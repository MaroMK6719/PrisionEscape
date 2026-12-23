using UnityEngine;

namespace Platybytes.PrisonRun
{
    public class GeneradorObstaculos : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] PartidaPrisonRun partida;
        [SerializeField] ObstaculoPrisonRun prefabObstaculo;

        [Header("Aparición")]
        [Min(0.1f)]
        [SerializeField] float intervalo = 1.6f;

        [SerializeField] float alturaAparicion = 6f;
        [SerializeField] float separacionCarriles = 1.6f;

        float tiempoHastaSiguiente;

        void Start()
        {
            if (partida == null || prefabObstaculo == null)
            {
                Debug.LogError(
                    "Falta asignar la partida o el prefab en el generador.",
                    this);

                enabled = false;
                return;
            }

            // Breve margen antes del primer obstáculo.
            tiempoHastaSiguiente = 0.8f;
        }

        void Update()
        {
            if (!partida.Jugando) return;

            tiempoHastaSiguiente -= Time.deltaTime;

            if (tiempoHastaSiguiente > 0f) return;

            CrearObstaculo();
            tiempoHastaSiguiente = intervalo;
        }

        void CrearObstaculo()
        {
            // Con enteros, el límite superior no se incluye: 0, 1 o 2.
            int carril = Random.Range(0, 3);

            float posicionX = (carril - 1) * separacionCarriles;

            Vector3 posicion = new Vector3(
                posicionX, alturaAparicion, 0f);

            ObstaculoPrisonRun nuevoObstaculo = Instantiate(
                prefabObstaculo, posicion, Quaternion.identity);

            // Se configura antes de que ejecute su Start.
            nuevoObstaculo.Configurar(partida);
        }
    }
}