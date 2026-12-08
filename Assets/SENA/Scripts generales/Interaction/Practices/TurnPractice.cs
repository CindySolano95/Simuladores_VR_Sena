using System.Collections;
using Autohand;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Girar una perilla con la muñeca, hacia cualquier lado. Solo mide el giro mientras está en la mano.</summary>
    public sealed class TurnPractice : Practice
    {
        [SerializeField] private Grabbable knob;
        [SerializeField] private HingeJoint hinge;
        [SerializeField] private Highlighter highlighter;
        [SerializeField, Range(20f, 85f)] private float degrees = 50f;

        protected override void SetUsable(bool usable)
        {
            knob.isGrabbable = usable;
            highlighter.Show(usable);
        }

        protected override void OnBegin()
        {
            knob.OnGrabEvent += OnGrab;
        }

        protected override void OnEnd()
        {
            knob.OnGrabEvent -= OnGrab;
            StopAllCoroutines();
            if (knob.HeldCount() > 0) knob.ForceHandsRelease();
        }

        private void OnGrab(Hand hand, Grabbable grabbable)
        {
            highlighter.Show(false);
            StopGuide();
            StopAllCoroutines();
            StartCoroutine(Measure());
        }

        private IEnumerator Measure()
        {
            while (knob.HeldCount() > 0 && !IsDone)
            {
                if (Mathf.Abs(hinge.angle) >= degrees) Complete();
                yield return null;
            }
        }
    }
}
