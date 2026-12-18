using System;

namespace Platybytes.Guardias
{
    // Punto de unión entre "Mata Guardias AR" y la partida completa del equipo.
    //
    // Mientras se prueba este minijuego solo, no hace falta tocar nada: empieza con 3 vidas
    // y al terminar enseña un botón para reintentar.
    //
    // Al juntarlo con los demás, el flujo de la partida solo tiene que:
    //   1. Antes de cargar la escena:   ConexionMataGuardias.Vidas = vidasDelJugador;
    //   2. Suscribirse una vez:          ConexionMataGuardias.AlTerminar += MiMetodo;   // (bool superado, int puntos)
    //   3. En MiMetodo, leer ConexionMataGuardias.Vidas para saber con cuántas vidas sale el jugador.
    public static class ConexionMataGuardias
    {
        public const int VidasMaximas = 3;

        // Vidas globales del jugador. Cada disparo de un guardia quita una.
        public static int Vidas = VidasMaximas;

        // Se llama al acabar (después de "¡SUPERADO!" o "¡PILLADO!").
        // superado: true si el jugador aguanta hasta el final del tiempo con vidas.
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
