using UnityEngine;

namespace Sena.Interaction
{
    /// <summary>Contorno luminoso. Crea sus copias la primera vez que se usa.</summary>
    public sealed class Highlighter : MonoBehaviour
    {
        [SerializeField] private Material outline;
        [Tooltip("Vacío: resalta todos los modelos hijos.")]
        [SerializeField] private MeshFilter[] targets;

        private GameObject[] _copies;

        public void Show(bool visible)
        {
            if (_copies == null)
            {
                if (!visible) return;
                Build();
            }
            foreach (GameObject copy in _copies) copy.SetActive(visible);
        }

        private void Build()
        {
            MeshFilter[] sources = targets != null && targets.Length > 0 ? targets : GetComponentsInChildren<MeshFilter>(true);
            _copies = new GameObject[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                var copy = new GameObject("Contorno");
                copy.transform.SetParent(sources[i].transform, false);
                copy.AddComponent<MeshFilter>().sharedMesh = sources[i].sharedMesh;
                var materials = new Material[sources[i].sharedMesh != null ? sources[i].sharedMesh.subMeshCount : 1];
                for (int m = 0; m < materials.Length; m++) materials[m] = outline;
                copy.AddComponent<MeshRenderer>().sharedMaterials = materials;
                _copies[i] = copy;
            }
        }
    }
}
