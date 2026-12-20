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
    /// <summary>Pone el módulo 4 dentro de la escena del garaje. Solo reemplaza lo que él mismo generó.</summary>
    public static partial class DieselSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel_Garaje.unity";
        public const string OutputFolder = "Assets/SENA/Modulo_Diesel/Generado";

        private static ArtContext _art;
        private static DieselArtContract _contract;
        private static AutoHandRig _rig;
        private static Hand _left;
        private static Hand _right;
        private static GameObject _workshop;

        // Las estaciones son de pie. Con los ojos más abajo (sentado o con el piso mal leído), la mesa y el motor
        // quedan a la altura de la cara y tapan los paneles: la persona sube hasta la altura cómoda.
        private const float SeatedEyesBelow = 1.4f;
        // La lista de pasos se ve sin apartar la mirada del motor. Los avisos salen corridos a la derecha para no taparla.
        private static readonly Vector3 HudBesideEngine = new Vector3(-0.69f, 1.5f, 1.1f);
        private const float NoticeOffset = 0.2f;

        [MenuItem("SENA/Diésel/2. Actualizar módulo en el garaje")]
        private static void BuildFromMenu()
        {
            string warning = $"Se vuelve a crear «{GeneratedRoot}» y se pierde lo que se haya cambiado a mano dentro de ese objeto. El resto de la escena no se toca.";
            if (EditorUtility.DisplayDialog("Actualizar módulo", warning, "Actualizar", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Prepara la interfaz entregada, el arte y los datos, y actualiza la escena.</summary>
        public static void BuildAll()
        {
            UiAtlas.RefreshPack("M4");
            DieselArt.BuildPrefabs();
            Build();
        }

        public static void Build()
        {
            Output = OutputFolder;
            _art = new ArtContext(DieselArt.Folder, ArtMode.Graybox);
            _contract = DieselArt.Contract;
            _workshop = OpenGarage();
            GameObject[] before = Roots;
            BuildSurroundings();
            Transform flow = Node(null, "Flujo", Vector3.zero);
            _rig = Player(flow, out ScreenFader fader);
            AutoHandPlayer player = Object.FindAnyObjectByType<AutoHandPlayer>();
            (_left, _right) = (player.handLeft, player.handRight);
            Set(_rig, "lowestCredibleEyes", SeatedEyesBelow);
            // La persona despeja un solo lado de su cuarto: todas las estaciones quedan hacia ahí.
            Set(_rig, "keepRealFront", true);
            // Sin desplazamiento, el cuerpo no cae ni lo empujan.
            Rigidbody body = player.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            Transform tasks = Node(null, "Tareas", Vector3.zero);
            TaskController[] controllers =
            {
                BuildPreparation(Node(tasks, "T1 Alistamiento", AtBench)),
                BuildInspection(Node(tasks, "T2 Inspeccion", AtEngine)),
                BuildCover(Node(tasks, "T3 Desmonte", AtEngine)),
                BuildEmissions(Node(tasks, "T4 Emisiones", AtEngine)),
                BuildClosing(Node(tasks, "T5 Cierre", AtEngine))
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

            GroupGenerated(before);
            DieselArt.SaveOwnAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        private static T Setup<T>(Transform station, int number, out Transform content, float panelDistance = 0.62f, Vector3? notices = null, Vector3? hud = null, float hudYaw = -32f) where T : TaskController
        {
            content = Node(station, "Contenido", Vector3.zero);
            T task = station.gameObject.AddComponent<T>();
            Set(task, "definition", DieselData.Task(number));
            Set(task, "playerSpot", Node(station, "Persona", Vector3.zero));
            Set(task, "panelSpot", Node(station, "Panel", new Vector3(0f, 0f, panelDistance)));
            Set(task, "noticeSpot", Node(station, "Avisos", notices ?? new Vector3(NoticeOffset, 1.72f, 1f)));
            Set(task, "hudSpot", Node(station, "Tablero", hud ?? HudBesideEngine, new Vector3(0f, hudYaw, 0f)));
            Set(task, "content", new[] { _workshop, content.gameObject });
            return task;
        }
    }
}
