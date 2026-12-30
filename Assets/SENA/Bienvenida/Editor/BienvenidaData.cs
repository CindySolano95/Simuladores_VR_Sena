using System;
using System.IO;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Crea los textos y el recorrido si aún no existen. Después se editan desde el Inspector.</summary>
    public static class BienvenidaData
    {
        private const string Folder = "Assets/SENA/DATA/Comun";

        // Puntos del dibujo del control, según el manifiesto del atlas.
        private static readonly Vector2 Trigger = new Vector2(100, 150);
        private static readonly Vector2 Grip = new Vector2(150, 230);
        private static readonly Vector2 Stick = new Vector2(122, 72);

        public static InductionDefinition Induction => Load<InductionDefinition>("Induccion", data =>
        {
            data.welcomeTitle = "Te damos la bienvenida";
            data.welcomeText = "En los próximos minutos vas a vivir, en primera persona, una jornada de trabajo real.";
            data.welcomeVoice = "Hola, soy Sumako. Te damos la bienvenida a la orientación vocacional del SENA. Aquí no hay preguntas de examen: " +
                                "vas a trabajar con tus manos, como lo haría un técnico. Primero practiquemos los movimientos.";
            data.languageNote = "Por ahora, solo en español.";

            Add(data, "Señala el botón y confírmalo", "Apunta con el rayo al botón «Presióname» y aprieta el gatillo.", "Gatillo", "confirmar", Trigger);
            Add(data, "Agarra el cubo y suéltalo en el círculo", "Acerca la mano al cubo, mantén presionado el botón lateral y suéltalo dentro del círculo.", "Botón lateral", "(grip) · agarrar", Grip);
            Add(data, "Gira la perilla", "Agárrala con el botón lateral y gira la muñeca.", "Botón lateral", "(grip) · agarrar y girar", Grip);
            Add(data, "Mantén presionado el gatillo", "Sostenlo 5 segundos, hasta que se llene la barra.", "Gatillo", "mantener 5 segundos", Trigger);
            Add(data, "Imita la silueta", "Toma la pieza, ponla vertical sobre el hueco y mantenla ahí hasta que encaje.", "Botón lateral", "(grip) · agarrar", Grip);
            Add(data, "Frota la mancha", "Toma la esponja y frota de un lado a otro hasta que la mancha desaparezca.", "Botón lateral", "(grip) · agarrar", Grip);
            Add(data, "Desplázate hasta el anillo", "Empuja la palanca del control derecho, apunta al anillo del piso y suéltala.", "Palanca derecha", "moverse", Stick);

            data.helpText = "¿Necesitas ayuda? Levanta la mano: tu facilitador vendrá a acompañarte.";
            data.menuTitle = "Y si necesitas una pausa…";
            data.menuText = "Presiona el <b>botón de menú</b> del control izquierdo. Allí puedes reanudar, repetir la instrucción o pedir ayuda.\n\n" +
                            "Si ves todo muy alto o muy bajo, mantén <b>A + X</b> por 3 segundos para ajustar tu altura.";
            data.breakTitle = "¡Listo! Ya conoces los movimientos";
            data.breakText = "Quítate el visor un momento.\nTu facilitador te indicará cuándo seguir.";
            data.breakVoice = "¡Muy bien! Ya conoces todos los movimientos. Quítate el visor un momento; tu facilitador te dirá cuándo seguimos.";
            data.hallwayVoice = "Vas a conocer cinco técnicos del SENA, uno tras otro, con una pausa entre cada uno. Hoy empezamos por este.";
            data.nextVoice = "Sigue {0}. Cuando quieras, entra.";
            data.finishedTitle = "¡Buen trabajo!";
            data.finishedText = "Completaste los módulos disponibles.\nMuy pronto habrá más.";
        });

        /// <summary>El primer módulo del recorrido va al centro, al frente de la persona. El orden de la lista es la cuarta fila del cuadrado latino del anexo técnico; hoy están disponibles M1, M2, M4 y M5.</summary>
        public static RouteDefinition Route => Load<RouteDefinition>("Recorrido", route =>
        {
            PortalDefinition environment = Add(route, "MON", 1, "Monitoreo Ambiental", "#007832");
            environment.role = "Auxiliar técnico";
            environment.minutes = 8;
            environment.scene = "Modulo1_Ambiental";
            environment.preview = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SENA/Modulo_Ambiental/Generado/Portal_M1.png");
            PortalDefinition farming = Add(route, "PRO", 2, "Producción Agropecuaria", "#39A900");
            farming.role = "Auxiliar técnico";
            farming.minutes = 8;
            farming.scene = "Modulo2_Agro";
            farming.preview = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SENA/Modulo_Agro/Generado/Portal_M2.png");
            PortalDefinition engines = Add(route, "MOT", 4, "Motores Diesel", "#00304D");
            engines.role = "Auxiliar técnico";
            engines.minutes = 8;
            engines.scene = "Modulo4_Diesel_Garaje";
            engines.preview = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SENA/Modulo_Diesel/Generado/Portal_M4.png");
            Add(route, "COC", 3, "Cocina", "#FDC300");
            PortalDefinition systems = Add(route, "SIS", 5, "Sistemas Teleinformáticos", "#71277A");
            systems.role = "Auxiliar técnico";
            systems.minutes = 8;
            systems.scene = "Modulo5_Sistemas";
            systems.preview = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SENA/Modulo_Sistemas/Generado/Portal_M5.png");
        });

        private static void Add(InductionDefinition data, string title, string instruction, string button, string use, Vector2 highlight) =>
            data.practices.Add(new PracticeDefinition { title = title, instruction = instruction, button = button, buttonUse = use, highlight = highlight });

        private static PortalDefinition Add(RouteDefinition route, string code, int number, string title, string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            var portal = new PortalDefinition { code = code, number = number, title = title, color = color };
            route.portals.Add(portal);
            return portal;
        }

        private static T Load<T>(string name, Action<T> fill) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Folder);
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
