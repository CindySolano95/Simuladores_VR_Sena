using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEngine;
using UnityEngine.Rendering;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.TaskKit;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Agro.Editor
{
    /// <summary>
    /// Tarea 4 en dos paradas del surco. En la mesa, la bomba del diseñador de espaldas a la persona, como para ponérsela,
    /// con la palanca a la derecha; los toques de la tapa, las fugas, la palanca y el alivio; el cepillo y la boquilla de
    /// repuesto al frente. En el surco, la lanza en su soporte a la derecha, la marca verde de la prueba a la izquierda y
    /// el surco al frente, con el viento y el paso de una persona o del perro que entran por el costado.
    /// </summary>
    public static partial class AgroSceneBuilder
    {
        /// <summary>Capa que no detiene los rayos de las manos ni los de la interfaz.</summary>
        private const int IgnoreRaycast = 2;
        // Desde los pies de la mesa, que están 10 cm bajo el piso.
        private const float PumpTable = 0.85f;
        // La bomba se corre hacia el fondo de la mesa para dejar libre el frente.
        private const float PumpBack = 0.08f;
        // Toques sobre la bomba, desde su centro y en sus ejes sin girar (la tapa grande y la palanca miran a su +Z).
        private static readonly Vector3 LidTouch = new Vector3(0f, 0.09f, 0.12f);
        private static readonly Vector3 LeverTouch = new Vector3(0.05f, 0.09f, 0.22f);
        private static readonly Vector3 ReliefTouch = new Vector3(0f, 0.09f, -0.08f);
        private static readonly Vector3 LeakTouch = new Vector3(0.02f, -0.24f, -0.17f);
        // Con la asistencia, cada bombeo de la palanca es un gesto corto; la tarea pide varios.
        private const float StrokeAssistSeconds = 0.5f;
        // El gatillo asistido se sostiene lo que dure la aplicación: el gesto no se completa antes.
        private const float HoldAssistSeconds = 60f;

        private static PumpSprayTask BuildPump(StationStop tableStop, StationStop furrowStop)
        {
            PumpSprayTask task = Setup<PumpSprayTask>(tableStop, AgroData.Task(4), out Transform content);
            ToolItem brush = Element(task, content, "Cepillo", Spot(tableStop, "Cepillo", PumpTable),
                "Cepillo de cerdas suaves para destapar la boquilla.", 0f, "Surco_Cepillo_Mango");
            Copy(content, "Boquilla de repuesto", Spot(tableStop, "Boquilla de repuesto", PumpTable), true, 0f, Designer("Surco_Boquilla_Repuesto"));

            Highlighter pumpGlow = BuildPumpTable(task, content, brush);

            Transform furrow = Node(content, "Surco", Vector3.zero);
            furrow.SetPositionAndRotation(furrowStop.PlayerSpot.position, furrowStop.PlayerSpot.rotation);
            ToolItem lance = BuildFurrow(task, furrowStop, furrow);

            Set(task, "parameters", AgroData.Parameters);
            Set(task, "furrowSpots", SpotsOf(furrowStop));
            Set(task, "furrowKit", furrow.gameObject);
            Set(task, "verifyEventId", "PRO.T4.E01");
            Set(task, "adverseEventIds", new[] { "PRO.T4.I01", "PRO.T4.I02" });
            Set(task, "cleanEventId", "PRO.T4.E03");
            Set(task, "faceEventId", "PRO.T4.E04");
            Set(task, "appliedEventId", "PRO.T4.E05");
            Set(task, "tooEarlyWarning", "Antes de aplicar termina la verificación: tapa, fugas, presión y una prueba sobre la marca verde, fuera del surco.");
            Set(task, "faceWarning", "Cuidado: aleja la boquilla de la cara.");
            Set(task, "calibratedNotice", "Calibración realizada. Ya puedes aplicar sobre el surco.");
            Set(task, "nextNotice", "Aplicación lista. Suelta el gatillo y haz la siguiente.");
            Set(task, "blockedNotice", "La boquilla se tapó. En la mesa: abre el alivio, límpiala con el cepillo y vuelve a dar presión con la palanca.");
            SetHints(task, Hint("PRO.T4.E01", pumpGlow), Hint("PRO.T4.E03", brush), Hint("PRO.T4.E05", lance));
            Finish(task, content);
            return task;
        }

        // ---------- Mesa ----------

        private static Highlighter BuildPumpTable(PumpSprayTask task, Transform content, ToolItem brush)
        {
            Transform table = Node(content, "Mesa de la bomba", Vector3.zero);
            Transform original = Designer("Bomba_Espalda");
            Transform pump = Copy(table, "Bomba", Vector3.zero, false, 0f, original);
            pump.localPosition = content.InverseTransformPoint(WorldBounds(new[] { original }).center) + Vector3.forward * PumpBack;
            // De espaldas a la persona, como para ponérsela: así la palanca queda a la derecha y la lanza a la izquierda.
            pump.localRotation = Quaternion.Euler(0f, 90f, 0f);

            Set(task, "lid", Touch(task, pump, "Tapa", LidTouch, GestureSeconds));
            Set(task, "leaks", Touch(task, pump, "Fugas", LeakTouch, GestureSeconds));
            Set(task, "lever", Touch(task, pump, "Palanca", LeverTouch, StrokeAssistSeconds));
            Set(task, "reliefValve", Touch(task, pump, "Alivio", ReliefTouch, GestureSeconds));
            foreach ((string text, Vector3 at) in new[] { ("Tapa", LidTouch), ("Fugas", LeakTouch), ("Palanca", LeverTouch), ("Alivio", ReliefTouch) })
            {
                // El rótulo queda delante del toque, hacia la persona, sin taparlo.
                Vector3 place = table.InverseTransformPoint(pump.TransformPoint(at)) + new Vector3(0f, 0.05f, -0.12f);
                Sign(table, text, place, 0.0006f);
            }

            Vector3 nozzle = table.InverseTransformPoint(HighestPoint(pump));
            RubSurface dirt = Rub(table, "Boquilla tapada", nozzle, Vector3.one * 0.09f, new[] { brush }, 0.25f, new GameObject[0]);
            GameObject soil = Shape(dirt.transform, "Tierra en la boquilla", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.03f, Color("Tierra en la boquilla", "#3B2F25"));
            Set(dirt, "dirt", new[] { soil });
            Set(task, "nozzleDirt", dirt);
            // Con la asistencia, el cepillo escogido limpia la boquilla señalándola, como en los demás frotados.
            AssistTarget unclog = Target(task, dirt.gameObject, null, RubSeconds);
            AssistedRub assistedRub = dirt.gameObject.AddComponent<AssistedRub>();
            Set(assistedRub, "surface", dirt);
            Set(assistedRub, "target", unclog);

            TMPro.TMP_Text gauge = ScaleScreen(table, new Vector3(-0.34f, 1.12f, 0.82f));
            gauge.text = "Tapa: pendiente\nFugas: pendientes\nPresión: 0 %";
            Set(task, "gauge", gauge);
            Set(task, "pumpOnTable", table.gameObject);
            return Glow(pump.gameObject);
        }

        /// <summary>
        /// Zona que se activa al tocarla con la mano. No se ve: la señala su rótulo. Con la asistencia, completar el gesto
        /// sobre ella vale como tocarla.
        /// </summary>
        private static TouchTarget Touch(PumpSprayTask task, Transform pump, string name, Vector3 at, float seconds)
        {
            Transform node = Node(pump, "Toque " + name, at);
            node.gameObject.layer = IgnoreRaycast;
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 0.1f;
            TouchTarget touch = node.gameObject.AddComponent<TouchTarget>();
            AssistedTouch assisted = node.gameObject.AddComponent<AssistedTouch>();
            Set(assisted, "target", Target(task, node.gameObject, null, seconds));
            Set(assisted, "touch", touch);
            return touch;
        }

        /// <summary>El punto más alto de la malla: en la bomba del diseñador es la punta de la lanza.</summary>
        private static Vector3 HighestPoint(Transform root)
        {
            Vector3 best = root.position;
            float top = float.NegativeInfinity;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 world = filter.transform.TransformPoint(vertex);
                if (world.y <= top) continue;
                top = world.y;
                best = world;
            }
            return best;
        }

        // ---------- Surco ----------

        private static ToolItem BuildFurrow(PumpSprayTask task, StationStop stop, Transform furrow)
        {
            ToolItem lance = Lance(furrow, Spot(stop, "Lanza"), out ParticleSystem spray);
            Pickable(task, lance);
            Set(task, "lance", lance);
            Set(task, "trigger", lance.gameObject.AddComponent<HeldTrigger>());
            Set(task, "spray", spray);

            // Delante, sobre el surco, de lado a lado; a la izquierda, la marca de la prueba, fuera del surco.
            Collider furrowArea = Area(furrow, "Zona del surco", new Vector3(0f, 0.625f, 1.2f), new Vector3(0.9f, 1.05f, 1.2f));
            Set(task, "furrow", furrowArea);
            Set(task, "furrowHold", AssistHold(task, furrowArea));
            Vector3 test = Spot(stop, "Prueba fuera del surco");
            Collider testArea = Area(furrow, "Zona de prueba", new Vector3(test.x, 0.6f, 0.35f), new Vector3(0.45f, 0.9f, 0.4f));
            Set(task, "testArea", testArea);
            Set(task, "testHold", AssistHold(task, testArea));
            Glow(Shape(furrow, "Marca de prueba", PrimitiveType.Cube, new Vector3(test.x, 0.11f, 0.35f), new Vector3(0.4f, 0.01f, 0.35f), Color("Marca de prueba", "#3CD26E")));
            Sign(furrow, "Prueba aquí, fuera del surco", new Vector3(test.x, 0.5f, 0.45f), 0.0006f);

            Set(task, "interferences", new TimedInterference[] { Wind(furrow, spray), Passer(furrow) });
            return lance;
        }

        /// <summary>
        /// Lanza de la bomba, de pie en su soporte: el mango con el gatillo abajo y la boquilla arriba. Se arma con formas
        /// porque en el arte del diseñador la lanza es parte de la misma malla de la bomba.
        /// </summary>
        private static ToolItem Lance(Transform furrow, Vector3 place, out ParticleSystem spray)
        {
            Transform node = Node(furrow, "Lanza", place);
            Transform model = Node(node, "Modelo", Vector3.zero);
            Material metal = Color("Lanza metal", "#9AA0A6");
            Material grip = Color("Lanza mango", "#1C1C1C");
            Shape(model, "Mango", PrimitiveType.Cylinder, new Vector3(0f, -0.22f, 0f), new Vector3(0.035f, 0.07f, 0.035f), grip);
            Shape(model, "Gatillo", PrimitiveType.Cube, new Vector3(0f, -0.17f, 0.024f), new Vector3(0.012f, 0.06f, 0.018f), grip);
            Shape(model, "Tubo", PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.012f, 0.25f, 0.012f), metal);
            Shape(model, "Boquilla", PrimitiveType.Cylinder, new Vector3(0f, 0.375f, 0f), new Vector3(0.02f, 0.025f, 0.02f), Color("Lanza boquilla", "#C9A46A"));
            ToolItem lance = Item(node, "Lanza", new Vector3(0f, 0.4f, 0f), "Aprieta el gatillo para aplicar. Mantén la boquilla baja, sobre el surco.");

            float bottom = place.y - 0.29f;
            Shape(furrow, "Soporte de la lanza", PrimitiveType.Cylinder, new Vector3(place.x, bottom / 2f, place.z), new Vector3(0.04f, bottom / 2f, 0.04f), Color("Estaca", "#7A5A3A"));

            spray = Spray(lance.Tip, furrow);
            return lance;
        }

        /// <summary>Aspersión fina que sale por la boquilla, a lo largo de la lanza. El viento la empuja hacia la derecha.</summary>
        private static ParticleSystem Spray(Transform tip, Transform furrow)
        {
            ParticleSystem spray = Node(tip, "Aspersión", Vector3.zero, new Vector3(-90f, 0f, 0f)).gameObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = spray.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.45f;
            main.startSpeed = 2.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
            main.maxParticles = 300;
            main.gravityModifier = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = spray.emission;
            emission.rateOverTime = 150f;
            ParticleSystem.ShapeModule shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.004f;
            Vector3 drift = furrow.TransformDirection(Vector3.right) * 2.5f;
            ParticleSystem.ForceOverLifetimeModule force = spray.forceOverLifetime;
            force.space = ParticleSystemSimulationSpace.World;
            force.x = drift.x;
            force.y = 0f;
            force.z = drift.z;
            force.enabled = false;
            ParticleSystemRenderer view = spray.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = Mat("Particulas aspersion", "Universal Render Pipeline/Unlit", new Color32(0xE4, 0xF0, 0xFF, 0x80), true);
            view.shadowCastingMode = ShadowCastingMode.Off;
            return spray;
        }

        /// <summary>Volumen donde se mira la boquilla. No choca ni detiene los rayos de las manos.</summary>
        private static Collider Area(Transform parent, string name, Vector3 center, Vector3 size)
        {
            Transform node = Node(parent, name, center);
            node.gameObject.layer = IgnoreRaycast;
            BoxCollider box = node.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return box;
        }

        /// <summary>
        /// Con la asistencia, sostener el rayo sobre la zona es apretar el gatillo con la boquilla en ella; soltarlo, soltar el
        /// gatillo. La tarea la enciende solo en el surco.
        /// </summary>
        private static AssistedHold AssistHold(PumpSprayTask task, Collider area)
        {
            AssistTarget target = Target(task, area.gameObject, null, HoldAssistSeconds);
            target.enabled = false;
            AssistedHold hold = area.gameObject.AddComponent<AssistedHold>();
            Set(hold, "target", target);
            return hold;
        }

        /// <summary>Viento fuerte: el polvo cruza de izquierda a derecha frente al surco y la aspersión se desvía.</summary>
        private static SprayWind Wind(Transform furrow, ParticleSystem spray)
        {
            SprayWind wind = Node(furrow, "Viento", Vector3.zero).gameObject.AddComponent<SprayWind>();
            ParticleSystem dust = WindKit.Gust(furrow, new Vector3(-2.2f, 1f, 1.4f), new Vector3(0f, 90f, 0f), "Viento del surco");
            Set(wind, "id", "viento");
            Set(wind, "dust", dust);
            Set(wind, "spray", spray);
            return wind;
        }

        /// <summary>
        /// Una persona o el perro entra por la derecha hasta quedar frente a la boquilla y vuelve. Son copias del trabajador y
        /// del perro del diseñador: los originales siguen con su recorrido por el camino.
        /// </summary>
        private static Passerby Passer(Transform furrow)
        {
            Transform from = Node(furrow, "Entrada del paso", new Vector3(2.6f, 0f, 1.7f));
            Transform to = Node(furrow, "Frente a la boquilla", new Vector3(0.35f, 0f, 1.7f));
            Passerby.Walker Walker(string source, string flag, float yawOffset)
            {
                Transform original = Designer(source);
                Transform body = Copy(furrow, source + " de paso", from.localPosition, true, 0f, original);
                KeepOriginal(original);
                body.gameObject.SetActive(false);
                return new Passerby.Walker { body = body, animator = body.GetComponentInChildren<Animator>(true), walkFlag = flag, yawOffset = yawOffset };
            }

            Passerby passer = Node(furrow, "Paso", Vector3.zero).gameObject.AddComponent<Passerby>();
            Set(passer, "id", "paso");
            Set(passer, "from", from);
            Set(passer, "to", to);
            // El trabajador del diseñador mira hacia su -Z; el perro, hacia su +Z (visto en las capturas).
            Set(passer, "walkers", new[] { Walker("Trabajador", "", 180f), Walker("Perro_Finca", "Camina", 0f) });
            return passer;
        }
    }
}
