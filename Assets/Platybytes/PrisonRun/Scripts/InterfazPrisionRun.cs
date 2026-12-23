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

        [Header("Pantallas")]
        [SerializeField] GameObject panelInicio;
        [SerializeField] GameObject botonReintentar;
        [SerializeField] GameObject botonMenu;

        TextMeshProUGUI etiquetaBotonFinal;

        void Start()
        {
            if (partida == null || textoTiempo == null
                || textoVida == null || textoResultado == null
                || panelInicio == null || botonReintentar == null)
            {
                Debug.LogError(
                    "Faltan referencias en InterfazPrisonRun.",
                    this);

                enabled = false;
                return;
            }

            etiquetaBotonFinal =
                botonReintentar.GetComponentInChildren<TextMeshProUGUI>(
                    true);
        }

        void LateUpdate()
        {
            bool conectada = ConexionPrisonRun.HayPartidaConectada;

            textoTiempo.text =
                "TIEMPO: " + Mathf.CeilToInt(partida.TiempoRestante);

            bool conservaVida =
                !partida.Terminada || partida.Victoria;

            textoVida.text =
                conservaVida ? "VIDA: 1" : "VIDA: 0";

            panelInicio.SetActive(
                partida.EstadoActual
                == PartidaPrisonRun.EstadoPartida.Preparado);

            botonReintentar.SetActive(partida.Terminada);

            if (etiquetaBotonFinal != null)
            {
                etiquetaBotonFinal.text = conectada
                    ? "VER RESULTADO"
                    : "REINTENTAR";
            }

            if (botonMenu != null)
            {
                botonMenu.SetActive(
                    partida.Terminada
                    && !conectada
                    && Application.CanStreamedLevelBeLoaded("Menu"));
            }

            switch (partida.EstadoActual)
            {
                case PartidaPrisonRun.EstadoPartida.CuentaAtras:
                    textoResultado.text =
                        partida.CuentaAtras.ToString();
                    break;

                case PartidaPrisonRun.EstadoPartida.Terminado:
                    textoResultado.text = partida.Victoria
                        ? "¡HAS ESCAPADO!"
                        : "¡PILLADO!";
                    break;

                default:
                    textoResultado.text = "";
                    break;
            }
        }
    }
}