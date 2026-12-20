using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Estación 4: motor encendido, escape a la derecha, sonda sobre el carro y monitor al frente.</summary>
    public static partial class DieselSceneBuilder
    {
        private const string ModuleFolder = "Assets/SENA/Modulo_Diesel/";
        private const float ExhaustHeight = 1.1f;
        /// <summary>El humo se aleja hacia arriba y al lado del monitor: se ve mientras se mide y no tapa la pantalla.</summary>
        private static readonly Vector3 SmokeDrift = new Vector3(0.5f, 1f, 0.9f);

        private static EmissionsTestTask BuildEmissions(Transform station)
        {
            EmissionsTestTask task = Setup<EmissionsTestTask>(station, 4, out Transform content, 0.5f, new Vector3(NoticeOffset, 1.78f, 1f));
            GlovesOn(content);
            ArtModel bench = Furniture(content, "banco_bajo", new Vector3(0f, 0f, 0.85f));
            ArtModel engine = Furniture(content, "motor_diesel", PlaceOf(content, bench.Anchor("SLOT_MOTOR")));
            CloseCover(content, engine);
            foreach (Transform pulley in engine.Node.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("PZ_polea_")))
                pulley.gameObject.AddComponent<Spin>();
            ArtModel pipe = Exhaust(content, PlaceOf(content, engine.Anchor("ANC_ZONA_ESCAPE")));

            ArtModel cart = Furniture(content, "carro_herramientas", new Vector3(0.9f, 0f, 0f), 90f);
            float cartTop = PlaceOf(content, cart.Anchor("ANC_ZONA_CARGA")).y;
            ToolItem probe = Tool(content, "sonda_emisiones", "Sonda de emisiones", new Vector3(0.74f, cartTop, 0.1f));
            HeldTrigger trigger = probe.gameObject.AddComponent<HeldTrigger>();
            Set(trigger, "item", probe);
            Transform inside = pipe.Anchor("SLOT_SONDA");
            GameObject guide = Silhouette(probe, InsertSlot(content, inside, probe, "Espacio sonda"));

            ArtModel stand = Furniture(content, "soporte_analizador", new Vector3(0f, 0f, 1.42f));
            ArtModel monitor = Fixed(content, "monitor_emisiones", PlaceOf(content, stand.Anchor("SLOT_MONITOR")));
            Cable(content, "Cable de la sonda", monitor.Anchor("ANC_CABLE"), probe, PartOf(probe, "ANC_CABLE"), 0.25f, cartTop * 0.8f);

            Transform mouth = pipe.Anchor("ANC_VFX_HUMO");
            // Un solo humo: ExhaustSmoke lo oscurece con el hollín y lo aclara al despejarse.
            ExhaustSmoke smoke = Smoke(mouth, "Humo del motor", content.TransformDirection(SmokeDrift)).gameObject.AddComponent<ExhaustSmoke>();
            smoke.ResetToNormal();
            AudioSource engineSound = Sound(mouth, "Motor encendido", "MOT_motor_diesel.wav", 0.5f);
            engineSound.loop = true;
            engineSound.playOnAwake = true;

            Set(task, "parameters", DieselData.Parameters);
            Set(task, "probe", probe);
            Set(task, "trigger", trigger);
            Set(task, "exhaust", inside);
            Set(task, "probeGuide", guide);
            Set(task, "monitor", Monitor(monitor.Anchor("ANC_PANTALLA")));
            Set(task, "exhaustSmoke", smoke);
            Set(task, "smokePuff", Sound(mouth, "Golpe de humo", "MOT_golpe_escape.wav", 0.7f));
            SetHints(task, Hint("MOT.T4.E02", probe), Hint("MOT.T4.E03", probe));
            return task;
        }

        /// <summary>El tubo sube desde el múltiple y se abre hacia la derecha, para que el humo no tape el monitor.</summary>
        private static ArtModel Exhaust(Transform content, Vector3 manifold)
        {
            Vector3 elbow = new Vector3(manifold.x, ExhaustHeight, manifold.z + 0.04f);
            float rise = elbow.y - manifold.y;
            Shape(content, "Bajante del escape", PrimitiveType.Cylinder, elbow + Vector3.down * rise / 2f,
                new Vector3(0.075f, rise / 2f + 0.03f, 0.075f), Color("Graybox 9A5B2A", "#9A5B2A"));
            return _art.Model(content, _contract.Find("tubo_escape"), elbow + Vector3.down * 0.04f, new Vector3(0f, 143f, 0f));
        }

        private static EmissionsMonitor Monitor(Transform screen)
        {
            RectTransform canvas = Canvas(screen, "Pantalla", Vector3.up * 0.002f, new Vector2(1280, 800), default, 0.0005f, false);
            canvas.rotation = Quaternion.LookRotation(-screen.up, Vector3.up);
            Panel(canvas, "M4_pantalla_emisiones", Vector2.zero, canvas.sizeDelta);
            Label(canvas, "Prueba de emisiones", new Vector2(-250, 320), new Vector2(640, 70), 46, TextAlignmentOptions.Left, true);
            EmissionsMonitor monitor = canvas.gameObject.AddComponent<EmissionsMonitor>();
            Set(monitor, "timer", Label(canvas, "", new Vector2(440, 320), new Vector2(260, 90), 72, TextAlignmentOptions.Right, true));

            int count = DieselData.Parameters.emissions.capture.requiredValid;
            Set(monitor, "bars", Enumerable.Range(0, count).Select(i => CaptureBar(canvas, i)).ToArray());
            Set(monitor, "valid", UiAtlas.Sprite("M4_barra_captura_verde_9s"));
            Set(monitor, "invalid", UiAtlas.Sprite("M4_barra_captura_roja_9s"));
            Set(monitor, "message", Label(canvas, "", new Vector2(0, -300), new Vector2(1140, 90), 58, TextAlignmentOptions.Center, true));

            RectTransform cause = Rect(canvas, "Causa", new Vector2(0, -155), new Vector2(1140, 130));
            Set(monitor, "causeRoot", cause.gameObject);
            Set(monitor, "causeIcon", Icon(cause, "M4_icono_causa_humo", new Vector2(-480, 0), 120));
            Set(monitor, "causeText", Label(cause, "", new Vector2(80, 0), new Vector2(940, 110), 44, TextAlignmentOptions.Left));
            Set(monitor, "causes", new[]
            {
                Cause("humo", "Interferencia: exceso de hollín"),
                Cause("desconexion", "Interferencia: la sonda se movió por la vibración"),
                Cause("gota", "Interferencia: condensación en el sensor")
            });
            return monitor;
        }

        private static Image CaptureBar(Transform canvas, int index)
        {
            float y = 180f - index * 150f;
            var place = new Vector2(130, y);
            var size = new Vector2(840, 90);
            Label(canvas, $"Captura {index + 1}", new Vector2(-440, y), new Vector2(260, 60), 40, TextAlignmentOptions.Left, true);
            Panel(canvas, "M4_barra_captura_base_9s", place, size);
            return Fill(canvas, "M4_barra_captura_verde_9s", place, size, false);
        }

        private static InterferenceCause Cause(string id, string text) =>
            new InterferenceCause { id = id, icon = UiAtlas.Sprite("M4_icono_causa_" + id), text = text };

        /// <summary>Humo entregado por el modelado, a la escala de la estación; su color y su cantidad los lleva ExhaustSmoke. El original no cambia.</summary>
        private static ParticleSystem Smoke(Transform mouth, string name, Vector3 drift)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ModuleFolder + "vfx/Steam.prefab");
            GameObject instance = Object.Instantiate(source, mouth);
            instance.name = name;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.rotation = Quaternion.LookRotation(drift);
            ParticleSystem smoke = instance.GetComponentInChildren<ParticleSystem>();
            var view = smoke.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = HeadsetSmoke(view.sharedMaterial);
            ParticleSystem.MainModule main = smoke.main;
            main.startLifetime = 2.2f;
            main.startSpeed = 0.5f;
            main.gravityModifier = -0.02f;
            main.maxParticles = 100;
            main.playOnAwake = true;
            main.prewarm = true;
            ParticleSystem.NoiseModule noise = smoke.noise;
            noise.strength = 0.12f;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.radius = 0.025f;
            return smoke;
        }

        /// <summary>
        /// El material entregado se desvanece con la textura de profundidad, que el visor no calcula: allí el humo saldría invisible.
        /// Además brilla por sí mismo, y el hollín se vería blanco; y calcular la luz en cada capa de humo es costoso para el visor.
        /// Se usa una copia sin esas tres cosas; el original no cambia.
        /// </summary>
        private static Material HeadsetSmoke(Material original)
        {
            const string path = ModuleFolder + "Arte/Humo_escape.mat";
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (copy == null) AssetDatabase.CreateAsset(copy = new Material(original), path);
            else copy.CopyPropertiesFromMaterial(original);
            copy.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            copy.SetFloat("_SoftParticlesEnabled", 0f);
            copy.SetFloat("_CameraFadingEnabled", 0f);
            copy.DisableKeyword("_SOFTPARTICLES_ON");
            copy.DisableKeyword("_FADING_ON");
            // URP vuelve a encender el brillo al importar si esta marca no dice que es negro.
            copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            copy.SetFloat("_EmissionEnabled", 0f);
            copy.SetColor("_EmissionColor", UnityEngine.Color.black);
            copy.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(copy);
            return copy;
        }

        /// <summary>Sonido que sale del escape y se atenúa al alejarse.</summary>
        private static AudioSource Sound(Transform parent, string name, string clip, float volume)
        {
            AudioSource audio = Node(parent, name, Vector3.zero).gameObject.AddComponent<AudioSource>();
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ModuleFolder + "Audio/" + clip);
            audio.volume = volume;
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 0.4f;
            audio.maxDistance = 8f;
            return audio;
        }
    }
}
