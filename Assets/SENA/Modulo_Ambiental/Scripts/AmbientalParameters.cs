using System;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Valores ajustables del módulo de Monitoreo Ambiental. Los eventos, metas y pesos están en los datos de cada tarea.</summary>
    [CreateAssetMenu(menuName = "SENA/Ambiental/Parámetros", fileName = "Parametros_Ambiental")]
    public sealed class AmbientalParameters : ScriptableObject
    {
        public KitSettings kit = new KitSettings();
    }

    [Serializable]
    public sealed class KitSettings
    {
        [Tooltip("Segundos de tarea en que suena el pito del vehículo: avisa que la salida está cerca.")]
        [Min(1f)] public float hornSeconds = 50f;
    }
}
