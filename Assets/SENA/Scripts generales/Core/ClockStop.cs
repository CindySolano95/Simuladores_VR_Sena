using System;

namespace Sena.Core
{
    /// <summary>Por qué está detenido el reloj de la tarea. Puede haber varios motivos a la vez.</summary>
    [Flags]
    public enum ClockStop
    {
        None = 0,
        /// <summary>La persona abrió el menú de pausa.</summary>
        Menu = 1,
        /// <summary>La persona se quitó el visor o abrió el menú del sistema.</summary>
        Headset = 2,
        /// <summary>La tarea espera a que se tome un elemento de reposición. Es el único motivo con límite.</summary>
        Supply = 4
    }
}
