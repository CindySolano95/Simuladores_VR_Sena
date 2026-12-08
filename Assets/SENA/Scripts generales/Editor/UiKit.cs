using Sena.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SerializedFields;

namespace Sena.EditorTools
{
    /// <summary>Piezas de interfaz con el tema oficial: lienzos, paneles, textos, botones y rótulos.</summary>
    public static class UiKit
    {
        private static UiTheme Theme => UiAtlas.Theme;

        /// <summary>Lienzo en el mundo: una unidad equivale a un milímetro con la escala normal.</summary>
        public static RectTransform Canvas(Transform parent, string name, Vector3 position, Vector2 size, Vector3 euler = default, float scale = 0.001f, bool interactive = true)
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            node.layer = LayerMask.NameToLayer("UI");
            node.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            if (interactive) node.AddComponent<GraphicRaycaster>();
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localPosition = position;
            rect.localEulerAngles = euler;
            rect.localScale = Vector3.one * scale;
            return rect;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Pieza del atlas. Las de nueve cortes se estiran y las de extremos redondos conservan su forma a cualquier altura.</summary>
        public static Image Panel(Transform parent, string sprite, Vector2 position, Vector2 size)
        {
            Image image = Rect(parent, sprite, position, size).gameObject.AddComponent<Image>();
            image.sprite = UiAtlas.Sprite(sprite);
            image.raycastTarget = false;
            Sprite source = image.sprite;
            if (source.border == Vector4.zero) return image;
            image.type = Image.Type.Sliced;
            bool rounded = source.border.y + source.border.w > source.rect.height * 0.85f;
            if (rounded) image.pixelsPerUnitMultiplier = source.rect.height / 2f / size.y;
            return image;
        }

        public static Image Icon(Transform parent, string sprite, Vector2 position, float size, Color? color = null)
        {
            Image image = Panel(parent, sprite, position, Vector2.one * size);
            image.preserveAspect = true;
            image.color = color ?? Color.white;
            return image;
        }

        /// <summary>Relleno que avanza: en círculo desde arriba o de izquierda a derecha.</summary>
        public static Image Fill(Transform parent, string sprite, Vector2 position, Vector2 size, bool radial)
        {
            Image image = Panel(parent, sprite, position, size);
            image.type = Image.Type.Filled;
            image.fillMethod = radial ? Image.FillMethod.Radial360 : Image.FillMethod.Horizontal;
            image.fillOrigin = radial ? (int)Image.Origin360.Top : 0;
            image.fillAmount = 0f;
            return image;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = false, Color? color = null)
        {
            TextMeshProUGUI label = Rect(parent, "Texto", position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = bold ? Theme.bold : Theme.regular;
            label.text = text;
            label.fontSize = fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * 0.6f;
            label.alignment = align;
            label.color = color ?? Theme.text;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Antetítulo en mayúsculas.</summary>
        public static TextMeshProUGUI Kicker(Transform parent, string text, Vector2 position, Vector2 size)
        {
            TextMeshProUGUI label = Label(parent, text, position, size, 26, TextAlignmentOptions.Left, true, Theme.kicker);
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 6f;
            return label;
        }

        public static SafeButton Button(Transform parent, string text, Vector2 position, Vector2 size,
            ButtonStyle style = ButtonStyle.Primary, float fontSize = 30f, string icon = null)
        {
            string family = style == ButtonStyle.Primary ? "CM_btn_primario" : style == ButtonStyle.Secondary ? "CM_btn_secundario" : "CM_btn_tecla";
            Image image = Panel(parent, family + "_normal_9s", position, size);
            image.name = "Boton " + text;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = UiAtlas.Sprite(family + "_hover_9s"),
                pressedSprite = UiAtlas.Sprite(family + "_presionado_9s"),
                selectedSprite = image.sprite,
                disabledSprite = style == ButtonStyle.Key ? image.sprite : UiAtlas.Sprite(family + "_inactivo_9s")
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            float iconSize = Mathf.Min(size.y * 0.62f, 52f);
            bool hasText = !string.IsNullOrEmpty(text);
            float space = 0f;
            if (icon != null)
            {
                Icon(image.transform, icon, new Vector2(hasText ? -size.x / 2f + iconSize * 1.1f : 0f, 0f), iconSize);
                space = iconSize * (style == ButtonStyle.Key ? 1.5f : 1.2f);
            }
            TextAlignmentOptions align = style == ButtonStyle.Key && icon != null ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            if (hasText) Label(image.transform, text, new Vector2(space / 2f, 0f), size - new Vector2(56f + space, 12f), fontSize, align, true);
            return image.gameObject.AddComponent<SafeButton>();
        }

        /// <summary>Botón con una flecha hacia arriba o hacia abajo.</summary>
        public static SafeButton ArrowButton(Transform parent, Vector2 position, Vector2 size, bool up)
        {
            SafeButton button = Button(parent, string.Empty, position, size, ButtonStyle.Key, 30f, "IC_siguiente");
            button.name = up ? "Boton subir" : "Boton bajar";
            button.transform.GetChild(0).localEulerAngles = new Vector3(0f, 0f, up ? 90f : -90f);
            return button;
        }

        /// <summary>Rótulo blanco que se ajusta al largo del texto.</summary>
        public static RectTransform Tag(Transform parent, string text, Vector3 position, Vector3 euler = default, float scale = 0.0006f)
        {
            RectTransform canvas = Canvas(parent, "Etiqueta " + text, position, new Vector2(400, 76), euler, scale, false);
            Image back = Panel(canvas, "CM_pnl_etiqueta_objeto_9s", Vector2.zero, canvas.sizeDelta);
            TextMeshProUGUI label = Label(canvas, text, Vector2.zero, canvas.sizeDelta, 32, TextAlignmentOptions.Center, true, Theme.darkText);
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var size = new Vector2(label.GetPreferredValues(text).x + 92f, 76f);
            canvas.sizeDelta = back.rectTransform.sizeDelta = label.rectTransform.sizeDelta = size;
            return canvas;
        }

        /// <summary>Ficha informativa de un componente: nombre y característica principal.</summary>
        public static RectTransform InfoCard(Transform parent, string text, string detail, Vector3 position, float scale = 0.0006f)
        {
            RectTransform canvas = Canvas(parent, "Ficha " + text, position, new Vector2(440, 164), default, scale, false);
            Panel(canvas, "CM_pnl_ficha_info_9s", Vector2.zero, canvas.sizeDelta);
            Icon(canvas, "IC_info", new Vector2(-150, 0), 56, Theme.guide);
            Label(canvas, text, new Vector2(45, 23), new Vector2(270, 42), 32, TextAlignmentOptions.Left, true);
            Label(canvas, detail, new Vector2(45, -23), new Vector2(270, 40), 30, TextAlignmentOptions.Left);
            return canvas;
        }

        /// <summary>Opciones de planilla, una junto a otra, para elegir una sola.</summary>
        public static ChoiceGroup Choices(Transform parent, string[] texts, int expected, Vector2 position, Vector2 size)
        {
            const float gap = 16f;
            RectTransform root = Rect(parent, "Opciones", position, size);
            float width = (size.x - gap * (texts.Length - 1)) / texts.Length;
            var options = new ChoiceButton[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                options[i] = Choice(root, texts[i], new Vector2(-size.x / 2f + width / 2f + i * (width + gap), 0f), new Vector2(width, size.y));
            ChoiceGroup group = root.gameObject.AddComponent<ChoiceGroup>();
            Set(group, "options", options);
            Set(group, "expected", expected);
            return group;
        }

        private static ChoiceButton Choice(Transform parent, string text, Vector2 position, Vector2 size)
        {
            Image frame = Panel(parent, "CM_campo_claro_normal_9s", position, size);
            frame.name = "Opcion " + text;
            frame.raycastTarget = true;
            Button button = frame.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.82f, 0.94f, 0.82f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            Label(frame.transform, text, new Vector2(-14, 0), size - new Vector2(100, 12), 30, TextAlignmentOptions.Left, false, Theme.ink);
            Image mark = Icon(frame.transform, "IC_check", new Vector2(size.x / 2f - 30f, 0f), 44, Theme.kicker);
            ChoiceButton choice = frame.gameObject.AddComponent<ChoiceButton>();
            Set(choice, "button", frame.gameObject.AddComponent<SafeButton>());
            Set(choice, "frame", frame);
            Set(choice, "normal", frame.sprite);
            Set(choice, "selected", UiAtlas.Sprite("CM_campo_claro_foco_9s"));
            Set(choice, "mark", mark.gameObject);
            return choice;
        }
    }
}
