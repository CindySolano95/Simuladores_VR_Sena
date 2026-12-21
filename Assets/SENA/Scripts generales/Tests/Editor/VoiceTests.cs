using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sena.EditorTools;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Tests.Editor
{
    /// <summary>Voz en off: cada texto encuentra su audio, lo que falta por grabar se puede listar y sin audio nada se rompe.</summary>
    public sealed class VoiceTests
    {
        private readonly List<Object> _created = new List<Object>();
        private VoiceLibrary _library;

        [SetUp]
        public void SetUp() => _library = Keep(ScriptableObject.CreateInstance<VoiceLibrary>());

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _created) Object.DestroyImmediate(item);
            _created.Clear();
        }

        private T Keep<T>(T item) where T : Object
        {
            _created.Add(item);
            return item;
        }

        private AudioClip Clip(float seconds) => Keep(AudioClip.Create("Voz", Mathf.RoundToInt(seconds * 8000), 1, 8000, false));

        private Narrator NewNarrator(VoiceLibrary library)
        {
            var narrator = Keep(new GameObject("Narrador")).AddComponent<Narrator>();
            var fields = new SerializedObject(narrator);
            fields.FindProperty("library").objectReferenceValue = library;
            fields.FindProperty("source").objectReferenceValue = narrator.GetComponent<AudioSource>();
            fields.ApplyModifiedPropertiesWithoutUndo();
            return narrator;
        }

        [Test]
        public void ElNarrador_UsaElAudioDeEseTexto_YDiceCuantoDura()
        {
            AudioClip clip = Clip(2.5f);
            _library.lines.Add(new VoiceLine { text = "Toma el frasco.", clip = clip });
            Narrator narrator = NewNarrator(_library);
            Assert.AreEqual(2.5f, narrator.Say("Toma el frasco."), 0.01f);
            Assert.AreSame(clip, narrator.GetComponent<AudioSource>().clip);
        }

        [Test]
        public void SinAudio_SeCallaYNoFalla()
        {
            _library.lines.Add(new VoiceLine { text = "Toma el frasco.", clip = Clip(1f) });
            _library.lines.Add(new VoiceLine { text = "Sin grabar." });
            Narrator narrator = NewNarrator(_library);
            narrator.Say("Toma el frasco.");
            foreach (string text in new[] { "Sin grabar.", "Texto que no está.", "", null })
            {
                Assert.AreEqual(0f, narrator.Say(text), text);
                Assert.IsNull(narrator.GetComponent<AudioSource>().clip, "No puede seguir sonando la frase anterior.");
            }
            Assert.AreEqual(0f, NewNarrator(null).Say("Toma el frasco."), "Sin biblioteca tampoco falla.");
        }

        [Test]
        public void Actualizar_ConservaLoGrabado_YListaLoPendiente()
        {
            AudioClip clip = Clip(1f);
            _library.lines.Add(new VoiceLine { text = "A", clip = clip });
            _library.lines.Add(new VoiceLine { text = "Vieja sin grabar" });
            _library.lines.Add(new VoiceLine { text = "Vieja grabada", clip = clip });
            VoiceCatalog.Sync(_library, new[] { "A", "B", "B", "", null });
            CollectionAssert.AreEquivalent(new[] { "A", "B", "Vieja grabada" }, _library.lines.Select(l => l.text));
            Assert.AreSame(clip, _library.Find("A"));
            CollectionAssert.AreEqual(new[] { "B" }, _library.Pending);
        }

        [Test]
        public void ElCatalogo_ReuneTodoLoQueDiceElFlujo()
        {
            var module = Keep(ScriptableObject.CreateInstance<ModuleDefinition>());
            module.mission = "Misión.";
            module.controls = "Controles.";
            module.restMessage = "Descansa.";
            var task = Keep(ScriptableObject.CreateInstance<TaskDefinition>());
            task.instruction = "Haz esto.";
            task.events.Add(new EventDefinition { id = "X", hint = "Busca aquí." });
            task.events.Add(new EventDefinition { id = "Y" });
            string[] texts = VoiceCatalog.TextsOf(module, new[] { task }, 20f).ToArray();
            CollectionAssert.IsSubsetOf(new[] { module.SpokenMission, "Descansa.", "Haz esto.", "Busca aquí.",
                RunnerTexts.StationDone, RunnerTexts.TimeUp, RunnerTexts.ClockRunsAgain, RunnerTexts.Overtime(20f) }, texts);
            Assert.IsFalse(texts.Any(string.IsNullOrEmpty));
            StringAssert.Contains("Misión.", module.SpokenMission);
            StringAssert.Contains("Controles.", module.SpokenMission);
        }
    }
}
