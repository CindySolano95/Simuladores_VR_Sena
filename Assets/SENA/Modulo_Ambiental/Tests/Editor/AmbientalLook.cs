using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Runtime;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Deja la escena abierta como la ve la persona en una parada: encendido lo de la tarea de esa parada y apagados
    /// los originales del diseñador que ya se reemplazaron por copias. Al cerrar, todo vuelve a como estaba.
    /// </summary>
    internal sealed class AmbientalLook : IDisposable
    {
        private readonly TaskController[] _tasks;
        private readonly Dictionary<GameObject, bool> _before = new Dictionary<GameObject, bool>();

        public AmbientalLook(IEnumerable<TaskController> tasks)
        {
            _tasks = tasks.ToArray();
            foreach (GameObject item in _tasks.SelectMany(Switchable)) _before[item] = item.activeSelf;
        }

        public IReadOnlyList<TaskController> Tasks => _tasks;

        public static int StationOf(TaskController task) => task.GetComponent<StationStop>().Station;

        public static ArtStandIn[] StandInsOf(TaskController task) => task.GetComponentsInChildren<ArtStandIn>(true);

        /// <summary>Lo que hay al llegar a la parada: su tarea a la vista y las de antes ya hechas.</summary>
        public void At(StationStop stop)
        {
            foreach (TaskController task in _tasks) task.SetContentActive(task.GetComponent<StationStop>() == stop);
            foreach (TaskController task in _tasks)
            foreach (GameObject original in StandInsOf(task).SelectMany(s => s.Originals))
                original.SetActive(StationOf(task) > stop.Station);
            Physics.SyncTransforms();
        }

        public void At(TaskController task) => At(task.GetComponent<StationStop>());

        public void Dispose()
        {
            foreach (KeyValuePair<GameObject, bool> item in _before)
                if (item.Key != null) item.Key.SetActive(item.Value);
            Physics.SyncTransforms();
        }

        private static IEnumerable<GameObject> Switchable(TaskController task) =>
            task.GetComponentsInChildren<ArtStandIn>(true).SelectMany(s => s.Originals)
                .Concat(new UnityEditor.SerializedObject(task).FindProperty("content") is { } content
                    ? Enumerable.Range(0, content.arraySize).Select(i => (GameObject)content.GetArrayElementAtIndex(i).objectReferenceValue)
                    : Enumerable.Empty<GameObject>())
                .Where(o => o != null);
    }
}
