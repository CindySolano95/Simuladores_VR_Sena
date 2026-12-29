using System;
using System.Collections;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// La bolsa de la plántula: con la plántula en una mano, se le quita acercando la otra mano a la bolsa. Queda a la vista
    /// el pan de tierra y la bolsa cae a un lado. Solo revisa la otra mano mientras la plántula está sostenida.
    /// </summary>
    [RequireComponent(typeof(ToolItem))]
    public sealed class SeedlingBag : MonoBehaviour
    {
        private readonly WaitForSeconds _check = new WaitForSeconds(0.05f);

        [SerializeField] private AutoHandRig rig;
        [Tooltip("El centro de la bolsa en la plántula.")]
        [SerializeField] private Transform bag;
        [Tooltip("Metros entre la palma libre y la bolsa para quitarla.")]
        [SerializeField, Min(0.03f)] private float distance = 0.12f;
        [Tooltip("Lo que se ve con la bolsa puesta.")]
        [SerializeField] private GameObject[] bagged = Array.Empty<GameObject>();
        [Tooltip("Lo que se ve al quitarla: el pan de tierra en la plántula y la bolsa en el suelo.")]
        [SerializeField] private GameObject[] opened = Array.Empty<GameObject>();

        private ToolItem _item;

        public event Action Opened;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _item = GetComponent<ToolItem>();
            _item.Grabbed += OnGrabbed;
            ShowBag(true);
        }

        private void OnDestroy() => _item.Grabbed -= OnGrabbed;

        /// <summary>Quita la bolsa, con la mano o con la asistencia.</summary>
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            StopAllCoroutines();
            if (_item.IsHeld) _item.HoldingHand.PlayHapticVibration(0.15f, 0.5f);
            ShowBag(false);
            Opened?.Invoke();
        }

        /// <summary>Vuelve a poner la bolsa, para empezar la tarea de nuevo.</summary>
        public void Restore()
        {
            IsOpen = false;
            ShowBag(true);
        }

        private void OnGrabbed(ToolItem item)
        {
            StopAllCoroutines();
            if (!IsOpen) StartCoroutine(WatchFreeHand());
        }

        private IEnumerator WatchFreeHand()
        {
            while (_item.IsHeld && !IsOpen)
            {
                Autohand.Hand free = rig.OtherHand(_item.HoldingHand);
                if (free != null && Vector3.Distance(free.palmTransform.position, bag.position) < distance)
                {
                    Open();
                    yield break;
                }
                yield return _check;
            }
        }

        private void ShowBag(bool on)
        {
            foreach (GameObject part in bagged) part.SetActive(on);
            foreach (GameObject part in opened) part.SetActive(!on);
        }
    }
}
