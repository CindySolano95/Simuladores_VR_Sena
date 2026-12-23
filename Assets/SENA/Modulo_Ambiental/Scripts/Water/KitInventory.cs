using System;
using System.Collections.Generic;
using System.Linq;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Los seis elementos de la maleta que hacen falta en el río.</summary>
    public enum KitElement { Gloves, Bottle, Multiparameter, Forms, Pen, Cooler }

    /// <summary>Cómo llegó un elemento al río.</summary>
    public enum KitCondition { Ready, Missing, Drained }

    /// <summary>
    /// Lo que entró a la maleta en el alistamiento. Si el alistamiento no se hizo (el módulo se abrió en otra tarea),
    /// todo cuenta como listo: la reposición solo corrige un alistamiento real.
    /// </summary>
    public sealed class KitInventory
    {
        private readonly Dictionary<KitElement, KitCondition> _conditions = new Dictionary<KitElement, KitCondition>();

        public bool IsRecorded { get; private set; }

        /// <summary>Un elemento que llegó sin servir, como el multiparámetro descargado, cuenta solo si no llegó otro que sirva.</summary>
        public void Record(IEnumerable<(KitElement element, bool usable)> packed)
        {
            _conditions.Clear();
            foreach ((KitElement element, bool usable) in packed)
            {
                KitCondition condition = usable ? KitCondition.Ready : KitCondition.Drained;
                if (!_conditions.TryGetValue(element, out KitCondition known) || known != KitCondition.Ready) _conditions[element] = condition;
            }
            IsRecorded = true;
        }

        public KitCondition ConditionOf(KitElement element)
        {
            if (!IsRecorded) return KitCondition.Ready;
            return _conditions.TryGetValue(element, out KitCondition condition) ? condition : KitCondition.Missing;
        }

        /// <summary>De lo que pide un paso, lo que no llegó listo, en el orden pedido.</summary>
        public IReadOnlyList<(KitElement element, KitCondition condition)> Lacking(params KitElement[] needed) =>
            needed.Select(e => (e, ConditionOf(e))).Where(l => l.Item2 != KitCondition.Ready).ToList();
    }
}
