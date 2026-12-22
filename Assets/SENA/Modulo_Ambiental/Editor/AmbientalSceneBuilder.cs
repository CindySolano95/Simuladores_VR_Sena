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

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Pone el jugador y las estaciones dentro de la escena del diseñador. Todo lo generado cuelga de un solo objeto y al
    /// reconstruir solo se reemplaza ese objeto: el ambiente, los materiales y las luces no se tocan.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        public const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";
        private const string OutputFolder = "Assets/SENA/Modulo_Ambiental/Generado";
        private const string GeneratedRoot = "Monitoreo Ambiental (generado)";

        // Las estaciones son de pie: con los ojos más abajo, la persona sube hasta la altura cómoda.
        private const float SeatedEyesBelow = 1.4f;
        // Hasta los cerros del fondo; después, la niebla del diseñador ya lo cubre todo.
        private const float ViewDistance = 700f;

        private static GameObject[] Roots => EditorSceneManager.GetActiveScene().GetRootGameObjects();

        [MenuItem("SENA/Ambiental/1. Actualizar módulo en la escena")]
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

            Transform flow = Node(null, "Flujo", Vector3.zero);
            AutoHandRig rig = BuildPlayer(flow, out ScreenFader fader);
            StationStop[] stops = BuildStops(Node(null, "Estaciones", Vector3.zero));

            StationTour tour = flow.gameObject.AddComponent<StationTour>();
            Set(tour, "stops", stops);
            DialogPanel dialog = CommonPanels.Dialog();
            // El panel común está hecho para leerse de cerca; aquí va más lejos y se agranda en la misma medida.
            dialog.transform.localScale = Vector3.one * PanelScale;
            Set(tour, "dialog", dialog);
            Set(tour, "player", rig);
            Set(tour, "fader", fader);

            GroupGenerated(before);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        /// <summary>Raíces vacías que quedaron sin su paquete de origen. No dibujan nada y en el visor solo dan errores.</summary>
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
            Set(rig, "lowestCredibleEyes", SeatedEyesBelow);
            // La persona despeja un solo lado de su cuarto: todas las estaciones quedan hacia ahí.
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
