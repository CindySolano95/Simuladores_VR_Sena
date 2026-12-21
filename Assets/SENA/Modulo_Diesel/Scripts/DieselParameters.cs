using System;
using Sena.Core;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Valores técnicos del módulo que el instructor puede ajustar sin tocar código.
    /// Los marcados «por validar» son provisionales.
    /// </summary>
    [CreateAssetMenu(menuName = "SENA/Diésel/Parámetros", fileName = "Parametros_Diesel")]
    public sealed class DieselParameters : ScriptableObject
    {
        [Header("Tarea 2 · Inspección técnica")]
        public InspectionParameters inspection = new InspectionParameters();
        [Header("Tarea 3 · Tapa de válvulas")]
        public CoverParameters cover = new CoverParameters();
        [Header("Tarea 4 · Emisiones")]
        public EmissionsParameters emissions = new EmissionsParameters();
        [Header("Tarea 5 · Orden de trabajo")]
        [Tooltip("Por validar con el instructor. Si cambian los textos, hay que reconstruir la escena.")]
        public FormField[] workOrder = Array.Empty<FormField>();
    }

    /// <summary>Campo de selección de una planilla y su respuesta.</summary>
    [Serializable]
    public sealed class FormField
    {
        public string title;
        public string[] options = Array.Empty<string>();
        [Tooltip("Posición de la opción correcta, desde cero.")]
        [Min(0)] public int expected;
    }

    [Serializable]
    public sealed class InspectionParameters
    {
        [Tooltip("Por validar (PV-04): presión de suministro que muestra el escáner.")]
        [Min(1f)] public float pressurePsi = 58f;
        [Tooltip("Segundos de «Estabilizando…» antes de que el valor quede fijo.")]
        [Range(1f, 15f)] public float stabilizeSeconds = 4f;
        [Tooltip("Grados que se gira la rosca de seguridad para que el acople no fugue.")]
        [Range(20f, 180f)] public float threadDegrees = 40f;
        [Tooltip("Componente evaluado. Si cambian los textos, hay que reconstruir la escena.")]
        public FormField component = new FormField();
        [Tooltip("Opciones de presión de la planilla. La correcta debe coincidir con la del escáner.")]
        public FormField pressure = new FormField();
    }

    [Serializable]
    public sealed class CoverParameters
    {
        [Tooltip("Por validar (PV-02): orden de aflojado. Cada número es la posición del perno: fila del frente de izquierda a derecha y luego la de atrás.")]
        public int[] looseningOrder = Array.Empty<int>();
        [Range(0.3f, 5f)] public float secondsPerBolt = 1.5f;
        [Range(5f, 60f)] public float maxTilt = 25f;
    }

    [Serializable]
    public sealed class EmissionsParameters
    {
        /// <summary>Con esta clave se recuerda en el visor la última partida. No debe cambiar.</summary>
        public const string LastInterferencesKey = "MOT.T4.ultimas_interferencias";

        public TimedCaptureSettings capture = new TimedCaptureSettings();
        public AnomalyCatalog interferences = new AnomalyCatalog();
        [Tooltip("Segundos de la captura en los que puede aparecer una interferencia (mínimo y máximo).")]
        public Vector2 onsetRange = new Vector2(3f, 6f);
        [Tooltip("Segundos que tarda en despejarse una interferencia.")]
        [Range(0.5f, 10f)] public float visibleSeconds = 3f;
    }
}
