using System;
using System.Linq;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Tarea 1: el alistamiento común con maleta, con lo propio de Monitoreo: el pito suena cuando dicen los parámetros del
    /// módulo y lo guardado queda anotado por elemento del río, para reponer allá lo que faltó o no sirve.
    /// </summary>
    public sealed class FieldKitTask : SuitcaseTask
    {
        [SerializeField] private AmbientalParameters parameters;
        [Tooltip("Donde queda lo que entró a la maleta, para reponer en el río lo que faltó.")]
        [SerializeField] private FieldKitRecord record;
        [Tooltip("Qué elemento del río cubre cada objeto de la mesa. Los que no cubren ninguno no van aquí.")]
        [SerializeField] private KitSupply[] supplies = Array.Empty<KitSupply>();

        protected override float HornSeconds => parameters.kit.hornSeconds;

        protected override void OnEnd(bool timeUp)
        {
            base.OnEnd(timeUp);
            if (record != null)
                record.Kit.Record(supplies.Where(s => Suitcase.Contains(s.item)).Select(s => (s.element, s.usable)));
        }
    }
}
