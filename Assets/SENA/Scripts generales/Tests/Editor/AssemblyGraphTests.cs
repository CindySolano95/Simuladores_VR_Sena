using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>
    /// Reglas de dependencia entre los ensamblados del proyecto (Assets/SENA), leídas de sus .asmdef:
    /// sin ciclos, el código común nunca depende de un módulo y un módulo nunca depende de otro.
    /// </summary>
    public sealed class AssemblyGraphTests
    {
        [System.Serializable]
        private sealed class AsmDef
        {
            public string name;
            public string[] references = new string[0];
            public bool noEngineReferences;
        }

        private static AsmDef Load(string name) =>
            AssetDatabase.FindAssets("t:AssemblyDefinitionAsset", new[] { "Assets/SENA" })
                .Select(guid => JsonUtility.FromJson<AsmDef>(File.ReadAllText(AssetDatabase.GUIDToAssetPath(guid))))
                .Single(asm => asm.name == name);

        private static Dictionary<string, string[]> Graph()
        {
            var byGuid = new Dictionary<string, string>();
            var raw = new List<AsmDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:AssemblyDefinitionAsset", new[] { "Assets/SENA" }))
            {
                var asm = JsonUtility.FromJson<AsmDef>(File.ReadAllText(AssetDatabase.GUIDToAssetPath(guid)));
                byGuid["GUID:" + guid] = asm.name;
                raw.Add(asm);
            }
            return raw.ToDictionary(a => a.name, a => a.references.Select(r => byGuid.TryGetValue(r, out string name) ? name : r).ToArray());
        }

        /// <summary>Módulo al que pertenece un ensamblado (Sena.Modulo.Sistemas.Editor → Sistemas), o null si es común.</summary>
        private static string ModuleOf(string assembly)
        {
            const string prefix = "Sena.Modulo.";
            if (!assembly.StartsWith(prefix)) return null;
            return assembly.Substring(prefix.Length).Split('.')[0];
        }

        [Test]
        public void HayEnsambladosDelProyecto() => Assert.Greater(Graph().Count, 5);

        // Falla si dos ensamblados se referencian en círculo: Unity no podría compilarlos.
        [Test]
        public void SinDependenciasCirculares()
        {
            List<string> cycles = Cycles(Graph());
            Assert.IsEmpty(cycles, string.Join("\n", cycles));
        }

        // Comprueba el detector con grafos inventados: uno con ciclo y otro sin él.
        [Test]
        public void DetectorDeCiclos_FuncionaConGrafosSinteticos()
        {
            var cyclic = new Dictionary<string, string[]> { ["A"] = new[] { "B" }, ["B"] = new[] { "C" }, ["C"] = new[] { "A" } };
            var acyclic = new Dictionary<string, string[]> { ["A"] = new[] { "B", "C" }, ["B"] = new[] { "C" }, ["C"] = new string[0] };
            CollectionAssert.IsNotEmpty(Cycles(cyclic));
            CollectionAssert.IsEmpty(Cycles(acyclic));
        }

        private static List<string> Cycles(Dictionary<string, string[]> graph)
        {
            var state = new Dictionary<string, int>();
            var cycles = new List<string>();

            void Visit(string node, Stack<string> path)
            {
                state[node] = 1;
                path.Push(node);
                foreach (string next in graph[node].Where(graph.ContainsKey))
                {
                    if (state.TryGetValue(next, out int s) && s == 1) cycles.Add(string.Join(" → ", path.Reverse().Append(next)));
                    else if (!state.ContainsKey(next)) Visit(next, path);
                }
                path.Pop();
                state[node] = 2;
            }

            foreach (string node in graph.Keys.Where(n => !state.ContainsKey(n)).ToList()) Visit(node, new Stack<string>());
            return cycles;
        }

        // Falla si el código común (núcleo, interacción, herramientas de Editor o pruebas comunes) depende de un módulo.
        [Test]
        public void CodigoComun_NoDependeDeModulos()
        {
            List<string> problems = Graph()
                .Where(asm => ModuleOf(asm.Key) == null)
                .SelectMany(asm => asm.Value.Where(r => ModuleOf(r) != null).Select(r => $"{asm.Key} → {r}"))
                .ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Falla si el núcleo puede usar Unity: su lógica (azar, captura, puntaje) se prueba y reproduce fuera del motor.
        [Test]
        public void Nucleo_NoReferenciaUnityNiOtrosEnsamblados()
        {
            AsmDef core = Load("Sena.Core");
            Assert.IsTrue(core.noEngineReferences, "Sena.Core debe tener noEngineReferences activo.");
            Assert.IsEmpty(core.references, "Sena.Core no debe referenciar otros ensamblados.");
        }

        // Falla si un módulo depende de otro (por ejemplo, Diésel de Sistemas): deben funcionar por separado.
        [Test]
        public void Modulos_NoDependenEntreSi()
        {
            List<string> problems = Graph()
                .Where(asm => ModuleOf(asm.Key) != null)
                .SelectMany(asm => asm.Value
                    .Where(r => ModuleOf(r) != null && ModuleOf(r) != ModuleOf(asm.Key))
                    .Select(r => $"{asm.Key} → {r}"))
                .ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
