using System.Collections.Generic;
using System.IO;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Crea los datos del módulo si aún no existen. Después se editan desde el Inspector.
    /// Los eventos son los del anexo (M2T1E01 a M2T5E06). Los que el anexo cuenta «uno por elemento» llevan un id por
    /// elemento (A, X, P) para que cada uno tenga su propio registro. Los eventos de tiempo los calcula el núcleo.
    /// </summary>
    public static class AgroData
    {
        public const int TaskCount = 5;
        public const string Code = "PRO";
        private const string Folder = "Assets/SENA/DATA/Agro";

        public static RulesAsset Rules => AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/SENA/DATA/Comun/Reglas.asset");

        public static ModuleDefinition Module => Load<ModuleDefinition>("Modulo_Agro", module =>
        {
            module.code = Code;
            module.title = "Técnico en Producción Agropecuaria";
            module.role = "Auxiliar técnico en producción agropecuaria";
            module.mission = "Jornada mixta en una finca familiar: cultivo y área pecuaria.\n" +
                             "Prepara, siembra, atiende los terneros, aplica y despacha.";
            module.controls = "<b>Botón lateral:</b> toma y suelta objetos.\n<b>Gatillo:</b> pulsa botones.\n<b>Menú (control izquierdo):</b> pausa.\n<b>A + X por 3 segundos:</b> ajusta tu altura.";
            module.closing = "Este resultado es orientador.\nNo define tu ingreso a ningún programa.";
            module.restTitle = "¡Buen trabajo! Hora de descansar";
            module.restMessage = "Quítate el visor y descansa un momento.\nTu facilitador te avisará cuándo seguir.";
            // El SENA pide el modo de asistencia; lo activa el facilitador para cada persona.
            module.assistance = AssistanceMode.OnRequest;
        });

        public static AgroParameters Parameters => Load<AgroParameters>("Parametros_Agro", _ => { });

        public static TaskDefinition Task(int number) => Load<TaskDefinition>($"Tarea_{number}", task => Fill(task, number));

        /// <summary>
        /// Vuelve a llenar los datos de una tarea que ya existe, en el mismo recurso: así no cambia su identificador y las
        /// escenas que la usan la siguen encontrando. Se usa cuando el plan cambia los pasos de una tarea ya creada.
        /// </summary>
        public static void Refill(int number)
        {
            TaskDefinition task = Task(number);
            task.events.Clear();
            Fill(task, number);
            EditorUtility.SetDirty(task);
            AssetDatabase.SaveAssetIfDirty(task);
        }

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
                    Describe(task, "Alista tu equipo de campo", "Alistamiento", "Bodega", "alistar", 60,
                        "Hoy trabajas en el cultivo y con los terneros. Primero alista en la maleta lo que vas a necesitar. " +
                        "El vehículo que nos lleva al lote sale en 60 segundos.\n\n" +
                        "Ya llevas puestas la camisa de manga larga y el sombrero.\n\n" +
                        "1. Guarda primero en la maleta tu protección.\n" +
                        "2. Guarda lo que necesitas para sembrar y para atender a los animales. No todo sirve: tómalo y míralo de cerca.\n" +
                        "3. Pulsa «Cerrar maleta».",
                        "Guarda primero tu protección en la maleta", "Guarda las herramientas y cierra la maleta");
                    Add(task, 1, "A01", "Lleva el overol impermeable", 0, EvaluationVariable.Preparation, ErrorType.Safety, "Guarda primero en la maleta la ropa y el calzado que te protegen en el campo.");
                    Add(task, 1, "A02", "Lleva las botas de caucho", 0, EvaluationVariable.Preparation, ErrorType.Safety);
                    Add(task, 1, "E02", "Guarda la protección antes que las herramientas", 0, EvaluationVariable.Protocol, ErrorType.Sequence);
                    Add(task, 1, "A03", "Lleva el barreno", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse, "Lleva a la maleta lo que necesitas para sembrar y para atender a los animales.");
                    Add(task, 1, "A04", "Lleva el palín", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, "A05", "Lleva las plántulas", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, "A06", "Lleva el kit de salud animal", 1, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    break;
                case 2:
                    Describe(task, "Siembra el cafeto", "Operación rutinaria", "Lote de café", "siembra", 120,
                        "Siembra una plántula de café en el lote.\n\n" +
                        "1. Ponte los guantes de nitrilo del kit.\n" +
                        "2. Elige una zona de suelo apta para sembrar.\n" +
                        "3. Ancla la cinta al cafeto, extiéndela hasta 6 m y clava la estaca.\n" +
                        "4. Gira el barreno con las dos manos hasta la marca roja de 15 cm.\n" +
                        "5. Saca la plántula de la bolsa, ponla en el hoyo y tápalo.\n" +
                        "6. Llena la planilla y guarda las herramientas limpias.",
                        "Ponte los guantes", "Elige la zona", "Marca 6 m con la cinta", "Abre el hoyo de 15 cm",
                        "Siembra la plántula", "Llena la planilla", "Guarda las herramientas limpias");
                    Add(task, 2, "E02", "Se pone los guantes", 0, EvaluationVariable.Protocol, ErrorType.Safety, "Acerca los guantes a tu otra mano para ponértelos.");
                    Add(task, 2, "E01", "Elige un terreno apto", 1, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Busca el suelo suelto y que drene: ni con piedras ni encharcado.", true);
                    Add(task, 2, "E03", "Marca la distancia de 6 m", 2, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Extiende la cinta hasta que marque 6 m y clava ahí la estaca.");
                    Add(task, 2, "E04", "Abre el hoyo a 15 cm", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Lleva el mango en círculo hasta que la marca roja llegue al suelo.");
                    Add(task, 2, "E05", "Quita la bolsa y siembra la plántula", 4, EvaluationVariable.Protocol, ErrorType.Sequence, "Quita la bolsa antes de poner la plántula en el hoyo.");
                    Add(task, 2, "E06", "Registra especie, distancia y profundidad", 5, EvaluationVariable.Recording, ErrorType.Recording, "Elige en la planilla la especie, la distancia y la profundidad.");
                    Add(task, 2, "E07", "Limpia las herramientas antes de guardarlas", 6, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Frota con el trapo la herramienta que brilla en naranja.");
                    break;
                case 3:
                    // Siete pasos, uno por punto de la instrucción: el tablero común tiene siete filas. Ni la instrucción ni el
                    // tablero dicen por dónde acercarse ni qué se observa: eso es lo que se juzga.
                    Describe(task, "Atiende a los terneros", "Detección de anomalía", "Corral de levante", "terneros", 100,
                        "Revisa a los terneros del corral y atiende al que lo necesita.\n\n" +
                        "1. Elige al ternero que necesita atención.\n" +
                        "2. Acércate al ternero de forma segura.\n" +
                        "3. Revisa el corral y atiende lo que pueda lastimar a los animales.\n" +
                        "4. Ponte los guantes y toma la temperatura en la base de la cola.\n" +
                        "5. Registra en la planilla lo que observas.\n" +
                        "6. Vacía el comedero y sirve 2 kg de concentrado con la báscula.\n" +
                        "7. Limpia el termómetro y guárdalo en el kit.",
                        "Elige al ternero", "Acércate al ternero", "Revisa el corral", "Toma la temperatura con guantes",
                        "Registra lo que observas", "Vacía el comedero y sirve 2 kg", "Guarda el termómetro limpio");
                    Add(task, 3, "E01", "Atiende al ternero con la anomalía", 0, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Observa a los tres terneros: uno no está bien.");
                    Add(task, 3, "E02", "Se acerca por el costado", 1, EvaluationVariable.Interpretation, ErrorType.Safety, "Elige el anillo del costado del animal, a la altura del hombro.");
                    Add(task, 3, "E03", "Atiende el peligro del corral", 2, EvaluationVariable.Interpretation, ErrorType.Safety, "Busca en el piso del corral algo que pueda lastimar a los animales y señálalo.");
                    Add(task, 3, "E04", "Se pone los guantes antes de tocar al animal", 3, EvaluationVariable.Protocol, ErrorType.Safety, "Ponte los guantes del kit acercándolos a tu otra mano.", true);
                    Add(task, 3, "E05", "Toma la temperatura sin mover el termómetro", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Pon el termómetro en la silueta de la base de la cola y espera quieto.");
                    Add(task, 3, "E06", "Registra la inapetencia", 4, EvaluationVariable.Recording, ErrorType.Recording, "Anota en la planilla la temperatura y lo que te avisó el tablero.");
                    Add(task, 3, "E07", "Vacía el comedero antes de servir", 5, EvaluationVariable.Protocol, ErrorType.Sequence, "Raspa con el palín los restos viejos del comedero.", true);
                    Add(task, 3, "E08", "Sirve 2 kg con la tara", 5, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Pon el balde en la báscula, pulsa «TARA», vierte el bulto hasta 2 kg y vacía el balde en el comedero.");
                    Add(task, 3, "E09", "Guarda el termómetro limpio", 6, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Frota el termómetro con el paño y llévalo a su silueta del kit.");
                    break;
                case 4:
                    Describe(task, "Aplica en el surco", "Gestión de presión", "Surco de cultivo", "aplicación", 60,
                        "Aplica el producto en el surco de fríjol con la bomba de espalda. Necesitas dos aplicaciones de 10 segundos.\n\n" +
                        "1. Verifica la bomba: la tapa, que no haya fugas, la presión y una prueba fuera del surco.\n" +
                        "2. Aplica con el gatillo apretado, moviendo la boquilla de lado a lado sobre el surco.\n" +
                        "3. Si pasa algo que lo hace inseguro, suelta el gatillo y espera.",
                        "Verifica la bomba", "Primera aplicación", "Segunda aplicación");
                    // Como en el ruido de Monitoreo, los pasos se marcan al completar cada aplicación y hay una sola pista.
                    Add(task, 4, "E01", "Verifica la bomba antes de aplicar", 0, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Revisa la tapa y las fugas, sube la presión y haz una prueba fuera del surco.");
                    Add(task, 4, "I01", "Suelta ante la primera condición adversa", -1, EvaluationVariable.Pressure, ErrorType.AnomalyOrDecision);
                    Add(task, 4, "I02", "Suelta ante la segunda condición adversa", -1, EvaluationVariable.Pressure, ErrorType.AnomalyOrDecision);
                    Add(task, 4, "E03", "Despresuriza y limpia la boquilla obstruida", -1, EvaluationVariable.Anomalies, ErrorType.EquipmentUse);
                    Add(task, 4, "E04", "Mantiene la boquilla lejos de la cara", -1, EvaluationVariable.Interpretation, ErrorType.Safety);
                    Add(task, 4, "E05", "Completa dos aplicaciones válidas", -1, EvaluationVariable.Recording, ErrorType.Recording, "Aprieta el gatillo 10 segundos moviendo la boquilla sobre el surco. Necesitas dos aplicaciones.");
                    break;
                default:
                    Describe(task, "Pesa la leche y deja el área biosegura", "Refinamiento y cierre", "Despacho", "pesaje y cierre", 60,
                        "Pesa cada cantina y registra el dato. Luego deja el área biosegura.\n\n" +
                        "1. Lleva cada cantina a la báscula y pulsa el botón azul «REGISTRAR».\n" +
                        "2. Deja la cantina pesada en la salida.\n" +
                        "3. Bota los guantes usados en el contenedor rojo.\n" +
                        "4. Lava y seca lo demás con el paño y déjalo en su silueta del estante.\n" +
                        "5. Pulsa «Finalizar jornada».",
                        "Pesa y registra las cantinas", "Bota los guantes", "Lava los elementos", "Guarda cada uno en su silueta", "Finaliza la jornada");
                    Add(task, 5, "P01", "Registra el peso de la primera cantina", 0, EvaluationVariable.Recording, ErrorType.Recording, "Pon la cantina en la báscula y pulsa el botón azul «REGISTRAR».");
                    Add(task, 5, "P02", "Registra el peso de la segunda cantina", 0, EvaluationVariable.Recording, ErrorType.Recording);
                    Add(task, 5, "P03", "Registra el peso de la tercera cantina", 0, EvaluationVariable.Recording, ErrorType.Recording);
                    Add(task, 5, "E02", "Bota los guantes en el contenedor de riesgo biológico", 1, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Los guantes tocaron a los animales: van al contenedor rojo.");
                    Add(task, 5, "E03", "Lava y seca antes de guardar", 2, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Toma el paño y frótalo sobre el elemento con borde naranja.");
                    Add(task, 5, "E04", "Guarda cada elemento en su silueta", 3, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva cada elemento a la silueta del estante que tiene su forma.");
                    Add(task, 5, "E05", "Finaliza sin elementos sucios", 4, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Revisa que todo esté limpio y pulsa «Finalizar jornada».");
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
