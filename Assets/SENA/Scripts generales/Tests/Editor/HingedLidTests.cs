using NUnit.Framework;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Tapa con bisagra. Gira sobre el borde trasero: al abrir, el borde delantero sube; al cerrar, vuelve a su sitio.
    /// Fuera de juego (o apagada) se pone de una vez en su posición, sin animar.
    /// </summary>
    public sealed class HingedLidTests
    {
        private GameObject _hinge;
        private HingedLid _lid;
        private Transform _front;

        [SetUp]
        public void SetUp()
        {
            _hinge = new GameObject("Bisagra");
            _lid = _hinge.AddComponent<HingedLid>();
            _front = new GameObject("Borde delantero").transform;
            _front.SetParent(_hinge.transform, false);
            _front.localPosition = new Vector3(0f, 0f, 0.3f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_hinge);

        [Test]
        public void AlEmpezar_EstaCerrada()
        {
            Assert.IsFalse(_lid.IsOpen);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, _hinge.transform.localRotation), 0.01f);
        }

        [Test]
        public void Abrir_LevantaElBordeDelantero()
        {
            float closedHeight = _front.position.y;

            _lid.SetOpen(true);

            Assert.IsTrue(_lid.IsOpen);
            Assert.Greater(_front.position.y, closedHeight + 0.25f, "El borde delantero debe subir casi todo el largo de la tapa.");
        }

        [Test]
        public void Cerrar_VuelveASuSitio()
        {
            Vector3 closed = _front.position;
            _lid.SetOpen(true);

            _lid.SetOpen(false);

            Assert.IsFalse(_lid.IsOpen);
            Assert.Less(Vector3.Distance(closed, _front.position), 0.001f);
        }
    }
}
