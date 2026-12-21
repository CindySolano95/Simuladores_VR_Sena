using System.Collections.Generic;
using System.Linq;
using Sena.Runtime;
using UnityEditor;

namespace Sena.EditorTools
{
    /// <summary>Reúne los textos que necesitan voz en off y los pasa a la biblioteca sin perder lo grabado.</summary>
    public static class VoiceCatalog
    {
        /// <summary>Lo que dice el flujo común: misión, instrucciones, pistas, avisos y descanso.</summary>
        public static IEnumerable<string> TextsOf(ModuleDefinition module, IEnumerable<TaskDefinition> tasks, float overtimeSeconds)
        {
            var texts = new List<string> { module.SpokenMission };
            foreach (TaskDefinition task in tasks)
            {
                texts.Add(task.instruction);
                texts.AddRange(task.events.Select(e => e.hint));
            }
            texts.Add(RunnerTexts.StationDone);
            texts.Add(RunnerTexts.Overtime(overtimeSeconds));
            texts.Add(RunnerTexts.TimeUp);
            texts.Add(RunnerTexts.ClockRunsAgain);
            texts.Add(module.restMessage);
            return Usable(texts);
        }

        /// <summary>Agrega lo nuevo y quita lo que ya no se dice, salvo que tenga grabación.</summary>
        public static void Sync(VoiceLibrary library, IEnumerable<string> texts)
        {
            string[] current = Usable(texts).ToArray();
            library.lines.RemoveAll(l => l.clip == null && !current.Contains(l.text));
            foreach (string text in current)
                if (library.lines.TrueForAll(l => l.text != text)) library.lines.Add(new VoiceLine { text = text });
            EditorUtility.SetDirty(library);
        }

        private static IEnumerable<string> Usable(IEnumerable<string> texts) => texts.Where(t => !string.IsNullOrEmpty(t)).Distinct();
    }
}
