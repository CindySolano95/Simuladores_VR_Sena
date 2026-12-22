#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Sena.Tests.PlayMode;
using UnityEngine;
using Hand = Autohand.Hand;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Las manos de la prueba, con el gesto propio de Motores: cerrar la mano sobre un punto de agarre.</summary>
    internal sealed class DieselDriver : HandDriver
    {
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
    }
}
#endif
