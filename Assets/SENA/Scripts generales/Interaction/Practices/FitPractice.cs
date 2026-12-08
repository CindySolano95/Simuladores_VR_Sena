using System.Collections;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Imitar una silueta: inclinar la pieza, dejarla vertical sobre el hueco y encajarla. Solo mide mientras está en la mano.</summary>
    public sealed class FitPractice : Practice
    {
        [SerializeField] private ToolItem piece;
        [SerializeField] private Highlighter highlighter;
        [SerializeField] private DropZone socket;
        [SerializeField] private Transform slot;
        [SerializeField, Min(0.1f)] private float holdSeconds = 0.5f;
        [SerializeField, Min(0.02f)] private float distance = 0.1f;
        [SerializeField, Range(5f, 45f)] private float maxTilt = 25f;

        protected override void SetUsable(bool usable)
        {
            piece.SetGrabbable(usable);
            highlighter.Show(usable);
        }

        protected override void OnBegin()
        {
            piece.Grabbed += OnGrabbed;
        }

        protected override void OnEnd()
        {
            piece.Grabbed -= OnGrabbed;
            StopAllCoroutines();
            piece.Drop();
        }

        private void OnGrabbed(ToolItem _)
        {
            highlighter.Show(false);
            StopAllCoroutines();
            if (!IsDone) StartCoroutine(Measure());
        }

        private IEnumerator Measure()
        {
            float held = 0f;
            while (piece.IsHeld)
            {
                held = IsAligned() ? held + Time.deltaTime : 0f;
                if (held >= holdSeconds)
                {
                    Fit();
                    yield break;
                }
                yield return null;
            }
        }

        private bool IsAligned()
        {
            // La pieza es simétrica: sirve cualquiera de sus dos extremos.
            float tilt = Vector3.Angle(piece.transform.up, Vector3.up);
            return Mathf.Min(tilt, 180f - tilt) <= maxTilt && Vector3.Distance(piece.transform.position, slot.position) <= distance;
        }

        private void Fit()
        {
            piece.Drop();
            socket.IsOpen = true;
            piece.TryPlace(socket);
            Complete();
        }
    }
}
