using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Cómo se adapta un modelo entregado al contrato de arte. El archivo original no se toca: aquí se indica
    /// qué lado es el frente, qué lado va arriba y cuánto mide en realidad.
    /// </summary>
    internal sealed class ArtPiece
    {
        /// <summary>Archivo, relativo a la carpeta del módulo.</summary>
        public readonly string File;
        /// <summary>Lado más largo, en metros.</summary>
        public readonly float Size;
        /// <summary>Dirección del modelo original que debe quedar hacia +Z.</summary>
        public Vector3 Front = Vector3.forward;
        /// <summary>Dirección del modelo original que debe quedar hacia +Y.</summary>
        public Vector3 Top = Vector3.up;
        /// <summary>Lugar del centro de la base dentro del prefab.</summary>
        public Vector3 Position;
        /// <summary>Mallas que se usan, cuando el archivo trae varias cosas. Vacío: todas.</summary>
        public string[] Parts = new string[0];
        /// <summary>Copia en espejo, para pares como los guantes.</summary>
        public bool Mirror;
        /// <summary>Aplasta la altura: sirve para ropa extendida sobre una mesa.</summary>
        public float Flatten = 1f;
        /// <summary>Color que reemplaza el material, o vacío para conservarlo.</summary>
        public string Tint;

        public ArtPiece(string file, float size)
        {
            File = file;
            Size = size;
        }
    }
}
