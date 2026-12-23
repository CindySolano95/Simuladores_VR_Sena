using System;
using Sena.Core;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Valores ajustables del módulo de Monitoreo Ambiental. Los eventos, metas y pesos están en los datos de cada tarea.</summary>
    [CreateAssetMenu(menuName = "SENA/Ambiental/Parámetros", fileName = "Parametros_Ambiental")]
    public sealed class AmbientalParameters : ScriptableObject
    {
        public KitSettings kit = new KitSettings();
        public NoiseSettings noise = new NoiseSettings();

        private void OnValidate() => noise.Validate();
    }

    [Serializable]
    public sealed class KitSettings
    {
        [Tooltip("Segundos de tarea en que suena el pito del vehículo: avisa que la salida está cerca.")]
        [Min(1f)] public float hornSeconds = 50f;
    }

    /// <summary>Medición de ruido (tarea 4): capturas, interferencias y lo que marca el sonómetro.</summary>
    [Serializable]
    public sealed class NoiseSettings
    {
        /// <summary>Memoria de la última combinación de interferencias en este visor.</summary>
        public const string LastInterferencesKey = "MON.T4";

        [Tooltip("Segundos que dura cada captura.")]
        [Min(1f)] public float captureSeconds = 10f;
        [Tooltip("Capturas que hay que guardar para terminar, sean válidas o no.")]
        [Min(1)] public int captures = 2;

        [Tooltip("Avión, perro y ráfaga: dos distintas por partida, una en el primer intento de cada captura.")]
        public AnomalyCatalog interferences = new AnomalyCatalog { variants = new[] { "avion", "perro", "rafaga" }, perRun = 2, required = true };
        [Tooltip("Segundos desde que empieza la captura hasta que aparece la interferencia: entre el mínimo (x) y el máximo (y).")]
        public Vector2 onsetRange = new Vector2(2f, 5f);
        [Tooltip("Segundos que la interferencia se oye y se ve.")]
        [Min(1f)] public float visibleSeconds = 6f;

        [Header("Pantalla del sonómetro")]
        [Tooltip("Decibeles con solo la maquinaria de fondo: entre x e y.")]
        public Vector2 calmLevel = new Vector2(62f, 66f);
        [Tooltip("Decibeles mientras dura una interferencia: entre x e y.")]
        public Vector2 loudLevel = new Vector2(78f, 86f);

        /// <summary>
        /// Ajusta lo que haría imposible la tarea: cada captura trae una interferencia distinta, así que no puede haber más
        /// capturas que interferencias, y cada interferencia sale antes de que la captura termine.
        /// </summary>
        public void Validate()
        {
            int available = interferences.variants?.Length ?? 0;
            captures = Mathf.Clamp(captures, 1, Mathf.Max(1, available));
            interferences.perRun = captures;
            captureSeconds = Mathf.Max(1f, captureSeconds);
            onsetRange.y = Mathf.Clamp(onsetRange.y, 0f, captureSeconds - 0.5f);
            onsetRange.x = Mathf.Clamp(onsetRange.x, 0f, onsetRange.y);
        }
    }
}
