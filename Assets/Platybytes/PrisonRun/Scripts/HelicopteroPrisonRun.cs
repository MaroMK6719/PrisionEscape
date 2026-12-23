using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class HelicopteroPrisonRun : MonoBehaviour
    {
        [Header("Ataque")]
        [Min(0.1f)]
        [SerializeField] float tiempoAviso = 1.6f;

        [Min(1.1f)]
        [SerializeField] float tiempoAvisoFinal = 1.1f;

        [Min(0.1f)]
        [SerializeField] float duracionDisparo = 0.35f;

        PartidaPrisonRun partida;
        PistaPerspectivaPrisonRun pista;
        Collider2D colliderJugador;

        SpriteRenderer zona;
        Sprite spriteAviso;

        float centroCarril;
        float mitadCarril;
        float reloj;
        bool disparando;

        public void Configurar(
            PartidaPrisonRun nuevaPartida,
            PistaPerspectivaPrisonRun nuevaPista,
            JugadorPrisonRun jugador,
            int carril,
            float separacionCarriles)
        {
            partida = nuevaPartida;
            pista = nuevaPista;
            colliderJugador = jugador.GetComponent<Collider2D>();

            centroCarril = (carril - 1) * separacionCarriles;
            mitadCarril = separacionCarriles / 2f;

            float altura = pista.AlturaHorizonte - 0.8f;
            float escala = pista.EscalaEnAltura(altura);

            transform.position = new Vector3(
                centroCarril * escala, altura, 0f);

            transform.localScale *= escala;

            GetComponent<SpriteRenderer>().sortingOrder = 9;

            CrearZona();
            reloj = Mathf.Lerp(
                tiempoAviso,
                tiempoAvisoFinal,
                partida.Progreso);
        }

        void Start()
        {
            if (partida == null || pista == null
                || colliderJugador == null)
            {
                Debug.LogError(
                    "El helicóptero necesita partida, pista y jugador.",
                    this);

                enabled = false;
            }
        }

        void LateUpdate()
        {
            if (!partida.Jugando)
            {
                zona.enabled = false;
                return;
            }

            reloj -= Time.deltaTime;

            if (!disparando)
            {
                // Durante el aviso no hacemos daño.
                if (reloj > 0f) return;

                disparando = true;
                reloj = duracionDisparo;
                zona.color = new Color(1f, 0.1f, 0.1f, 0.6f);
            }
            else if (reloj <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            ComprobarImpacto();
        }

        void ComprobarImpacto()
        {
            // El jugador se mueve con Transform.
            // Sincronizamos antes de consultar su collider.
            Physics2D.SyncTransforms();

            Bounds limites = colliderJugador.bounds;

            float izquierda = centroCarril - mitadCarril;
            float derecha = centroCarril + mitadCarril;

            bool dentroDelCarril =
                limites.max.x > izquierda
                && limites.min.x < derecha;

            if (dentroDelCarril)
                partida.Perder();
        }

        void CrearZona()
        {
            GameObject objeto = new GameObject("CarrilAviso");
            objeto.transform.SetParent(pista.transform, false);

            zona = objeto.AddComponent<SpriteRenderer>();

            SpriteRenderer carretera =
                pista.GetComponent<SpriteRenderer>();

            zona.sharedMaterial = carretera.sharedMaterial;
            zona.sortingLayerID = carretera.sortingLayerID;
            zona.sortingOrder = 8;
            zona.color = new Color(1f, 0.8f, 0f, 0.3f);

            spriteAviso = Instantiate(pista.SpriteBase);

            float izquierda = centroCarril - mitadCarril;
            float derecha = centroCarril + mitadCarril;

            Vector2[] vertices =
            {
                Punto(izquierda, pista.AlturaInferior),
                Punto(derecha, pista.AlturaInferior),

                Punto(izquierda, pista.AlturaCercana),
                Punto(derecha, pista.AlturaCercana),

                Punto(izquierda, pista.AlturaHorizonte),
                Punto(derecha, pista.AlturaHorizonte)
            };

            ushort[] triangulos =
            {
                0, 2, 1,
                1, 2, 3,
                2, 4, 3,
                3, 4, 5
            };

            spriteAviso.OverrideGeometry(vertices, triangulos);
            zona.sprite = spriteAviso;
        }

        Vector2 Punto(float posicionX, float altura)
        {
            Vector3 mundo = new Vector3(
                posicionX * pista.EscalaEnAltura(altura),
                altura,
                0f);

            Vector3 local =
                zona.transform.InverseTransformPoint(mundo);

            return new Vector2(local.x, local.y)
                * spriteAviso.pixelsPerUnit
                + spriteAviso.pivot;
        }

        void OnDestroy()
        {
            if (zona != null)
                Destroy(zona.gameObject);

            if (spriteAviso != null)
                Destroy(spriteAviso);
        }
    }
}