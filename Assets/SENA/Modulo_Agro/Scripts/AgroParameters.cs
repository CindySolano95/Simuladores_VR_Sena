using System;
using Sena.Core;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>Valores ajustables de Producción Agropecuaria. Los eventos, metas y pesos de la evaluación están en los datos de cada tarea.</summary>
    [CreateAssetMenu(menuName = "SENA/Agropecuaria/Parámetros", fileName = "Parametros_Agro")]
    public sealed class AgroParameters : ScriptableObject
    {
        public StoreroomSettings storeroom = new StoreroomSettings();
        public PlantingSettings planting = new PlantingSettings();
        public CalfSettings calves = new CalfSettings();
        public SpraySettings spray = new SpraySettings();
        public DispatchSettings dispatch = new DispatchSettings();
    }

    /// <summary>Alistamiento en la bodega (tarea 1).</summary>
    [Serializable]
    public sealed class StoreroomSettings
    {
        [Tooltip("Segundos de tarea en que suena el motor del vehículo: avisa que la salida al lote está cerca.")]
        [Min(1f)] public float engineSeconds = 50f;
    }

    /// <summary>Siembra del cafeto en el lote (tarea 2).</summary>
    [Serializable]
    public sealed class PlantingSettings
    {
        [Tooltip("Metros de cinta entre el cafeto y la estaca: la distancia de siembra.")]
        [Min(1f)] public float spacing = 6f;
        [Tooltip("Metros por segundo que sale la cinta mientras la persona apunta la carcasa hacia el cafeto.")]
        [Min(0.5f)] public float tapeSpeed = 3f;
        [Tooltip("Grados entre la carcasa y la dirección al cafeto que todavía cuentan como apuntarle.")]
        [Range(10f, 80f)] public float tapeAim = 45f;
        [Tooltip("Metros desde el suelo hasta la marca roja del barreno.")]
        [Min(0.05f)] public float depth = 0.15f;
        [Tooltip("Grados de giro de la muñeca que hacen falta para llegar a la marca.")]
        [Min(45f)] public float turnDegrees = 300f;
        [Tooltip("Grados desde la vertical que todavía cuentan como barreno derecho.")]
        [Range(3f, 30f)] public float maxTilt = 12f;
        [Tooltip("Metros que las manos se corren sin querer al girar la muñeca: hasta ahí el barreno no se inclina.")]
        [Min(0f)] public float leanDeadZone = 0.06f;
        [Tooltip("Metros del mango a la punta del barreno corto del lote.")]
        [Min(0.3f)] public float lever = 0.66f;
        [Tooltip("Metros entre la mano libre y la bolsa, con la plántula en la otra mano, para quitarle la bolsa.")]
        [Min(0.03f)] public float unbagDistance = 0.12f;
    }

    /// <summary>Revisión y alimentación de los terneros (tarea 3).</summary>
    [Serializable]
    public sealed class CalfSettings
    {
        /// <summary>Memoria del último peligro del corral en este visor.</summary>
        public const string LastHazardKey = "PRO.T3";
        /// <summary>Vidrio roto en el piso: se retira.</summary>
        public const string Sharp = "cortante";
        /// <summary>Piso mojado y liso: se señala y se evita.</summary>
        public const string Slippery = "resbalosa";

        [Tooltip("Grados entre hacia dónde mira la cabeza del animal y la persona desde los que ya cuenta como costado (x) y hasta los que deja de contar (y). Más cerca de la cabeza es de frente; más lejos, por detrás.")]
        [Range(10f, 90f)] public float sideFrom = 40f;
        [Range(90f, 170f)] public float sideTo = 125f;

        [Tooltip("Un objeto cortante o una zona resbalosa: uno por ejecución, sin repetir el de la anterior.")]
        public AnomalyCatalog hazards = new AnomalyCatalog { variants = new[] { Sharp, Slippery }, perRun = 1, required = true };

        [Tooltip("Segundos de contacto quieto en la base de la cola hasta que el termómetro marca.")]
        [Min(1f)] public float measureSeconds = 5f;
        [Tooltip("Lo que marca el termómetro, en grados Celsius.")]
        public float temperature = 38.5f;
        [Tooltip("Metros desde la silueta hasta donde la punta todavía cuenta como bien puesta.")]
        [Min(0.01f)] public float tipRadius = 0.06f;
        [Tooltip("Metros por segundo de la punta desde los que el termómetro se da por movido y la lectura empieza de nuevo.")]
        [Min(0.02f)] public float steadySpeed = 0.15f;

        [Tooltip("Kilos de concentrado que hay que servir.")]
        [Min(0.1f)] public double ration = 2.0;
        [Tooltip("Kilos de más o de menos que todavía cuentan como la ración.")]
        [Min(0f)] public double tolerance = 0.1;
        [Tooltip("Lo que pesa el balde vacío, en kilos: sin la tara, la báscula lo suma.")]
        [Min(0f)] public double bucketKilograms = 0.6;
        [Tooltip("Kilos por segundo que salen del bulto inclinado sobre el balde.")]
        [Min(0.05f)] public float pourRate = 0.5f;
        [Tooltip("Grados desde la vertical hacia abajo con los que la boca todavía vierte.")]
        [Range(10f, 90f)] public float pourTilt = 75f;
        [Tooltip("Metros que hay que mover el palín sobre los restos del comedero para vaciarlo.")]
        [Min(0.1f)] public float scrapeDistance = 1.2f;

        [Tooltip("Segundos y fuerza de la vibración al elegir mal o al servir sobre los restos.")]
        [Min(0f)] public float buzzSeconds = 0.35f;
        [Range(0f, 1f)] public float buzzStrength = 0.7f;
    }

    /// <summary>Aplicación con bomba de espalda en el surco (tarea 4).</summary>
    [Serializable]
    public sealed class SpraySettings
    {
        /// <summary>Memoria de la última combinación de eventos en este visor.</summary>
        public const string LastInterferencesKey = "PRO.T4";
        /// <summary>Evento sin interferencia: la aplicación es válida.</summary>
        public const string Calm = "calma";
        /// <summary>Evento de la boquilla obstruida: deja de salir producto hasta despresurizar y limpiar.</summary>
        public const string Blocked = "boquilla";

        [Tooltip("Bombeos de la palanca hasta la presión de trabajo.")]
        [Min(1)] public int strokes = 6;
        [Tooltip("Segundos de la prueba de aspersión fuera del surco.")]
        [Min(0.2f)] public float testSeconds = 1f;
        [Tooltip("Segundos con el gatillo apretado sobre el surco que dura cada aplicación.")]
        [Min(1f)] public float applicationSeconds = 10f;
        [Tooltip("Aplicaciones que hay que completar.")]
        [Min(1)] public int applications = 2;

        [Tooltip("Viento fuerte, paso de una persona o el perro, boquilla obstruida y calma: uno distinto por aplicación. Como la calma sale a lo sumo una vez, siempre hay al menos una condición adversa.")]
        public AnomalyCatalog events = new AnomalyCatalog { variants = new[] { "viento", "paso", Blocked, Calm }, perRun = 2, required = true };
        [Tooltip("Segundos desde que empieza la aplicación hasta que aparece el evento: entre el mínimo (x) y el máximo (y).")]
        public Vector2 onsetRange = new Vector2(2f, 5f);
        [Tooltip("Segundos que dura el viento o el paso. La boquilla sigue tapada hasta limpiarla.")]
        [Min(1f)] public float visibleSeconds = 5f;

        [Tooltip("Distancia mínima entre la boquilla y el visor, en metros. Más cerca es un error de seguridad.")]
        [Min(0.05f)] public float faceDistance = 0.3f;
        [Tooltip("Segundos que la boquilla puede salir del surco, en el movimiento de lado a lado, sin cortar la aplicación.")]
        [Min(0f)] public float furrowGraceSeconds = 0.6f;
    }

    /// <summary>Pesaje de leche en el despacho (tarea 5).</summary>
    [Serializable]
    public sealed class DispatchSettings
    {
        [Tooltip("Lo que marca la báscula con cada cantina, en kilos. El storyboard da 25 kg de ejemplo; los pesos reales los confirma el SENA.")]
        public float[] canKilograms = { 25f, 25f, 25f };
        [Tooltip("Masa con que se mueve la cantina en la mano: más masa, más lenta. Simula el peso sin vibración fuerte.")]
        [Min(1f)] public float canMass = 12f;
        [Tooltip("Segundos y fuerza de la vibración cuando la salida no recibe una cantina sin registrar.")]
        [Min(0f)] public float refusalBuzzSeconds = 0.35f;
        [Range(0f, 1f)] public float refusalBuzzStrength = 0.7f;

        public float KilogramsOf(int can) => canKilograms != null && can >= 0 && can < canKilograms.Length ? canKilograms[can] : 0f;
    }
}
