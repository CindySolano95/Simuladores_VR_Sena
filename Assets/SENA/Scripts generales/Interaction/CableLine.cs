using System.Collections;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Cable visual entre un equipo y un objeto. Solo se redibuja mientras el objeto se mueve.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class CableLine : MonoBehaviour
    {
        private const int Points = 20;

        [SerializeField] private Transform start;
        [SerializeField] private ToolItem item;
        [SerializeField] private Transform end;
        [SerializeField] private float sag = 0.12f;
        [Tooltip("Opcional: el cable descansa a esta altura y no atraviesa la mesa.")]
        [SerializeField] private Transform floor;

        private LineRenderer _line;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = Points;
            item.Grabbed += OnGrabbed;
        }

        private void OnEnable() => StartCoroutine(Follow());
        private void OnDestroy() => item.Grabbed -= OnGrabbed;

        private void OnGrabbed(ToolItem _)
        {
            StopAllCoroutines();
            if (isActiveAndEnabled) StartCoroutine(Follow());
        }

        private IEnumerator Follow()
        {
            float restUntil = Time.time + 3f;
            while (item.IsHeld || Time.time < restUntil)
            {
                if (item.IsHeld) restUntil = Time.time + 3f;
                Draw();
                yield return null;
            }
        }

        private void Draw()
        {
            float lowest = floor != null ? floor.position.y : float.MinValue;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                Vector3 point = Vector3.Lerp(start.position, end.position, t);
                point.y = Mathf.Max(lowest, point.y - Mathf.Sin(t * Mathf.PI) * sag);
                _line.SetPosition(i, point);
            }
        }
    }
}
