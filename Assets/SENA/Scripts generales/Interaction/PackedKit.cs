using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>
    /// Lo que entró a la maleta en el alistamiento, para las tareas siguientes: lo escribe el alistamiento al cerrarse y lo
    /// leen las tareas que reponen lo que faltó. Vive mientras dura la escena. Si el alistamiento no se hizo (el módulo se
    /// abrió en otra tarea), todo cuenta como alistado: la reposición solo corrige un alistamiento real.
    /// </summary>
    public sealed class PackedKit : MonoBehaviour
    {
        private readonly HashSet<ToolItem> _packed = new HashSet<ToolItem>();

        public bool IsRecorded { get; private set; }

        public void Record(IReadOnlyCollection<ToolItem> packed)
        {
            _packed.Clear();
            _packed.UnionWith(packed ?? Array.Empty<ToolItem>());
            IsRecorded = true;
        }

        /// <summary>Verdadero si el alistamiento se hizo y el elemento no entró a la maleta.</summary>
        public bool Lacks(ToolItem item) => IsRecorded && !_packed.Contains(item);
    }
}
