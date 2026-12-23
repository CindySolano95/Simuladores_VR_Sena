using System.Collections.Generic;
using System.Linq;

namespace Sena.Modulo.Ambiental
{
    /// <summary>Aviso de reposición: un solo aviso por paso, que nombra todo lo que falta.</summary>
    public static class SupplyNotice
    {
        private const string Table = "la mesa de reposición";

        private readonly struct Name
        {
            public readonly string Text;
            public readonly bool Plural, Feminine;
            public Name(string text, bool plural, bool feminine) => (Text, Plural, Feminine) = (text, plural, feminine);
        }

        private static Name NameOf(KitElement element)
        {
            switch (element)
            {
                case KitElement.Gloves: return new Name("los guantes de nitrilo", true, false);
                case KitElement.Bottle: return new Name("el frasco ámbar", false, false);
                case KitElement.Multiparameter: return new Name("el multiparámetro", false, false);
                case KitElement.Forms: return new Name("las planillas", true, true);
                case KitElement.Pen: return new Name("el esfero", false, false);
                default: return new Name("la nevera de icopor", false, true);
            }
        }

        public static string For(IReadOnlyList<(KitElement element, KitCondition condition)> lacking)
        {
            var parts = new List<string>();
            foreach ((KitElement element, _) in lacking.Where(l => l.condition == KitCondition.Drained))
                parts.Add($"Batería descargada: toma {NameOf(element).Text} de {Table}.");

            Name[] missing = lacking.Where(l => l.condition == KitCondition.Missing).Select(l => NameOf(l.element)).ToArray();
            if (missing.Length > 0)
            {
                bool plural = missing.Length > 1 || missing[0].Plural;
                string pronoun = (missing.All(n => n.Feminine) ? "la" : "lo") + (plural ? "s" : "");
                string list = missing.Length == 1
                    ? missing[0].Text
                    : string.Join(", ", missing.Take(missing.Length - 1).Select(n => n.Text)) + " y " + missing[missing.Length - 1].Text;
                parts.Add($"Te falta{(plural ? "n" : "")} {list}: tóma{pronoun} de {Table}.");
            }
            return parts.Count == 0 ? null : string.Join(" ", parts);
        }
    }
}
