using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Sena.EditorTools.SceneKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Escena del garaje: es del modelado y el módulo vive dentro de ella. Todo lo generado cuelga de un solo objeto,
    /// y al reconstruir solo se reemplaza ese objeto. El ambiente, las luces y lo que se agregue a mano no se tocan.
    /// </summary>
    public static partial class DieselSceneBuilder
    {
        private const string GarageRoot = "Garaje";
        private const string GeneratedRoot = "Motores Diésel (generado)";
        private const string SamplesRoot = "Modelos de muestra (apagados)";

        // Altura del banco de la pared del fondo, donde trabaja la estación 1.
        private const float BenchTop = 0.93f;
        // Lugar de la persona en cada estación, dentro del garaje.
        private static readonly Vector3 AtBench = new Vector3(-0.4f, 0f, 3.14f);
        private static readonly Vector3 AtEngine = new Vector3(0.6f, 0f, 0.9f);

        private static GameObject[] Roots => EditorSceneManager.GetActiveScene().GetRootGameObjects();

        /// <summary>Abre la escena, quita lo generado antes y devuelve el ambiente.</summary>
        private static GameObject OpenGarage()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject garage = Roots.FirstOrDefault(r => r.name == GarageRoot);
            if (garage == null) throw new MissingReferenceException($"{ScenePath} no tiene el objeto {GarageRoot}.");
            Object.DestroyImmediate(Roots.FirstOrDefault(r => r.name == GeneratedRoot));
            if (Roots.All(r => r.name != SamplesRoot)) SetSamplesAside();
            return garage;
        }

        /// <summary>Reúne bajo un solo objeto todo lo que se creó desde que se abrió la escena.</summary>
        private static void GroupGenerated(ICollection<GameObject> before)
        {
            GameObject[] created = Roots.Where(r => !before.Contains(r)).ToArray();
            Transform group = Node(null, GeneratedRoot, Vector3.zero);
            foreach (GameObject root in created) root.transform.SetParent(group, true);
        }

        private static void BuildSurroundings()
        {
            BoxCollider floor = Node(null, "Piso", Vector3.down * 0.05f).gameObject.AddComponent<BoxCollider>();
            floor.size = new Vector3(8f, 0.1f, 11f);
            // La iluminación calculada es tenue y los objetos que se mueven no la reciben completa: una luz suave los aclara.
            Light fill = Node(null, "Luz de relleno", Vector3.up * 3f, new Vector3(50f, 20f, 0f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.7f;
            fill.shadows = LightShadows.None;
        }

        /// <summary>
        /// Una sola vez: agrupa y apaga los modelos sueltos y la cámara que el modelado dejó como muestra. Cada estación pone
        /// sus propios objetos a partir de los mismos archivos. La etiqueta evita que las muestras entren al APK.
        /// </summary>
        private static void SetSamplesAside()
        {
            GameObject[] samples = Roots.Where(IsSample).ToArray();
            GameObject group = Node(null, SamplesRoot, Vector3.zero).gameObject;
            group.tag = "EditorOnly";
            foreach (GameObject sample in samples) sample.transform.SetParent(group.transform, true);
            group.SetActive(false);
        }

        /// <summary>Objetos de muestra, cámaras y efectos. Las luces, sondas, reflejos y el ambiente no lo son.</summary>
        private static bool IsSample(GameObject root) =>
            root.name != GarageRoot
            && root.GetComponentInChildren<Light>(true) == null
            && (root.GetComponentInChildren<MeshRenderer>(true) != null || root.GetComponentInChildren<Camera>(true) != null
                || root.GetComponentInChildren<ParticleSystem>(true) != null);
    }
}
