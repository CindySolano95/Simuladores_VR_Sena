using Sena.EditorTools;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.CommonPanelPrefabs;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Pantallas de la entrada: bienvenida, práctica, pausa de ajuste, tarjeta del portal y subtítulos.</summary>
    public static class BienvenidaPanels
    {
        private const TextAlignmentOptions Left = TextAlignmentOptions.Left;
        private const string Sounds = "Assets/AutoHand/Examples/Sounds/";

        private static UiTheme Theme => UiAtlas.Theme;

        public static WelcomePanel Welcome()
        {
            WelcomePanel panel = Create<WelcomePanel>("Panel de bienvenida", new Vector2(1040, 720), 0.00095f, -0.08f, out RectTransform root);
            // Alrededor del logo queda libre más del 23 % de su alto.
            Icon(root, "ID_logo_sena_blanco", new Vector2(0, 475), 160);
            Set(panel, "title", Label(root, "Título", new Vector2(0, 240), new Vector2(840, 66), 50, Left, true));
            Set(panel, "body", Label(root, "Texto", new Vector2(0, 148), new Vector2(840, 96), 33, Left));
            Kicker(root, "Código del aspirante", new Vector2(0, 45), new Vector2(840, 34));
            Set(panel, "code", Label(root, "A-0000", new Vector2(0, -8), new Vector2(840, 60), 48, Left, true));
            SafeButton language = Button(root, "Español", new Vector2(-260, -105), new Vector2(320, 84), ButtonStyle.Secondary, 32, "IC_idioma");
            Set(panel, "languageButton", language);
            Set(panel, "languageLabel", language.GetComponentInChildren<TextMeshProUGUI>());
            Set(panel, "languageNote", Label(root, "Nota", new Vector2(170, -105), new Vector2(480, 50), 28, Left));
            Connect(panel, Button(root, "Continuar", new Vector2(265, -245), new Vector2(310, 92), ButtonStyle.Primary, 34));
            return panel;
        }

        public static PracticePanel Practice(int practices)
        {
            PracticePanel panel = Create<PracticePanel>("Panel de practica", new Vector2(1180, 700), 0.0009f, -0.04f, out RectTransform root);
            Set(panel, "lowestHeight", 1.32f);
            Set(panel, "highestHeight", 1.8f);
            Set(panel, "theme", Theme);
            Set(panel, "kicker", Kicker(root, "Entrenamiento cero", new Vector2(0, 258), new Vector2(960, 34)));
            Set(panel, "title", Label(root, "Título", new Vector2(0, 200), new Vector2(960, 62), 46, Left, true));

            Image drawing = Panel(root, "IN_control_dibujo", new Vector2(-330, -10), new Vector2(320, 340));
            Set(panel, "drawing", drawing.rectTransform);
            Image highlight = Panel(root, "IN_resalte_boton", Vector2.zero, new Vector2(96, 96));
            highlight.gameObject.AddComponent<PulseGraphic>();
            Set(panel, "highlight", highlight.rectTransform);

            Set(panel, "button", Label(root, "Botón", new Vector2(160, 95), new Vector2(580, 50), 38, Left, true, Theme.kicker));
            Set(panel, "buttonUse", Label(root, "uso", new Vector2(160, 47), new Vector2(580, 44), 32, Left));
            Set(panel, "instruction", Label(root, "Instrucción", new Vector2(160, -75), new Vector2(580, 160), 34, TextAlignmentOptions.TopLeft));
            Set(panel, "marks", Marks(root, "IN_practica_estado_pendiente", practices, new Vector2(-455, -260)));
            Set(panel, "audioSource", Audio(panel.gameObject, "Place Sound.mp3", 0.6f));
            return panel;
        }

        public static DialogPanel Break(int practices)
        {
            DialogPanel panel = Create<DialogPanel>("Panel de pausa de ajuste", new Vector2(1100, 620), 0.0009f, 0f, out RectTransform root);
            Texts(panel, root, 890, 215);
            Marks(root, "IN_practica_estado_hecho", practices, new Vector2(-420, -35));
            Connect(panel, Button(root, "Continuar", new Vector2(290, -200), new Vector2(310, 92), ButtonStyle.Primary, 34));
            return panel;
        }

        /// <summary>Tarjeta del módulo, por debajo de la vista del portal.</summary>
        public static DialogPanel Card()
        {
            DialogPanel panel = Create<DialogPanel>("Tarjeta del modulo", new Vector2(960, 470), 0.0012f, -0.42f, out RectTransform root);
            Set(panel, "lowestHeight", 0.85f);
            Set(panel, "highestHeight", 1.3f);
            Texts(panel, root, 760, 140);
            Connect(panel, Button(root, "Entrar", new Vector2(240, -135), new Vector2(280, 92), ButtonStyle.Primary, 36));
            return panel;
        }

        public static SubtitlePanel Subtitles()
        {
            var node = new GameObject("Subtitulos");
            RectTransform root = Canvas(node.transform, "Lienzo", Vector3.zero, new Vector2(1280, 220), new Vector3(20, 0, 0), 0.0009f, false);
            Panel(root, "CM_pnl_subtitulo_9s", Vector2.zero, root.sizeDelta);
            SubtitlePanel panel = node.AddComponent<SubtitlePanel>();
            Set(panel, "root", root.gameObject);
            Set(panel, "aboveEyes", -0.66f);
            Set(panel, "lowestHeight", 0.6f);
            Set(panel, "highestHeight", 1.1f);
            Set(panel, "label", Label(root, "Subtítulo", Vector2.zero, new Vector2(1120, 150), 32));
            return panel;
        }

        public static AudioSource Audio(GameObject node, string clip, float volume)
        {
            AudioSource audio = node.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.volume = volume;
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + clip);
            return audio;
        }

        private static T Create<T>(string name, Vector2 size, float scale, float aboveEyes, out RectTransform root) where T : FloatingPanel
        {
            T panel = Board<T>(name, size, scale, out root);
            root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<FadeInPanel>();
            Set(panel, "aboveEyes", aboveEyes);
            return panel;
        }

        private static void Texts(DialogPanel panel, RectTransform root, float width, float top)
        {
            Set(panel, "kicker", Kicker(root, "Momento", new Vector2(0, top), new Vector2(width, 34)));
            Set(panel, "title", Label(root, "Título", new Vector2(0, top - 55), new Vector2(width, 62), 46, Left, true));
            Set(panel, "body", Label(root, "Texto", new Vector2(0, top - 145), new Vector2(width, 100), 34, Left));
        }

        private static Image[] Marks(RectTransform root, string sprite, int count, Vector2 first)
        {
            var marks = new Image[count];
            for (int i = 0; i < count; i++) marks[i] = Icon(root, sprite, first + Vector2.right * i * 62f, 46);
            return marks;
        }
    }
}
