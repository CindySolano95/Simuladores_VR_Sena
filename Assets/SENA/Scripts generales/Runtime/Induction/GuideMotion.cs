using System.Collections;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>Silueta que muestra un movimiento pasando por varios puntos. Solo se ve mientras lo muestra.</summary>
    public sealed class GuideMotion : MonoBehaviour
    {
        private static readonly WaitForSeconds Rest = new WaitForSeconds(0.5f);

        [SerializeField] private GameObject visual;
        [SerializeField] private Transform[] points;
        [SerializeField, Min(0.1f)] private float secondsPerPoint = 0.8f;
        [SerializeField, Min(1)] private int repetitions = 2;

        private void Awake() => visual.SetActive(false);

        /// <param name="slowness">1 es la velocidad normal; 2, la mitad.</param>
        public void Play(float slowness)
        {
            Stop();
            StartCoroutine(Move(secondsPerPoint * slowness));
        }

        public void Stop()
        {
            StopAllCoroutines();
            visual.SetActive(false);
        }

        private IEnumerator Move(float seconds)
        {
            Transform mover = visual.transform;
            for (int i = 0; i < repetitions; i++)
            {
                mover.SetPositionAndRotation(points[0].position, points[0].rotation);
                visual.SetActive(true);
                yield return Rest;
                for (int p = 1; p < points.Length; p++)
                    for (float time = 0f; time < seconds; time += Time.deltaTime)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, time / seconds);
                        mover.SetPositionAndRotation(Vector3.Lerp(points[p - 1].position, points[p].position, t),
                            Quaternion.Slerp(points[p - 1].rotation, points[p].rotation, t));
                        yield return null;
                    }
                yield return Rest;
            }
            visual.SetActive(false);
        }
    }
}
