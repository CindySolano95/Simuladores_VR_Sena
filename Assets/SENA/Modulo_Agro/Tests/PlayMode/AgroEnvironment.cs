#if UNITY_EDITOR
using Sena.Tests.PlayMode;

namespace Sena.Modulo.Agro.PlayTests
{
    /// <summary>La escena de M02 cargada para una prueba, con la limpieza común de evidencias y sesiones.</summary>
    internal sealed class AgroEnvironment : ModuleEnvironment
    {
        public const string ScenePath = "Assets/SENA/Modulo_Agro/Escenas/Modulo2_Agro.unity";

        public AgroEnvironment(int seed) : base(ScenePath, "M02", seed) { }
    }
}
#endif
