#if UNITY_EDITOR
using Sena.Tests.PlayMode;

namespace Sena.Modulo.Ambiental.PlayTests
{
    /// <summary>La escena de M01 cargada para una prueba, con la limpieza común de evidencias y sesiones.</summary>
    internal sealed class AmbientalEnvironment : ModuleEnvironment
    {
        public const string ScenePath = "Assets/SENA/Modulo_Ambiental/Escenas/Modulo1_Ambiental.unity";

        public AmbientalEnvironment(int seed) : base(ScenePath, "M01", seed) { }
    }
}
#endif
