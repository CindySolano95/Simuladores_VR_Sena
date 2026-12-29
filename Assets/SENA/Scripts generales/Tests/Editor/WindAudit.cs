using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Revisión común de una ráfaga de viento armada en una escena: polvo fino, una nube baja de polvo con cuerpo y hojas
    /// que giran. Cada parte con textura suave hecha por código (sin cuadros ni rayas), turbulencia, aparición y
    /// desaparición graduales, sin sombras y dentro de un presupuesto de partículas que el visor aguanta.
    /// </summary>
    public static class WindAudit
    {
        public const string CloudName = Sena.EditorTools.WindNames.Cloud, LeavesName = Sena.EditorTools.WindNames.Leaves;
        public const string Shader = "Universal Render Pipeline/Particles/Unlit";
        /// <summary>Entre las tres partes, para que la ráfaga no pese en Quest 2 (todas son transparentes).</summary>
        public const int ParticleBudget = 160;

        public static IEnumerable<string> Problems(ParticleSystem dust)
        {
            if (dust == null) { yield return "No hay polvo."; yield break; }
            ParticleSystem cloud = Child(dust, CloudName), leaves = Child(dust, LeavesName);
            if (cloud == null) yield return $"Falta «{CloudName}» bajo el polvo.";
            if (leaves == null) yield return $"Faltan «{LeavesName}» bajo el polvo.";

            ParticleSystem[] parts = dust.GetComponentsInChildren<ParticleSystem>(true);
            int total = parts.Sum(p => p.main.maxParticles);
            if (total > ParticleBudget) yield return $"La ráfaga lleva {total} partículas; el presupuesto es {ParticleBudget}.";

            foreach (ParticleSystem part in parts)
                foreach (string problem in PartProblems(part))
                    yield return $"{part.name}: {problem}";

            if (cloud != null)
            {
                if (cloud.main.startSize.constantMax < 0.4f) yield return "La nube de polvo no tiene cuerpo: sus soplos miden menos de 40 cm.";
                if (cloud.transform.position.y >= dust.transform.position.y) yield return "La nube de polvo debe ir más baja que el polvo fino: es más densa cerca del suelo.";
            }
            if (leaves != null && !leaves.rotationOverLifetime.enabled) yield return "Las hojas no giran.";
        }

        private static IEnumerable<string> PartProblems(ParticleSystem part)
        {
            ParticleSystem.MainModule main = part.main;
            if (main.playOnAwake) yield return "arranca sola; solo debe salir con la interferencia.";
            if (!main.loop) yield return "no se repite mientras dura la interferencia.";
            if (main.simulationSpace != ParticleSystemSimulationSpace.World) yield return "no queda en el mundo al moverse.";
            if (!part.noise.enabled) yield return "sin turbulencia: va en línea recta.";

            ParticleSystem.ColorOverLifetimeModule fade = part.colorOverLifetime;
            if (!fade.enabled) yield return "no aparece ni desaparece poco a poco.";
            else
            {
                Gradient gradient = fade.color.gradient;
                if (gradient == null || gradient.Evaluate(0f).a > 0.05f || gradient.Evaluate(1f).a > 0.05f)
                    yield return "aparece o desaparece de golpe.";
            }

            var view = part.GetComponent<ParticleSystemRenderer>();
            if (view.renderMode == ParticleSystemRenderMode.Stretch) yield return "se dibuja como rayas, parece lluvia.";
            if (view.shadowCastingMode != ShadowCastingMode.Off || view.receiveShadows) yield return "proyecta o recibe sombras.";
            Material material = view.sharedMaterial;
            if (material == null) { yield return "sin material."; yield break; }
            if (material.shader == null || material.shader.name != Shader) yield return $"usa {material.shader?.name} en vez de {Shader}.";
            if (!material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) yield return "no es transparente.";
            var texture = material.GetTexture("_BaseMap") as Texture2D;
            if (texture == null) { yield return "sin textura: se ve como un cuadro plano."; yield break; }
            string path = AssetDatabase.GetAssetPath(texture);
            if (!path.Contains("/Generado/")) yield return $"la textura {path} no es propia.";
            else if (BorderAlpha(path) > 0.02f) yield return "la textura no se desvanece en el borde: se ven los cuadros.";
        }

        private static ParticleSystem Child(ParticleSystem dust, string name) =>
            dust.transform.Cast<Transform>().FirstOrDefault(t => t.name == name)?.GetComponent<ParticleSystem>();

        /// <summary>Alfa más alto en el contorno de la imagen, leído del archivo tal como se guardó.</summary>
        private static float BorderAlpha(string path)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            image.LoadImage(File.ReadAllBytes(path));
            int w = image.width, h = image.height;
            float max = 0f;
            for (int i = 0; i < w; i++)
                max = Mathf.Max(max, image.GetPixel(i, 0).a, image.GetPixel(i, h - 1).a);
            for (int j = 0; j < h; j++)
                max = Mathf.Max(max, image.GetPixel(0, j).a, image.GetPixel(w - 1, j).a);
            Object.DestroyImmediate(image);
            return max;
        }
    }
}
