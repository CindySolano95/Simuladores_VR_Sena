using System;
using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Un objeto y el elemento de la maleta que cubre: en el alistamiento, lo que se guarda; en el río, lo que se usa.</summary>
    [Serializable]
    public sealed class KitSupply
    {
        public ToolItem item;
        public KitElement element;
        [Tooltip("Falso si llega sin servir, como el multiparámetro descargado.")]
        public bool usable = true;
        [Tooltip("Opcional: donde queda el objeto al tomarlo de la mesa de reposición, para usarlo junto a lo demás.")]
        public Transform workSpot;
    }

    /// <summary>
    /// Lo que entró a la maleta, para las tareas siguientes. Lo escribe el alistamiento al cerrarse y lo lee la muestra de agua
    /// para saber qué reponer. Vive mientras dura la escena: cada visita empieza sin registro.
    /// </summary>
    public sealed class FieldKitRecord : MonoBehaviour
    {
        public KitInventory Kit { get; } = new KitInventory();
    }
}
