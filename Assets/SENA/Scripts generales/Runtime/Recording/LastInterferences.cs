using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>
    /// Interferencias de la última partida en este visor. Se guardan aunque se cierre la aplicación,
    /// para que la siguiente partida presente otra combinación. Cada tarea usa su propia clave.
    /// </summary>
    public static class LastInterferences
    {
        private const char Separator = ',';

        public static IReadOnlyList<string> Load(string key)
        {
            string saved = PlayerPrefs.GetString(key, string.Empty);
            return saved.Length == 0 ? Array.Empty<string>() : saved.Split(Separator);
        }

        public static void Save(string key, IEnumerable<string> ids)
        {
            PlayerPrefs.SetString(key, string.Join(Separator.ToString(), ids));
            PlayerPrefs.Save();
        }
    }
}
