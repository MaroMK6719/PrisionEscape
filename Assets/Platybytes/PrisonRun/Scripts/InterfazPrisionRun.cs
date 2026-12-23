using TMPro;
using UnityEngine;

namespace Platybytes.PrisonRun
{
    public class InterfazPrisonRun : MonoBehaviour
    {
        [SerializeField] PartidaPrisonRun partida;

        [Header("Textos")]
        [SerializeField] TextMeshProUGUI textoTiempo;
        [SerializeField] TextMeshProUGUI textoVida;
        [SerializeField] TextMeshProUGUI textoResultado;

        void Start()
        {
            if (partida == null || textoTiempo == null
                || textoVida == null || textoResultado == null)
            {
                Debug.LogError(
                    "Faltan referencias en InterfazPrisonRun.", this);

                enabled = false;
            }
        }

        void LateUpdate()
        {
            int segundos = Mathf.CeilToInt(partida.TiempoRestante);
            textoTiempo.text = "TIEMPO: " + segundos;

            bool conservaVida = partida.Jugando || partida.Victoria;
            textoVida.text = conservaVida ? "VIDA: 1" : "VIDA: 0";

            if (partida.Jugando)
            {
                textoResultado.text = "";
            }
            else
            {
                textoResultado.text = partida.Victoria
                    ? "¡HAS ESCAPADO!"
                    : "¡PILLADO!";
            }
        }
    }
}