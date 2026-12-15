#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Management;
using static Sena.Modulo.Sistemas.PlayTests.R5Driver;

namespace Sena.Modulo.Sistemas.PlayTests
{
    /// <summary>
    /// Tolerancia al soltar: un objeto soltado un poco fuera de su zona entra en ella; uno soltado lejos vuelve a
    /// su lugar. Protege en parte lo que R5 no cubre (la mutación G de R5 soltaba siempre en el centro).
    /// Las distancias se miden desde el centro de masa hasta el borde del disparador de la zona y quedan
    /// lejos del límite actual (7 cm) para no depender de la precisión del seguimiento de la mano.
    /// La tolerancia definitiva se valida en el visor (R7).
    /// </summary>
    public sealed class DropToleranceTests
    {
        private const float Inside = 0.04f;
        private const float Outside = 0.12f;
        private const float Precision = 0.015f;

        private R5Environment _environment;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_environment == null) yield break;
            R5Environment environment = _environment;
            _environment = null;
            yield return environment.Close();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SoltarCercaDeLaZona_DentroDeLaTolerancia_Entra() => Drop(Inside, expectPlaced: true);

        [UnityTest, Timeout(300000)]
        public IEnumerator SoltarLejosDeLaZona_FueraDeLaTolerancia_VuelveASuLugar() => Drop(Outside, expectPlaced: false);

        private IEnumerator Drop(float gap, bool expectPlaced)
        {
            XRGeneralSettings xr = XRGeneralSettings.Instance;
            if (xr != null && xr.Manager != null && xr.Manager.activeLoader != null)
                Assert.Ignore("Hay un visor XR activo: esta prueba se corre sin visor (modo por lotes).");

            _environment = new R5Environment(1);
            yield return _environment.LoadScene();
            Assert.AreEqual(_environment.Marker, VisitSession.Code, "La sesión no usa el código de la prueba; sus archivos no se podrían aislar.");
            var runner = Find<ModuleRunner>();
            yield return Until(() => runner.State == ModuleState.Mission && PanelButton<MissionPanel>() != null, "misión");
            yield return ClickPanel<MissionPanel>();
            yield return Until(() => PanelButton<DialogPanel>() != null, "instrucción 1");
            yield return ClickPanel<DialogPanel>();
            yield return Until(() => runner.State == ModuleState.TaskActive && runner.TaskIndex == 0, "tarea 1 activa");

            var kit = Field<DropZone>(Find<KitTask>(), "kit");
            ToolItem item = M05Walkthrough.RequiredEntries().First().item;
            var body = item.GetComponent<Rigidbody>();
            var zone = kit.GetComponent<Collider>();
            Vector3 home = item.transform.position;

            var driver = new R5Driver();
            yield return driver.Grab(driver.Right, item);
            Vector3 top = zone.bounds.center + Vector3.up * zone.bounds.extents.y;
            Vector3 target = top + Vector3.up * gap;
            Vector3 comOffset = body.worldCenterOfMass - item.transform.position;
            yield return driver.MoveHeld(driver.Right, item.transform, target - comOffset, tolerance: 0.005f);

            Vector3 center = body.worldCenterOfMass;
            float measured = Vector3.Distance(zone.ClosestPoint(center), center);
            Assert.AreEqual(gap, measured, Precision,
                $"La mano no llevó el objeto a {gap * 100:0} cm de la zona (quedó a {measured * 100:0.0} cm); la prueba no sería concluyente.");

            yield return driver.Release(driver.Right);
            if (expectPlaced)
            {
                yield return Until(() => kit.Contains(item), $"{item.name} dentro del kit tras soltarlo a {gap * 100:0} cm", 5f);
                Assert.AreSame(kit, item.Zone);
                yield break;
            }

            Assert.IsFalse(kit.Contains(item), $"{item.name} entró al kit aunque se soltó a {gap * 100:0} cm.");
            Assert.IsNull(item.Zone);
            yield return Until(() => Vector3.Distance(item.transform.position, home) < 0.01f, $"{item.name} de vuelta en su lugar", 10f);
        }
    }
}
#endif
