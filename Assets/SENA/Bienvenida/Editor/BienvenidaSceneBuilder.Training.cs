using System.Linq;
using Autohand;
using Autohand.Demo;
using Sena.EditorTools;
using Sena.Interaction;
using Sena.Runtime;
using UnityEditor;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using static Sena.EditorTools.UiKit;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Bienvenida.Editor
{
    /// <summary>Entrenamiento cero: una mesa neutra con todos los objetos a la vista y siete gestos. No aparece nada de ningún técnico.</summary>
    public static partial class BienvenidaSceneBuilder
    {
        private const float Top = 0.75f;
        // Dos filas, como en el storyboard: atrás cubo, botón y perilla; adelante mancha y pieza.
        private const float Back = 0.58f;
        private const float Front = 0.385f;
        private const string Markers = "Assets/SENA/UI/SENA_OV_Atlas_UI_v1/02_Comun/marcadores/png/";

        private static Transform _table;

        private static Material Gray => Paint("Gris", "#71858F");
        private static Material Dark => Paint("Oscuro", "#233B48");
        private static Material Green => Paint("Verde", "#39A900");
        private static Material Yellow => Paint("Amarillo", "#FDC300");

        private static Practice[] BuildPractices(Transform root)
        {
            _table = BuildTable(root);
            return new Practice[]
            {
                BuildButton(root), BuildCube(root), BuildKnob(root), BuildTrigger(root), BuildFit(root), BuildRub(root), BuildMove(root)
            };
        }

        private static Transform BuildTable(Transform root)
        {
            // Los tonos medios descansan la vista dentro del visor.
            Transform top = Node(root, "Mesa y objetos", Vector3.zero);
            Transform table = Node(top, "Mesa", new Vector3(0f, 0f, 0.6f));
            Shape(table, "Tablero", PrimitiveType.Cube, new Vector3(0f, Top - 0.02f, 0f), new Vector3(1.3f, 0.04f, 0.66f), Paint("Mesa", "#A3B1B8"), default, true);
            Shape(table, "Canto", PrimitiveType.Cube, new Vector3(0f, Top - 0.055f, 0f), new Vector3(1.24f, 0.03f, 0.6f), Green);
            foreach (float x in new[] { -0.55f, 0.55f })
                Shape(table, "Pata", PrimitiveType.Cube, new Vector3(x, (Top - 0.07f) / 2f, 0f), new Vector3(0.06f, Top - 0.07f, 0.5f), Gray);
            return top;
        }

        /// <summary>content queda siempre sobre la mesa; aids solo aparece cuando llega el turno de la práctica.</summary>
        private static T Setup<T>(Transform root, string name, out Transform content, out Transform aids) where T : Practice
        {
            content = Node(_table, name, Vector3.zero);
            Transform node = Node(root, name, Vector3.zero);
            aids = Node(node, "Ayudas", Vector3.zero);
            T practice = node.gameObject.AddComponent<T>();
            Set(practice, "aids", new[] { aids.gameObject });
            return practice;
        }

        private static ButtonPractice BuildButton(Transform root)
        {
            ButtonPractice practice = Setup<ButtonPractice>(root, "1 Senalar", out _, out Transform aids);
            RectTransform canvas = Canvas(aids, "Boton flotante", new Vector3(0f, 1.02f, 1.2f), new Vector2(440, 130));
            Set(practice, "button", Button(canvas, "Presióname", Vector2.zero, new Vector2(400, 112), ButtonStyle.Primary, 42));
            return practice;
        }

        private static PlacePractice BuildCube(Transform root)
        {
            PlacePractice practice = Setup<PlacePractice>(root, "2 Agarrar", out Transform content, out _);
            var start = new Vector3(-0.4f, Top + 0.042f, Back);
            var target = new Vector3(-0.19f, Top + 0.042f, Back);
            ToolItem cube = Solid(content, "Cubo", PrimitiveType.Cube, start, Vector3.one * 0.08f, Paint("Cubo", "#5B6BE0"));
            Decal(content, "Circulo", new Vector3(-0.19f, Top + 0.003f, Back), 0.2f, "CM_anillo_teletransporte_normal");
            Transform slot = Node(content, "Destino", target);
            Set(practice, "item", cube);
            Set(practice, "highlighter", cube.GetComponent<Highlighter>());
            Set(practice, "zone", Zone(content, "Zona", target, new Vector3(0.22f, 0.2f, 0.22f), new[] { cube }, new[] { slot }));
            Set(practice, "guide", Guide(practice, cube, Vector3.up * 0.045f, default, 0.7f,
                (start, default), (start + new Vector3(0.06f, 0.16f, 0f), default), (target + new Vector3(-0.04f, 0.14f, 0f), default), (target, default)));
            return practice;
        }

        private static TurnPractice BuildKnob(Transform root)
        {
            const float KnobX = 0.31f;
            TurnPractice practice = Setup<TurnPractice>(root, "3 Girar", out Transform content, out _);
            // La consola mira hacia la persona para que el giro salga de la muñeca.
            Transform console = Node(content, "Consola", new Vector3(KnobX, Top + 0.12f, Back + 0.04f), new Vector3(35f, 0f, 0f));
            Shape(content, "Apoyo", PrimitiveType.Cube, new Vector3(KnobX, Top + 0.04f, Back + 0.1f), new Vector3(0.2f, 0.08f, 0.1f), Gray);
            Transform plate = Node(console, "Base", new Vector3(0f, 0f, 0.02f));
            Shape(plate, "Placa", PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.22f, 0.03f), Gray);
            Rigidbody plateBody = plate.gameObject.AddComponent<Rigidbody>();
            plateBody.isKinematic = true;

            Transform knob = Node(console, "Perilla", new Vector3(0f, 0f, -0.035f));
            knob.gameObject.layer = LayerMask.NameToLayer("Grabbable");
            Shape(knob, "Disco", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.11f, 0.025f, 0.11f), Dark, new Vector3(90f, 0f, 0f));
            Shape(knob, "Agarre", PrimitiveType.Cube, new Vector3(0f, 0f, -0.035f), new Vector3(0.028f, 0.11f, 0.035f), Dark);
            BoxCollider box = knob.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -0.015f);
            box.size = new Vector3(0.1f, 0.1f, 0.075f);

            // Misma configuración de las perillas de Auto Hand.
            Rigidbody body = knob.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.angularDamping = 100f;
            HingeJoint hinge = knob.gameObject.AddComponent<HingeJoint>();
            hinge.connectedBody = plateBody;
            hinge.axis = Vector3.forward;
            hinge.anchor = Vector3.zero;
            hinge.useLimits = true;
            hinge.limits = new JointLimits { min = -90f, max = 90f };
            Grabbable grabbable = knob.gameObject.AddComponent<Grabbable>();
            grabbable.parentOnGrab = false;
            grabbable.jointBreakForce = 2000f;

            Set(practice, "knob", grabbable);
            Set(practice, "hinge", hinge);
            Set(practice, "highlighter", Glow(knob.gameObject));
            Shape(knob, "Marca", PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.054f), new Vector3(0.008f, 0.03f, 0.004f), Green);
            Vector3 place = console.localPosition + console.localRotation * new Vector3(0f, 0f, -0.11f);
            Set(practice, "guide", Guide(practice, null, Vector3.zero, new Vector3(-90f, 0f, 0f), 0.9f,
                (place, new Vector3(35f, 0f, 0f)), (place, new Vector3(35f, 0f, -70f))));
            return practice;
        }

        private static HoldTriggerPractice BuildTrigger(Transform root)
        {
            HoldTriggerPractice practice = Setup<HoldTriggerPractice>(root, "4 Sostener", out Transform content, out Transform aids);
            Shape(content, "Base", PrimitiveType.Cylinder, new Vector3(0.06f, Top + 0.012f, Back), new Vector3(0.18f, 0.012f, 0.18f), Gray);
            GameObject cap = Shape(content, "Boton", PrimitiveType.Cylinder, new Vector3(0.06f, Top + 0.042f, Back), new Vector3(0.13f, 0.022f, 0.13f), Paint("Rojo", "#E2483D"));
            RectTransform canvas = Canvas(aids, "Barra", new Vector3(0.06f, 1f, 0.95f), new Vector2(640, 120), default, 0.001f, false);
            Panel(canvas, "CM_pnl_tablero_9s", Vector2.zero, canvas.sizeDelta);
            Panel(canvas, "CM_barra_base_9s", Vector2.zero, new Vector2(520, 40));
            Set(practice, "bar", Fill(canvas, "CM_barra_relleno_9s", Vector2.zero, new Vector2(520, 40), false));
            Set(practice, "cap", cap.transform);
            return practice;
        }

        private static FitPractice BuildFit(Transform root)
        {
            FitPractice practice = Setup<FitPractice>(root, "5 Imitar", out Transform content, out Transform aids);
            var start = new Vector3(0.2f, Top + 0.027f, Front);
            var lying = new Vector3(0f, 0f, 90f);
            var target = new Vector3(0.42f, Top + 0.12f, Front);
            ToolItem piece = Solid(content, "Pieza", PrimitiveType.Cylinder, start, new Vector3(0.05f, 0.08f, 0.05f), Yellow, lying);
            Shape(content, "Soporte", PrimitiveType.Cylinder, new Vector3(0.42f, Top + 0.03f, Front), new Vector3(0.14f, 0.03f, 0.14f), Gray);
            Shape(content, "Hueco", PrimitiveType.Cylinder, new Vector3(0.42f, Top + 0.0605f, Front), new Vector3(0.06f, 0.001f, 0.06f), Dark);
            Transform slot = Node(content, "Destino", target);
            // Un poco más grande que la pieza, para que no parpadeen al encajar.
            Silhouette(piece, Node(aids, "Destino visible", target)).transform.localScale = Vector3.one * 1.04f;
            DropZone socket = Zone(content, "Zona", target, Vector3.one * 0.18f, new[] { piece }, new[] { slot });
            Set(socket, "open", false);
            Set(practice, "piece", piece);
            Set(practice, "highlighter", piece.GetComponent<Highlighter>());
            Set(practice, "socket", socket);
            Set(practice, "slot", slot);
            Set(practice, "guide", Guide(practice, piece, Vector3.right * 0.03f, new Vector3(0f, 0f, -90f), 0.9f,
                (start, lying), (start + new Vector3(0.08f, 0.2f, 0f), lying), (target + Vector3.up * 0.12f, Vector3.zero), (target, Vector3.zero)));
            return practice;
        }

        private static RubPractice BuildRub(Transform root)
        {
            RubPractice practice = Setup<RubPractice>(root, "6 Frotar", out Transform content, out _);
            var start = new Vector3(-0.38f, Top + 0.022f, Front);
            var stain = new Vector3(-0.1f, Top, Front);
            ToolItem sponge = Solid(content, "Esponja", PrimitiveType.Cube, start, new Vector3(0.08f, 0.04f, 0.11f), Yellow);
            Material brown = Paint("Mancha", "#7A5530");
            Vector2[] drops = { new Vector2(-0.09f, 0.02f), new Vector2(0.09f, -0.03f), new Vector2(-0.03f, -0.05f), new Vector2(0.04f, 0.05f), new Vector2(-0.01f, 0f), new Vector2(0.05f, 0f) };
            GameObject[] dirt = drops.Select((p, i) => Shape(content, "Mancha", PrimitiveType.Cylinder, stain + new Vector3(p.x, 0.001f + i * 0.0006f, p.y),
                new Vector3(0.1f + i % 3 * 0.02f, 0.0005f, 0.09f), brown)).ToArray();
            Set(practice, "sponge", sponge);
            Set(practice, "highlighter", sponge.GetComponent<Highlighter>());
            Set(practice, "surface", Rub(content, "Superficie", stain + Vector3.up * 0.05f, new Vector3(0.36f, 0.14f, 0.24f), new[] { sponge }, 1.4f, dirt));
            Vector3 left = stain + new Vector3(-0.09f, 0.025f, 0f);
            Vector3 right = stain + new Vector3(0.11f, 0.025f, 0f);
            Set(practice, "guide", Guide(practice, sponge, Vector3.up * 0.025f, default, 0.45f,
                (start, default), (left, default), (right, default), (left, default), (right, default)));
            return practice;
        }

        private static MovePractice BuildMove(Transform root)
        {
            MovePractice practice = Setup<MovePractice>(root, "7 Desplazarse", out _, out Transform aids);
            // La mesa se retira: deja libre el paso y el anillo se ve también desde una silla.
            Set(practice, "removed", new[] { _table.gameObject });
            var place = new Vector3(0.75f, 0f, 2.1f);
            Transform ring = Node(aids, "Anillo", place);
            Decal(ring, "Marca", Vector3.up * 0.01f, 1f, "CM_anillo_teletransporte_activo");
            BoxCollider area = ring.gameObject.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = Vector3.up * 0.15f;
            area.size = new Vector3(1.1f, 0.3f, 1.1f);
            TeleportPoint point = ring.gameObject.AddComponent<TeleportPoint>();
            // El destino va fuera de las ayudas: la persona sigue allí cuando el anillo desaparece.
            point.teleportPoint = Node(practice.transform, "Llegada", place);
            point.alwaysShow = true;
            point.matchDirection = false;

            Teleporter teleporter = _player.handRight.GetComponentInChildren<Teleporter>(true);
            teleporter.onlyUseTeleportPoints = true;
            teleporter.preventCapsuleOverlap = false;
            // La palanca la maneja la práctica; el enlace original exige hundirla.
            teleporter.GetComponent<OpenXRTeleporterLink>().enabled = false;
            Set(practice, "player", _rig);
            Set(practice, "teleporter", teleporter);
            Set(practice, "ring", point);
            Set(practice, "panelSpotAfter", Node(practice.transform, "Paneles", place + Vector3.forward * 1.45f));
            return practice;
        }

        /// <summary>Color plano que se actualiza al reconstruir la escena.</summary>
        private static Material Paint(string name, string html)
        {
            Material material = Color(name, html);
            material.SetColor("_BaseColor", Html(html));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Objeto simple que se puede tomar.</summary>
        private static ToolItem Solid(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Material material, Vector3 euler = default)
        {
            Transform node = Node(parent, name, Vector3.zero);
            Shape(node, "Modelo", type, Vector3.zero, size, material);
            ToolItem item = Item(node, name);
            node.localPosition = position;
            node.localEulerAngles = euler;
            return item;
        }

        private static void Decal(Transform parent, string name, Vector3 position, float size, string texture)
        {
            Material material = Mat(texture, "Universal Render Pipeline/Unlit", UnityEngine.Color.white, true);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Markers}{texture}.png"));
            EditorUtility.SetDirty(material);
            Shape(parent, name, PrimitiveType.Quad, position, Vector3.one * size, material, new Vector3(90f, 0f, 0f));
        }

        /// <summary>Mano cian, con una copia del objeto si lo hay, que recorre los puntos indicados.</summary>
        private static GuideMotion Guide(Practice practice, ToolItem item, Vector3 palm, Vector3 handEuler, float seconds, params (Vector3 position, Vector3 euler)[] path)
        {
            Transform root = Node(practice.transform, "Guia", Vector3.zero);
            Transform visual = Node(root, "Silueta", path[0].position, path[0].euler);
            if (item != null) Silhouette(item, visual);
            Transform hand = Node(visual, "Mano", palm, handEuler);
            hand.gameObject.AddComponent<MeshFilter>().sharedMesh = BienvenidaMeshes.Hand(_player.handRight);
            MeshRenderer renderer = hand.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Ghost;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GuideMotion guide = root.gameObject.AddComponent<GuideMotion>();
            Set(guide, "visual", visual.gameObject);
            Set(guide, "points", path.Select((p, i) => Node(root, $"Punto {i + 1}", p.position, p.euler)).ToArray());
            Set(guide, "secondsPerPoint", seconds);
            return guide;
        }
    }
}
