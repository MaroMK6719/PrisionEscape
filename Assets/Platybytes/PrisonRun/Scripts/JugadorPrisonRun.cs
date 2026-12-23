using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Toque = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Platybytes.PrisonRun
{
    public class JugadorPrisonRun : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] float separacionCarriles = 1.6f;
        [SerializeField] float velocidadLateral = 12f;

        [Header("Deslizamiento")]
        [Tooltip("Distancia mínima como proporción del ancho de pantalla.")]
        [Range(0.02f, 0.3f)]
        [SerializeField] float umbralDeslizamiento = 0.08f;

        // 0 = izquierda, 1 = centro, 2 = derecha.
        int carrilDestino = 1;

        Finger dedoActivo;
        Vector2 inicioGesto;
        bool gestoConsumido;

        void Awake()
        {
            // Conservamos la altura y profundidad colocadas en la escena.
            Vector3 posicion = transform.position;
            posicion.x = 0f;
            transform.position = posicion;
        }

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();

            Toque.onFingerDown += IniciarGesto;
            Toque.onFingerMove += MoverGesto;
            Toque.onFingerUp += TerminarGesto;
        }

        void OnDisable()
        {
            Toque.onFingerDown -= IniciarGesto;
            Toque.onFingerMove -= MoverGesto;
            Toque.onFingerUp -= TerminarGesto;

            EnhancedTouchSupport.Disable();
            dedoActivo = null;
        }

        void Update()
        {
            LeerTeclado();
            MoverJugador();
        }

        void LeerTeclado()
        {
            Keyboard teclado = Keyboard.current;

            // En un móvil puede no existir teclado.
            if (teclado == null) return;

            bool izquierda = teclado.leftArrowKey.wasPressedThisFrame
                             || teclado.aKey.wasPressedThisFrame;

            bool derecha = teclado.rightArrowKey.wasPressedThisFrame
                           || teclado.dKey.wasPressedThisFrame;

            // Si se pulsan ambos sentidos a la vez, no cambiamos.
            if (izquierda == derecha) return;

            CambiarCarril(derecha ? 1 : -1);
        }

        void CambiarCarril(int direccion)
        {
            carrilDestino = Mathf.Clamp(
                carrilDestino + direccion, 0, 2);
        }

        void MoverJugador()
        {
            float destinoX = (carrilDestino - 1) * separacionCarriles;

            Vector3 posicion = transform.position;

            posicion.x = Mathf.MoveTowards(
                posicion.x,
                destinoX,
                velocidadLateral * Time.deltaTime);

            transform.position = posicion;
        }

        void IniciarGesto(Finger dedo)
        {
            // Solo seguimos un dedo cada vez.
            if (dedoActivo != null) return;

            dedoActivo = dedo;
            inicioGesto = dedo.currentTouch.screenPosition;
            gestoConsumido = false;
        }

        void MoverGesto(Finger dedo)
        {
            if (dedo != dedoActivo || gestoConsumido) return;

            Vector2 desplazamiento =
                dedo.currentTouch.screenPosition - inicioGesto;

            float distanciaMinima =
                Screen.width * umbralDeslizamiento;

            if (Mathf.Abs(desplazamiento.x) < distanciaMinima)
                return;

            // El movimiento debe ser principalmente horizontal.
            if (Mathf.Abs(desplazamiento.x)
                < Mathf.Abs(desplazamiento.y) * 1.2f)
                return;

            CambiarCarril(desplazamiento.x > 0f ? 1 : -1);

            // Un deslizamiento solo produce un cambio de carril.
            gestoConsumido = true;
        }

        void TerminarGesto(Finger dedo)
        {
            if (dedo == dedoActivo)
                dedoActivo = null;
        }

        void OnApplicationFocus(bool tieneFoco)
        {
            if (!tieneFoco)
                dedoActivo = null;
        }
    }
}