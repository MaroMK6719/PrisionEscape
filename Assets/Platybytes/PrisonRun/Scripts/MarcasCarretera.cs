using UnityEngine;

namespace Platybytes.PrisonRun
{
    public class MarcasCarreteraPrisonRun : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] PartidaPrisonRun partida;
        [SerializeField] PistaPerspectivaPrisonRun pista;
        [SerializeField] SpriteRenderer plantillaMarca;

        [Header("Movimiento")]
        [Min(0.1f)]
        [SerializeField] float velocidad = 3f;

        [Header("Distribución")]
        [Min(1)]
        [SerializeField] int marcasPorSeparador = 8;

        [Min(0.1f)]
        [SerializeField] float separacion = 1.5f;

        [Min(0.05f)]
        [SerializeField] float longitud = 0.75f;

        [SerializeField] float ancho = 0.04f;
        [SerializeField] float distanciaAlCentro = 0.8f;
        [SerializeField] float alturaInferior = -6f;

        SpriteRenderer[,] marcas;
        float[] alturas;

        void Start()
        {
            if (partida == null || pista == null
                || plantillaMarca == null
                || plantillaMarca.sprite == null)
            {
                Debug.LogError(
                    "Faltan referencias en las marcas de carretera.", this);

                enabled = false;
                return;
            }

            marcas = new SpriteRenderer[2, marcasPorSeparador];
            alturas = new float[marcasPorSeparador];

            for (int i = 0; i < marcasPorSeparador; i++)
            {
                alturas[i] = alturaInferior + i * separacion;

                for (int lado = 0; lado < 2; lado++)
                {
                    GameObject objeto = new GameObject(
                        "Marca_" + lado + "_" + i);

                    objeto.transform.SetParent(transform, false);

                    SpriteRenderer imagen =
                        objeto.AddComponent<SpriteRenderer>();

                    imagen.sprite = plantillaMarca.sprite;
                    imagen.sharedMaterial = plantillaMarca.sharedMaterial;
                    imagen.color = Color.white;
                    imagen.sortingLayerID = plantillaMarca.sortingLayerID;
                    imagen.sortingOrder = 1;

                    marcas[lado, i] = imagen;
                }
            }

            DibujarMarcas();
        }

        void Update()
        {
            if (!partida.Jugando) return;

            float recorridoCompleto =
                marcasPorSeparador * separacion;

            for (int i = 0; i < marcasPorSeparador; i++)
            {
                alturas[i] -= velocidad
                    * partida.MultiplicadorVelocidad
                    * Time.deltaTime;

                // Reutilizamos la misma marca cuando sale por abajo.
                while (alturas[i] + longitud / 2f < alturaInferior)
                    alturas[i] += recorridoCompleto;
            }

            DibujarMarcas();
        }

        void DibujarMarcas()
        {
            for (int i = 0; i < marcasPorSeparador; i++)
            {
                DibujarMarca(
                    marcas[0, i], -distanciaAlCentro, alturas[i]);

                DibujarMarca(
                    marcas[1, i], distanciaAlCentro, alturas[i]);
            }
        }

        void DibujarMarca(
            SpriteRenderer imagen, float posicionX, float altura)
        {
            float inferior = Mathf.Max(
                altura - longitud / 2f, alturaInferior);

            float superior = Mathf.Min(
                altura + longitud / 2f, pista.AlturaHorizonte);

            if (superior <= inferior)
            {
                imagen.enabled = false;
                return;
            }

            imagen.enabled = true;

            Vector3 inicio = new Vector3(
                posicionX * pista.EscalaEnAltura(inferior),
                inferior,
                0f);

            Vector3 final = new Vector3(
                posicionX * pista.EscalaEnAltura(superior),
                superior,
                0f);

            Vector3 direccion = final - inicio;
            float escala = pista.EscalaEnAltura(
                (inferior + superior) / 2f);

            imagen.transform.position = (inicio + final) / 2f;

            float angulo = Mathf.Atan2(
                direccion.y, direccion.x) * Mathf.Rad2Deg - 90f;

            imagen.transform.rotation =
                Quaternion.Euler(0f, 0f, angulo);

            imagen.transform.localScale = new Vector3(
                ancho * escala,
                direccion.magnitude,
                1f);
        }
    }
}