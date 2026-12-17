#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Autohand;
using NUnit.Framework;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
using Hand = Autohand.Hand;
using Object = UnityEngine.Object;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>
    /// Actúa como la persona: pulsa botones con el puntero y mueve las manos de Auto Hand.
    /// Nunca llama a Complete ni a métodos que salten la validación de una tarea;
    /// todo pasa por los eventos de la interfaz, los agarres, las sueltas y los disparadores de física.
    /// </summary>
    internal sealed class DieselDriver
    {
        /// <summary>El botón ignora pulsaciones a menos de 0,25 s reales de la anterior.</summary>
        private const float ClickGapSeconds = 0.3f;
        private const float RealTimeout = 60f;

        public DieselDriver()
        {
            Hand[] hands = Object.FindObjectsByType<Hand>(FindObjectsInactive.Exclude);
            Right = hands.Single(h => !h.left);
            Left = hands.Single(h => h.left);
        }

        public Hand Right { get; }
        public Hand Left { get; }

        // ---------- Lectura de la configuración de la escena (solo lectura) ----------

        public static T Field<T>(object owner, string name)
        {
            for (Type type = owner.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null) return (T)field.GetValue(owner);
            }
            throw new MissingFieldException(owner.GetType().Name, name);
        }

        public static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        // ---------- Espera ----------

        public static IEnumerator Until(Func<bool> condition, string what, float realSeconds = RealTimeout)
        {
            float end = Time.realtimeSinceStartup + realSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Tiempo agotado esperando: {what}");
                yield return null;
            }
        }

        public static IEnumerator Physics(int steps)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
        }

        // ---------- Interfaz ----------

        /// <summary>Clic de puntero real: respeta si el botón está visible y habilitado.</summary>
        public static IEnumerator Click(SafeButton button)
        {
            yield return Until(() => button.isActiveAndEnabled && button.Interactable, $"botón disponible {button.name}");
            yield return new WaitForSecondsRealtime(ClickGapSeconds);
            Assert.IsTrue(button.isActiveAndEnabled && button.Interactable, $"El botón {button.name} dejó de estar disponible.");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return null;
        }

        /// <summary>El botón disponible de un panel flotante (misión, instrucción o resultado).</summary>
        public static SafeButton PanelButton<T>() where T : FloatingPanel =>
            Find<T>().GetComponentsInChildren<SafeButton>().FirstOrDefault(b => b.isActiveAndEnabled && b.Interactable);

        public static IEnumerator ClickPanel<T>() where T : FloatingPanel
        {
            yield return Until(() => PanelButton<T>() != null, $"panel {typeof(T).Name}");
            yield return Click(PanelButton<T>());
        }

        // ---------- Manos ----------

        /// <summary>Lleva la mano libre a un punto; el seguimiento físico de Auto Hand la mueve.</summary>
        public IEnumerator Reach(Hand hand, Vector3 position, float tolerance = 0.03f)
        {
            hand.follow.position = position;
            for (int i = 0; i < 200 && Vector3.Distance(hand.transform.position, position) > tolerance; i++)
                yield return new WaitForFixedUpdate();
        }

        /// <summary>Toma el objeto como la mano real: solo si Auto Hand lo permite, con sus eventos de agarre.</summary>
        /// <param name="returned">La tarea lo va a devolver enseguida: no se exige que quede en la mano.</param>
        public IEnumerator Grab(Hand hand, ToolItem item, bool returned = false)
        {
            var grabbable = item.GetComponent<Grabbable>();
            // Una mano real no toma algo nuevo sin soltar lo que tiene; Auto Hand no lo impide al crear la conexión.
            Assert.IsFalse(hand.IsHolding(), $"La mano ya sostiene {(hand.GetHeld() != null ? hand.GetHeld().name : "algo")}; no puede tomar {item.name}.");
            Assert.IsTrue(hand.CanGrab(grabbable), $"La mano no puede tomar {item.name} (¿tarea en curso?).");
            Vector3 handPosition = item.transform.position + Vector3.up * 0.06f;
            hand.follow.SetPositionAndRotation(handPosition, hand.transform.rotation);
            hand.CreateGrabConnection(grabbable, handPosition, hand.transform.rotation, item.transform.position, item.transform.rotation, true);
            yield return Physics(3);
            Assert.IsTrue(returned || item.IsHeld, $"{item.name} no quedó en la mano.");
        }

        public IEnumerator Release(Hand hand)
        {
            hand.Release();
            yield return Physics(2);
            yield return null;
        }

        /// <summary>
        /// Lleva un punto del objeto sostenido (su punta, su centro) a una posición y orientación,
        /// moviendo la mano como un cuerpo rígido. Se recalcula en cada paso de física.
        /// </summary>
        public void Aim(Hand hand, Transform point, Vector3 position, Quaternion? rotation = null)
        {
            Quaternion delta = rotation.HasValue ? rotation.Value * Quaternion.Inverse(point.rotation) : Quaternion.identity;
            Vector3 fromPoint = hand.transform.position - point.position;
            hand.follow.SetPositionAndRotation(position + delta * fromPoint, delta * hand.transform.rotation);
        }

        public IEnumerator MoveHeld(Hand hand, Transform point, Vector3 position, Quaternion? rotation = null, float tolerance = 0.02f)
        {
            for (int i = 0; i < 150; i++)
            {
                Aim(hand, point, position, rotation);
                yield return new WaitForFixedUpdate();
                if (Vector3.Distance(point.position, position) < tolerance) yield break;
            }
        }

        /// <summary>Suelta el objeto encima de la zona: la colocación la decide el propio objeto al soltarse.</summary>
        public IEnumerator Place(Hand hand, ToolItem item, DropZone zone)
        {
            if (!item.IsHeld) yield return Grab(hand, item);
            Vector3 center = zone.GetComponent<Collider>().bounds.center;
            Transform anchor = item.transform;
            Vector3 comOffset = item.GetComponent<Rigidbody>().worldCenterOfMass - anchor.position;
            yield return MoveHeld(hand, anchor, center - comOffset);
            yield return Release(hand);
        }

        /// <summary>
        /// Frota la superficie con la punta de la herramienta, de lado a lado, hasta limpiarla.
        /// El límite queda por debajo de los 30 s de la primera pista para que una frotada lenta no la dispare.
        /// </summary>
        public IEnumerator Rub(Hand hand, ToolItem tool, RubSurface surface, float realSeconds = 25f)
        {
            if (!tool.IsHeld) yield return Grab(hand, tool);
            Collider area = surface.GetComponent<Collider>();
            Vector3 center = area.bounds.center;
            Vector3 axis = surface.transform.right;
            float span = Mathf.Clamp(Vector3.Scale(area.bounds.size, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z))).magnitude * 0.3f, 0.02f, 0.06f);
            yield return MoveHeld(hand, tool.Tip, center);
            float end = Time.realtimeSinceStartup + realSeconds;
            for (int step = 0; !surface.IsClean; step++)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"No se limpió {surface.name}.");
                Aim(hand, tool.Tip, center + axis * (span * Mathf.Sin(step * 0.35f)));
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>
        /// Apoya la punta sobre el objetivo, en su eje o inclinada, hasta que termine o se acabe el tiempo.
        /// Si el objetivo pide encajar, la punta llega desde arriba y baja por el eje; si se sale, la persona
        /// levanta la herramienta y vuelve a bajarla.
        /// </summary>
        public IEnumerator Hold(Hand hand, ToolItem tool, HoldTarget target, float tiltDegrees, Func<bool> done, float gameSeconds)
        {
            const int lowerSteps = 20;
            const int settleSteps = 30;
            float drop = target.SeatDepth > 0f ? target.SeatDepth + 0.02f : 0f;
            if (!tool.IsHeld) yield return Grab(hand, tool);
            // Inclinarla es levantar el mango, como cuando el brazo queda alto.
            Vector3 handle = tool.transform.position - tool.Tip.position;
            Vector3 up = Quaternion.AngleAxis(tiltDegrees, Vector3.Cross(handle, target.transform.up)) * target.transform.up;
            float end = Time.time + gameSeconds;
            float realEnd = Time.realtimeSinceStartup + RealTimeout;
            int lowering = 0;
            while (!done() && Time.time < end)
            {
                if (Time.realtimeSinceStartup > realEnd) Assert.Fail($"Sin respuesta en {target.name}.");
                Quaternion upright = Quaternion.FromToRotation(tool.Tip.up, up) * tool.Tip.rotation;
                // Primero la deja derecha encima del punto; desde ahí baja. Llegar de lado no encaja.
                if (drop > 0f && (lowering == 0 || lowering > lowerSteps + settleSteps && !target.IsSeated))
                {
                    yield return MoveHeld(hand, tool.Tip, target.transform.position + target.Axis * drop, upright, 0.01f);
                    lowering = 0;
                }
                float lift = drop * Mathf.Clamp01(1f - lowering / (float)lowerSteps);
                Aim(hand, tool.Tip, target.transform.position + target.Axis * lift, upright);
                lowering++;
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>Retira la herramienta del objetivo, como al levantar la mano.</summary>
        public IEnumerator Lift(Hand hand, ToolItem tool, float height = 0.15f)
        {
            Vector3 above = tool.Tip.position + Vector3.up * height;
            yield return MoveHeld(hand, tool.Tip, above);
        }

        /// <summary>Toca con la mano libre un objetivo de contacto.</summary>
        public IEnumerator Touch(Hand hand, TouchTarget target)
        {
            yield return Reach(hand, target.transform.position + Vector3.up * 0.15f, 0.05f);
            yield return Reach(hand, target.GetComponent<Collider>().bounds.center, 0.01f);
            yield return Physics(5);
        }

        /// <summary>Cierra la mano libre sobre un punto de agarre, como al apretar el botón lateral del control.</summary>
        public IEnumerator Grip(Hand hand, GripPoint point)
        {
            Assert.IsFalse(hand.IsHolding(), $"La mano ya sostiene algo; no puede agarrar {point.name}.");
            // El punto puede moverse, por ejemplo si va en la otra mano: se sigue en cada paso.
            for (int i = 0; i < 200 && Vector3.Distance(hand.palmTransform.position, point.transform.position) > 0.02f; i++)
            {
                hand.follow.position = point.transform.position + hand.transform.position - hand.palmTransform.position;
                yield return new WaitForFixedUpdate();
            }
            hand.Grab();
            yield return Physics(3);
        }

        /// <summary>Gira la muñeca alrededor de un eje, de a poco.</summary>
        public IEnumerator Twist(Hand hand, Vector3 axis, float degrees, int steps = 30)
        {
            Quaternion start = hand.follow.rotation;
            for (int i = 1; i <= steps; i++)
            {
                hand.follow.rotation = Quaternion.AngleAxis(degrees * i / steps, axis) * start;
                yield return new WaitForFixedUpdate();
            }
            yield return Physics(10);
        }
    }
}
#endif
