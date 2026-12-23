using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platybytes.PrisonRun
{
    public class PartidaPrisonRun : MonoBehaviour
    {
        public enum EstadoPartida
        {
            Preparado,
            CuentaAtras,
            Jugando,
            Terminado
        }

        [Header("Referencias")]
        [SerializeField] JugadorPrisonRun jugador;

        [Header("Reglas")]
        [Min(1f)]
        [SerializeField] float duracion = 60f;

        [Min(1)]
        [SerializeField] int segundosCuentaAtras = 3;

        [Header("Dificultad")]
        [Range(1f, 1.5f)]
        [SerializeField] float multiplicadorVelocidadFinal = 1.5f;

        public EstadoPartida EstadoActual { get; private set; }

        public bool Jugando =>
            EstadoActual == EstadoPartida.Jugando;

        public bool Terminada =>
            EstadoActual == EstadoPartida.Terminado;

        public bool Victoria { get; private set; }
        public float TiempoRestante { get; private set; }
        public int CuentaAtras { get; private set; }

        public float Progreso =>
            duracion > 0f
                ? Mathf.Clamp01(1f - TiempoRestante / duracion)
                : 0f;

        public float MultiplicadorVelocidad =>
            Mathf.Lerp(1f, multiplicadorVelocidadFinal, Progreso);

        bool reiniciando;

        void Awake()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            Application.targetFrameRate = 60;
            
            if (jugador == null)
            {
                Debug.LogError(
                    "Falta asignar el Jugador en PartidaPrisonRun.",
                    this);

                enabled = false;
                return;
            }

            TiempoRestante = duracion;
            Victoria = false;
            CuentaAtras = 0;
            EstadoActual = EstadoPartida.Preparado;

            jugador.enabled = false;
        }

        void Update()
        {
            if (!Jugando) return;

            TiempoRestante = Mathf.Max(
                0f, TiempoRestante - Time.deltaTime);

            if (TiempoRestante <= 0f)
                Terminar(true);
        }

        public void Comenzar()
        {
            if (EstadoActual != EstadoPartida.Preparado
                || jugador == null)
                return;

            StartCoroutine(SecuenciaInicio());
        }

        IEnumerator SecuenciaInicio()
        {
            EstadoActual = EstadoPartida.CuentaAtras;

            for (int numero = segundosCuentaAtras; numero >= 1; numero--)
            {
                CuentaAtras = numero;
                yield return new WaitForSeconds(1f);
            }

            CuentaAtras = 0;
            EstadoActual = EstadoPartida.Jugando;
            jugador.enabled = true;
        }

        public void Perder()
        {
            Terminar(false);
        }

        void Terminar(bool victoria)
        {
            if (!Jugando) return;

            Victoria = victoria;
            EstadoActual = EstadoPartida.Terminado;
            jugador.enabled = false;

            Debug.Log(
                victoria ? "¡HAS ESCAPADO!" : "¡PILLADO!",
                this);
        }

        public void Reintentar()
        {
            if (!Terminada || reiniciando) return;

            if (ConexionPrisonRun.HayPartidaConectada)
            {
                reiniciando = true;
                ConexionPrisonRun.Terminar(Victoria);
                return;
            }

            int indiceEscena = gameObject.scene.buildIndex;

            if (indiceEscena < 0)
            {
                Debug.LogError(
                    "Añade PrisonRun a la Scene List para reintentar.",
                    this);

                return;
            }

            reiniciando = true;
            SceneManager.LoadScene(indiceEscena);
        }

        public void VolverAlMenu()
        {
            if (ConexionPrisonRun.HayPartidaConectada) return;
            if (!Application.CanStreamedLevelBeLoaded("Menu")) return;

            SceneManager.LoadScene("Menu");
        }
    }
}