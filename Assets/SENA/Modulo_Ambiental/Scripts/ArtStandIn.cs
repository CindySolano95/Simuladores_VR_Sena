using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sena.Modulo.Ambiental
{
    /// <summary>
    /// Apaga, al empezar, las piezas del diseñador que el módulo reemplaza por copias al alcance de la mano.
    /// La escena guardada no cambia: el diseñador las sigue viendo y editando donde las dejó.
    /// </summary>
    public sealed class ArtStandIn : MonoBehaviour
    {
        [SerializeField] private GameObject[] originals = Array.Empty<GameObject>();

        public IReadOnlyList<GameObject> Originals => originals;

        private void Awake()
        {
            foreach (GameObject original in originals)
                if (original != null) original.SetActive(false);
        }
    }
}
