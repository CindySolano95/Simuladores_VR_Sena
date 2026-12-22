#if UNITY_EDITOR
using Sena.Tests.PlayMode;

namespace Sena.Modulo.Diesel.PlayTests
{
    /// <summary>Entorno de las pruebas jugadas de Motores: su escena y su carpeta de evidencias.</summary>
    internal sealed class DieselEnvironment : ModuleEnvironment
    {
        private const string ScenePath = "Assets/SENA/Modulo_Diesel/Escenas/Modulo4_Diesel_Garaje.unity";

        public DieselEnvironment(int seed) : base(ScenePath, "M04", seed) { }
    }
}
#endif
