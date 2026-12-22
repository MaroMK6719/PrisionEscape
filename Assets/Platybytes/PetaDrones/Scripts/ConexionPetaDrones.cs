using System;

namespace Platybytes.Drones
{
    // Punto de unión entre "Peta Drones VR" y la partida completa del equipo.
    // Funciona igual que ConexionMataGuardias:
    //   1. Antes de cargar la escena:   ConexionPetaDrones.Vidas = vidasDelJugador;
    //   2. Suscribirse una vez:          ConexionPetaDrones.AlTerminar += MiMetodo;   // (bool superado, int puntos)
    //   3. En MiMetodo, leer ConexionPetaDrones.Vidas para saber con cuántas vidas sale el jugador.
    // Si se abre la escena sola, empieza con 3 vidas y al terminar deja repetir.
    public static class ConexionPetaDrones
    {
        public const int VidasMaximas = 3;

        // Vidas globales del jugador. Cada 3 drones que explotan quitan una.
        public static int Vidas = VidasMaximas;

        public static event Action<bool, int> AlTerminar;

        public static bool HayPartidaConectada
        {
            get { return AlTerminar != null; }
        }

        internal static void PerderVida()
        {
            if (Vidas > 0) Vidas--;
        }

        internal static void Terminar(bool superado, int puntos)
        {
            if (AlTerminar != null) AlTerminar(superado, puntos);
        }
    }
}
