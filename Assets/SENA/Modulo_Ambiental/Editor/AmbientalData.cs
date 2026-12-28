using System.Collections.Generic;
using System.IO;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Crea los datos del módulo si aún no existen. Después se editan desde el Inspector.
    /// Los eventos son los del anexo; los que el anexo cuenta «uno por elemento» llevan un id por elemento
    /// (A, R, I) para que cada uno tenga su propio registro.
    /// </summary>
    public static class AmbientalData
    {
        public const int TaskCount = 5;
        public const string Code = "MON";
        private const string Folder = "Assets/SENA/DATA/Ambiental";

        public static RulesAsset Rules => AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/SENA/DATA/Comun/Reglas.asset");

        public static ModuleDefinition Module => Load<ModuleDefinition>("Modulo_Ambiental", module =>
        {
            module.code = Code;
            module.title = "Técnico en Monitoreo Ambiental";
            module.role = "Auxiliar técnico en monitoreo ambiental";
            module.mission = "Hoy sales al campo a tomar muestras de agua y suelo y a medir el ruido.\n" +
                             "Prepárate, mide con cuidado y deja todo limpio al terminar.";
            module.controls = "<b>Botón lateral:</b> toma y suelta objetos.\n<b>Gatillo:</b> pulsa botones.\n<b>Menú (control izquierdo):</b> pausa.\n<b>A + X por 3 segundos:</b> ajusta tu altura.";
            module.closing = "Este resultado es orientador.\nNo define tu ingreso a ningún programa.";
            module.restTitle = "¡Buen trabajo! Hora de descansar";
            module.restMessage = "Quítate el visor y descansa un momento.\nTu facilitador te avisará cuándo seguir.";
            // El SENA pide el modo de asistencia; lo activa el facilitador para cada persona.
            module.assistance = AssistanceMode.OnRequest;
        });

        public static AmbientalParameters Parameters => Load<AmbientalParameters>("Parametros_Ambiental", _ => { });

        public static TaskDefinition Task(int number) => Load<TaskDefinition>($"Tarea_{number}", task => Fill(task, number));

        /// <summary>Crea los datos de las tareas que aún no los tienen, aunque su escena se arme en un hito posterior.</summary>
        public static void EnsureTasks()
        {
            for (int number = 1; number <= TaskCount; number++) Task(number);
        }

        public static string Id(int task, string suffix) => $"{Code}.T{task}.{suffix}";

        private static void Fill(TaskDefinition task, int number)
        {
            switch (number)
            {
                case 1:
                    Describe(task, "Prepara tu kit de muestreo", "Alistamiento", "Laboratorio", "maleta", 60,
                        "Para salir al campo, primero preparamos el kit. " +
                        "El vehículo que nos lleva a la zona sale en 60 segundos.\n\n" +
                        "Las botas impermeables ya las tienes puestas. La protección no te la pones aquí: va guardada en la maleta.\n\n" +
                        "1. Guarda primero en la maleta tu protección.\n" +
                        "2. Guarda lo que necesitas para medir, registrar y conservar la muestra. No todo sirve: tómalo y míralo de cerca.\n" +
                        "3. Pulsa «Cerrar maleta».",
                        "Guarda primero tu protección en la maleta", "Guarda los equipos y cierra la maleta");
                    Add(task, 1, "A04", "Lleva los guantes de nitrilo", 0, EvaluationVariable.Preparation, ErrorType.Safety, "Guarda primero en la maleta la protección para tus manos. Te la pondrás en el río.");
                    Add(task, 1, "E02", "Guarda la protección antes que los equipos", 0, EvaluationVariable.Protocol, ErrorType.Sequence);
                    Add(task, 1, "A01", "Lleva el multiparámetro con batería", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse, "Lleva a la maleta lo que necesitas para medir, registrar y conservar la muestra.");
                    Add(task, 1, "A02", "Lleva el esfero", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, "A03", "Lleva el frasco ámbar", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, "A05", "Lleva las planillas", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, "A06", "Lleva la nevera de icopor", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    break;
                case 2:
                    Describe(task, "Toma la muestra de agua", "Operación rutinaria", "Orilla del río", "agua", 120,
                        "Toma una muestra de agua del río y mide su temperatura.\n\n" +
                        "1. Elige un sitio plano y firme en la orilla.\n" +
                        "2. Ponte los guantes, toma el frasco y quítale la tapa.\n" +
                        "3. Sumérgelo boca abajo, gíralo contra la corriente y tápalo bajo el agua.\n" +
                        "4. Pon el frasco en el soporte, toma la sonda y métela sin tocar el fondo ni las paredes. Espera a que la pantalla diga «Fijo».\n" +
                        "5. Anota el tipo de muestra y la temperatura.\n" +
                        "6. Guarda el frasco en la nevera.",
                        "Elige un sitio seguro", "Ponte los guantes y destapa el frasco", "Llena y tapa el frasco bajo el agua",
                        "Mide la temperatura con la sonda", "Anota la medición", "Guarda el frasco en la nevera");
                    Add(task, 2, "E01", "Elige la zona plana", 0, EvaluationVariable.Interpretation, ErrorType.Safety, "Busca el sitio de la orilla que se ve plano y firme.", true);
                    Add(task, 2, "E02", "Se pone los guantes antes de tomar el frasco", 1, EvaluationVariable.Protocol, ErrorType.Safety, "Acerca los guantes a tu otra mano para ponértelos.");
                    Add(task, 2, "E03", "Llena contra la corriente y tapa bajo el agua", 2, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Mete el frasco boca abajo, gíralo hacia donde viene el agua y tápalo sin sacarlo.", false, "frasco");
                    Add(task, 2, "E04", "Evita o corrige las burbujas", 2, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision, null, false, "frasco");
                    Add(task, 2, "E05", "Mide con la sonda estable", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Con el frasco en el soporte, mete la sonda sin tocar el fondo ni las paredes y espera a que diga «Fijo».");
                    Add(task, 2, "E06", "Registra el tipo de muestra y la temperatura", 4, EvaluationVariable.Recording, ErrorType.Recording, "Elige el tipo de muestra y la temperatura que marca la pantalla.");
                    Add(task, 2, "E07", "Guarda el frasco en la nevera", 5, EvaluationVariable.Protocol, ErrorType.OrderAndCleaning, "Lleva el frasco a la nevera de icopor.");
                    break;
                case 3:
                    Describe(task, "Toma la muestra de suelo", "Detección de anomalía", "Terreno abierto", "suelo", 100,
                        "Saca una muestra de tierra con el barreno, una herramienta que se gira para perforar.\n\n" +
                        "1. Elige dónde perforar: el suelo debe ser blando.\n" +
                        "2. Quita las hojas secas que brillan: pasa la mano sobre ellas.\n" +
                        "3. Toma el mango del barreno y llévalo en círculo, sin tirar hacia un lado, hasta la marca roja.\n" +
                        "4. Sácalo, pasa la tierra a la bolsa, ciérrala y pulsa «Etiquetado rápido».",
                        "Elige dónde perforar", "Quita las hojas secas", "Gira el barreno derecho", "Llega a la marca de 20 cm", "Embolsa y etiqueta");
                    Add(task, 3, "E01", "Evita la zona rocosa", 0, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Busca el suelo blando, sin piedras.");
                    Add(task, 3, "E02", "Retira la hojarasca antes de perforar", 1, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Pasa la mano sobre las hojas que brillan para apartarlas.");
                    Add(task, 3, "E03", "Mantiene el barreno vertical", 2, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Lleva el mango en círculo sin tirar hacia un lado.");
                    Add(task, 3, "E04", "Perfora hasta los 20 cm", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Sigue girando hasta que la marca roja llegue al suelo.");
                    Add(task, 3, "E05", "Etiqueta la muestra", 4, EvaluationVariable.Recording, ErrorType.Recording, "Pulsa «Etiquetado rápido».");
                    break;
                case 4:
                    Describe(task, "Mide el ruido", "Gestión de presión", "Zona industrial", "ruido", 60,
                        "Mide el ruido de la zona con el sonómetro. Necesitas dos mediciones limpias.\n\n" +
                        "1. Pulsa el botón verde del sonómetro (iniciar) y espera 10 segundos.\n" +
                        "2. Si pasa algo que hace ruido, pulsa el botón amarillo (pausa) y vuelve a empezar.\n" +
                        "3. Al completar 10 segundos, pulsa el botón azul (guardar).",
                        "Guarda la primera medición", "Guarda la segunda medición");
                    // Ningún evento marca su paso: los pasos se marcan al guardar, valga o no la captura (los marca la tarea).
                    // Por lo mismo hay una sola pista, que sirve en cualquier momento.
                    Add(task, 4, "I01", "Pausa ante la primera interferencia", -1, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision);
                    Add(task, 4, "I02", "Pausa ante la segunda interferencia", -1, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision);
                    Add(task, 4, "E02", "Guarda una captura sin interferencia", -1, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision);
                    Add(task, 4, "E03", "Completa dos capturas válidas", -1, EvaluationVariable.Recording, ErrorType.Recording, "Pulsa el botón verde, espera 10 segundos y pulsa el botón azul. Necesitas dos mediciones.");
                    break;
                default:
                    Describe(task, "No dejes rastro", "Refinamiento y cierre", "Laboratorio", "residuos", 60,
                        "La jornada terminó. Deja el laboratorio limpio, en el orden que quieras.\n\n" +
                        "1. Bota cada residuo en su caneca: blanca para aprovechables, verde para orgánicos y negra para no aprovechables.\n" +
                        "2. Limpia los equipos sucios con el pañuelo hasta que su borde se ponga verde.\n" +
                        "3. Deja cada equipo en su silueta del estante.\n" +
                        "4. Pulsa «Finalizar jornada».",
                        "Bota los residuos", "Limpia los equipos", "Guarda cada equipo en su silueta", "Finaliza la jornada");
                    Add(task, 5, "R01", "Clasifica los restos de fruta", 0, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva cada residuo a una caneca. Lee su letrero.");
                    Add(task, 5, "R02", "Clasifica las servilletas", 0, EvaluationVariable.Closure, ErrorType.OrderAndCleaning);
                    Add(task, 5, "R03", "Clasifica la envoltura", 0, EvaluationVariable.Closure, ErrorType.OrderAndCleaning);
                    Add(task, 5, "R04", "Clasifica los guantes usados", 0, EvaluationVariable.Closure, ErrorType.OrderAndCleaning);
                    Add(task, 5, "E02", "Limpia los equipos antes de guardarlos", 1, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Toma el pañuelo y frótalo sobre el equipo con borde naranja.");
                    Add(task, 5, "E03", "Guarda cada equipo en su silueta", 2, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva cada equipo a la silueta del estante que tiene su forma.");
                    Add(task, 5, "E04", "Finaliza sin equipos sucios", 3, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Revisa que todo esté limpio y pulsa «Finalizar jornada».");
                    break;
            }
        }

        private static void Describe(TaskDefinition task, string title, string moment, string place, string detail, int goal, string instruction, params string[] steps)
        {
            task.title = title;
            task.moment = moment;
            task.place = place;
            task.placeDetail = detail;
            task.goalSeconds = goal;
            task.instruction = $"{instruction}\n\n<b>Meta: {goal} segundos</b>";
            task.steps = new List<string>(steps);
        }

        private static void Add(TaskDefinition task, int number, string suffix, string label, int step, EvaluationVariable variable,
            ErrorType type, string hint = null, bool blocking = false, string action = null) =>
            task.events.Add(new EventDefinition
            {
                id = Id(number, suffix), label = label, step = step, variable = variable,
                errorType = type, hint = hint, blocking = blocking, actionKey = action
            });

        private static T Load<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Folder);
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
