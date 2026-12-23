using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class FondoPrisonRun : MonoBehaviour
    {
        [SerializeField] Camera camara;
        SpriteRenderer imagen;

        void Start()
        {
            imagen = GetComponent<SpriteRenderer>();
            if (camara == null) camara = Camera.main;

            if (camara == null || imagen.sprite == null || !camara.orthographic)
            {
                Debug.LogError("El fondo necesita un sprite y la camara ortografica.", this);
                enabled = false;
                return;
            }

            imagen.sortingOrder = -20;
        }

        void LateUpdate()
        {
            float alto = camara.orthographicSize * 2f;
            float ancho = alto * camara.aspect;
            Vector3 medida = imagen.sprite.bounds.size;
            float escala = Mathf.Max(ancho / medida.x, alto / medida.y);

            transform.localScale = new Vector3(escala, escala, 1f);
            transform.position = new Vector3(
                camara.transform.position.x,
                camara.transform.position.y,
                0f);
        }
    }
}

