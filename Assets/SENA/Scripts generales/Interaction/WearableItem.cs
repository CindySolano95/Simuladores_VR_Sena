using System;
using System.Collections;
using Autohand;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Dónde se pone una prenda: en la muñeca de la otra mano o en la cara, como unas gafas.</summary>
    public enum WearPlace { OtherHand, Face }

    /// <summary>Se pone acercándolo a la otra mano o a la cara. Solo revisa la distancia mientras está sostenido.</summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class WearableItem : MonoBehaviour
    {
        private const float WearDistance = 0.2f;

        [SerializeField] private WearPlace place = WearPlace.OtherHand;
        [Tooltip("Lo puesto acompaña a la mano o a la cabeza. Desactivado: queda con la tarea y se retira al terminarla.")]
        [SerializeField] private bool attachToWearer = true;

        [SerializeField] private AutoHandRig rig;
        [Tooltip("Modelo sin física que queda en la muñeca.")]
        [SerializeField] private GameObject wornVisual;
        [SerializeField] private Vector3 wristOffset = new Vector3(0f, 0f, -0.09f);

        private readonly WaitForSeconds _check = new WaitForSeconds(0.05f);
        private ToolItem _item;

        public event Action Worn;

        public bool IsWorn { get; private set; }
        public WearPlace Place => place;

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
            StartCoroutine(WatchWearPlace());
        }

        private IEnumerator WatchWearPlace()
        {
            while (_item.IsHeld)
            {
                Hand holding = _item.HoldingHand;
                Hand other = rig.OtherHand(holding);
                Transform target = place == WearPlace.Face ? rig.Head : other.transform;
                if (Vector3.Distance(_item.transform.position, target.position) < WearDistance)
                {
                    Wear(place == WearPlace.Face ? holding : other);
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
            if (attachToWearer)
            {
                bool onFace = place == WearPlace.Face;
                wornVisual.transform.SetParent(onFace ? rig.Head : hand.transform, false);
                wornVisual.transform.localPosition = onFace ? Vector3.zero : wristOffset;
            }
            wornVisual.SetActive(true);
            gameObject.SetActive(false);
            Worn?.Invoke();
        }
    }
}
