#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using static Sena.Modulo.Diesel.PlayTests.DieselDriver;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>
    /// La persona despeja un lado de su cuarto y trabaja siempre hacia ahí: ninguna estación gira su frente real,
    /// mire hacia donde mire al cambiar.
    /// </summary>
    [Category("M04")]
    public sealed class DieselStationTests
    {
        private const float StandingEyes = 1.6f;
        private DieselEnvironment _environment;
        private AutoHandPlayer _player;
        private AutoHandRig _rig;
        private Transform[] _spots;

        [UnitySetUp]
        public IEnumerator OpenModule()
        {
            _environment = new DieselEnvironment(1);
            yield return _environment.LoadScene();
            _rig = Find<AutoHandRig>();
            _player = Find<AutoHandPlayer>();
            _spots = Field<TaskController[]>(Find<ModuleRunner>(), "tasks").Select(t => t.PlayerSpot).ToArray();
            yield return Until(() => Find<ModuleRunner>().State == ModuleState.Mission, "misión");
        }

        [UnityTearDown]
        public IEnumerator CloseModule() => _environment.Close();

        [UnityTest]
        public IEnumerator AlCambiarDeEstacion_ElFrenteRealEsElMismo()
        {
            yield return StandAt(Vector3.zero, 0f);
            _rig.MoveTo(_spots[0]);
            float front = RealFront(_spots[0]);
            float[] glances = { 70f, -60f, 25f, 170f };
            for (int i = 1; i < _spots.Length; i++)
            {
                yield return StandAt(new Vector3(0.2f * i, 0f, -0.1f * i), glances[i - 1]);
                _rig.MoveTo(_spots[i]);
                Assert.AreEqual(0f, Mathf.DeltaAngle(front, RealFront(_spots[i])), 1f, $"La estación {i + 1} quedó girada respecto al cuarto de la persona.");
                AssertStandsOn(_spots[i]);
            }
        }

        [UnityTest]
        public IEnumerator SiElVisorTardaEnUbicarALaPersona_LaEstacionQuedaFrenteAElla()
        {
            // La escena abre antes de que el visor reporte la cabeza.
            yield return StandAt(new Vector3(0.6f, 0f, -0.4f), 50f);
            yield return null;
            yield return null;
            AssertStandsOn(_spots[0]);
            Assert.AreEqual(50f, Mathf.DeltaAngle(0f, RealFront(_spots[0])), 1f, "La primera estación no quedó hacia donde miraba la persona.");
        }

        /// <summary>Todas las estaciones cargan a la vez: ninguna debe dejar puestos sus guantes antes de tiempo.</summary>
        [UnityTest]
        public IEnumerator AlEmpezar_LasManosVanSinGuantes()
        {
            yield return null;
            foreach (Hand hand in new[] { _player.handLeft, _player.handRight })
            {
                string[] materials = hand.GetComponentsInChildren<SkinnedMeshRenderer>().Select(s => s.sharedMaterial.name).ToArray();
                CollectionAssert.DoesNotContain(materials, "Guante", $"{hand.name} empieza con guantes.");
                CollectionAssert.AllItemsAreUnique(materials, $"{hand.name} perdió el material de alguna de sus partes.");
            }
        }

        /// <summary>Lo que hace el visor: mueve y gira la cabeza dentro del cuarto, en grados desde el frente del visor.</summary>
        private IEnumerator StandAt(Vector3 floor, float yaw)
        {
            Transform head = _rig.Head, room = _player.trackingContainer;
            head.SetPositionAndRotation(room.TransformPoint(floor + Vector3.up * StandingEyes), room.rotation * Quaternion.Euler(0f, yaw, 0f));
            yield return null;
        }

        /// <summary>Hacia qué lado del cuarto queda el frente de la estación.</summary>
        private float RealFront(Transform spot) => Mathf.DeltaAngle(_player.trackingContainer.eulerAngles.y, spot.eulerAngles.y);

        private void AssertStandsOn(Transform spot)
        {
            Vector3 offset = Vector3.ProjectOnPlane(_rig.Head.position - spot.position, Vector3.up);
            Assert.Less(offset.magnitude, 0.03f, $"La persona quedó a {offset.magnitude:0.00} m de su lugar en {spot.parent.name}.");
        }
    }
}
#endif
