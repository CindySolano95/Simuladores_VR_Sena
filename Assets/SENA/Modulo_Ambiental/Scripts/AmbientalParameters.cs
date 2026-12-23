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
        public WaterSettings water = new WaterSettings();
        public SoilSettings soil = new SoilSettings();
        public NoiseSettings noise = new NoiseSettings();

        private void OnValidate() => noise.Validate();
    }

    [Serializable]
    public sealed class KitSettings
    {
        [Tooltip("Segundos de tarea en que suena el pito del vehículo: avisa que la salida está cerca.")]
        [Min(1f)] public float hornSeconds = 50f;
    }

    /// <summary>Muestra de agua (tarea 2): cómo se llena el frasco y cómo lee la sonda.</summary>
    [Serializable]
    public sealed class WaterSettings
    {
        [Tooltip("Segundos con la boca contra la corriente, bajo el agua, para que el frasco se llene.")]
        [Min(0.1f)] public float fillSeconds = 1.5f;
        [Tooltip("Qué tan alineada debe ir la boca: 0,5 deja 60° de margen hacia abajo al entrar y hacia la corriente al llenar.")]
        [Range(0.2f, 0.95f)] public float facing = 0.5f;
        [Tooltip("Metros bajo la superficie a los que la boca ya cuenta como sumergida.")]
        [Min(0f)] public float mouthDepth = 0.02f;

        [Header("Sonda del multiparámetro")]
        [Tooltip("Segundos quieta dentro del frasco, sin tocar fondo ni paredes, para que la lectura quede «Fijo».")]
        [Min(0.5f)] public float stabilizeSeconds = 3f;
        [Tooltip("Radio y alto del espacio interior del frasco, en metros.")]
        [Min(0.005f)] public float innerRadius = 0.028f;
        [Min(0.02f)] public float innerHeight = 0.13f;
        [Tooltip("Cercanía al vidrio que ya cuenta como tocarlo, en metros.")]
        [Min(0.001f)] public float wallMargin = 0.005f;
        [Tooltip("Temperatura que marca la pantalla al quedar fija, en °C. La planilla ofrece esta y dos más.")]
        public float temperature = 18.4f;
    }

    /// <summary>Muestra de suelo (tarea 3): cuánto se gira el barreno y cuánto se puede inclinar.</summary>
    [Serializable]
    public sealed class SoilSettings
    {
        [Tooltip("Metros desde el suelo hasta la marca roja del barreno.")]
        [Min(0.05f)] public float depth = 0.2f;
        [Tooltip("Grados de giro de la muñeca que hacen falta para llegar a la marca. 360: unas cuatro vueltas de muñeca.")]
        [Min(45f)] public float turnDegrees = 360f;
        [Tooltip("Grados desde la vertical que todavía cuentan como barreno derecho.")]
        [Range(3f, 30f)] public float maxTilt = 10f;
        [Tooltip("Metros que las manos se corren sin querer al girar la muñeca: hasta ahí el barreno no se inclina.")]
        [Min(0f)] public float leanDeadZone = 0.06f;
        [Tooltip("Metros del mango a la punta: con más palanca, el mismo corrimiento de las manos lo inclina menos.")]
        [Min(0.3f)] public float lever = 0.95f;
        [Tooltip("Segundos con la punta del barreno sobre la bolsa para que la tierra pase.")]
        [Min(0.1f)] public float bagSeconds = 0.4f;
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
