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
        [Header("Camión en la vía")] public TruckRoute truckRoute = new TruckRoute();
        Material water; Transform truck; Vector3 truckOrigin; float truckClock;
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
            var c = GameObject.Find("Camion_Via"); if (c) { truck = c.transform; truckOrigin = truck.position; }
        }

        void Update()
        {
            if (water) water.SetTextureOffset("_BumpMap", new Vector2(-Time.time * flowSpeed, 0)); // corriente hacia +X (izquierda → derecha desde la orilla)
            if (!truck || holdTraffic) return;
            truckClock += Time.deltaTime;
            bool onRoad = truckRoute.TryPosition(truckOrigin, truckClock, out Vector3 position);
            truck.gameObject.SetActive(onRoad);
            if (onRoad) truck.position = position;
        }
    }
}
