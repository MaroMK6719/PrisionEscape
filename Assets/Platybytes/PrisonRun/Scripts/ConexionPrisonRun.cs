using System;

namespace Platybytes.PrisonRun
{
    public static class ConexionPrisonRun
    {
        public static event Action<bool> AlTerminar;

        public static bool HayPartidaConectada =>
            AlTerminar != null;

        public static void Terminar(bool victoria)
        {
            AlTerminar?.Invoke(victoria);
        }
    }
}