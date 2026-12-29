using Sena.Interaction;
using UnityEngine;

namespace Sena.Modulo.Agro
{
    /// <summary>
    /// Tarea 1: alistar en la bodega el equipo de campo. Es la maleta común; el aviso del motor sale de los parámetros del
    /// módulo para que se ajuste sin tocar la escena.
    /// </summary>
    public sealed class AgroKitTask : SuitcaseTask
    {
        [SerializeField] private AgroParameters parameters;

        protected override float HornSeconds => parameters != null ? parameters.storeroom.engineSeconds : base.HornSeconds;
    }
}
