using System.Collections.Generic;
using System.IO;
using Sena.Core;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>Crea los datos del módulo si aún no existen. Después se editan desde el Inspector.</summary>
    public static class DieselData
    {
        public const int TaskCount = 5;
        private const string Folder = "Assets/SENA/DATA/Diesel";

        public static RulesAsset Rules => AssetDatabase.LoadAssetAtPath<RulesAsset>("Assets/SENA/DATA/Comun/Reglas.asset");

        public static ModuleDefinition Module => Load<ModuleDefinition>("Modulo_Diesel", module =>
        {
            module.code = "MOT";
            module.title = "Técnico en Mantenimiento de los Motores Diésel";
            module.role = "Auxiliar técnico en mantenimiento de motores diésel";
            module.mission = "Llega un vehículo diésel a mantenimiento preventivo y con fallas reportadas por el operador.\n" +
                             "Prepárate, diagnostica y entrega.";
            module.controls = "<b>Botón lateral:</b> toma y suelta objetos.\n<b>Gatillo:</b> pulsa botones.\n<b>Menú (control izquierdo):</b> pausa.\n<b>A + X por 3 segundos:</b> ajusta tu altura.";
            module.closing = "Este resultado es orientador.\nNo define tu ingreso a ningún programa.";
            module.restTitle = "¡Buen trabajo! Hora de descansar";
            module.restMessage = "Quítate el visor y descansa un momento.\nTu facilitador te avisará cuándo seguir.";
        });

        public static DieselParameters Parameters => Load<DieselParameters>("Parametros_Diesel", parameters =>
        {
            parameters.inspection.component = Field("Componente evaluado", 2, "Bomba", "Inyectores", "Riel");
            parameters.inspection.pressure = Field("Presión medida", 1, "38 PSI", "58 PSI", "78 PSI");
            // Posiciones: 0 a 3 la fila del frente y 4 a 7 la de atrás, de izquierda a derecha. En cruz, de afuera hacia el centro.
            parameters.cover.looseningOrder = new[] { 0, 7, 3, 4, 1, 6, 2, 5 };
            parameters.emissions.interferences = new AnomalyCatalog { variants = new[] { "humo", "desconexion", "gota" }, perRun = 2, required = true };
            parameters.workOrder = new[]
            {
                Field("Diagnóstico encontrado", 1, "Sin hallazgos", "Junta con desgaste"),
                Field("Trabajos realizados", 0, "Tapa desmontada", "Cambio de inyectores"),
                Field("Insumos utilizados", 1, "Aceite y filtro", "Limpiador y paño"),
                Field("Solución aplicada", 0, "Fuga corregida", "Bomba reemplazada")
            };
        });

        public static TaskDefinition Task(int number) => Load<TaskDefinition>($"Tarea_{number}", task => Fill(task, number));

        private static void Fill(TaskDefinition task, int number)
        {
            switch (number)
            {
                case 1:
                    Describe(task, "Prepara el carro", "Alistamiento", "Taller", "alistar", 60,
                        "Te damos la bienvenida al taller. Antes de tocar el motor, protégete y alista tus herramientas.\n\n" +
                        "1. Ponte el overol y las botas acercándolos a tu otra mano.\n" +
                        "2. Deja el reloj y el anillo en la bandeja: se pueden enganchar.\n" +
                        "3. Lleva el limpiador de frenos al estante de inflamables, a tu izquierda.\n" +
                        "4. Guarda en el carro, a tu derecha, las gafas, los guantes y lo que sirve para medir y desarmar.\n" +
                        "5. Cierra el carro.",
                        "Ponte el overol y las botas", "Deja reloj y anillo en la bandeja", "Aleja el limpiador de las chispas",
                        "Guarda gafas y guantes en el carro", "Carga las herramientas y cierra");
                    Add(task, 1, 1, "Se pone el overol", 0, EvaluationVariable.Preparation, ErrorType.Safety, "Toma el overol y acércalo a tu otra mano para ponértelo.");
                    Add(task, 1, 2, "Alista las gafas de seguridad", 3, EvaluationVariable.Preparation, ErrorType.Safety, "Lleva las gafas al carro, a tu derecha: las usarás en el motor.");
                    Add(task, 1, 3, "Alista los guantes de nitrilo", 3, EvaluationVariable.Preparation, ErrorType.Safety, "Lleva los guantes al carro, a tu derecha: los usarás en el motor.");
                    Add(task, 1, 4, "Se pone las botas de seguridad", 0, EvaluationVariable.Preparation, ErrorType.Safety, "Toma las botas y acércalas a tu otra mano para ponértelas.");
                    Add(task, 1, 5, "Retira reloj y anillo y los deja en la bandeja", 1, EvaluationVariable.Interpretation, ErrorType.Safety, "Mira tus manos: lo que se puede enganchar va en la bandeja personal.");
                    Add(task, 1, 6, "Aleja el limpiador inflamable de las chispas", 2, EvaluationVariable.Interpretation, ErrorType.Safety);
                    Add(task, 1, 7, "Selecciona el calibrador de galgas", 4, EvaluationVariable.Preparation, ErrorType.EquipmentUse, "Lleva al carro lo que necesitas para medir y desarmar, y ciérralo.");
                    Add(task, 1, 8, "Selecciona el manual de servicio", 4, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 9, "Selecciona las llaves milimétricas", 4, EvaluationVariable.Preparation, ErrorType.EquipmentUse);
                    Add(task, 1, 10, "Se protege antes de tomar herramientas", 0, EvaluationVariable.Protocol, ErrorType.Sequence);
                    break;
                case 2:
                    Describe(task, "Inspección técnica", "Operación rutinaria", "Banco de pruebas", "presión", 120,
                        "Revisa el sistema que lleva el combustible al motor y mide su presión.\n\n" +
                        "1. Señala cada manguera y pulsa «Revisar».\n" +
                        "2. Acerca la mano al riel de inyección: es la zona segura.\n" +
                        "3. Toma las gafas y los guantes del carro, a tu derecha, y póntelos.\n" +
                        "4. Conecta el manómetro (el reloj que mide la presión) y el escáner.\n" +
                        "5. Anota lo que marca y lleva el manómetro al estante de limpieza.",
                        "Revisa mangueras y conexiones", "Elige una zona segura", "Ponte las gafas y los guantes", "Acopla el manómetro sin fugas",
                        "Conecta el escáner", "Anota la medición", "Lleva el manómetro al estante");
                    Add(task, 2, 1, "Revisa mangueras y conexiones", 0, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Señala cada conexión del motor y pulsa «Revisar».");
                    Add(task, 2, 2, "Elige la zona de trabajo segura", 1, EvaluationVariable.Interpretation, ErrorType.Safety, "Acerca la mano al riel de inyección. Las poleas giran y el escape quema.", true);
                    Add(task, 2, 3, "Usa guantes y gafas antes de medir", 2, EvaluationVariable.Protocol, ErrorType.Safety, "Ponte los guantes (acércalos a tu otra mano) y las gafas (llévalas a tu cara).");
                    Add(task, 2, 4, "Acopla el manómetro y ajusta la rosca", 3, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Quita el tapón, pon el manómetro en la silueta y gira su perilla amarilla para que no gotee.", false, "acople");
                    Add(task, 2, 5, "Evita o corrige la fuga de combustible", 3, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision, null, false, "acople");
                    Add(task, 2, 6, "Conecta el escáner al puerto OBD-II", 4, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Lleva el conector del escáner al puerto OBD-II del banco.");
                    Add(task, 2, 7, "Registra el componente y la presión", 5, EvaluationVariable.Recording, ErrorType.Recording, "Elige el componente medido y la presión que muestra el escáner.");
                    Add(task, 2, 8, "Guarda el manómetro en el estante de limpieza", 6, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva el manómetro al estante de limpieza, a tu izquierda.");
                    break;
                case 3:
                    Describe(task, "Desmonte para inspección", "Detección de anomalía", "Bloque del motor", "desmonte", 100,
                        "Quita la tapa de válvulas, la cubierta de arriba del motor, para revisarlo por dentro.\n\n" +
                        "1. Usa la llave en milímetros (mm).\n" +
                        "2. Limpia la tapa para que no caiga mugre al motor.\n" +
                        "3. Baja la llave sobre cada perno, en el orden de los números, y sostenla derecha hasta que salga.\n" +
                        "4. Revisa la junta y guarda las piezas en la bandeja.",
                        "Elige la llave correcta", "Despeja la zona de trabajo", "Suelta los 8 pernos en orden", "Verifica el estado de la junta",
                        "Guarda las piezas en la bandeja", "Etiqueta las piezas");
                    Add(task, 3, 1, "Elige la llave milimétrica", 0, EvaluationVariable.Protocol, ErrorType.EquipmentUse, "Los pernos son milimétricos: busca la llave en mm.");
                    Add(task, 3, 2, "Limpia la zona antes de abrir", 1, EvaluationVariable.Protocol, ErrorType.OrderAndCleaning, "Pasa el paño o el aire sobre la tapa.");
                    Add(task, 3, 3, "Suelta los pernos en el orden indicado", 2, EvaluationVariable.Protocol, ErrorType.Sequence, "Baja la llave sobre el perno que sigue y sostenla derecha hasta que salga.");
                    Add(task, 3, 4, "Mantiene vertical la herramienta", 2, EvaluationVariable.Protocol, ErrorType.EquipmentUse);
                    Add(task, 3, 5, "Identifica el desgaste de la junta", 3, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "La junta es el empaque bajo la tapa: señala la zona con la marca roja.");
                    Add(task, 3, 6, "Guarda la tapa y los pernos en la bandeja", 4, EvaluationVariable.Protocol, ErrorType.OrderAndCleaning, "Lleva la tapa a la bandeja de piezas, a tu derecha.");
                    Add(task, 3, 7, "Etiqueta las piezas", 5, EvaluationVariable.Recording, ErrorType.Recording, "Pulsa «Etiquetado de piezas», sobre la bandeja de tu derecha.");
                    break;
                case 4:
                    Describe(task, "Prueba de emisiones", "Gestión de presión", "Estación de emisiones", "escape", 60,
                        "Mide el humo del escape para saber si el motor quema bien el combustible.\n\n" +
                        "1. Mete la sonda en el tubo de escape.\n" +
                        "2. Sostén el gatillo hasta llenar la barra. Hazlo dos veces.\n" +
                        "3. Si la barra se pone roja, algo interfiere: suelta el gatillo, espera y vuelve a empezar.",
                        "Responde a las interferencias", "Completa la primera captura", "Completa la segunda captura");
                    Add(task, 4, 1, "Detecta cada interferencia y suelta el gatillo", 0, EvaluationVariable.Anomalies, ErrorType.AnomalyOrDecision);
                    Add(task, 4, 2, "Completa la primera captura estable", 1, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Lleva la sonda al escape y sostén el gatillo hasta llenar la barra.");
                    Add(task, 4, 3, "Completa la segunda captura estable", 2, EvaluationVariable.Interpretation, ErrorType.AnomalyOrDecision, "Repite la captura sin sacar la sonda del escape.");
                    break;
                default:
                    Describe(task, "Cierre del servicio", "Refinamiento y cierre", "Mesa de trabajo", "cierre", 60,
                        "El trabajo terminó. Deja todo limpio y en su lugar, en el orden que quieras.\n\n" +
                        "1. Lleva los pernos usados a la caja de desechos.\n" +
                        "2. Limpia el micrómetro y el escáner con el paño, y guárdalos.\n" +
                        "3. Guarda el manual y revisa que no quede nada sobre el motor.\n" +
                        "4. Completa la orden de trabajo.",
                        "Desecha los pernos usados", "Limpia los equipos de precisión", "Guarda cada equipo en su lugar",
                        "Revisa que no quede nada en el motor", "Completa la orden de trabajo");
                    Add(task, 5, 1, "Lleva los pernos usados a desechos técnicos", 0, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva los pernos a la caja de desechos técnicos.");
                    Add(task, 5, 2, "Limpia el micrómetro", 1, EvaluationVariable.Closure, ErrorType.EquipmentUse, "Pasa el paño de microfibra por el micrómetro.");
                    Add(task, 5, 3, "Limpia el escáner", 1, EvaluationVariable.Closure, ErrorType.EquipmentUse, "Pasa el paño de microfibra por el escáner.");
                    Add(task, 5, 4, "Guarda el micrómetro en su estuche", 2, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva el micrómetro a su estuche.");
                    Add(task, 5, 5, "Deja el escáner en su base de carga", 2, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva el escáner a su base de carga.");
                    Add(task, 5, 6, "Guarda el manual en el cajón", 2, EvaluationVariable.Closure, ErrorType.OrderAndCleaning, "Lleva el manual al cajón del escritorio.");
                    Add(task, 5, 7, "Retira la herramienta olvidada en el motor", 3, EvaluationVariable.Closure, ErrorType.Safety, "Mira sobre el motor: quedó una herramienta.");
                    Add(task, 5, 8, "Completa la orden de trabajo", 4, EvaluationVariable.Recording, ErrorType.Recording, "Elige una opción en cada campo de la orden de trabajo.");
                    break;
            }
        }

        private static FormField Field(string title, int expected, params string[] options) =>
            new FormField { title = title, expected = expected, options = options };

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
                id = $"MOT.T{number}.E{index:00}", label = label, step = step, variable = variable,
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
