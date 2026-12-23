using UnityEngine;

namespace Platybytes.PrisonRun
{
    public class PartidaPrisonRun : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] JugadorPrisonRun jugador;

        [Header("Reglas")]
        [Min(1f)]
        [SerializeField] float duracion = 60f;

        public bool Jugando { get; private set; }
        public float TiempoRestante { get; private set; }
        public bool Victoria { get; private set; }

        void Start()
        {
            if (jugador == null)
            {
                Debug.LogError(
                    "Falta asignar el Jugador en PartidaPrisonRun.", this);

                enabled = false;
                return;
            }

            TiempoRestante = duracion;
            Jugando = true;
        }

        void Update()
        {
            if (!Jugando) return;

            TiempoRestante = Mathf.Max(
                0f, TiempoRestante - Time.deltaTime);

            if (TiempoRestante <= 0f)
                Terminar(true);
        }

        public void Perder()
        {
            Terminar(false);
        }

        void Terminar(bool victoria)
        {
            // Evita terminar o registrar el resultado varias veces.
            if (!Jugando) return;
            
            Victoria = victoria;
            Jugando = false;
            jugador.enabled = false;

            Debug.Log(
                victoria
                    ? "¡HAS ESCAPADO! Tiempo completado."
                    : "¡PILLADO! Has tocado un obstáculo.",
                this);
        }
    }
}