using NUnit.Framework;
using Sena.Tests.Editor;

namespace Sena.Modulo.Agro.Tests
{
    /// <summary>
    /// Las paradas de la finca, con las reglas comunes de alcance y de paneles, y los puntos propios del módulo sobre el
    /// arte real: si el diseñador mueve una mesa o una zona, la prueba avisa que hay que mover el punto.
    /// </summary>
    public sealed class AgroStationTests : StationLayoutTests
    {
        protected override string ScenePath => AgroSceneTests.ScenePath;

        [TestCase("T1 Alistamiento", "Elemento", "Bodega_Mesa_Tablero", 0.06f)]
        [TestCase("T1 Alistamiento", "Maleta", "Bodega_Mesa_Tablero", 0.1f)]
        [TestCase("T2 Elegir zona", "Anillo zona pedregosa", "Zona_Pedregosa", 0.04f)]
        [TestCase("T2 Elegir zona", "Anillo zona encharcada", "Zona_Encharcada", 0.04f)]
        [TestCase("T2 Elegir zona", "Anillo zona suelta", "Zona_Suelta_Drenada", 0.04f)]
        [TestCase("T2 Siembra", "Hoyo", "Zona_Suelta_Drenada", 0.04f)]
        [TestCase("T3 Corral", "Peligro objeto cortante", "Peligro_Objeto_Cortante", 0.04f)]
        [TestCase("T3 Corral", "Peligro zona resbalosa", "Peligro_Zona_Resbalosa", 0.04f)]
        [TestCase("T4 Verificar bomba", "Bomba", "Surco_Soporte_Bomba_Tablero", 0.45f)]
        [TestCase("T5 Pesaje", "Cantina en la báscula", "Bascula_Plataforma", 0.5f)]
        [TestCase("T5 Pesaje", "Cantina por pesar", "Despacho_Tarima_Cantinas_Base", 0.65f)]
        [TestCase("T5 Cierre", "Mesa de lavado", "Despacho_Mesa_Top", 0.06f)]
        [TestCase("T5 Cierre", "Estante de siluetas", "Despacho_Estante_Repisa", 0.06f)]
        [TestCase("T1 Alistamiento", "Barreno", "Bodega_Piso", 0.92f)]
        [TestCase("T5 Pesaje", "Salida", "Despacho_Tarima_Cantinas_Base", 0.65f)]
        [TestCase("T5 Cierre", "Termómetro", "Despacho_Mesa_Top", 0.06f)]
        [TestCase("T5 Cierre", "Guantes usados", "Despacho_Mesa_Top", 0.06f)]
        public void LosPuntos_CaenSobreElArteReal(string stop, string point, string surface, float gap) => AssertOnSurface(stop, point, surface, gap);
    }
}
