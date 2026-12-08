using System;
using System.Collections;
using Autohand;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Se pone acercándolo a la otra mano. Solo revisa la distancia mientras está sostenido.</summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class WearableItem : MonoBehaviour
    {
        private const float WearDistance = 0.2f;

        [SerializeField] private AutoHandRig rig;
        [Tooltip("Modelo sin física que queda en la muñeca.")]
        [SerializeField] private GameObject wornVisual;
        [SerializeField] private Vector3 wristOffset = new Vector3(0f, 0f, -0.09f);

        private readonly WaitForSeconds _check = new WaitForSeconds(0.05f);
        private ToolItem _item;

        public event Action Worn;

        public bool IsWorn { get; private set; }

        private void Awake()
        {
            _item = GetComponent<ToolItem>();
            _item.Grabbed += OnGrabbed;
            wornVisual.SetActive(false);
        }

        private void OnDestroy() => _item.Grabbed -= OnGrabbed;

        private void OnGrabbed(ToolItem item)
        {
            StopAllCoroutines();
            StartCoroutine(WatchOtherHand());
        }

        private IEnumerator WatchOtherHand()
        {
            while (_item.IsHeld)
            {
                Hand other = rig.OtherHand(_item.HoldingHand);
                if (Vector3.Distance(_item.transform.position, other.transform.position) < WearDistance)
                {
                    Wear(other);
                    yield break;
                }
                yield return _check;
            }
        }

        public void Wear(Hand hand)
        {
            if (IsWorn) return;
            IsWorn = true;
            _item.Drop();
            hand.PlayHapticVibration(0.2f, 0.6f);
            wornVisual.transform.SetParent(hand.transform, false);
            wornVisual.transform.localPosition = wristOffset;
            wornVisual.SetActive(true);
            gameObject.SetActive(false);
            Worn?.Invoke();
        }
    }
}
