using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class ObstaculoPrisonRun : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] PartidaPrisonRun partida;

        [Header("Movimiento")]
        [Min(0.1f)]
        [SerializeField] float velocidad = 3f;

        [SerializeField] float limiteInferior = -6f;

        Rigidbody2D cuerpo;
        SpriteRenderer imagen;
        PistaPerspectivaPrisonRun pista;

        Vector3 escalaOriginal;
        float posicionCarril;

        void Awake()
        {
            cuerpo = GetComponent<Rigidbody2D>();
            imagen = GetComponent<SpriteRenderer>();
            escalaOriginal = transform.localScale;
        }

        public void Configurar(
            PartidaPrisonRun nuevaPartida,
            PistaPerspectivaPrisonRun nuevaPista)
        {
            partida = nuevaPartida;
            pista = nuevaPista;

            // Guardamos el centro del carril antes de proyectarlo.
            posicionCarril = cuerpo.position.x;

            float altura = cuerpo.position.y;
            float escala = pista.EscalaEnAltura(altura);

            cuerpo.position = new Vector2(
                posicionCarril * escala, altura);

            ActualizarAspecto(altura, escala);
        }

        void Start()
        {
            if (partida == null || pista == null)
            {
                Debug.LogError(
                    "El obstáculo necesita una partida y una pista.", this);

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

            float velocidadActual =
                velocidad * partida.MultiplicadorVelocidad;

            float siguienteAltura =
                cuerpo.position.y
                - velocidadActual * Time.fixedDeltaTime;

            float escala = pista.EscalaEnAltura(siguienteAltura);

            cuerpo.MovePosition(new Vector2(
                posicionCarril * escala,
                siguienteAltura));

            ActualizarAspecto(siguienteAltura, escala);

            if (siguienteAltura < limiteInferior)
                Destroy(gameObject);
        }

        void ActualizarAspecto(float altura, float escala)
        {
            transform.localScale = new Vector3(
                escalaOriginal.x * escala,
                escalaOriginal.y * escala,
                escalaOriginal.z);

            // Los obstáculos se hacen visibles al llegar al horizonte.
            imagen.enabled = altura <= pista.AlturaHorizonte;

            // Los cercanos se dibujan por encima de los lejanos.
            imagen.sortingOrder = 2 + Mathf.RoundToInt(escala * 5f);
        }

        void OnTriggerEnter2D(Collider2D otro)
        {
            if (partida == null || !partida.Jugando) return;

            if (otro.GetComponent<JugadorPrisonRun>() != null)
                partida.Perder();
        }
    }
}