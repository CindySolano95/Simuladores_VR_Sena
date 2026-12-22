#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using Sena.Core;
using Sena.Interaction;
using Sena.Runtime;
using Sena.Tests.PlayMode;
using UnityEngine;
using static Sena.Tests.PlayMode.HandDriver;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Tareas 3 y 4: trabajo sobre el motor.</summary>
    internal sealed partial class DieselWalkthrough
    {
        // Una mano sin obstáculos alcanza el control con menos de este retraso.
        private const float FreeHandGap = 0.01f;
        private const float FreeHandAngle = 6f;

        // ---------- Tarea 3: desmontaje de la tapa de válvulas ----------

        private IEnumerator ValveCover()
        {
            var task = Find<ValveCoverTask>();
            var wrench = Field<ToolItem>(task, "wrench");
            var dirt = Field<RubSurface>(task, "dirt");
            var cloth = Field<ToolItem[]>(dirt, "tools")[0];
            var cover = Field<ToolItem>(task, "cover");
            var tray = Field<DropZone>(task, "tray");
            var finish = Field<SafeButton>(task, "finishButton");
            SafeButton[] spots = Field<SafeButton[]>(task, "gasketSpots");
            int worn = Field<int>(task, "wornSpot");
            HoldTarget[] bolts = Field<HoldTarget[]>(task, "_sequence");

            yield return ReachAll(bolts);
            if (Corrected)
            {
                // Prueba la llave de pulgadas y luego apoya la correcta sin haber limpiado.
                var wrongWrench = Field<ToolItem>(task, "wrongWrench");
                yield return _d.Hold(_d.Right, wrongWrench, bolts[0], 0f, () => !wrongWrench.IsHeld, 5f);
                yield return Failed("MOT.T3.E01");
                yield return _d.Hold(_d.Right, wrench, bolts[0], 0f, () => Failures("MOT.T3.E02") == 1, 5f);
                yield return Failed("MOT.T3.E02");
                yield return _d.Release(_d.Right);
            }
            yield return _d.Rub(_d.Right, cloth, dirt);
            yield return _d.Release(_d.Right);

            // La llave que soltó vuelve sola a su lugar; tomarla mientras cae da una trayectoria distinta cada vez.
            yield return Until(() => wrench.GetComponent<Rigidbody>().isKinematic, "llave en su lugar");
            yield return _d.Grab(_d.Right, wrench);
            if (Corrected)
            {
                yield return _d.Hold(_d.Right, wrench, bolts[1], 0f, () => Failures("MOT.T3.E03") == 1, 5f);
                yield return Failed("MOT.T3.E03");
                yield return _d.Lift(_d.Right, wrench);
                yield return _d.Hold(_d.Right, wrench, bolts[0], 45f, () => Failures("MOT.T3.E04") == 1, 5f);
                yield return Failed("MOT.T3.E04");
            }
            foreach (HoldTarget bolt in bolts)
            {
                yield return _d.Hold(_d.Right, wrench, bolt, 0f, () => bolt.IsComplete, 10f);
                Assert.Less(Vector3.Distance(_d.Right.transform.position, _d.Right.follow.position), FreeHandGap, $"Algo frena la mano que sostiene la llave sobre {bolt.name} {Array.IndexOf(bolts, bolt) + 1}.");
                yield return Until(() => bolt.IsComplete, $"{bolt.name} suelto", 1f);
                yield return _d.Lift(_d.Right, wrench, 0.08f);
            }
            yield return _d.Release(_d.Right);
            yield return Until(() => Resolved("MOT.T3.E04"), "pernos sueltos");

            yield return _d.Grab(_d.Right, cover);
            if (Corrected)
            {
                yield return Click(spots[(worn + 1) % spots.Length]);
                yield return Failed("MOT.T3.E05");
            }
            yield return Click(spots[worn]);
            yield return Store(cover, tray);

            if (Corrected)
            {
                yield return Click(finish);
                yield return Failed("MOT.T3.E07");
            }
            // Con la tapa guardada ya se puede etiquetar: la bandeja se cierra sola.
            yield return Click(Field<SafeButton>(task, "labelButton"));
            yield return Click(finish);
        }

        /// <summary>La mano trabaja pegada a los pernos: la caja del motor, más grande que lo que se ve, no debe frenarla.</summary>
        private IEnumerator ReachAll(HoldTarget[] bolts)
        {
            Vector3 front = _d.Right.follow.position;
            for (int i = 0; i < bolts.Length; i++)
            {
                yield return _d.Reach(_d.Right, bolts[i].transform.position);
                yield return Physics(20);
                AssertFree(_d.Right, $"{bolts[i].name} {i + 1}");
            }
            yield return _d.Reach(_d.Right, front);
        }

        // ---------- Tarea 4: prueba de emisiones ----------

        private IEnumerator Emissions()
        {
            var task = Find<EmissionsTestTask>();
            var probe = Field<ToolItem>(task, "probe");
            var exhaust = Field<Transform>(task, "exhaust");
            string time = "MOT.T4.TIEMPO";

            using (var trigger = new VirtualTrigger())
            {
                yield return _d.Grab(_d.Right, probe);
                yield return _d.MoveHeld(_d.Right, probe.Tip, exhaust.position, exhaust.rotation);

                // Cada captura trae su interferencia. La persona suelta y repite; si se equivoca, sostiene la primera hasta el final.
                bool mistaken = Corrected;
                foreach (string capture in new[] { "MOT.T4.E02", "MOT.T4.E03" })
                {
                    Assert.IsFalse(Resolved("MOT.T4.E01"), "La respuesta se acredita al atender todas las interferencias.");
                    trigger.Set(true);
                    yield return HoldProbe(probe, exhaust, () => task.State == CaptureState.Interfered, $"interferencia de {capture}");
                    if (mistaken) yield return HoldProbe(probe, exhaust, () => Failures("MOT.T4.E01") == 1, "captura en rojo");
                    mistaken = false;
                    trigger.Set(false);

                    yield return HoldProbe(probe, exhaust, () => task.State == CaptureState.Ready, "señal estable");
                    trigger.Set(true);
                    yield return HoldProbe(probe, exhaust, () => Resolved(capture), $"captura {capture}");
                    trigger.Set(false);
                    // Soltar y volver a apretar toma varios cuadros: en el mismo, la tarea no vería que se soltó.
                    yield return HoldProbe(probe, exhaust, () => !trigger.IsPressed, "gatillo suelto");
                }
                yield return HoldProbe(probe, exhaust, () => Resolved(time), "fin de la prueba");
            }
        }

        /// <summary>Mantiene la punta de la sonda dentro del escape mientras espera.</summary>
        private IEnumerator HoldProbe(ToolItem probe, Transform exhaust, Func<bool> done, string what)
        {
            float end = Time.realtimeSinceStartup + 30f;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, end, $"Tiempo agotado esperando: {what}");
                if (probe.IsHeld) _d.Aim(_d.Right, probe.Tip, exhaust.position, exhaust.rotation);
                yield return new WaitForFixedUpdate();
            }
            // Un instante más, para que la tarea lea el cambio del gatillo en su Update.
            yield return null;
            yield return null;
        }
    }
}
#endif
