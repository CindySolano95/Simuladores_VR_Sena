using System;
using UnityEngine;

namespace Sena.EditorTools
{
    /// <summary>
    /// Graybox: el arte puede faltar y se usan sustitutos y anclajes provisionales, con aviso.
    /// Production: todo debe ser arte definitivo; un faltante, un duplicado o un provisional detiene la construcción.
    /// </summary>
    public enum ArtMode { Graybox, Production }

    /// <summary>Punto de interacción con nombre convenido dentro del arte (ANC_*, TIP, SLOT).</summary>
    [Serializable]
    public sealed class AnchorSpec
    {
        [Tooltip("Nombre exacto del objeto vacío dentro del modelo, por ejemplo ANC_PERNO_01 o TIP.")]
        public string name;

        [Tooltip("Posición provisional, relativa al nodo del modelo, mientras el arte no traiga el anclaje.")]
        public Vector3 position;

        [Tooltip("Giro provisional, relativo al nodo del modelo. Convención: +Y sigue el eje de trabajo.")]
        public Vector3 euler;
    }

    /// <summary>
    /// Datos de un modelo del contrato de arte: archivo, tamaño del sustituto provisional y anclajes esperados.
    /// Los valores provisionales viven en datos, no en el código del constructor.
    /// </summary>
    [Serializable]
    public sealed class ModelSpec
    {
        [Tooltip("Archivo relativo a la carpeta de arte del módulo, por ejemplo MOT_motor.prefab.")]
        public string file;

        [Tooltip("Tamaño real en metros del sustituto provisional (ancho, alto, fondo). Se apoya en su base.")]
        public Vector3 placeholderSize = new Vector3(0.1f, 0.1f, 0.1f);

        [Tooltip("Anclajes que el arte debe traer, con su posición provisional.")]
        public AnchorSpec[] anchors = Array.Empty<AnchorSpec>();
    }
}
