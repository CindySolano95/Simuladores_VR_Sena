using UnityEngine;
using UnityEngine.Rendering;
using static Sena.EditorTools.GroundKit;

namespace Sena.EditorTools
{
    /// <summary>
    /// Ráfaga de viento que cruza frente a la persona, sin luces nuevas ni efectos de pantalla. Son tres sistemas de
    /// partículas sin iluminar y sin sombras: polvo fino, una nube baja de soplos grandes y tenues (más densa cerca del
    /// suelo, como una neblina de polvo) y unas hojas secas que giran. Las texturas se hacen con ruido al armar la escena
    /// y se desvanecen hacia el borde, para que no se vean cuadros. La turbulencia hace que nada vaya en línea recta.
    /// El polvo es el sistema principal: al darle Play o Stop con sus hijos se mueve todo junto.
    /// </summary>
    public static class WindKit
    {
        private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        private const int GrainTexels = 32, PuffTexels = 64, LeafTexels = 64;
        private static readonly Color Dust = new Color32(0xD9, 0xC8, 0xA0, 0xFF);

        /// <param name="parent">Donde cuelga la ráfaga.</param>
        /// <param name="localPosition">Desde dónde sale, a un lado de la vista; el +Z del giro es hacia donde sopla.</param>
        /// <param name="name">Prefijo de sus materiales, distinto por escena.</param>
        public static ParticleSystem Gust(Transform parent, Vector3 localPosition, Vector3 localEuler, string name)
        {
            ParticleSystem grains = System(parent, "Polvo", localPosition, localEuler);
            Configure(grains, lifetime: 1.4f, speed: (4.5f, 6.5f), size: (0.02f, 0.05f), max: 70, rate: 45f, color: Dust, alpha: 0.85f);
            Box(grains, new Vector3(1.5f, 1.6f, 0.2f), Vector3.zero);
            Turbulence(grains, 0.9f, 1.2f);
            Draw(grains, name + " polvo fino", Texture(name + " grano", GrainTexels, Grain));

            ParticleSystem cloud = System(grains.transform, WindNames.Cloud, new Vector3(0f, -0.25f, 0f), Vector3.zero);
            Configure(cloud, lifetime: 2.2f, speed: (2.2f, 3.4f), size: (0.4f, 0.8f), max: 24, rate: 9f, color: Dust, alpha: 0.22f);
            // Los soplos no bajan del suelo: un cuadro cortado por el piso deja una raya recta.
            Box(cloud, new Vector3(1.2f, 0.3f, 0.2f), Vector3.zero);
            Turbulence(cloud, 0.5f, 0.4f);
            Grow(cloud, 0.8f, 1.25f);
            Spin(cloud, 25f);
            Draw(cloud, name + " nube de polvo", Texture(name + " soplo", PuffTexels, Puff));

            ParticleSystem leaves = System(grains.transform, WindNames.Leaves, new Vector3(0f, -0.2f, 0f), Vector3.zero);
            Configure(leaves, lifetime: 1.8f, speed: (3f, 4.5f), size: (0.05f, 0.09f), max: 14, rate: 6f, color: Color.white, alpha: 1f);
            ParticleSystem.MainModule leafMain = leaves.main;
            leafMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.85f, 0.6f), new Color(0.75f, 0.8f, 0.45f));
            leafMain.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            leafMain.gravityModifier = 0.15f;
            Box(leaves, new Vector3(1.2f, 1.2f, 0.2f), Vector3.zero);
            Turbulence(leaves, 0.6f, 0.8f);
            Spin(leaves, 360f);
            Draw(leaves, name + " hojas", Texture(name + " hoja", LeafTexels, Leaf));
            return grains;
        }

        private static ParticleSystem System(Transform parent, string name, Vector3 localPosition, Vector3 localEuler)
        {
            ParticleSystem system = SceneKit.Node(parent, name, localPosition, localEuler).gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        private static void Configure(ParticleSystem system, float lifetime, (float min, float max) speed, (float min, float max) size,
            int max, float rate, Color color, float alpha)
        {
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.min, speed.max);
            main.startSize = new ParticleSystem.MinMaxCurve(size.min, size.max);
            main.startColor = color;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;

            // Entra suave, cruza y se apaga: nada aparece ni desaparece de golpe.
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, 0.2f), new GradientAlphaKey(alpha, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        private static void Box(ParticleSystem system, Vector3 scale, Vector3 position)
        {
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = scale;
            shape.position = position;
        }

        /// <summary>Ruido que desvía cada partícula: el viento no sopla en línea recta.</summary>
        private static void Turbulence(ParticleSystem system, float strength, float frequency)
        {
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
            noise.scrollSpeed = 0.6f;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }

        private static void Grow(ParticleSystem system, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        private static void Spin(ParticleSystem system, float degrees)
        {
            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-degrees * Mathf.Deg2Rad, degrees * Mathf.Deg2Rad);
        }

        private static void Draw(ParticleSystem system, string material, Texture2D texture)
        {
            Material own = OwnMaterial(material, ParticleShader);
            own.SetTexture("_BaseMap", texture);
            own.SetColor("_BaseColor", Color.white);
            own.SetFloat("_Surface", 1f);
            own.SetFloat("_Blend", 0f);
            own.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            own.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            own.SetFloat("_ZWrite", 0f);
            own.SetOverrideTag("RenderType", "Transparent");
            own.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            own.renderQueue = (int)RenderQueue.Transparent;
            ParticleSystemRenderer view = system.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Billboard;
            view.sharedMaterial = own;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.maxParticleSize = 0.6f;
        }

        private delegate Color Painter(float x, float y);

        /// <summary>Textura propia: cada píxel con su pintor, en coordenadas de -1 a 1 desde el centro.</summary>
        private static Texture2D Texture(string name, int size, Painter paint)
        {
            var pixels = new Color[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
                pixels[j * size + i] = paint((i + 0.5f) / size * 2f - 1f, (j + 0.5f) / size * 2f - 1f);
            return Save(name, pixels, size, TextureUse.Color);
        }

        /// <summary>Grano de polvo: un punto suave, más denso al centro.</summary>
        private static Color Grain(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return new Color(1f, 1f, 1f, Smooth(0.9f, 0.2f, r));
        }

        /// <summary>Soplo de polvo: mancha redonda deshilachada con ruido, que se pierde antes del borde.</summary>
        private static Color Puff(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float wisps = Fbm(x * 2.2f + 3f, y * 2.2f + 7f);
            float body = Smooth(0.95f, 0.15f, r + 0.35f * (wisps - 0.5f)) * Smooth(0.98f, 0.75f, r);
            float shade = Mathf.Lerp(0.85f, 1f, Fbm(x * 4f + 11f, y * 4f + 2f));
            return new Color(shade, shade, shade, body * Mathf.Lerp(0.55f, 1f, wisps));
        }

        /// <summary>Hoja seca: óvalo en punta con nervadura y bordes mordidos, más oscura hacia la orilla.</summary>
        private static Color Leaf(float x, float y)
        {
            float along = y / 0.9f;
            float half = 0.42f * Mathf.Sqrt(Mathf.Clamp01(1f - along * along)) * (1f - 0.25f * along);
            float bite = 0.06f * (Fbm(y * 9f + 4f, 1.7f) - 0.5f);
            float edge = half + bite - Mathf.Abs(x);
            float alpha = Smooth(0f, 0.04f, edge) * Smooth(0.95f, 0.88f, Mathf.Abs(y));
            float vein = Smooth(0.03f, 0f, Mathf.Abs(x)) * 0.35f;
            float tone = Mathf.Lerp(0.55f, 0.85f, Smooth(0f, 0.25f, edge)) * Mathf.Lerp(0.85f, 1.05f, Fbm(x * 5f + 8f, y * 5f));
            Color brown = new Color(0.62f, 0.45f, 0.24f) * tone;
            return new Color(brown.r - vein * 0.2f, brown.g - vein * 0.2f, brown.b - vein * 0.15f, alpha);
        }
    }

    /// <summary>Nombres de las partes de la ráfaga, los mismos que revisan las pruebas.</summary>
    public static class WindNames
    {
        public const string Cloud = "Nube de polvo", Leaves = "Hojas";
    }
}
