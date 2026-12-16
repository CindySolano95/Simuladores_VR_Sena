using System.Collections.Generic;
using Sena.EditorTools;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Valores iniciales del contrato de arte, en metros. El frente de cada modelo fijo es +Z; en las herramientas,
    /// +Z va hacia la punta. Solo se usan para crear lo que falte en el contrato.
    /// </summary>
    internal static class DieselArtDefaults
    {
        // Hacia dónde apunta el eje Y del anclaje.
        private static readonly Vector3 Up = Vector3.zero;
        private static readonly Vector3 Front = new Vector3(90f, 0f, 0f);

        public static IEnumerable<ModelSpec> All()
        {
            // Comunes
            yield return Model("motor_diesel", 0.8f, 0.75f, 0.7f,
                At("ANC_ZONA_POLEAS", 0.3f, 0.35f, 0.35f, Front), At("ANC_ZONA_ESCAPE", -0.3f, 0.42f, 0.35f, Front),
                At("ANC_ZONA_INYECTORES", 0f, 0.55f, 0.36f, Front),
                At("ANC_INSP_01", 0.2f, 0.64f, 0.34f, Front), At("ANC_INSP_02", 0f, 0.64f, 0.34f, Front), At("ANC_INSP_03", -0.2f, 0.64f, 0.34f, Front),
                At("SLOT_TAPON_SCHRADER", 0f, 0.55f, 0.385f, Front), At("SLOT_ACOPLE", 0f, 0.55f, 0.385f, Front),
                At("ANC_VFX_GOTEO", 0f, 0.53f, 0.39f, Up));
            yield return Model("carro_herramientas", 0.75f, 0.85f, 0.45f,
                At("ANC_ZONA_CARGA", 0f, 0.85f, 0f, Up),
                At("SLOT_HERR_01", -0.25f, 0.852f, 0.1f, Up), At("SLOT_HERR_02", 0f, 0.852f, 0.1f, Up), At("SLOT_HERR_03", 0.25f, 0.852f, 0.1f, Up),
                At("SLOT_HERR_04", -0.25f, 0.852f, -0.1f, Up), At("SLOT_HERR_05", 0f, 0.852f, -0.1f, Up), At("SLOT_HERR_06", 0.25f, 0.852f, -0.1f, Up));
            yield return Model("manual_servicio", 0.21f, 0.03f, 0.28f);
            yield return Model("escaner_obd2", 0.12f, 0.04f, 0.22f, At("ANC_PANTALLA", 0f, 0.041f, 0.04f, Up), At("ANC_CABLE", 0f, 0.02f, 0.11f, Front));
            yield return Model("mesa_taller", 1.6f, 0.9f, 0.8f);

            // Tarea 1
            yield return Model("torquimetro_danado", 0.05f, 0.05f, 0.45f);
            yield return Model("calibrador_galgas", 0.03f, 0.02f, 0.11f);
            yield return Model("overol", 0.35f, 0.1f, 0.3f);
            yield return Model("gafas_seguridad", 0.15f, 0.05f, 0.17f);
            yield return Model("guantes_nitrilo", 0.12f, 0.03f, 0.25f);
            yield return Model("limpiador_frenos", 0.07f, 0.25f, 0.07f);
            yield return Model("juego_llaves_mm", 0.3f, 0.03f, 0.2f);
            yield return Model("botas_seguridad", 0.3f, 0.3f, 0.3f);
            yield return Model("reloj_pulsera", 0.045f, 0.012f, 0.045f);
            yield return Model("anillo", 0.022f, 0.006f, 0.022f);
            yield return Model("bandeja_personal", 0.25f, 0.04f, 0.18f, At("ANC_ZONA_DEPOSITO", 0f, 0.02f, 0f, Up), At("ANC_ROTULO", 0f, 0.03f, 0.091f, Front));
            yield return Model("estante_inflamables", 0.6f, 1f, 0.35f, At("ANC_ZONA_DEPOSITO", 0f, 0.72f, 0.05f, Up), At("ANC_ROTULO", 0f, 0.95f, 0.176f, Front));
            yield return Model("amoladora", 0.4f, 0.3f, 0.25f, At("ANC_VFX_CHISPAS", -0.16f, 0.17f, 0.1f, Front));

            // Tarea 2
            yield return Model("banco_pruebas", 1.2f, 0.7f, 0.8f, At("SLOT_MOTOR", 0f, 0.7f, 0f, Up), At("SLOT_PUERTO_OBD2", -0.5f, 0.7f, 0.33f, Up));
            yield return Model("tapon_schrader", 0.012f, 0.015f, 0.012f);
            yield return Model("manometro_combustible", 0.08f, 0.08f, 0.05f);
            yield return Model("acople_manometro", 0.03f, 0.03f, 0.08f, At("TIP", 0f, 0.015f, 0.08f, Front), At("ANC_EJE_ROSCA", 0f, 0.015f, 0.05f, -Front), At("PZ_rosca_seguridad", 0f, 0.015f, 0.05f, -Front));
            yield return Model("conector_obd2", 0.045f, 0.02f, 0.06f, At("TIP", 0f, 0.01f, 0.06f, Front), At("ANC_CABLE", 0f, 0.01f, 0f, -Front));
            yield return Model("puerto_obd2", 0.05f, 0.025f, 0.03f, At("SLOT_CONECTOR", 0f, 0.0125f, 0.03f, Front));
            yield return Model("estante_limpieza", 0.8f, 1.2f, 0.4f, At("SLOT_MANOMETRO", 0f, 1.01f, 0.08f, Up));

            // Entorno
            yield return Model("piso_bahia", 8f, 0.02f, 8f);
            yield return Model("nave", 8f, 3.2f, 8f);
            yield return Model("vehiculo_diesel", 2f, 2f, 4.4f);
            yield return Model("estanteria", 1.4f, 1.9f, 0.45f);
            yield return Model("panel_herramientas", 1.8f, 1f, 0.06f);
            yield return Model("compresor", 0.9f, 0.8f, 0.45f);
            yield return Model("extintor", 0.18f, 0.55f, 0.18f);
        }

        private static ModelSpec Model(string id, float width, float height, float depth, params AnchorSpec[] anchors) =>
            new ModelSpec { file = DieselArtContract.FileOf(id), placeholderSize = new Vector3(width, height, depth), anchors = anchors };

        private static AnchorSpec At(string name, float x, float y, float z, Vector3 euler) =>
            new AnchorSpec { name = name, position = new Vector3(x, y, z), euler = euler };
    }
}
