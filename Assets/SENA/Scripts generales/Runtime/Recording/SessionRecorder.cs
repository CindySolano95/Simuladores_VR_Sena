using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Sena.Core;
using UnityEngine;

namespace Sena.Runtime
{
    /// <summary>
    /// Guarda cada evento en el visor apenas ocurre (una línea JSON) y, al terminar, un CSV.
    /// Usa un código de sesión aleatorio; no contiene datos personales.
    /// </summary>
    public sealed class SessionRecorder : IDisposable
    {
        [Serializable]
        private sealed class Line
        {
            public string time;
            public string session;
            public string type;
            public int task;
            public string id;
            public string value;
            public int failures;
            public bool hint;
            public bool omitted;
            public string detail;
        }

        private readonly string _session = Guid.NewGuid().ToString("N").Substring(0, 8);
        private readonly string _basePath;
        private FileStream _stream;
        private float _assistedSeconds;

        public SessionRecorder(string moduleCode)
        {
            string folder = Path.Combine(Application.persistentDataPath, "Sesiones");
            _basePath = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd_HHmmss}_{moduleCode}_{VisitSession.Code}_{_session}");
            Guard(() =>
            {
                Directory.CreateDirectory(folder);
                _stream = new FileStream(_basePath + ".jsonl", FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            });
        }

        public void WriteTaskStart(int task, string title) => Write(new Line { type = "inicio", task = task, detail = title });

        public void WriteTaskEnd(int task, float seconds, bool timeUp) =>
            Write(new Line { type = "fin", task = task, value = Invariant(seconds), detail = timeUp ? "tiempo agotado" : "terminada" });

        /// <summary>Deja constancia de una pausa, su final o un pedido de ayuda.</summary>
        public void WritePause(int task, float elapsed, string detail) =>
            Write(new Line { type = "pausa", task = task, value = Invariant(elapsed), detail = detail });

        /// <summary>Un dato medido durante la tarea, como un tiempo de reacción.</summary>
        public void WriteNote(int task, string id, float seconds, string detail) =>
            Write(new Line { type = "dato", task = task, id = id, value = Invariant(seconds), detail = detail });

        /// <summary>Marca que la tarea se hizo con el modo de asistencia. Es un ajuste razonable: no cambia el resultado.</summary>
        public void WriteAssistance(int task, float seconds)
        {
            _assistedSeconds += seconds;
            Write(new Line { type = "asistencia", task = task, value = Invariant(seconds), detail = "ajuste razonable" });
        }

        public void WriteFailure(EvaluationEvent item) =>
            Write(new Line { type = "intento", task = item.Task, id = item.Id, failures = item.Failures });

        public void WriteResolution(EvaluationEvent item) => Write(new Line
        {
            type = "evento", task = item.Task, id = item.Id, value = Invariant(item.Value),
            failures = item.Failures, hint = item.HintUsed, omitted = item.Omitted
        });

        public void WriteReport(ScoreReport report, IReadOnlyList<EvaluationEvent> events)
        {
            Write(new Line { type = "resultado", value = Invariant(report.Index), detail = ResultText.LevelName(report.Level) });

            var csv = new StringBuilder("Sesión;Tarea;Evento;Variable;Valor;Intentos fallidos;Pista;Omitido\n");
            foreach (EvaluationEvent item in events)
                csv.Append($"{_session};{item.Task};{item.Id};{item.Variable};{ResultText.Number(item.Value, "0.00")};{item.Failures};{YesNo(item.HintUsed)};{YesNo(item.Omitted)}\n");
            foreach (KeyValuePair<EvaluationVariable, double> variable in report.Variables)
                csv.Append($"{_session};;;{variable.Key};{ResultText.Number(variable.Value, "0.00")};;;\n");
            if (_assistedSeconds > 0f)
                csv.Append($"{_session};;Ajuste razonable;Modo de asistencia;{ResultText.Number(_assistedSeconds, "0.0")};;;\n");
            csv.Append($"{_session};;;ICO;{ResultText.Number(report.Index, "0.00")};;;\n");
            Guard(() => File.WriteAllText(_basePath + ".csv", csv.ToString(), new UTF8Encoding(true)));
        }

        public void Dispose()
        {
            _stream?.Dispose();
            _stream = null;
        }

        private void Write(Line line)
        {
            if (_stream == null) return;
            line.time = DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
            line.session = _session;
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(line) + "\n");
            Guard(() =>
            {
                _stream.Write(bytes, 0, bytes.Length);
                _stream.Flush(true);
            });
        }

        /// <summary>Si el almacenamiento falla, se deja constancia y la experiencia continúa.</summary>
        private static void Guard(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"No se pudo guardar la sesión: {exception.Message}");
            }
        }

        private static string Invariant(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
        private static string YesNo(bool value) => value ? "Sí" : "No";
    }
}
