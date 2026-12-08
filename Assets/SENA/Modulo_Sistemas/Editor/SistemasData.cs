using System.Collections.Generic;
using System.IO;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Sistemas.Editor
{
    /// <summary>Crea los datos del módulo si aún no existen. Después se editan desde el Inspector.</summary>
    public static class SistemasData
    {
        private const string Folder = "Assets/SENA/DATA/Sistemas";
        private const string Common = "Assets/SENA/DATA/Comun";

        public static RulesAsset Rules => Load<RulesAsset>(Common + "/Reglas.asset", _ => { });

        public static ModuleDefinition Module => Load<ModuleDefinition>(Folder + "/Modulo_Sistemas.asset", module =>
        {
            module.code = "SIS";
            module.title = "Técnico en Sistemas Teleinformáticos";
            module.role = "Auxiliar técnico en sistemas teleinformáticos";
            module.mission = "El área de soporte de un cliente reporta varios incidentes.\n" +
                             "Prepara tu kit, instala, haz mantenimiento, prueba la red y entrega.";
            module.controls = "<b>Botón lateral:</b> toma y suelta objetos.\n<b>Gatillo:</b> pulsa botones.\n<b>Menú (control izquierdo):</b> pausa.\n<b>A + X por 3 segundos:</b> ajusta tu altura.";
            module.closing = "Este resultado es orientador.\nNo define tu ingreso a ningún programa.";
            module.restTitle = "¡Buen trabajo! Hora de descansar";
            module.restMessage = "Quítate el visor y descansa un momento.\nTu facilitador te avisará cuándo seguir.";
        });

        public static TaskDefinition Task(int number) => Load<TaskDefinition>($"{Folder}/Tarea_{number}.asset", task => Fill(task, number));

        private static void Fill(TaskDefinition task, int number)
        {
            switch (number)
            {
                case 1:
                    Describe(task, "Prepara tu kit de soporte", "Alistamiento", "Laboratorio", "alistar", 60,
                        "Te damos la bienvenida al laboratorio. Primero debemos protegernos y preparar el kit.\n\n" +
                        "Elige tu protección personal y póntela acercándola a la otra mano. Luego guarda en la caja las herramientas " +
                        "que necesitas. Asegúrate de que estén en buen estado.",
                        "Ponte tu protección", "Guarda 5 elementos en la caja", "Pulsa «Cerrar kit»");
                    Add(task, 1, 1, "Selecciona la pulsera antiestática", 0, EvaluationVariable.Preparation, ErrorType.Safety, "Busca el elemento que evita descargas eléctricas.");
                    Add(task, 1, 2, "Selecciona la ponchadora", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse, "Guarda las herramientas en buen estado y cierra el kit.");
                    Add(task, 1, 3, "Selecciona los conectores RJ45", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 4, "Selecciona la memoria USB", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 5, "Selecciona la brocha", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 6, "Selecciona el destornillador de precisión", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 7, "Se protege antes de tomar herramientas", 0, EvaluationVariable.Protocol, ErrorType.Sequence);
                    break;
                case 2:
                    Describe(task, "Instala y configura la red", "Operación rutinaria", "Oficina", "instalación", 120,
                        "Llegamos a la oficina del cliente. Instala el sistema operativo y configura la red.\n\n" +
                        "Conecta el equipo a la toma más segura y cuida los circuitos de las descargas estáticas. " +
                        "La orden de servicio está a tu derecha.",
                        "Conecta el equipo a una toma segura", "Conecta la pulsera al chasis", "Inserta la memoria USB",
                        "Configura el arranque", "Escribe la dirección IP", "Registra el servicio", "Guarda el material");
                    Add(task, 2, 1, "Identifica la toma regulada como segura", 0, EvaluationVariable.Interpretation, ErrorType.Safety, "La toma regulada está marcada en naranja.", true, "toma");
                    Add(task, 2, 2, "Conecta el equipo a la toma regulada", 0, EvaluationVariable.Protocol, ErrorType.Safety, null, true, "toma");
                    Add(task, 2, 3, "Conecta la pulsera al chasis antes de manipularlo", 1, EvaluationVariable.Protocol, ErrorType.Safety, "Lleva la pinza de la pulsera hasta el chasis.", false, "pulsera");
                    Add(task, 2, 4, "Responde al riesgo de descarga estática", 1, EvaluationVariable.Anomalies, ErrorType.Safety, null, false, "pulsera");
                    Add(task, 2, 5, "Inserta la memoria USB", 2, EvaluationVariable.Protocol, ErrorType.Sequence, "Lleva la memoria USB al puerto frontal del equipo.");
                    Add(task, 2, 6, "Configura la BIOS, guarda y reinicia", 3, EvaluationVariable.Protocol, ErrorType.Sequence, "Sube «Memoria USB» al primer lugar y pulsa «Guardar y reiniciar».");
                    Add(task, 2, 7, "Escribe la dirección IP", 4, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Escribe 192.168.1.10 y pulsa «Aceptar».");
                    Add(task, 2, 8, "Registra equipo e IP con estado Conectado", 5, EvaluationVariable.Recording, ErrorType.Recording, "Elige PC 1, la IP 192.168.1.10 y pulsa «Registrar».");
                    Add(task, 2, 9, "Guarda las herramientas en la caja", 6, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva la USB, la ponchadora y el destornillador a la caja.");
                    break;
                case 3:
                    Describe(task, "Haz mantenimiento preventivo", "Detección de anomalía", "Taller", "hardware", 100,
                        "Ahora haremos el mantenimiento preventivo del equipo. Elige una superficie segura, limpia la carcasa y " +
                        "retira los tornillos en el orden indicado.\n\n" +
                        "Mantén el destornillador vertical. El tiempo es limitado: el cliente necesita su equipo pronto.",
                        "Elige dónde trabajar", "Limpia la carcasa", "Retira los tornillos 1, 2 y 3", "Extrae la memoria RAM",
                        "Reinstala la memoria RAM", "Encuentra y resuelve la falla", "Etiqueta las partes");
                    Add(task, 3, 1, "Elige la alfombrilla antiestática", 0, EvaluationVariable.Interpretation, ErrorType.Safety, "La alfombrilla azul protege el equipo.", true);
                    Add(task, 3, 2, "Limpia la carcasa antes del primer tornillo", 1, EvaluationVariable.Protocol, ErrorType.OrderAndCleaning, "Pasa la brocha sobre la tapa del equipo.");
                    Add(task, 3, 3, "Retira los tornillos en el orden indicado", 2, EvaluationVariable.Protocol, ErrorType.Sequence, "Apoya la punta del destornillador en el tornillo que sigue y espera.");
                    Add(task, 3, 4, "Mantiene vertical el destornillador", 2, EvaluationVariable.Protocol, ErrorType.EquipmentUse);
                    Add(task, 3, 5, "Extrae la memoria RAM por la marca", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Toca la marca amarilla y luego saca la memoria.");
                    Add(task, 3, 6, "Revisa y reinstala la RAM alineada", 4, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Suelta la memoria sobre el equipo, encima de la silueta.");
                    Add(task, 3, 7, "Detecta y resuelve la falla presentada", 5, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision, "Compara el disipador, la unidad SSD y los condensadores.");
                    Add(task, 3, 8, "Etiqueta las partes", 6, EvaluationVariable.Recording, ErrorType.Recording, "Pulsa «Etiquetado de partes» junto al recipiente de tornillos.");
                    break;
                case 4:
                    Describe(task, "Prueba la estabilidad", "Gestión de presión", "Oficina", "prueba de red", 40,
                        "Comprueba si el internet del cliente es estable. Guarda dos pruebas de 10 segundos.\n\n" +
                        "Solo valen si la señal se mantiene constante. Si ves que se cae o se pone inestable, pausa la prueba y vuelve a empezar.",
                        "Descarta la prueba inestable", "Guarda la primera prueba", "Guarda la segunda prueba");
                    Add(task, 4, 1, "Detecta la falla de señal y descarta la prueba", 0, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision);
                    Add(task, 4, 2, "Guarda la primera prueba estable", 1, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Pulsa «Iniciar» y observa la señal.");
                    Add(task, 4, 3, "Guarda la segunda prueba estable", 2, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Inicia otra prueba y guárdala si es constante.");
                    break;
                default:
                    Describe(task, "Cierra y entrega", "Refinamiento y cierre", "Laboratorio", "cierre", 60,
                        "Último paso: deja el puesto limpio y cada cosa en su lugar.\n\n" +
                        "Puedes hacerlo en el orden que quieras. Cuando termines, pulsa «Finalizar».",
                        "Pon la tapa del equipo", "Guarda la USB en su estuche", "Recoge el cable", "Limpia la pantalla",
                        "Limpia el teclado", "Ubica el destornillador", "Ubica la ponchadora");
                    string[] hints = { "Lleva la tapa a la silueta del equipo.", "Lleva la USB a su estuche.", "Deja el cable en la bandeja.",
                        "Pasa el paño por la pantalla.", "Pasa el paño o la brocha por el teclado.", "Cuelga el destornillador en su silueta.", "Cuelga la ponchadora en su silueta." };
                    for (int i = 0; i < hints.Length; i++)
                        Add(task, 5, i + 1, task.steps[i], i, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, hints[i]);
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

        private static void Add(TaskDefinition task, int number, int index, string label, int step, EvaluationVariable variable,
            ErrorType type, string hint = null, bool blocking = false, string action = null) =>
            task.events.Add(new EventDefinition
            {
                id = $"SIS.T{number}.E{index:00}", label = label, step = step, variable = variable,
                errorType = type, hint = hint, blocking = blocking, actionKey = action
            });

        private static T Load<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
