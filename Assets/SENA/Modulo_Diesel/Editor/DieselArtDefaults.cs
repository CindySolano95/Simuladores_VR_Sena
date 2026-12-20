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
        private static readonly Vector3 Turned = new Vector3(0f, 180f, 0f);

        public static IEnumerable<ModelSpec> All()
        {
            // Comunes
            yield return Model("motor_diesel", 0.8f, 0.61f, 0.6f,
                At("ANC_ZONA_POLEAS", 0.3f, 0.33f, 0.35f, Front), At("ANC_ZONA_ESCAPE", -0.3f, 0.36f, 0.37f, Front),
                At("ANC_ZONA_INYECTORES", 0f, 0.5f, 0.27f, Front),
                At("ANC_INSP_01", 0.2f, 0.6f, 0.25f, Front), At("ANC_INSP_02", 0f, 0.6f, 0.25f, Front), At("ANC_INSP_03", -0.2f, 0.6f, 0.25f, Front),
                At("SLOT_TAPON_SCHRADER", 0f, 0.5f, 0.295f, Front), At("SLOT_ACOPLE", 0f, 0.5f, 0.295f, Front),
                At("ANC_VFX_GOTEO", 0f, 0.48f, 0.3f, Up),
                At("SLOT_TAPA_VALVULAS", 0f, 0.61f, 0f, Up),
                At("SLOT_PERNO_01", 0.19f, 0.69f, 0.07f, Up), At("SLOT_PERNO_02", 0.065f, 0.69f, 0.07f, Up),
                At("SLOT_PERNO_03", -0.065f, 0.69f, 0.07f, Up), At("SLOT_PERNO_04", -0.19f, 0.69f, 0.07f, Up),
                At("SLOT_PERNO_05", 0.19f, 0.69f, -0.07f, Up), At("SLOT_PERNO_06", 0.065f, 0.69f, -0.07f, Up),
                At("SLOT_PERNO_07", -0.065f, 0.69f, -0.07f, Up), At("SLOT_PERNO_08", -0.19f, 0.69f, -0.07f, Up),
                At("SLOT_OLVIDO", 0.02f, 0.677f, 0f, new Vector3(0f, 90f, 0f)));
            yield return Model("carro_herramientas", 0.89f, 0.9f, 0.6f,
                At("ANC_ZONA_CARGA", 0f, 0.9f, 0f, Up),
                At("SLOT_HERR_01", -0.25f, 0.9f, 0.13f, Up), At("SLOT_HERR_02", 0f, 0.9f, 0.13f, Up), At("SLOT_HERR_03", 0.25f, 0.9f, 0.13f, Up),
                At("SLOT_HERR_04", -0.25f, 0.9f, -0.13f, Up), At("SLOT_HERR_05", 0f, 0.9f, -0.13f, Up), At("SLOT_HERR_06", 0.25f, 0.9f, -0.13f, Up));
            yield return Model("manual_servicio", 0.21f, 0.03f, 0.28f);
            yield return Model("escaner_obd2", 0.12f, 0.04f, 0.22f, At("ANC_PANTALLA", 0f, 0.041f, 0.054f, Up), At("ANC_CABLE", 0f, 0.02f, 0.11f, Front));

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
            yield return Model("bandeja_personal", 0.3f, 0.02f, 0.23f, At("ANC_ZONA_DEPOSITO", 0f, 0.008f, 0f, Up), At("ANC_ROTULO", 0f, 0.03f, 0.12f, Front));
            yield return Model("estante_inflamables", 0.43f, 1.8f, 0.49f, At("ANC_ZONA_DEPOSITO", 0f, 1.06f, 0.05f, Up), At("ANC_ROTULO", 0f, 1.42f, 0.25f, Front));
            yield return Model("amoladora", 0.4f, 0.3f, 0.25f, At("ANC_VFX_CHISPAS", -0.16f, 0.17f, 0.1f, Front));

            // Tarea 2
            yield return Model("banco_pruebas", 1f, 0.75f, 0.58f, At("SLOT_MOTOR", 0f, 0.75f, 0f, Up), At("SLOT_PUERTO_OBD2", -0.3f, 0.705f, 0.29f, Up));
            yield return Model("tapon_schrader", 0.012f, 0.015f, 0.012f);
            yield return Model("manometro_combustible", 0.08f, 0.08f, 0.05f);
            yield return Model("acople_manometro", 0.07f, 0.07f, 0.17f, At("TIP", 0f, 0.035f, 0.08f, Front), At("ANC_EJE_ROSCA", 0f, 0.035f, -0.075f, -Front), At("PZ_rosca_seguridad", 0f, 0.035f, -0.075f, -Front));
            yield return Model("conector_obd2", 0.045f, 0.02f, 0.06f, At("TIP", 0f, 0.01f, 0.06f, Front), At("ANC_CABLE", 0f, 0.01f, 0f, -Front));
            yield return Model("puerto_obd2", 0.05f, 0.025f, 0.03f, At("SLOT_CONECTOR", 0f, 0.0125f, 0.03f, Front));
            yield return Model("estante_limpieza", 0.43f, 1.8f, 0.49f, At("SLOT_MANOMETRO", 0f, 1.06f, 0.05f, Up));

            // Tarea 3. En las llaves, el eje Y de la punta es el del perno.
            yield return Model("banco_bajo", 1f, 0.4f, 0.58f, At("SLOT_MOTOR", 0f, 0.4f, 0f, Up));
            yield return Model("llave_mm", 0.034f, 0.008f, 0.2f, At("TIP", 0f, 0.004f, 0.088f, Up));
            yield return Model("llave_pulgadas", 0.034f, 0.008f, 0.2f, At("TIP", 0f, 0.004f, 0.088f, Up));
            yield return Model("pano_taller", 0.2f, 0.01f, 0.16f, At("TIP", 0f, 0f, 0f, Up));
            yield return Model("pistola_aire", 0.04f, 0.15f, 0.2f, At("TIP", 0f, 0.13f, 0.12f, Front));
            yield return Model("tapa_valvulas", 0.5f, 0.07f, 0.2f);
            yield return Model("junta_tapa", 0.52f, 0.003f, 0.18f, At("PZ_marca_desgaste", -0.17f, 0.002f, 0.075f, Up));
            yield return Model("perno_tapa", 0.018f, 0.035f, 0.018f);
            yield return Model("bandeja_piezas", 0.6f, 0.065f, 0.31f,
                At("SLOT_PIEZA", 0f, 0.012f, -0.03f, Up), At("PZ_tapa_bandeja", 0f, 0.085f, -0.155f, Up),
                At("SLOT_PERNO_01", 0.21f, 0.02f, 0.105f, Up), At("SLOT_PERNO_02", 0.15f, 0.02f, 0.105f, Up),
                At("SLOT_PERNO_03", 0.09f, 0.02f, 0.105f, Up), At("SLOT_PERNO_04", 0.03f, 0.02f, 0.105f, Up),
                At("SLOT_PERNO_05", -0.03f, 0.02f, 0.105f, Up), At("SLOT_PERNO_06", -0.09f, 0.02f, 0.105f, Up),
                At("SLOT_PERNO_07", -0.15f, 0.02f, 0.105f, Up), At("SLOT_PERNO_08", -0.21f, 0.02f, 0.105f, Up));

            // Tarea 4
            yield return Model("sonda_emisiones", 0.08f, 0.05f, 0.4f, At("TIP", 0f, 0.02f, 0.2f, Front), At("ANC_CABLE", 0f, 0.02f, -0.2f, -Front));
            yield return Model("tubo_escape", 0.08f, 0.08f, 0.3f, At("SLOT_SONDA", 0f, 0.04f, 0.22f, Front), At("ANC_VFX_HUMO", 0f, 0.04f, 0.3f, Up));
            yield return Model("monitor_emisiones", 0.68f, 0.45f, 0.06f, At("ANC_PANTALLA", 0f, 0.225f, 0.031f, Front), At("ANC_CABLE", 0f, 0.02f, 0f, -Front));
            yield return Model("soporte_analizador", 0.6f, 1.2f, 0.4f, At("SLOT_MONITOR", 0f, 1.2f, 0.16f, Up));

            // Tarea 5. En los lugares de guardado, el objeto queda derecho para quien está al frente.
            yield return Model("micrometro", 0.13f, 0.02f, 0.05f);
            yield return Model("pano_microfibra", 0.15f, 0.01f, 0.15f, At("TIP", 0f, 0f, 0f, Up));
            yield return Model("estuche_micrometro", 0.22f, 0.12f, 0.18f, At("SLOT_MICROMETRO", 0f, 0.024f, 0.03f, Turned));
            yield return Model("base_carga_escaner", 0.15f, 0.12f, 0.12f, At("SLOT_ESCANER", 0f, 0.128f, -0.028f, new Vector3(-70f, 180f, 0f)));
            yield return Model("caja_desechos", 0.42f, 1f, 0.38f, At("ANC_ZONA_DEPOSITO", 0f, 0.5f, 0.02f, Up), At("ANC_ROTULO", 0f, 1.06f, -0.1f, Up));
            yield return Model("escritorio_cajon", 1.2f, 0.75f, 0.6f, At("PZ_cajon", 0f, 0.6f, 0.3f, Up), At("SLOT_MANUAL", 0f, 0.612f, 0.43f, Turned));
            yield return Model("tableta", 0.18f, 0.01f, 0.25f, At("ANC_PANTALLA", 0f, 0.007f, 0f, Up));
        }

        private static ModelSpec Model(string id, float width, float height, float depth, params AnchorSpec[] anchors) =>
            new ModelSpec { file = DieselArtContract.FileOf(id), placeholderSize = new Vector3(width, height, depth), anchors = anchors };

        private static AnchorSpec At(string name, float x, float y, float z, Vector3 euler) =>
            new AnchorSpec { name = name, position = new Vector3(x, y, z), euler = euler };
    }
}
