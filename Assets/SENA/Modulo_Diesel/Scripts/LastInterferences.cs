using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sena.Modulo.Diesel
{
    /// <summary>
    /// Interferencias de la última partida en este visor. Se guardan aunque se cierre la aplicación,
    /// para que la siguiente partida presente otra combinación.
    /// </summary>
    public static class LastInterferences
    {
        private const string Key = "MOT.T4.ultimas_interferencias";
        private const char Separator = ',';

        public static IReadOnlyList<string> Load()
        {
            string saved = PlayerPrefs.GetString(Key, string.Empty);
            return saved.Length == 0 ? Array.Empty<string>() : saved.Split(Separator);
        }

        public static void Save(IEnumerable<string> ids)
        {
            PlayerPrefs.SetString(Key, string.Join(Separator.ToString(), ids));
            PlayerPrefs.Save();
        }
    }
}
