using System.Collections.Generic;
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
using static Sena.EditorTools.StationKit;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Pone el jugador y las paradas dentro de la finca del diseñador. Todo lo generado cuelga de un solo objeto y al
    /// reconstruir solo se reemplaza ese objeto: el ambiente, los materiales y las luces no se tocan.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Modulo_Agro/Escenas/Modulo2_Agro.unity";
        private const string OutputFolder = "Assets/SENA/Modulo_Agro/Generado";
        private const string GeneratedRoot = "Producción Agropecuaria (generado)";
        public const string ModuleKey = "M2";
        public const int TaskCount = 5;

        // Las paradas son de pie: con los ojos más abajo, la persona sube hasta la altura cómoda.
        private const float SeatedEyes = 1.4f;
        // La niebla del diseñador cubre todo desde los 520 m: más allá no hay nada que dibujar.
        private const float ViewDistance = 600f;

        private static readonly string[] ArtRootNames = { "Finca_SENA_Modulo2", "Instancias_Meshy", "Animales_y_Personas" };

        private static GameObject[] Roots => EditorSceneManager.GetActiveScene().GetRootGameObjects();

        [MenuItem("SENA/Agropecuaria/1. Actualizar módulo en la escena")]
        private static void BuildFromMenu()
        {
            string warning = $"Se vuelve a crear «{GeneratedRoot}» y se pierde lo que se haya cambiado a mano dentro de ese objeto. El resto de la escena no se toca.";
            if (EditorUtility.DisplayDialog("Actualizar módulo", warning, "Actualizar", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            Output = OutputFolder;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Object.DestroyImmediate(Roots.FirstOrDefault(r => r.name == GeneratedRoot));
            RemoveBrokenObjects();
            GameObject[] before = Roots;

            // El arte de la finca viene en dos raíces: lo modelado a mano y las instancias de Meshy.
            TaskKit.ArtRoots = ArtRootNames.Select(name => Roots.Single(r => r.name == name).transform).ToArray();

            Transform flow = Node(null, "Flujo", Vector3.zero);
            AutoHandRig rig = BuildPlayer(flow, out ScreenFader fader);
            StationStop[] stops = BuildStops(Node(null, "Paradas", Vector3.zero));

            TaskController[] tasks = BuildTasks(stops, Node(null, "Registro de la maleta", Vector3.zero).gameObject.AddComponent<PackedKit>());
            ModuleRunner runner = flow.gameObject.AddComponent<ModuleRunner>();
            Set(runner, "module", AgroData.Module);
            Set(runner, "rules", AgroData.Rules);
            Set(runner, "tasks", tasks);
            Set(runner, "player", rig);
            Set(runner, "mission", Farther(CommonPanels.Mission(ModuleKey, TaskCount)));
            Set(runner, "dialog", Farther(CommonPanels.Dialog()));
            Set(runner, "result", Farther(CommonPanels.Result()));
            Set(runner, "pauseMenu", Farther(CommonPanels.Pause()));
            Set(runner, "hud", CommonPanels.Hud(tasks.Max(t => t.Definition.steps.Count)));
            Set(runner, "fader", fader);
            TaskKit.AssistPointers(tasks);

            IntegrateLot();
            GroupGenerated(before);
            AgroData.EnsureTasks();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        /// <summary>Las tareas que ya están armadas, en orden. Cada hito agrega la suya.</summary>
        /// <param name="packed">Lo que entró a la maleta: lo escribe el alistamiento y lo leen las tareas de campo.</param>
        private static TaskController[] BuildTasks(StationStop[] stops, PackedKit packed)
        {
            StationStop Named(string name) => stops.Single(s => s.name == name);
            AgroKitTask kit = BuildKit(stops.First(s => s.Station == 1), packed);
            return new TaskController[]
            {
                kit,
                BuildPlanting(Named("T2 Elegir zona"), Named("T2 Siembra"), Named("T2 Guardar"), packed, kit),
                BuildCalves(Named("T3 Corral"), Named("T3 Ternero"), Named("T3 Comedero"), packed, kit),
                BuildPump(Named("T4 Verificar bomba"), Named("T4 Aplicación")),
                BuildDispatch(Named("T5 Pesaje"), Named("T5 Cierre"))
            };
        }

        /// <summary>
        /// Raíces vacías que quedaron sin su paquete de origen: el XR Origin y el XR Interaction Manager del paquete que el
        /// proyecto no usa, el módulo de entrada del EventSystem y los scripts de prueba del diseñador. No dibujan nada.
        /// </summary>
        private static void RemoveBrokenObjects()
        {
            foreach (GameObject root in Roots.Where(IsBroken)) Object.DestroyImmediate(root);
        }

        private static bool IsBroken(GameObject root) =>
            root.transform.childCount == 0 && !root.TryGetComponent(out Renderer _)
            && (PrefabUtility.IsPrefabAssetMissing(root) || GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) > 0);

        private static AutoHandRig BuildPlayer(Transform flow, out ScreenFader fader)
        {
            AutoHandRig rig = Player(flow, out fader);
            Set(rig, "lowestCredibleEyes", SeatedEyes);
            // La persona despeja un solo lado de su cuarto: todas las paradas quedan hacia ahí.
            Set(rig, "keepRealFront", true);
            AutoHandPlayer player = Object.FindAnyObjectByType<AutoHandPlayer>();
            // Sin desplazamiento, el cuerpo no cae ni lo empujan.
            Rigidbody body = player.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            // El jugador común viene para interiores: aquí se ven el cielo y los cerros del diseñador.
            player.headCamera.clearFlags = CameraClearFlags.Skybox;
            player.headCamera.farClipPlane = ViewDistance;
            return rig;
        }

        /// <summary>Reúne bajo un solo objeto todo lo que se creó desde que se abrió la escena.</summary>
        private static void GroupGenerated(ICollection<GameObject> before)
        {
            GameObject[] created = Roots.Where(r => !before.Contains(r)).ToArray();
            Transform group = Node(null, GeneratedRoot, Vector3.zero);
            foreach (GameObject root in created) root.transform.SetParent(group, true);
        }
    }
}
