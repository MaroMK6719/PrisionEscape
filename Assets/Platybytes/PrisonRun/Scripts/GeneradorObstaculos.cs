using System.Collections.Generic;
using UnityEngine;

namespace Platybytes.PrisonRun
{
    public class GeneradorObstaculos : MonoBehaviour
    {
        public enum ModoGeneracion
        {
            Mixto,
            Alambre,
            Tanque,
            Coche,
            Helicoptero
        }

        [Header("Referencias")]
        [SerializeField] PartidaPrisonRun partida;
        [SerializeField] PistaPerspectivaPrisonRun pista;
        [SerializeField] JugadorPrisonRun jugador;

        [Header("Prefabs")]
        [SerializeField] ObstaculoPrisonRun prefabObstaculo;
        [SerializeField] ObstaculoPrisonRun prefabTanque;
        [SerializeField] ObstaculoPrisonRun prefabCoche;
        [SerializeField] HelicopteroPrisonRun prefabHelicoptero;

        [Header("Aparición")]
        [Min(1.4f)]
        [SerializeField] float intervaloInicial = 1.8f;

        [Min(1.4f)]
        [SerializeField] float intervaloFinal = 1.4f;

        [SerializeField] float alturaAparicion = 6f;
        [SerializeField] float separacionCarriles = 1.6f;

        [Header("Pruebas")]
        [SerializeField] ModoGeneracion modo = ModoGeneracion.Mixto;

        readonly List<ObstaculoPrisonRun> activos =
            new List<ObstaculoPrisonRun>();

        HelicopteroPrisonRun helicopteroActivo;

        float tiempoHastaSiguiente = 0.8f;
        bool cocheEnCurso;
        bool hayPendiente;
        ModoGeneracion siguiente;

        void Start()
        {
            if (partida == null || pista == null || jugador == null
                || prefabObstaculo == null || prefabTanque == null
                || prefabCoche == null || prefabHelicoptero == null)
            {
                Debug.LogError(
                    "Falta asignar alguna referencia del generador.",
                    this);

                enabled = false;
            }
        }

        void Update()
        {
            if (!partida.Jugando) return;

            activos.RemoveAll(obstaculo => obstaculo == null);

            // El helicóptero dispone de un turno propio.
            if (helicopteroActivo != null) return;

            // Esperamos a que el coche abandone la pista.
            if (cocheEnCurso)
            {
                if (activos.Count > 0) return;

                cocheEnCurso = false;
            }

            tiempoHastaSiguiente -= Time.deltaTime;

            if (tiempoHastaSiguiente > 0f) return;

            if (!hayPendiente)
            {
                siguiente = modo == ModoGeneracion.Mixto
                    ? (ModoGeneracion)Random.Range(1, 5)
                    : modo;

                hayPendiente = true;
            }

            bool necesitaPistaLibre =
                siguiente == ModoGeneracion.Coche
                || siguiente == ModoGeneracion.Helicoptero;

            if (necesitaPistaLibre && activos.Count > 0)
                return;

            CrearSiguiente();

            hayPendiente = false;
            tiempoHastaSiguiente = Mathf.Lerp(
                intervaloInicial,
                intervaloFinal,
                partida.Progreso);
        }

        void CrearSiguiente()
        {
            if (siguiente == ModoGeneracion.Helicoptero)
            {
                helicopteroActivo = Instantiate(prefabHelicoptero);

                helicopteroActivo.Configurar(
                    partida,
                    pista,
                    jugador,
                    Random.Range(0, 3),
                    separacionCarriles);

                return;
            }

            ObstaculoPrisonRun plantilla;
            float posicionX;

            if (siguiente == ModoGeneracion.Tanque)
            {
                plantilla = prefabTanque;

                posicionX = Random.Range(0, 2) == 0
                    ? -separacionCarriles / 2f
                    : separacionCarriles / 2f;
            }
            else
            {
                plantilla = siguiente == ModoGeneracion.Coche
                    ? prefabCoche
                    : prefabObstaculo;

                posicionX =
                    (Random.Range(0, 3) - 1) * separacionCarriles;
            }

            Vector3 posicion = new Vector3(
                posicionX, alturaAparicion, 0f);

            ObstaculoPrisonRun nuevoObstaculo = Instantiate(
                plantilla, posicion, Quaternion.identity);

            nuevoObstaculo.Configurar(partida, pista);
            activos.Add(nuevoObstaculo);

            cocheEnCurso =
                siguiente == ModoGeneracion.Coche;
        }
    }
}