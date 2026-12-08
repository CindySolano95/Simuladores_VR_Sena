using System.IO;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using static Sena.Modulo.Sistemas.Editor.SceneKit;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Arma la escena jugable del módulo 5. Al reconstruirla se pierden los cambios hechos a mano en ella.</summary>
    public static partial class SistemasSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Modulo_Sistemas/Escenas/Modulo5_Sistemas.unity";
        private const float Top = 0.75f;
        private static readonly Vector3 OfficePosition = new Vector3(60f, 0f, 0f);

        private static AutoHandRig _rig;
        private static GameObject _workshop;
        private static GameObject _office;

        [MenuItem("SENA/Sistemas/2. Reconstruir escena")]
        private static void BuildFromMenu()
        {
            const string warning = "Se reemplaza Modulo5_Sistemas.unity y se pierden los cambios hechos a mano en ella.";
            if (EditorUtility.DisplayDialog("Reconstruir escena", warning, "Reconstruir", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildLight();
            Transform flow = Node(null, "Flujo", Vector3.zero);
            ScreenFader fader = BuildPlayer(flow);
            BuildEnvironments();

            Transform tasks = Node(null, "Tareas", Vector3.zero);
            TaskController[] controllers =
            {
                BuildKit(Node(tasks, "T1 Alistamiento", Vector3.zero)),
                BuildNetwork(Node(tasks, "T2 Instalacion", OfficePosition)),
                BuildMaintenance(Node(tasks, "T3 Mantenimiento", Vector3.zero)),
                BuildCapture(Node(tasks, "T4 Conexion", OfficePosition)),
                BuildClosing(Node(tasks, "T5 Cierre", Vector3.zero))
            };

            ModuleRunner runner = flow.gameObject.AddComponent<ModuleRunner>();
            Set(runner, "module", SistemasData.Module);
            Set(runner, "rules", SistemasData.Rules);
            Set(runner, "tasks", controllers);
            Set(runner, "player", _rig);
            Set(runner, "mission", CommonPanels.Mission("M5", UnityEngine.Color.white, controllers.Length));
            Set(runner, "dialog", CommonPanels.Dialog());
            Set(runner, "result", CommonPanels.Result());
            Set(runner, "pauseMenu", CommonPanels.Pause());
            Set(runner, "hud", CommonPanels.Hud(7, controllers.Length));
            Set(runner, "fader", fader);

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        private static void BuildLight()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.87f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.64f, 0.67f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.41f, 0.4f);
            RenderSettings.fog = false;
            Light light = Node(null, "Luz principal", Vector3.up * 3f, new Vector3(55f, 30f, 0f)).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.6f;
            light.shadows = LightShadows.None;
        }

        private static ScreenFader BuildPlayer(Transform flow)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SENA/Prefabs/XRPlayer_SENA.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            AutoHandPlayer player = instance.GetComponentInChildren<AutoHandPlayer>();
            // Todo está al alcance de la persona: no hay desplazamiento con palanca ni teletransporte.
            player.useMovement = false;
            foreach (Teleporter teleporter in instance.GetComponentsInChildren<Teleporter>(true)) teleporter.gameObject.SetActive(false);
            // Las manos de previsualización duplican el costo de física y no se usan.
            foreach (HandProjector projector in instance.GetComponentsInChildren<HandProjector>(true)) projector.gameObject.SetActive(false);

            Camera camera = player.headCamera;
            camera.tag = "MainCamera";
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0xDD, 0xE3, 0xE6, 0xFF);

            _rig = flow.gameObject.AddComponent<AutoHandRig>();
            Set(_rig, "player", player);

            Material black = Mat("Fundido", "Universal Render Pipeline/Unlit", UnityEngine.Color.black, true, 4500);
            GameObject cover = Shape(camera.transform, "Fundido", PrimitiveType.Quad, new Vector3(0f, 0f, 0.1f), Vector3.one, black);
            ScreenFader fader = flow.gameObject.AddComponent<ScreenFader>();
            Set(fader, "cover", cover.GetComponent<Renderer>());
            return fader;
        }

        private static void BuildEnvironments()
        {
            Transform parent = Node(null, "Ambientes", Vector3.zero);
            _workshop = Environment(parent, EnvironmentBuilder.WorkshopPath, Vector3.zero);
            _office = Environment(parent, EnvironmentBuilder.OfficePath, OfficePosition);
        }

        private static GameObject Environment(Transform parent, string path, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            instance.transform.position = position;
            return instance;
        }

        /// <summary>Mesa de trabajo y puntos comunes a todas las estaciones.</summary>
        private static T Setup<T>(Transform station, int number, GameObject environment, out Transform content) where T : TaskController
        {
            content = Node(station, "Contenido", Vector3.zero);
            Model(content, "TableWork.prefab", new Vector3(0f, 0f, 0.62f));
            BoxCollider table = Node(content, "Mesa_Colision", new Vector3(0f, Top / 2f, 0.62f)).gameObject.AddComponent<BoxCollider>();
            table.size = new Vector3(1.7f, Top, 0.8f);

            T task = station.gameObject.AddComponent<T>();
            Set(task, "definition", SistemasData.Task(number));
            Set(task, "playerSpot", Node(station, "Persona", Vector3.zero));
            // El panel va delante de los monitores y de la caja; los avisos, por encima de ellos.
            Set(task, "panelSpot", Node(station, "Panel", new Vector3(0f, 0f, 0.62f)));
            Set(task, "noticeSpot", Node(station, "Avisos", new Vector3(0f, 1.52f, 1.25f)));
            Set(task, "hudSpot", Node(station, "Tablero", new Vector3(-1.05f, 1.53f, 0.9f), new Vector3(0f, -49f, 0f)));
            Set(task, "content", new[] { environment, content.gameObject });
            return task;
        }

        /// <summary>Monitor con un lienzo interactivo de 720 × 420 sobre la pantalla.</summary>
        private static RectTransform Monitor(Transform content, Vector3 position, string background)
        {
            Material dark = Color("Oscuro", "#2B3036");
            Shape(content, "Base monitor", PrimitiveType.Cube, position + new Vector3(0f, 0.01f, 0.06f), new Vector3(0.26f, 0.02f, 0.18f), dark);
            Shape(content, "Soporte monitor", PrimitiveType.Cube, position + new Vector3(0f, 0.08f, 0.08f), new Vector3(0.05f, 0.16f, 0.03f), dark);
            Shape(content, "Monitor", PrimitiveType.Cube, position + new Vector3(0f, 0.32f, 0.03f), new Vector3(0.75f, 0.45f, 0.035f), dark);
            RectTransform canvas = Canvas(content, "Pantalla", position + new Vector3(0f, 0.32f, 0.008f), new Vector2(720, 420));
            Panel(canvas, background, Vector2.zero, canvas.sizeDelta);
            return canvas;
        }

        private static ToolItem At(ToolItem item, Vector3 position, Vector3 euler)
        {
            item.transform.localPosition = position;
            item.transform.localEulerAngles = euler;
            return item;
        }
    }
}
