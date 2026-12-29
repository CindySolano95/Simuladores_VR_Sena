using System;
using System.Collections.Generic;
using System.Linq;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Tests
{
    /// <summary>
    /// Deja la escena abierta como la ve la persona en una parada: encendido lo de la tarea de esa parada y apagados
    /// los originales del diseñador que ya se reemplazaron por copias. Al cerrar, todo vuelve a como estaba.
    /// </summary>
    /// <summary>Un sitio de trabajo dentro de una tarea, con lo que la persona tiene delante.</summary>
    internal sealed class TaskView
    {
        public TaskView(TaskController task, string name, Transform player, Transform panel, Transform hud, Transform notice, GameObject[] content) =>
            (Task, Name, Player, Panel, Hud, Notice, Content) = (task, name, player, panel, hud, notice, content);

        public TaskController Task { get; }
        public string Name { get; }
        public Transform Player { get; }
        public Transform Panel { get; }
        public Transform Hud { get; }
        public Transform Notice { get; }
        public GameObject[] Content { get; }
    }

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
            // Una tarea puede tener varias paradas, como la orilla y el agua: se ve en todas las de su estación.
            foreach (TaskController task in _tasks) task.SetContentActive(StationOf(task) == stop.Station);
            foreach (TaskController task in _tasks)
            foreach (GameObject original in StandInsOf(task).SelectMany(s => s.Originals))
                original.SetActive(StationOf(task) > stop.Station);
            Physics.SyncTransforms();
        }

        public void At(TaskController task) => At(task.GetComponent<StationStop>());

        /// <summary>Como después de llegar a cada sitio de la tarea: lo que espera a la persona ya está a la vista.</summary>
        public void Reached(TaskController task)
        {
            At(task);
            SerializedProperty sites = new SerializedObject(task).FindProperty("hiddenUntilReached");
            for (int i = 0; i < sites.arraySize; i++)
                if (sites.GetArrayElementAtIndex(i).objectReferenceValue is GameObject site) site.SetActive(true);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Los sitios donde trabaja la persona en una tarea: el de su parada y uno por cada traslado (TaskSpots) que tenga.
        /// Cada parte del contenido pertenece al sitio más cercano.
        /// </summary>
        public static TaskView[] ViewsOf(TaskController task)
        {
            var spots = new List<(string name, Transform player, Transform panel, Transform hud, Transform notice)>
                { (task.name, task.PlayerSpot, task.PanelSpot, task.HudSpot, task.NoticeSpot) };
            SerializedProperty field = new SerializedObject(task).GetIterator();
            while (field.NextVisible(true))
                if (field.type == nameof(TaskSpots))
                    spots.Add(($"{task.name} · {field.displayName}", Ref(field, "player"), Ref(field, "panel"), Ref(field, "hud"), Ref(field, "notice")));
            GameObject[] content = ContentOf(task);
            return spots.Select((s, i) => new TaskView(task, s.name, s.player, s.panel, s.hud, s.notice,
                content.Where(c => Nearest(c.transform.position) == i).ToArray())).ToArray();

            int Nearest(Vector3 point) => spots.Select((s, i) => (i, distance: Vector3.Distance(point, s.player.position))).OrderBy(d => d.distance).First().i;
        }

        private static Transform Ref(SerializedProperty spots, string name) => (Transform)spots.FindPropertyRelative(name).objectReferenceValue;

        private static GameObject[] ContentOf(TaskController task)
        {
            SerializedProperty content = new SerializedObject(task).FindProperty("content");
            return Enumerable.Range(0, content.arraySize).Select(i => (GameObject)content.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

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
