using UnityEngine;

namespace SenaAmbiental
{
    /// Vida del escenario ambiental: corriente del río y camión en la vía. El avión y el perro solo aparecen como
    /// interferencias de la medición de ruido, para que nada ajeno a la prueba se confunda con ellas.
    public class AmbAmbiente : MonoBehaviour
    {
        public static readonly (string vr, string focus)[] Stations =
        {
            ("VR_01", "Lab_Mesa_Trabajo_Tablero"),
            ("VR_02", "Orilla_Rocas_Grandes"),
            ("VR_03", "Terreno_Hojarasca_Base"),
            ("VR_04", "Bodega_Industrial_A_Porton"),
            ("VR_05", "Lab_Mesa_Residuos_Tablero"),
        };
        [Header("Río")] public float flowSpeed = 0.06f;
        [Header("Camión en la vía")] public float truckPeriod = 30f, truckSpeed = 9f;
        Material water; Transform truck; Vector3 truckA, truckB; float truckClock;
        bool holdTraffic;

        /// Mientras se mide el ruido el camión no pasa: se oculta y su recorrido espera.
        public bool HoldTraffic
        {
            get => holdTraffic;
            set
            {
                holdTraffic = value;
                if (value && truck) truck.gameObject.SetActive(false);
            }
        }

        void Start()
        {
            var w = GameObject.Find("Rio_Agua"); if (w) water = w.GetComponent<Renderer>().material;
            var c = GameObject.Find("Camion_Via"); if (c) { truck = c.transform; truckA = truck.position; truckB = truckA + new Vector3(-70, 0, 0); }
        }

        void Update()
        {
            if (water) water.SetTextureOffset("_BumpMap", new Vector2(-Time.time * flowSpeed, 0)); // corriente hacia +X (izquierda → derecha desde la orilla)
            if (!truck || holdTraffic) return;
            truckClock += Time.deltaTime;
            float d = (truckB - truckA).magnitude, dur = d / truckSpeed;
            float k = (truckClock % truckPeriod) / dur;
            truck.gameObject.SetActive(k <= 1f);
            if (k <= 1f) truck.position = Vector3.Lerp(truckA, truckB, k);
        }
    }
}
