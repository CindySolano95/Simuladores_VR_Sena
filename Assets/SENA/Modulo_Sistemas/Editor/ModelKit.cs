using Sena.Interaction;
using UnityEngine;
using Shared = Sena.EditorTools.ModelKit;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>
    /// Modelos y herramientas del módulo de sistemas. Conserva las llamadas del constructor de M05 y delega en el
    /// ModelKit compartido con la carpeta de modelos de este módulo; no tiene implementación propia.
    /// </summary>
    public static class ModelKit
    {
        public const string Models = "Assets/SENA/Modulo_Sistemas/PROYECTO/cosas/";

        /// <summary>Instancia un modelo centrado en su nodo. Con size mayor que cero ajusta su lado más largo.</summary>
        public static Transform Model(Transform parent, string file, Vector3 position, float size = 0f, Vector3 modelEuler = default, bool onBase = true, Vector3 euler = default, string skipMesh = null) =>
            Shared.Model(parent, Models, file, position, size, modelEuler, onBase, euler, skipMesh);

        /// <summary>Crea una herramienta a partir de un modelo, apoyada sobre la altura indicada.</summary>
        public static ToolItem Tool(Transform parent, string file, string display, Vector3 rest, float size, Vector3 modelEuler = default, Vector3? tip = null, float yaw = 0f, string skipMesh = null) =>
            Shared.Tool(parent, Models, file, display, rest, size, modelEuler, tip, yaw, skipMesh);
    }
}
