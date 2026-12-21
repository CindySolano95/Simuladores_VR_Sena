namespace Sena.Runtime
{
    /// <summary>Avisos del flujo, iguales en todos los módulos. Están juntos para poder grabarlos una sola vez.</summary>
    public static class RunnerTexts
    {
        public const string StationDone = "Estación completada.";
        public const string TimeUp = "El tiempo de esta estación terminó. Continuemos.";
        public const string ClockRunsAgain = "El tiempo vuelve a correr.";

        public static string Overtime(float limitSeconds) => $"Pasaste el tiempo meta. Tienes {limitSeconds:0} segundos más para terminar.";
    }
}
