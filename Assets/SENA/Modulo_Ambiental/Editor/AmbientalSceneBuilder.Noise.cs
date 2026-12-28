using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using SenaAmbiental;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tarea 4: el sonómetro del diseñador se queda en su trípode. Sobre su cara va la pantalla con los decibeles y los
    /// tres botones (▶, II, ✓); el avión y el perro del diseñador y una ráfaga de polvo son las interferencias.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        private const string AudioFolder = "Assets/SENA/Modulo_Ambiental/Audio/";
        // La cara del sonómetro mira a la persona a 0,66 m. La pantalla va 1 cm por delante, donde está la del modelo,
        // y los botones debajo. Con esta escala la pantalla mide 12 × 7 cm: más grande que la del modelo, para leerse de pie.
        private const float MeterFace = 0.65f, ScreenHeight = 1.135f, KeysHeight = 1.077f, MeterScale = 0.0006f;
        private static readonly Vector2 ScreenSize = new Vector2(200, 120), KeySize = new Vector2(76, 57);
        private const float KeyGap = 8f;
        private static readonly Color ScreenText = new Color32(0xA8, 0xE0, 0x7F, 0xFF);
        // El vuelo cruza de izquierda a derecha a 120 m al frente y 35 m de alto: en 6 s pasa de un lado al otro de la vista.
        private static readonly Vector3 FlightStart = new Vector3(-150f, 35f, 120f), FlightEnd = new Vector3(150f, 35f, 120f);
        // El avión del diseñador mira hacia donde lo movía el ambiente.
        private static readonly Vector3 PlaneHeading = new Vector3(150f, 0f, 65f);

        private static NoiseMeasurementTask BuildNoise(StationStop stop)
        {
            NoiseMeasurementTask task = Setup<NoiseMeasurementTask>(stop, 4, out Transform content);
            MeshRenderer meter = Scenery("Sonometro_Tripode").GetComponent<MeshRenderer>();

            SoundMeter display = MeterScreen(content);
            RectTransform keys = Canvas(content, "Botones del sonómetro", new Vector3(0f, KeysHeight, MeterFace),
                new Vector2(KeySize.x * 3f + KeyGap * 2f, KeySize.y), Vector3.zero, MeterScale);
            float step = KeySize.x + KeyGap;
            Set(task, "startButton", Key(keys, "M1_btn_sonometro_iniciar", "Iniciar", -step));
            Set(task, "pauseButton", Key(keys, "M1_btn_sonometro_pausar", "Pausar", 0f));
            Set(task, "saveButton", Key(keys, "M1_btn_sonometro_guardar", "Guardar", step));
            Set(task, "runningOnly", new[] { keys.gameObject });
            Set(task, "meter", display);

            Transform noises = Node(stop.transform, "Interferencias", Vector3.zero);
            NoiseInterference[] interferences =
            {
                Flyover(noises, stop.transform),
                Dog(noises),
                Gust(noises)
            };
            Machinery(content);

            Transform outline = Node(content, "Contorno del sonómetro", Vector3.zero);
            Highlighter glow = Glow(outline.gameObject);
            Set(glow, "targets", new[] { meter.GetComponent<MeshFilter>() });

            Set(task, "parameters", AmbientalData.Parameters);
            Set(task, "interferences", interferences);
            Set(task, "scenery", Object.FindAnyObjectByType<AmbAmbiente>());
            Set(task, "interferenceEventIds", new[] { AmbientalData.Id(4, "I01"), AmbientalData.Id(4, "I02") });
            Set(task, "cleanEventId", AmbientalData.Id(4, "E02"));
            Set(task, "allValidEventId", AmbientalData.Id(4, "E03"));
            // Una sola pista, la de completar las mediciones: decir cuándo pausar o si una captura valió delataría la anomalía.
            SetHints(task, Hint(AmbientalData.Id(4, "E03"), glow));
            Set(task, "notMeasuredWarning", "Aún no hay 10 segundos medidos: pulsa el botón verde y espera.");
            Finish(task, content);
            return task;
        }

        /// <summary>La pantalla del sonómetro y, por encima del protector de viento, cuántas capturas van guardadas.</summary>
        private static SoundMeter MeterScreen(Transform content)
        {
            RectTransform screen = Canvas(content, "Pantalla del sonómetro", new Vector3(0f, ScreenHeight, MeterFace), ScreenSize,
                Vector3.zero, MeterScale, false);
            Panel(screen, "M1_pantalla_sonometro", Vector2.zero, ScreenSize);
            TextMeshProUGUI level = Label(screen, "-- dB", new Vector2(0f, 16f), new Vector2(180f, 60f), 52f, TextAlignmentOptions.Center, true, ScreenText);
            TextMeshProUGUI status = Label(screen, "Listo", new Vector2(0f, -36f), new Vector2(180f, 34f), 26f, TextAlignmentOptions.Center, false, ScreenText);
            RectTransform sign = Tag(content, "Capturas guardadas: 0 de 2", new Vector3(0f, 1.48f, MeterFace + 0.02f));
            SoundMeter meter = screen.gameObject.AddComponent<SoundMeter>();
            Set(meter, "level", level);
            Set(meter, "status", status);
            Set(meter, "saved", sign.GetComponentInChildren<TextMeshProUGUI>(true));
            return meter;
        }

        /// <summary>Botón físico del sonómetro, dibujado por el diseñador.</summary>
        private static SafeButton Key(RectTransform keys, string sprite, string name, float x)
        {
            Image image = Panel(keys, sprite, new Vector2(x, 0f), KeySize);
            image.name = "Boton " + name;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = UnityEngine.Color.white, highlightedColor = new Color(0.85f, 0.95f, 1f), pressedColor = new Color(0.7f, 0.7f, 0.7f),
                selectedColor = UnityEngine.Color.white, disabledColor = new Color(1f, 1f, 1f, 0.5f), colorMultiplier = 1f, fadeDuration = 0.08f
            };
            return image.gameObject.AddComponent<SafeButton>();
        }

        private static PlaneFlyover Flyover(Transform noises, Transform stop)
        {
            PlaneFlyover flyover = Node(noises, "Avión", Vector3.zero).gameObject.AddComponent<PlaneFlyover>();
            AudioSource sound = Sound(noises, "Sonido del avión", "MON_avion.wav", 1f, 50f, 400f);
            sound.rolloffMode = AudioRolloffMode.Linear;
            Set(flyover, "id", "avion");
            Set(flyover, "sound", sound);
            Set(flyover, "plane", Scenery("Avion_Sobrevuelo"));
            Set(flyover, "from", stop.TransformPoint(FlightStart));
            Set(flyover, "to", stop.TransformPoint(FlightEnd));
            Set(flyover, "originalHeading", PlaneHeading);
            Set(flyover, "soundSource", sound.transform);
            return flyover;
        }

        /// <summary>El perro del diseñador olfatea a un lado; cuando es la interferencia, ladra.</summary>
        private static BarkingDog Dog(Transform noises)
        {
            Transform dog = Scenery("Perro_Ambiental");
            BarkingDog barking = Node(noises, "Perro", Vector3.zero).gameObject.AddComponent<BarkingDog>();
            AudioSource sound = Sound(noises, "Ladrido", "MON_ladrido.wav", 0.9f, 1.5f, 30f);
            sound.transform.position = dog.position + Vector3.up * 0.5f;
            Set(barking, "id", "perro");
            Set(barking, "sound", sound);
            Set(barking, "dog", dog.GetComponentInChildren<Animator>(true));
            return barking;
        }

        /// <summary>Polvo y hojas que cruzan por delante, de izquierda a derecha, con su soplido.</summary>
        private static WindGust Gust(Transform noises)
        {
            WindGust gust = Node(noises, "Ráfaga", Vector3.zero).gameObject.AddComponent<WindGust>();
            ParticleSystem dust = Node(noises, "Polvo", new Vector3(-3f, 1f, 2.2f), new Vector3(0f, 90f, 0f)).gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = dust.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = 70f;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.5f, 1.6f, 0.2f);
            ParticleSystemRenderer view = dust.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Stretch;
            view.lengthScale = 4f;
            view.sharedMaterial = Mat("Particulas polvo", "Universal Render Pipeline/Unlit", new Color32(0xD9, 0xC8, 0xA0, 0x70), true);
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            AudioSource sound = Sound(noises, "Soplido", "MON_rafaga.wav", 0.8f, 2f, 15f);
            sound.transform.localPosition = new Vector3(-1f, 1.5f, 1.5f);
            Set(gust, "id", "rafaga");
            Set(gust, "sound", sound);
            Set(gust, "dust", dust);
            return gust;
        }

        /// <summary>El ruido de fondo que se mide: la maquinaria de la bodega, en bucle mientras la estación está a la vista.</summary>
        private static void Machinery(Transform content)
        {
            AudioSource sound = Sound(content, "Maquinaria de la bodega", "MON_maquinaria.wav", 0.5f, 5f, 60f);
            sound.transform.position = Scenery("Bodega_Industrial_A_Porton").position + Vector3.up * 2f;
            sound.loop = true;
            sound.playOnAwake = true;
        }

        private static AudioSource Sound(Transform parent, string name, string clip, float volume, float near, float far)
        {
            AudioSource audio = Node(parent, name, Vector3.zero).gameObject.AddComponent<AudioSource>();
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + clip)
                         ?? throw new MissingReferenceException($"No está el sonido {clip}.");
            audio.volume = volume;
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = near;
            audio.maxDistance = far;
            return audio;
        }

        /// <summary>Pieza del diseñador fuera del laboratorio: la zona industrial, los animales o el cielo.</summary>
        private static Transform Scenery(string name) =>
            Roots.Where(r => r.name != GeneratedRoot).SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == name)
            ?? throw new MissingReferenceException($"No está «{name}» en la escena del diseñador.");
    }
}
