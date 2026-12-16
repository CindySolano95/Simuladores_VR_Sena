using System.IO;
using System.Linq;
using Autohand;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Arma la escena jugable del módulo 4. Al reconstruirla se pierden los cambios hechos a mano en ella.</summary>
    public static partial class DieselSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel.unity";
        public const string OutputFolder = "Assets/SENA/Modulo_Diesel/Generado";
        private const float TableTop = 0.9f;

        private static ArtContext _art;
        private static DieselArtContract _contract;
        private static AutoHandRig _rig;
        private static Hand _left;
        private static Hand _right;
        private static GameObject _workshop;

        [MenuItem("SENA/Diésel/2. Reconstruir escena")]
        private static void BuildFromMenu()
        {
            const string warning = "Se reemplaza Modulo4_Diesel.unity y se pierden los cambios hechos a mano en ella.";
            if (EditorUtility.DisplayDialog("Reconstruir escena", warning, "Reconstruir", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Crea todo desde cero: interfaz del módulo, arte provisional, datos y escena.</summary>
        public static void BuildAll()
        {
            UiAtlas.RefreshPack("M4");
            DieselArt.BuildPlaceholders();
            Build();
        }

        public static void Build()
        {
            Output = OutputFolder;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _art = new ArtContext(DieselArt.Folder, ArtMode.Graybox);
            _contract = DieselArt.Contract;
            BuildLight();
            Transform flow = Node(null, "Flujo", Vector3.zero);
            _rig = Player(flow, out ScreenFader fader);
            AutoHandPlayer player = Object.FindAnyObjectByType<AutoHandPlayer>();
            (_left, _right) = (player.handLeft, player.handRight);
            _workshop = BuildWorkshop(Node(null, "Ambientes", Vector3.zero));

            Transform tasks = Node(null, "Tareas", Vector3.zero);
            TaskController[] controllers =
            {
                BuildPreparation(Node(tasks, "T1 Alistamiento", Vector3.zero)),
                BuildInspection(Node(tasks, "T2 Inspeccion", Vector3.zero))
            };

            ModuleRunner runner = flow.gameObject.AddComponent<ModuleRunner>();
            Set(runner, "module", DieselData.Module);
            Set(runner, "rules", DieselData.Rules);
            Set(runner, "tasks", controllers);
            Set(runner, "player", _rig);
            Set(runner, "mission", CommonPanels.Mission("M4", UnityEngine.Color.white, controllers.Length));
            Set(runner, "dialog", CommonPanels.Dialog());
            Set(runner, "result", CommonPanels.Result());
            Set(runner, "pauseMenu", CommonPanels.Pause());
            Set(runner, "hud", CommonPanels.Hud(controllers.Max(c => c.Definition.steps.Count), controllers.Length));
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

        /// <summary>Taller compartido por todas las estaciones: cada una ocupa el mismo lugar, en su momento.</summary>
        private static GameObject BuildWorkshop(Transform parent)
        {
            Transform root = Node(parent, "Taller", Vector3.zero);
            Fixed(root, "nave", Vector3.zero);
            BoxCollider floor = Fixed(root, "piso_bahia", Vector3.zero).Node.gameObject.AddComponent<BoxCollider>();
            floor.center = Vector3.down * 0.05f;
            floor.size = new Vector3(8f, 0.1f, 8f);
            Fixed(root, "vehiculo_diesel", new Vector3(-2.6f, 0f, 2f), -40f);
            Fixed(root, "panel_herramientas", new Vector3(0.9f, 1.1f, 3.88f));
            Fixed(root, "estanteria", new Vector3(3.6f, 0f, 1.8f), 90f);
            Fixed(root, "compresor", new Vector3(2.4f, 0f, 3.4f));
            Fixed(root, "extintor", new Vector3(-0.8f, 0f, 3.75f));
            return root.gameObject;
        }

        private static T Setup<T>(Transform station, int number, out Transform content, float panelDistance = 0.62f, float noticeHeight = 1.6f) where T : TaskController
        {
            content = Node(station, "Contenido", Vector3.zero);
            T task = station.gameObject.AddComponent<T>();
            Set(task, "definition", DieselData.Task(number));
            Set(task, "playerSpot", Node(station, "Persona", Vector3.zero));
            Set(task, "panelSpot", Node(station, "Panel", new Vector3(0f, 0f, panelDistance)));
            Set(task, "noticeSpot", Node(station, "Avisos", new Vector3(0f, noticeHeight, 1f)));
            Set(task, "hudSpot", Node(station, "Tablero", new Vector3(-1.05f, 1.53f, 0.9f), new Vector3(0f, -49f, 0f)));
            Set(task, "content", new[] { _workshop, content.gameObject });
            return task;
        }
    }
}
