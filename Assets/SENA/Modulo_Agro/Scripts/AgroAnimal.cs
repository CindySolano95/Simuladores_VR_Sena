using UnityEngine;

namespace SenaAgro
{
    /// Comportamiento sencillo de los animales y del trabajador de la finca.
    public class AgroAnimal : MonoBehaviour
    {
        public string kind; public Animator animator;
        [Header("Recorrido (perro y trabajador)")] public bool walk; public Vector3 a, b; public float speed = 1f; public float pause = 4f;
        float next; bool toB = true; float wait;

        void Start()
        {
            next = Time.time + Random.Range(12f, 22f);
            if (walk) { transform.position = new Vector3(a.x, transform.position.y, a.z); Face(b - a, true); }
            if (animator) animator.Update(Random.Range(0f, 2f));
        }

        public void Startle(float delay) { next = Time.time + delay; }

        void Face(Vector3 dir, bool instant)
        {
            dir.y = 0; if (dir.sqrMagnitude < 1e-4f) return;
            // el modelo viene mirando hacia -X del mundo (dirección inicial de marcha de A a B)
            var q = Quaternion.FromToRotation(Vector3.left, dir.normalized);
            transform.rotation = instant ? q : Quaternion.RotateTowards(transform.rotation, q, 140f * Time.deltaTime);
        }

        void Update()
        {
            if (kind == "Ternero_Activo" && animator && Time.time > next)
            {
                animator.SetTrigger("Sobresalto"); next = Time.time + Random.Range(14f, 24f);
            }
            if (!walk) return;
            var target = toB ? b : a; target.y = transform.position.y;
            if (wait > 0)
            {
                wait -= Time.deltaTime; Face(target - transform.position, false);
                if (wait <= 0 && animator) { animator.SetBool("Camina", true); animator.speed = 1; }
                return;
            }
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            Face(target - transform.position, false);
            if ((transform.position - target).sqrMagnitude < 0.01f)
            {
                toB = !toB; wait = kind == "Perro_Finca" ? pause : 1.2f;
                if (animator) { if (kind == "Perro_Finca") animator.SetBool("Camina", false); else animator.speed = 0.0f; }
            }
        }
    }
}
