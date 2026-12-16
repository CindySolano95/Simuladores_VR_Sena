using System.Linq;
using Sena.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Garaje del módulo. Parte de la escena del modelado, que nunca se modifica, y conserva su iluminación calculada.
    /// De ella solo se quitan los objetos sueltos: cada estación pone los suyos.
    /// </summary>
    public static partial class DieselSceneBuilder
    {
        private const string GarageScene = "Assets/SENA/Modulo_Diesel/Escenas/Garaje.unity";
        private const string GarageRoot = "Garaje";

        // Altura del banco de la pared del fondo, donde trabaja la estación 1.
        private const float BenchTop = 0.93f;
        // Lugar de la persona en cada estación, dentro del garaje.
        private static readonly Vector3 AtBench = new Vector3(-0.4f, 0f, 3.14f);
        private static readonly Vector3 AtEngine = new Vector3(0.6f, 0f, 0.9f);

        private static GameObject OpenGarage()
        {
            EditorSceneManager.OpenScene(GarageScene, OpenSceneMode.Single);
            GameObject garage = null;
            foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == GarageRoot) garage = root;
                else if (IsLoose(root)) Object.DestroyImmediate(root);
            }
            if (garage == null) throw new MissingReferenceException($"{GarageScene} no tiene el objeto {GarageRoot}.");

            BoxCollider floor = Node(null, "Piso", Vector3.down * 0.05f).gameObject.AddComponent<BoxCollider>();
            floor.size = new Vector3(8f, 0.1f, 11f);
            // La iluminación calculada es tenue y los objetos que se mueven no la reciben completa: una luz suave los aclara.
            Light fill = Node(null, "Luz de relleno", Vector3.up * 3f, new Vector3(50f, 20f, 0f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.7f;
            fill.shadows = LightShadows.None;
            return garage;
        }

        /// <summary>Objetos de muestra, cámaras y efectos. Las luces, sondas y reflejos se conservan.</summary>
        private static bool IsLoose(GameObject root) =>
            root.GetComponentInChildren<Light>(true) == null
            && (root.GetComponentInChildren<MeshRenderer>(true) != null || root.GetComponentInChildren<Camera>(true) != null
                || root.GetComponentInChildren<ParticleSystem>(true) != null);
    }
}
