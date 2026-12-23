using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class ObstaculoPrisonRun : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] PartidaPrisonRun partida;

        [Header("Movimiento")]
        [Min(0.1f)]
        [SerializeField] float velocidad = 3f;

        [SerializeField] float limiteInferior = -6f;

        Rigidbody2D cuerpo;

        public void Configurar(PartidaPrisonRun nuevaPartida)
        {
            partida = nuevaPartida;
        }

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
        }

        void Start()
        {
            if (partida == null)
            {
                Debug.LogError(
                    "Falta asignar ControlPartida en el obstáculo.", this);

                enabled = false;
            }
        }

        void FixedUpdate()
        {
            if (!partida.Jugando)
            {
                cuerpo.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 siguientePosicion =
                cuerpo.position
                + Vector2.down * velocidad * Time.fixedDeltaTime;

            cuerpo.MovePosition(siguientePosicion);

            if (cuerpo.position.y < limiteInferior)
                Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (partida == null || !partida.Jugando) return;

            JugadorPrisonRun jugador =
                otro.GetComponent<JugadorPrisonRun>();

            if (jugador != null)
                partida.Perder();
        }
    }
}