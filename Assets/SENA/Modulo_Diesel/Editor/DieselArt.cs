using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sena.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Arte del módulo: contrato y prefabs. Un prefab armado a mano, sin marca de provisional ni renglón en
    /// ArtSources, nunca se sobrescribe.
    /// </summary>
    public static class DieselArt
    {
        public const string Folder = "Assets/SENA/Modulo_Diesel/Arte/Prefabs";
        private const string ContractPath = "Assets/SENA/Modulo_Diesel/Arte/Contrato_Arte.asset";

        public static DieselArtContract Contract
        {
            get
            {
                var contract = AssetDatabase.LoadAssetAtPath<DieselArtContract>(ContractPath);
                if (contract == null)
                {
                    Directory.CreateDirectory(Folder);
                    contract = ScriptableObject.CreateInstance<DieselArtContract>();
                    AssetDatabase.CreateAsset(contract, ContractPath);
                }
                if (contract.AddMissing(DieselArtDefaults.All())) EditorUtility.SetDirty(contract);
                return contract;
            }
        }

        /// <summary>
        /// Crea o rehace los prefabs del contrato: adapta los modelos entregados y hace provisionales para lo que falte.
        /// Conserva el archivo y, con él, sus referencias.
        /// </summary>
        [MenuItem("SENA/Diésel/1. Preparar arte")]
        public static void BuildPrefabs()
        {
            SceneKit.Output = DieselSceneBuilder.OutputFolder;
            Directory.CreateDirectory(Folder);
            foreach (ModelSpec spec in Contract.Models)
            {
                string path = ModelKit.PathOf(Folder, spec.file);
                bool delivered = ArtSources.Find(DieselArtContract.IdOf(spec), out ArtPiece[] pieces);
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (existing != null && !delivered && !IsPlaceholder(existing)) continue;
                GameObject model = GrayboxFactory.Create(spec, pieces);
                PrefabUtility.SaveAsPrefabAsset(model, path);
                Object.DestroyImmediate(model);
            }
            SaveOwnAssets();
        }

        /// <summary>Guarda solo lo que genera el módulo. Guardar todo el proyecto reescribiría los materiales del modelado.</summary>
        public static void SaveOwnAssets()
        {
            string[] folders = { "Assets/SENA/DATA/Diesel", "Assets/SENA/Modulo_Diesel/Arte", DieselSceneBuilder.OutputFolder };
            foreach (string guid in AssetDatabase.FindAssets(string.Empty, folders)) AssetDatabase.SaveAssetIfDirty(new GUID(guid));
        }

        /// <summary>Lo que falta para entregar: modelos provisionales o sin sus anclajes.</summary>
        [MenuItem("SENA/Diésel/Revisar entrega de arte")]
        public static void Report()
        {
            var art = new ArtContext(Folder, ArtMode.Graybox);
            List<string> problems = Contract.Models.SelectMany(art.Inspect).ToList();
            Debug.Log(problems.Count == 0 ? "El arte está completo." : $"Arte pendiente ({problems.Count}):\n{string.Join("\n", problems)}");
        }

        private static bool IsPlaceholder(GameObject prefab) =>
            prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name == ModelKit.PlaceholderMarker);
    }
}
