using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sena.Runtime;

namespace Sena.Modulo.Sistemas.PlayTests
{
    /// <summary>
    /// Único lugar donde las pruebas entran a campos privados de <see cref="VisitSession"/> (ADR-008, aceptada el
    /// 14 dic 2026). Es temporal: en H1.4 se evalúa inyectar la persistencia y retirar esta reflexión.
    /// Si un campo desaparece o cambia de tipo, el acceso falla diciendo cuál y por qué. Que la sesión siga usando
    /// esos campos lo comprueban <see cref="SetCode"/> (para el código) y <c>VisitSessionAccessTests</c> (para los dos).
    /// </summary>
    internal static class VisitSessionAccess
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        /// <summary>Código de visitante guardado, sin generar uno nuevo como haría <see cref="VisitSession.Code"/>.</summary>
        public static string StoredCode => (string)Field("_code", typeof(string)).GetValue(null);

        /// <summary>Fija el código de visitante y comprueba que la sesión lo usa.</summary>
        public static void SetCode(string code)
        {
            Field("_code", typeof(string)).SetValue(null, code);
            if (code != null && VisitSession.Code != code)
                throw new InvalidOperationException($"VisitSession ya no usa el campo privado «_code» para su código. {Fix}");
        }

        public static string[] CompletedModules =>
            ((HashSet<string>)Field("Completed", typeof(HashSet<string>)).GetValue(null)).ToArray();

        internal static FieldInfo Field(string name, Type type)
        {
            FieldInfo field = typeof(VisitSession).GetField(name, PrivateStatic);
            if (field == null || field.FieldType != type)
                throw new InvalidOperationException($"Las pruebas necesitan el campo privado estático «{name}» ({type.Name}) de VisitSession, " +
                            $"y ya no existe o cambió de tipo. {Fix}");
            return field;
        }

        private const string Fix = "Actualiza VisitSessionAccess o reemplaza la reflexión por un punto de entrada (ADR-008).";
    }
}
