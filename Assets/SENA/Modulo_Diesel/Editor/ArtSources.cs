using System.Collections.Generic;
using UnityEngine;

namespace Sena.Modulo.Diesel.Editor
{
    /// <summary>
    /// Modelos entregados que usa cada pieza del contrato. Para cambiar un modelo basta con cambiar su renglón.
    /// Si un prefab se arma a mano, se quita de aquí y deja de generarse.
    /// </summary>
    internal static class ArtSources
    {
        private const string Scanner = "assets 3d/Escáner de diagnóstico OBD/Escáner de diagnóstico OBD.fbx";
        private const string Glove = "assets 3d/gloves/glove 1.fbx";
        private const string Boot = "assets 3d/botas/zapatos de seguridad.fbx";
        private const string Cabinet = "WorkShop/interior parts/cupboard3/cupboard3.FBX";

        private const string Wrenches = "assets 3d/Combination wrench set/Combination Wrench.fbx";
        private const string Lift = "WorkShop/interior parts/truck/truck.FBX";
        private const string Engine = "Motor diesel/motor diesel.fbx";
        // Medidas en el archivo del motor: su lado más largo y el de cada pieza que se usa suelta.
        private const float EngineLongest = 0.615f, CoverLongest = 0.404f, BoltLongest = 0.016f, GasketLongest = 0.398f;
        // El motor mide 0,8 m de largo; sus piezas sueltas conservan la misma escala.
        private const float EngineScale = 0.8f / EngineLongest;
        // El múltiple de escape (+X del archivo) queda hacia la persona y el riel de inyección, arriba.
        private static readonly Vector3 EngineFront = Vector3.right;

        private static readonly Dictionary<string, ArtPiece[]> Table = new Dictionary<string, ArtPiece[]>
        {
            ["motor_diesel"] = One(new ArtPiece(Engine, EngineLongest * EngineScale) { Front = EngineFront }),
            ["carro_herramientas"] = One(new ArtPiece("assets 3d/Tool car/Tool cart.fbx", 0.9f) { Front = Vector3.back }),
            ["escaner_obd2"] = One(new ArtPiece(Scanner, 0.22f) { Front = Vector3.up, Top = Vector3.forward, Parts = new[] { "Escáner_de_diagnóstico_OBD" } }),

            ["torquimetro_danado"] = One(new ArtPiece("assets 3d/Torque wrench/Torque wrench.fbx", 0.42f) { Front = Vector3.up, Top = Vector3.back }),
            ["calibrador_galgas"] = One(new ArtPiece("assets 3d/Feeler gauge_/Feeler gauge.fbx", 0.18f)),
            ["overol"] = One(new ArtPiece("assets 3d/Overalls/Overalls.fbx", 0.76f) { Front = Vector3.right, Top = Vector3.forward, Flatten = 0.45f }),
            ["gafas_seguridad"] = One(new ArtPiece("assets 3d/gafas de seguridad/gafdas de seguridad.fbx", 0.15f)),
            ["guantes_nitrilo"] = new[]
            {
                new ArtPiece(Glove, 0.19f) { Front = Vector3.down, Top = Vector3.forward, Position = new Vector3(0.055f, 0f, 0f) },
                new ArtPiece(Glove, 0.19f) { Front = Vector3.down, Top = Vector3.forward, Position = new Vector3(-0.055f, 0f, 0f), Mirror = true }
            },
            ["limpiador_frenos"] = One(new ArtPiece("assets 3d/Limpiador de frenos/limpiador.fbx", 0.25f) { Front = Vector3.left }),
            ["juego_llaves_mm"] = One(new ArtPiece(Wrenches, 0.24f)),
            ["botas_seguridad"] = new[]
            {
                new ArtPiece(Boot, 0.3f) { Front = Vector3.left, Position = new Vector3(0.075f, 0f, 0f) },
                new ArtPiece(Boot, 0.3f) { Front = Vector3.left, Position = new Vector3(-0.075f, 0f, 0f), Mirror = true }
            },
            ["reloj_pulsera"] = One(new ArtPiece("assets 3d/reloj/DigitalWristwatch.fbx", 0.075f) { Front = Vector3.up, Top = Vector3.left }),
            ["anillo"] = One(new ArtPiece("assets 3d/ring/Gold_Band_Ring_FBX.fbx", 0.024f)),
            ["bandeja_personal"] = One(new ArtPiece("assets 3d/Bandeja para objetos/model.fbx", 0.3f) { Front = Vector3.right }),
            ["estante_inflamables"] = One(new ArtPiece(Cabinet, 1.8f) { Front = Vector3.right }),

            ["banco_pruebas"] = One(new ArtPiece(Lift, 1f)),
            ["tapon_schrader"] = One(new ArtPiece("assets 3d/Schrader valve/Schrader-ventiel.fbx", 0.024f) { Front = Vector3.up, Top = Vector3.forward, Parts = new[] { "Mesh" } }),
            ["manometro_combustible"] = One(new ArtPiece("assets 3d/Manometr/Manometr.fbx", 0.11f) { Front = Vector3.right, Parts = new[] { "precion", "Plane" } }),
            ["conector_obd2"] = One(new ArtPiece(Scanner, 0.07f) { Front = new Vector3(0.26f, -0.13f, 0.96f), Position = new Vector3(0f, 0f, 0.03f), Parts = new[] { "entrada__OBD" } }),
            ["estante_limpieza"] = One(new ArtPiece(Cabinet, 1.8f) { Front = Vector3.right }),

            // La misma mesa elevadora, más baja.
            ["banco_bajo"] = One(new ArtPiece(Lift, 1f) { Flatten = 0.4f / 0.75f }),
            ["llave_mm"] = One(new ArtPiece(Wrenches, 0.2f) { Front = Vector3.left, Parts = new[] { "defaultMaterial.002" } }),
            ["llave_pulgadas"] = One(new ArtPiece(Wrenches, 0.2f) { Front = Vector3.left, Parts = new[] { "defaultMaterial.005" } }),
            ["pano_taller"] = One(new ArtPiece("assets 3d/pañol/paño.fbx", 0.2f) { Parts = new[] { "azul" } }),
            ["junta_tapa"] = One(new ArtPiece(Engine, GasketLongest * EngineScale) { Front = EngineFront, Parts = new[] { "Empaque_de_la_tapa_de_válvulas_" } }),
            // La tapa sale con su tapón de llenado de aceite.
            ["tapa_valvulas"] = One(new ArtPiece(Engine, CoverLongest * EngineScale) { Front = EngineFront, Parts = new[] { "Tapa_de_válvulas_independiente", "tapa" } }),
            // Solo trae la tapita de la cabeza; el cuerpo lo completa BoltShape.
            ["perno_tapa"] = One(new ArtPiece(Engine, BoltLongest * EngineScale) { Parts = new[] { "perno" }, Position = Vector3.up * BoltShape.HeadHeight }),
            ["bandeja_piezas"] = One(new ArtPiece("assets 3d/Bolt tray/Bolt tray.fbx", 0.6f)),

            ["sonda_emisiones"] = One(new ArtPiece("assets 3d/analizador de gases/analisador de gases.fbx", 0.22f)
                { Front = Vector3.up, Top = Vector3.forward, Position = new Vector3(0f, 0f, -0.09f) }),

            ["micrometro"] = One(new ArtPiece("assets 3d/micrometro/micrometro.fbx", 0.13f) { Front = Vector3.up, Top = Vector3.forward }),
            ["pano_microfibra"] = One(new ArtPiece("assets 3d/pañol/paño.fbx", 0.15f) { Parts = new[] { "verde" } }),
            ["estuche_micrometro"] = One(new ArtPiece("assets 3d/estuche/case.fbx", 0.22f) { Front = Vector3.right }),
            ["caja_desechos"] = One(new ArtPiece("assets 3d/Caneca/SciFi Dumpster HP.fbx", 1f)),
            ["tableta"] = One(new ArtPiece("assets 3d/tableta/tableta.fbx", 0.25f))
        };

        public static bool Find(string id, out ArtPiece[] pieces) => Table.TryGetValue(id, out pieces);

        private static ArtPiece[] One(ArtPiece piece) => new[] { piece };
    }
}
