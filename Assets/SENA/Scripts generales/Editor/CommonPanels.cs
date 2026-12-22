using System;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Sena.EditorTools
{
    /// <summary>
    /// Pantallas iguales en todos los módulos: misión, instrucción, tablero, pausa y resultado. Cada una es un
    /// prefab compartido en <see cref="Folder"/>: su diseño se cambia en el prefab y llega a todas las escenas.
    /// Lo propio de cada escena, como la distancia o el tamaño, se ajusta en su raíz.
    /// </summary>
    public static class CommonPanels
    {
        public const string Folder = "Assets/SENA/Prefabs/Paneles/";
        public const string DialogPath = Folder + "Panel de dialogo.prefab";
        public const string MissionBasePath = Folder + "Panel de mision.prefab";
        public const string ResultPath = Folder + "Panel de resultado.prefab";
        public const string PausePath = Folder + "Menu de pausa.prefab";
        public const string HudPath = Folder + "Tablero de tarea.prefab";

        /// <summary>Estaciones y filas con que se crean los paneles; luego manda lo que tenga cada prefab.</summary>
        public const int Stations = 5, HudSteps = 7;

        /// <summary>Campos con los que el flujo de cada escena apunta a sus paneles comunes.</summary>
        public static readonly string[] Fields = { "mission", "dialog", "result", "pauseMenu", "hud" };

        /// <summary>Círculo de estación en el atlas, seguido de la clave del módulo; la variante de cada módulo pone el suyo.</summary>
        public const string StationIcon = "PA_circulo_estacion_";
        /// <summary>Nombre de los círculos de estación en la misión, igual en todas las variantes.</summary>
        public const string StationCircle = "Circulo de estacion";

        /// <summary>Variante de la misión con el color de estación del módulo, por ejemplo M5.</summary>
        public static string MissionPath(string moduleKey) => $"{Folder}Panel de mision {moduleKey}.prefab";

        public static DialogPanel Dialog() => Place<DialogPanel>(DialogPath);
        public static ResultPanel Result() => Place<ResultPanel>(ResultPath);
        public static PauseMenu Pause() => Place<PauseMenu>(PausePath);

        /// <param name="moduleKey">Clave del módulo en el atlas, por ejemplo M5.</param>
        public static MissionPanel Mission(string moduleKey, int stations)
        {
            string path = MissionVariant(moduleKey);
            int shown = Count<MissionPanel>(path, "places");
            if (stations != shown)
                throw new InvalidOperationException($"{path} muestra {shown} estaciones y el módulo tiene {stations}.");
            return Place<MissionPanel>(path);
        }

        public static TaskHud Hud(int maxSteps)
        {
            int rows = HudRows();
            if (maxSteps > rows)
                throw new InvalidOperationException($"El tablero tiene {rows} filas y una tarea pide {maxSteps}: agrégalas en {HudPath}.");
            return Place<TaskHud>(HudPath);
        }

        /// <summary>Filas de pasos que tiene hoy el prefab del tablero.</summary>
        public static int HudRows() => Count<TaskHud>(HudPath, "steps");

        private static int Count<T>(string path, string field) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException($"Falta {path}. Créalo con «{CommonPanelPrefabs.MenuPath}».");
            return new SerializedObject(prefab.GetComponent<T>()).FindProperty(field).arraySize;
        }

        /// <summary>Pone el prefab en la escena abierta, enlazado a él.</summary>
        public static T Place<T>(string path) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException($"Falta {path}. Créalo con «{CommonPanelPrefabs.MenuPath}».");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            return instance.GetComponent<T>();
        }

        /// <summary>La variante del módulo; si aún no existe, la saca de la misión base con su círculo de estación.</summary>
        public static string MissionVariant(string moduleKey)
        {
            string path = MissionPath(moduleKey);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return path;
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MissionBasePath);
            if (basePrefab == null)
                throw new InvalidOperationException($"Falta {MissionBasePath}. Créalo con «{CommonPanelPrefabs.MenuPath}».");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                Sprite icon = UiAtlas.Sprite(StationIcon + moduleKey);
                foreach (Image image in instance.GetComponentsInChildren<Image>(true))
                    if (image.name == StationCircle) image.sprite = icon;
                PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
            return path;
        }
    }
}
