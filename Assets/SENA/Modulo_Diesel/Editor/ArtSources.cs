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

        private static readonly Dictionary<string, ArtPiece[]> Table = new Dictionary<string, ArtPiece[]>
        {
            ["motor_diesel"] = One(new ArtPiece("WorkShop/interior parts/engine/engine.FBX", 0.8f) { Front = Vector3.left, Parts = new[] { "Cylinder437" } }),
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
            ["juego_llaves_mm"] = One(new ArtPiece("assets 3d/Combination wrench set/Combination Wrench.fbx", 0.24f)),
            ["botas_seguridad"] = new[]
            {
                new ArtPiece(Boot, 0.3f) { Front = Vector3.left, Position = new Vector3(0.075f, 0f, 0f) },
                new ArtPiece(Boot, 0.3f) { Front = Vector3.left, Position = new Vector3(-0.075f, 0f, 0f), Mirror = true }
            },
            ["reloj_pulsera"] = One(new ArtPiece("assets 3d/reloj/DigitalWristwatch.fbx", 0.075f) { Front = Vector3.up, Top = Vector3.left }),
            ["anillo"] = One(new ArtPiece("assets 3d/ring/Gold_Band_Ring_FBX.fbx", 0.024f)),
            ["bandeja_personal"] = One(new ArtPiece("assets 3d/Bandeja para objetos/model.fbx", 0.3f) { Front = Vector3.right }),
            ["estante_inflamables"] = One(new ArtPiece(Cabinet, 1.8f) { Front = Vector3.right, Tint = "#E0A800" }),

            ["banco_pruebas"] = One(new ArtPiece("WorkShop/interior parts/truck/truck.FBX", 1f)),
            ["tapon_schrader"] = One(new ArtPiece("assets 3d/Schrader valve/Schrader-ventiel.fbx", 0.024f) { Front = Vector3.up, Top = Vector3.forward, Parts = new[] { "Mesh" } }),
            ["manometro_combustible"] = One(new ArtPiece("assets 3d/Manometr/Manometr.fbx", 0.11f) { Front = Vector3.right, Parts = new[] { "precion", "Plane" } }),
            ["conector_obd2"] = One(new ArtPiece(Scanner, 0.07f) { Front = new Vector3(0.26f, -0.13f, 0.96f), Position = new Vector3(0f, 0f, 0.03f), Parts = new[] { "entrada__OBD" } }),
            ["estante_limpieza"] = One(new ArtPiece(Cabinet, 1.8f) { Front = Vector3.right })
        };

        public static bool Find(string id, out ArtPiece[] pieces) => Table.TryGetValue(id, out pieces);

        private static ArtPiece[] One(ArtPiece piece) => new[] { piece };
    }
}
