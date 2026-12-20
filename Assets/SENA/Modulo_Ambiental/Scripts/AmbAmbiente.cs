using UnityEngine;

namespace SenaAmbiental
{
    /// Vida del escenario ambiental: corriente del río, avión que cruza, camión en la vía y perro ladrando.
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
        [Header("Avión")] public float planePeriod = 45f, planeDuration = 12f;
        [Header("Camión en la vía")] public float truckPeriod = 30f, truckSpeed = 9f;
        Material water; Transform plane, truck; Vector3 planeA, planeB, truckA, truckB; float t0;

        void Start()
        {
            t0 = Time.time;
            var w = GameObject.Find("Rio_Agua"); if (w) water = w.GetComponent<Renderer>().material;
            var p = GameObject.Find("Avion_Sobrevuelo"); if (p) { plane = p.transform; planeA = plane.position; planeB = planeA + new Vector3(150, 7, 65); }
            var c = GameObject.Find("Camion_Via"); if (c) { truck = c.transform; truckA = truck.position; truckB = truckA + new Vector3(-70, 0, 0); }
        }

        void Update()
        {
            float t = Time.time - t0;
            if (water) water.SetTextureOffset("_BumpMap", new Vector2(-t * flowSpeed, 0)); // corriente hacia +X (izquierda → derecha desde la orilla)
            if (plane)
            {
                float k = (t % planePeriod) / planeDuration;
                plane.gameObject.SetActive(k <= 1f);
                if (k <= 1f) plane.position = Vector3.Lerp(planeA, planeB, k);
            }
            if (truck)
            {
                float d = (truckB - truckA).magnitude, dur = d / truckSpeed;
                float k = (t % truckPeriod) / dur;
                truck.gameObject.SetActive(k <= 1f);
                if (k <= 1f) truck.position = Vector3.Lerp(truckA, truckB, k);
            }
        }
    }
}
