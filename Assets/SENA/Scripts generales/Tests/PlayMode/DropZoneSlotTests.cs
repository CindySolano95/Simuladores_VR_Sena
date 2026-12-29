using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Tests.PlayMode
{
    /// <summary>
    /// Espacios de una zona. Sin dueños, cada objeto ocupa el primer espacio libre, como siempre lo han hecho Motores y
    /// Sistemas. Con dueños, cada objeto va a su propio espacio, en el orden que sea, y un espacio sin dueño recibe a cualquiera.
    /// </summary>
    public sealed class DropZoneSlotTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created) Object.Destroy(created);
            _created.Clear();
        }

        [Test]
        public void SinDuenos_CadaObjetoOcupaElPrimerEspacioLibre()
        {
            DropZone zone = Zone(3, out Transform[] slots);
            ToolItem first = Item("Primero"), second = Item("Segundo");

            Assert.IsTrue(second.TryPlace(zone));
            Assert.IsTrue(first.TryPlace(zone));

            Assert.AreEqual(slots[0].position, second.transform.position, "El primero que entra ocupa el primer espacio.");
            Assert.AreEqual(slots[1].position, first.transform.position);
            second.GoHome();
            ToolItem third = Item("Tercero");
            Assert.IsTrue(third.TryPlace(zone));
            Assert.AreEqual(slots[0].position, third.transform.position, "El espacio que se libera vuelve a ser el primero libre.");
        }

        [Test]
        public void ConDuenos_CadaObjetoVaASuEspacioEnCualquierOrden()
        {
            DropZone zone = Zone(3, out Transform[] slots);
            ToolItem first = Item("Primero"), second = Item("Segundo"), guest = Item("Sin espacio propio");
            FieldInfo owners = typeof(DropZone).GetField("slotOwners", Private);
            Assert.IsNotNull(owners, "La zona no permite indicar qué objeto va en cada espacio.");
            owners.SetValue(zone, new[] { first, second, null });

            Assert.IsTrue(second.TryPlace(zone));
            Assert.IsTrue(guest.TryPlace(zone));
            Assert.IsTrue(first.TryPlace(zone));

            Assert.AreEqual(slots[1].position, second.transform.position, "Entró primero, pero su espacio es el segundo.");
            Assert.AreEqual(slots[0].position, first.transform.position, "Su espacio lo esperó aunque entraran otros antes.");
            Assert.AreEqual(slots[2].position, guest.transform.position, "Sin espacio propio, va al que no tiene dueño.");
            Assert.IsFalse(Item("Otro").TryPlace(zone), "Sin espacios libres para él, no entra.");
        }

        [Test]
        public void ConFiltro_SoloEntraLoQueAdmiteYAlQuitarloVuelveATodos()
        {
            DropZone zone = Zone(2, out _);
            ToolItem registered = Item("Registrada"), pending = Item("Sin registrar");
            zone.Admits = item => item == registered;

            Assert.IsFalse(pending.TryPlace(zone), "Lo que el filtro no admite no entra, aunque haya espacio.");
            Assert.IsTrue(registered.TryPlace(zone));
            zone.Admits = null;
            Assert.IsTrue(pending.TryPlace(zone), "Sin filtro, la zona recibe como siempre.");
        }

        private DropZone Zone(int count, out Transform[] slots)
        {
            var node = new GameObject("Zona");
            _created.Add(node);
            node.AddComponent<BoxCollider>().isTrigger = true;
            DropZone zone = node.AddComponent<DropZone>();
            slots = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                slots[i] = new GameObject($"Espacio {i + 1}").transform;
                slots[i].SetParent(node.transform, false);
                slots[i].localPosition = new Vector3(i * 0.3f, 0.1f, 0f);
            }
            typeof(DropZone).GetField("slots", Private).SetValue(zone, slots);
            return zone;
        }

        private ToolItem Item(string name)
        {
            var node = new GameObject(name);
            _created.Add(node);
            node.transform.position = new Vector3(0f, 0f, -1f);
            node.AddComponent<BoxCollider>();
            // Como en la escena: el cuerpo antes que el agarre, o AutoHand avisa que falta.
            node.AddComponent<Rigidbody>().isKinematic = true;
            node.AddComponent<Autohand.Grabbable>();
            return node.AddComponent<ToolItem>();
        }
    }
}
