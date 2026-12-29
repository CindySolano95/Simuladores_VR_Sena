using NUnit.Framework;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// El sitio de trabajo de una opción no se ve ni se puede tomar mientras se elige: aparece al llegar y vuelve a ocultarse
    /// al reiniciar la tarea.
    /// </summary>
    public sealed class SiteRevealTests
    {
        private GameObject _scenery, _site;
        private Collider _tool;
        private HiddenSites _sites;

        [SetUp]
        public void SetUp()
        {
            _scenery = new GameObject("Escenario");
            _site = new GameObject("Sitio de trabajo");
            _tool = new GameObject("Herramienta").AddComponent<BoxCollider>();
            _tool.transform.SetParent(_site.transform);
            _sites = new HiddenSites(new[] { _site, null });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_scenery);
            Object.DestroyImmediate(_site);
        }

        [Test]
        public void AlOcultar_ElSitioNoSeVeYSusPiezasNoSePuedenTomar()
        {
            _sites.Hide();

            Assert.IsTrue(_scenery.activeSelf, "Solo se ocultan los sitios marcados.");
            Assert.IsFalse(_site.activeSelf, "El sitio de trabajo delata la opción correcta.");
            Assert.IsFalse(_tool.gameObject.activeInHierarchy, "Una pieza oculta no debe poder tomarse.");
        }

        [Test]
        public void AlLlegar_ElSitioAparece()
        {
            _sites.Hide();

            Assert.IsTrue(_sites.Reveal(_site));
            Assert.IsTrue(_site.activeSelf);
            Assert.IsTrue(_tool.gameObject.activeInHierarchy);
        }

        [Test]
        public void AlReiniciar_ElSitioVuelveAOcultarse()
        {
            _sites.Hide();
            _sites.Reveal(_site);
            _sites.Hide();

            Assert.IsFalse(_site.activeSelf);
        }

        [Test]
        public void SoloSeMuestraLoQueEsperaLaLlegada()
        {
            _scenery.SetActive(false);

            Assert.IsFalse(_sites.Reveal(_scenery));
            Assert.IsFalse(_scenery.activeSelf, "Reveal solo enciende sitios marcados como ocultos hasta llegar.");
        }

        [Test]
        public void SinSitios_NoHaceNada()
        {
            var none = new HiddenSites(null);
            none.Hide();

            Assert.IsFalse(none.Reveal(_site));
            Assert.IsTrue(_site.activeSelf);
        }
    }
}
