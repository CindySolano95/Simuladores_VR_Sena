using System.Linq;
using Sena.EditorTools;
using Sena.Interaction;
using UnityEngine;
using static Sena.EditorTools.SceneKit;
using static Sena.EditorTools.SerializedFields;
using Highlighter = Sena.Interaction.Highlighter;

namespace Sena.Modulo.Ambiental.Editor
{
    /// <summary>
    /// Tapas que se quitan de verdad. Si el modelo ya trae la tapa aparte, se usa esa; si viene pegada, se parte por su
    /// altura en dos mallas propias. El modelo del diseñador no se toca: las piezas partidas se guardan en lo generado.
    /// </summary>
    public static partial class AmbientalSceneBuilder
    {
        // Dónde empieza cada tapa, como fracción de la altura del modelo: el corte cae en el hueco entre cuerpo y tapa.
        private const float BottleCut = 0.84f, CoolerCut = 0.6f;
        // El forro va un poco adentro de las paredes, y su borde cierra arriba hasta ellas: así la nevera se ve con grosor.
        private const float CoolerWall = 0.012f, CoolerFloor = 0.02f;
        // La cara de abajo de la tapa de la nevera, que el modelo no trae: una placa delgada, apenas más chica que la tapa.
        private const float LidUnderside = 0.006f, LidInset = 0.004f;
        // La nevera que ya es hueca: lo que se guarda adentro se aparta de sus paredes y de su fondo.
        private const float ModelWall = 0.025f, ModelFloor = 0.03f;

        /// <summary>Una pieza que el modelo trae aparte, por el final de su nombre (la tapa, el agua), o ninguna.</summary>
        private static GameObject ModelPart(Transform node, string suffix)
        {
            MeshFilter part = node.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.EndsWith(suffix));
            return part != null ? part.gameObject : null;
        }

        /// <summary>
        /// Parte la copia de un modelo por una fracción de su altura. El modelo se queda con la parte de abajo y la de arriba
        /// pasa a una pieza hija suya, en el mismo sitio y con el mismo material: no es otra pieza del diseñador.
        /// </summary>
        private static GameObject SplitTop(Transform node, string name, float fraction)
        {
            MeshFilter source = node.GetComponentsInChildren<MeshFilter>(true).Single();
            Quaternion orientation = Quaternion.Inverse(node.rotation) * source.transform.rotation;
            (Mesh below, Mesh above) = MeshKit.ByHeight(source.sharedMesh, orientation, fraction);
            string folder = Output + "/Mallas/";
            source.sharedMesh = MeshKit.Save(below, folder + name + " cuerpo.asset");

            var top = new GameObject("Tapa");
            top.layer = source.gameObject.layer;
            top.transform.SetParent(source.transform, false);
            top.AddComponent<MeshFilter>().sharedMesh = MeshKit.Save(above, folder + name + " tapa.asset");
            MeshRenderer original = source.GetComponent<MeshRenderer>();
            MeshRenderer renderer = top.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = original.sharedMaterials;
            renderer.shadowCastingMode = original.shadowCastingMode;
            return top;
        }

        /// <summary>
        /// La tapa de la nevera, sobre una bisagra en el borde que no mira a la persona: al abrirse sube por delante y se va
        /// hacia atrás. Devuelve el espacio de adentro en los ejes de la nevera. Los contornos ya hechos pasan a incluir la tapa.
        /// </summary>
        private static HingedLid CoolerLid(ToolItem cooler, out Bounds inside)
        {
            Transform node = cooler.transform;
            // La persona está en el origen del contenido. El frente es el lado de la caja que más la mira.
            Vector3 toPlayer = node.InverseTransformDirection(Vector3.ProjectOnPlane(node.parent.position - node.position, Vector3.up));
            Vector3 front = Side(toPlayer);
            Vector3 back = -front;
            GameObject modeled = ModelPart(node, "_Tapa");
            if (modeled != null) TurnHingeBack(cooler, modeled, back);
            GameObject top = modeled != null ? modeled : SplitTop(node, "Nevera de icopor", CoolerCut);
            Bounds lid = MeshBounds(top.GetComponent<MeshFilter>(), node);
            Bounds body = MeshBounds(node.GetComponentsInChildren<MeshFilter>(true).Single(f => f.gameObject != top), node);

            // La tapa del modelo gira donde el diseñador puso su bisagra; la partida, en su borde de atrás.
            Vector3 hingePlace = modeled != null ? node.InverseTransformPoint(top.transform.position)
                : new Vector3(lid.center.x, lid.min.y, lid.center.z) + Vector3.Scale(back, lid.extents);
            // La bisagra cerrada no tiene giro propio y su frente es +Z: la orienta el nodo de afuera.
            Transform frame = Node(node, "Bisagra de la tapa", hingePlace);
            frame.localRotation = Quaternion.LookRotation(front, Vector3.up);
            Transform hinge = Node(frame, "Giro de la tapa", Vector3.zero);
            top.transform.SetParent(hinge, true);
            HingedLid hinged = hinge.gameObject.AddComponent<HingedLid>();
            if (modeled == null) Underside(node, hinge, lid);

            foreach (Highlighter glow in node.GetComponents<Highlighter>())
                Set(glow, "targets", node.GetComponentsInChildren<MeshFilter>(true));
            inside = modeled != null ? Hollow(body, lid.min.y) : Liner(node, body, lid.min.y);
            return hinged;
        }

        /// <summary>El lado de la caja (derecha, izquierda, adelante o atrás) que más se acerca a una dirección.</summary>
        private static Vector3 Side(Vector3 direction) =>
            new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }.OrderByDescending(d => Vector3.Dot(d, direction)).First();

        /// <summary>La nevera que trae su tapa también trae su bisagra, en un borde fijo: se gira el modelo para que ese borde quede atrás.</summary>
        private static void TurnHingeBack(ToolItem cooler, GameObject top, Vector3 back)
        {
            Transform node = cooler.transform;
            Bounds lid = MeshBounds(top.GetComponent<MeshFilter>(), node);
            Vector3 hingeSide = Side(node.InverseTransformPoint(top.transform.position) - lid.center);
            TurnModel(cooler, Vector3.SignedAngle(hingeSide, back, Vector3.up));
        }

        /// <summary>El hueco de la nevera que ya es hueca, del fondo hasta la tapa, apartado de las paredes.</summary>
        private static Bounds Hollow(Bounds body, float rimHeight)
        {
            float bottom = body.min.y + ModelFloor;
            var size = new Vector3(body.size.x - 2f * ModelWall, rimHeight - bottom, body.size.z - 2f * ModelWall);
            return new Bounds(new Vector3(body.center.x, bottom + size.y / 2f, body.center.z), size);
        }

        /// <summary>El modelo no trae la cara de abajo de la tapa: abierta se vería hueca. Va una placa que gira con ella.</summary>
        private static void Underside(Transform node, Transform hinge, Bounds lid)
        {
            Vector3 center = new Vector3(lid.center.x, lid.min.y + 0.001f + LidUnderside / 2f, lid.center.z);
            Vector3 span = hinge.InverseTransformVector(node.TransformVector(lid.size));
            var size = new Vector3(Mathf.Abs(span.x) - 2f * LidInset, LidUnderside, Mathf.Abs(span.z) - 2f * LidInset);
            Shape(hinge, "Cara interior de la tapa", PrimitiveType.Cube, hinge.InverseTransformPoint(node.TransformPoint(center)), size,
                Color("Interior de la nevera", "#ECEAE4"));
        }

        /// <summary>Forro del interior, de la base hasta la tapa, con su borde hasta las paredes del modelo. Devuelve su espacio.</summary>
        private static Bounds Liner(Transform node, Bounds body, float rimHeight)
        {
            float bottom = body.min.y + CoolerFloor;
            var size = new Vector3(body.size.x - 2f * CoolerWall, rimHeight - bottom, body.size.z - 2f * CoolerWall);
            Transform liner = Node(node, "Forro", new Vector3(body.center.x, bottom, body.center.z));
            liner.gameObject.layer = node.gameObject.layer;
            liner.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshKit.Save(MeshKit.OpenBoxLiner(size, CoolerWall), Output + "/Mallas/Nevera de icopor forro.asset");
            MeshRenderer renderer = liner.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Color("Interior de la nevera", "#ECEAE4");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Bounds(liner.localPosition + Vector3.up * size.y / 2f, size);
        }

        /// <summary>La caja exacta de una malla vista desde otro objeto: con sus vértices, no con la caja del renderizado.</summary>
        private static Bounds MeshBounds(MeshFilter filter, Transform frame)
        {
            Matrix4x4 toFrame = frame.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Vector3[] points = filter.sharedMesh.vertices.Select(v => toFrame.MultiplyPoint3x4(v)).ToArray();
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 point in points) bounds.Encapsulate(point);
            return bounds;
        }
    }
}
