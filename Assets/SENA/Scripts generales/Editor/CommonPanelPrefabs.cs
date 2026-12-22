using System;
using Sena.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.EditorTools
{
    /// <summary>
    /// Arma por primera vez los prefabs de <see cref="CommonPanels"/>. Solo crea los que falten: una vez creados,
    /// el diseño vive en el prefab y se edita allí, no aquí.
    /// </summary>
    public static class CommonPanelPrefabs
    {
        public const string MenuPath = "SENA/Paneles comunes/Crear los que falten";
        private const TextAlignmentOptions Left = TextAlignmentOptions.Left;
        private const string Sounds = "Assets/AutoHand/Examples/Sounds/";
        /// <summary>Círculo de la misión base; cada módulo usa su variante.</summary>
        private const string BaseStation = "M1";

        private static UiTheme Theme => UiAtlas.Theme;

        [MenuItem(MenuPath)]
        public static void CreateMissing()
        {
            System.IO.Directory.CreateDirectory(CommonPanels.Folder);
            Save(CommonPanels.DialogPath, () => Dialog());
            Save(CommonPanels.MissionBasePath, () => Mission());
            Save(CommonPanels.ResultPath, () => Result());
            Save(CommonPanels.PausePath, () => Pause());
            Save(CommonPanels.HudPath, () => Hud());
            AssetDatabase.SaveAssets();
        }

        private static void Save(string path, Func<Component> build)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            GameObject[] before = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            try
            {
                PrefabUtility.SaveAsPrefabAsset(build().gameObject, path);
            }
            finally
            {
                // También si falló a medias: no queda nada suelto en la escena abierta.
                foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                    if (Array.IndexOf(before, root) < 0) UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>Tablero flotante con su lienzo; también lo usan los paneles propios de Bienvenida.</summary>
        public static T Board<T>(string name, Vector2 size, float scale, out RectTransform root) where T : FloatingPanel
        {
            var node = new GameObject(name);
            root = Canvas(node.transform, "Lienzo", Vector3.zero, size, default, scale);
            Panel(root, "CM_pnl_tablero_9s", Vector2.zero, size);
            T panel = node.AddComponent<T>();
            Set(panel, "root", root.gameObject);
            return panel;
        }

        public static void Connect(ActionPanel panel, SafeButton button)
        {
            Set(panel, "button", button);
            Set(panel, "buttonLabel", button.GetComponentInChildren<TextMeshProUGUI>());
        }

        private static DialogPanel Dialog()
        {
            DialogPanel panel = Board<DialogPanel>("Panel de dialogo", new Vector2(1100, 700), 0.00062f, out RectTransform root);
            Set(panel, "kicker", Kicker(root, "Tarea", new Vector2(0, 260), new Vector2(850, 34)));
            Set(panel, "title", Label(root, "Título", new Vector2(0, 205), new Vector2(850, 60), 44, Left, true));
            Set(panel, "body", Label(root, "Texto", new Vector2(0, 15), new Vector2(850, 290), 32, Left));
            Connect(panel, Button(root, "Comenzar", new Vector2(265, -235), new Vector2(320, 90), ButtonStyle.Primary, 34));
            return panel;
        }

        private static MissionPanel Mission()
        {
            MissionPanel panel = Board<MissionPanel>("Panel de mision", new Vector2(1400, 820), 0.0005f, out RectTransform root);
            Set(panel, "kicker", Kicker(root, "Módulo", new Vector2(0, 310), new Vector2(1160, 34)));
            Set(panel, "title", Label(root, "Tu rol", new Vector2(0, 250), new Vector2(1160, 60), 46, Left, true));
            Set(panel, "body", Label(root, "Misión", new Vector2(0, 160), new Vector2(1160, 90), 32, Left));

            const int stations = CommonPanels.Stations;
            var places = new TextMeshProUGUI[stations];
            var details = new TextMeshProUGUI[stations];
            Panel(root, "CM_segmento_progreso_pendiente_9s", new Vector2(0, 18), new Vector2(980, 6)).name = "Recorrido";
            for (int i = 0; i < stations; i++)
            {
                float x = -490f + i * 980f / (stations - 1);
                Icon(root, CommonPanels.StationIcon + BaseStation, new Vector2(x, 18), 96).name = CommonPanels.StationCircle;
                Label(root, (i + 1).ToString(), new Vector2(x, 18), new Vector2(80, 60), 40, TextAlignmentOptions.Center, true, Color.white);
                places[i] = Label(root, "Lugar", new Vector2(x, -62), new Vector2(200, 40), 30, TextAlignmentOptions.Center, true);
                details[i] = Label(root, "acción", new Vector2(x, -100), new Vector2(215, 38), 28);
            }
            Set(panel, "places", places);
            Set(panel, "details", details);
            Set(panel, "controls", Label(root, "Controles", new Vector2(-230, -265), new Vector2(700, 130), 30, Left));
            Connect(panel, Button(root, "Comenzar jornada", new Vector2(365, -265), new Vector2(430, 96), ButtonStyle.Primary, 34));
            return panel;
        }

        private static ResultPanel Result()
        {
            ResultPanel panel = Board<ResultPanel>("Panel de resultado", new Vector2(1420, 920), 0.0005f, out RectTransform root);
            Kicker(root, "Resultado del módulo", new Vector2(-80, 360), new Vector2(980, 34));
            Set(panel, "title", Label(root, "Tu jornada", new Vector2(-80, 285), new Vector2(980, 106), 44, Left, true));
            // Alrededor del logo queda libre el 23 % de su alto.
            Icon(root, "ID_logo_sena_blanco", new Vector2(520, 325), 104);

            var ringPlace = new Vector2(-360, 20);
            Panel(root, "RS_anillo_afinidad_base", ringPlace, new Vector2(310, 310));
            Set(panel, "ring", Fill(root, "RS_anillo_afinidad_relleno", ringPlace, new Vector2(310, 310), true));
            TextMeshProUGUI percent = Label(root, "0 %", ringPlace + Vector2.up * 14, new Vector2(230, 80), 64);
            percent.font = Theme.extraBold;
            Set(panel, "percent", percent);
            Label(root, "afinidad", ringPlace + Vector2.down * 44, new Vector2(200, 40), 28);
            Set(panel, "chip", Panel(root, "RS_chip_nivel_alta_9s", new Vector2(-360, -190), new Vector2(450, 66)));
            Set(panel, "level", Label(root, "Nivel", new Vector2(-360, -190), new Vector2(410, 50), 30, TextAlignmentOptions.Center, true));
            Set(panel, "high", UiAtlas.Sprite("RS_chip_nivel_alta_9s"));
            Set(panel, "medium", UiAtlas.Sprite("RS_chip_nivel_media_9s"));
            Set(panel, "low", UiAtlas.Sprite("RS_chip_nivel_fortalecimiento_9s"));

            Icon(root, "IC_fortaleza", new Vector2(-60, 130), 64, Theme.kicker);
            Label(root, "Fortaleza", new Vector2(285, 142), new Vector2(580, 40), 30, Left, true, Theme.kicker);
            Set(panel, "strength", Label(root, "Texto", new Vector2(285, 78), new Vector2(580, 84), 32, TextAlignmentOptions.TopLeft));
            Icon(root, "IC_crecer", new Vector2(-60, -20), 64, Theme.attention);
            Label(root, "Para seguir creciendo", new Vector2(285, -8), new Vector2(580, 40), 30, Left, true, Theme.attention);
            Set(panel, "growth", Label(root, "Texto", new Vector2(285, -88), new Vector2(580, 110), 32, TextAlignmentOptions.TopLeft));

            Panel(root, "CM_segmento_progreso_pendiente_9s", new Vector2(0, -270), new Vector2(1140, 3)).name = "Linea";
            Set(panel, "note", Label(root, "Nota", new Vector2(-170, -352), new Vector2(800, 88), 30, Left));
            Connect(panel, Button(root, "Continuar", new Vector2(420, -352), new Vector2(300, 90), ButtonStyle.Primary, 34));
            return panel;
        }

        private static PauseMenu Pause()
        {
            PauseMenu menu = Board<PauseMenu>("Menu de pausa", new Vector2(820, 720), 0.0006f, out RectTransform root);
            Kicker(root, "Pausa", new Vector2(0, 275), new Vector2(600, 34));
            Set(menu, "message", Label(root, "El tiempo está detenido", new Vector2(0, 200), new Vector2(600, 94), 40, Left, true));
            string[] fields = { "resumeButton", "repeatButton", "helpButton" };
            string[] texts = { "Reanudar", "Repetir instrucción", "Pedir ayuda" };
            string[] icons = { "IC_reanudar", "IC_repetir_instruccion", "IC_mano_ayuda" };
            for (int i = 0; i < fields.Length; i++)
                Set(menu, fields[i], Button(root, texts[i], new Vector2(0, 75 - i * 124), new Vector2(600, 106), ButtonStyle.Key, 34, icons[i]));
            return menu;
        }

        private static TaskHud Hud()
        {
            Transform node = new GameObject("Tablero de tarea").transform;
            RectTransform root = Canvas(node, "Lienzo", Vector3.zero, new Vector2(800, 800), default, 0.00085f, false);
            TaskHud hud = node.gameObject.AddComponent<TaskHud>();
            Set(hud, "root", root.gameObject);
            Set(hud, "theme", Theme);
            Set(hud, "frame", Panel(root, "CM_pnl_tablero_9s", Vector2.zero, root.sizeDelta).rectTransform);
            Set(hud, "kicker", Kicker(root, "Tarea", new Vector2(-70, 312), new Vector2(480, 60)));
            Set(hud, "title", Label(root, "Título", new Vector2(-70, 238), new Vector2(480, 92), 40, Left, true));

            var ringPlace = new Vector2(246, 262);
            var ringSize = new Vector2(132, 132);
            Panel(root, "CM_anillo_tiempo_base", ringPlace, ringSize);
            Set(hud, "ring", Fill(root, "CM_anillo_tiempo_relleno_verde", ringPlace, ringSize, true));
            Set(hud, "clock", Label(root, "60 s", ringPlace, new Vector2(94, 50), 32, TextAlignmentOptions.Center, true));

            var steps = new StepView[CommonPanels.HudSteps];
            for (int i = 0; i < steps.Length; i++)
            {
                RectTransform row = Rect(root, $"Paso {i + 1}", new Vector2(0, 148 - i * 58), new Vector2(620, 54));
                steps[i] = row.gameObject.AddComponent<StepView>();
                Set(steps[i], "icon", Icon(row, "IN_practica_estado_pendiente", new Vector2(-288, 0), 42));
                Set(steps[i], "label", Label(row, "Paso", new Vector2(28, 0), new Vector2(560, 54), 31, Left));
            }
            Set(hud, "steps", steps);

            RectTransform segments = Rect(root, "Avance del modulo", Vector2.zero, new Vector2(620, 20));
            var marks = new Image[CommonPanels.Stations];
            for (int i = 0; i < marks.Length; i++) marks[i] = Panel(segments, "CM_segmento_progreso_pendiente_9s", new Vector2(-283 + i * 64, 0), new Vector2(52, 12));
            Set(hud, "segmentsRoot", segments);
            Set(hud, "segments", marks);

            RectTransform notice = Canvas(node, "Aviso", Vector3.zero, new Vector2(1000, 144), default, 0.001f, false);
            Set(hud, "noticeRoot", notice.gameObject);
            Set(hud, "noticeFrame", Panel(notice, "CM_pnl_toast_aviso_9s", Vector2.zero, notice.sizeDelta));
            Set(hud, "noticeIcon", Icon(notice, "IC_alerta", new Vector2(-408, 0), 72, Theme.attention));
            Set(hud, "notice", Label(notice, "Aviso", new Vector2(35, 0), new Vector2(750, 100), 34, Left));

            AudioSource audio = node.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.volume = 0.6f;
            Set(hud, "audioSource", audio);
            Set(hud, "noticeClip", AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "SwitchSoundOne.wav"));
            Set(hud, "stepClip", AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "Place Sound.mp3"));
            return hud;
        }
    }
}
