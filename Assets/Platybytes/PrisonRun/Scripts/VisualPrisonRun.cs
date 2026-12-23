using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class VisualPrisonRun : MonoBehaviour
    {
        [SerializeField] Sprite spriteVisual;
        [Range(0.1f, 2f)]
        [SerializeField] float anchoRelativo = 1f;
        [SerializeField] bool anclarAlSuelo = true;

        SpriteRenderer original;
        SpriteRenderer visual;
        Color colorOriginal;

        void Awake()
        {
            original = GetComponent<SpriteRenderer>();
            colorOriginal = original.color;

            if (spriteVisual == null)
            {
                Debug.LogError("Asigna el Sprite Visual.", this);
                enabled = false;
                return;
            }

            // Conserva el Square y los colliders originales para la logica.
            Color invisible = original.color;
            invisible.a = 0f;
            original.color = invisible;

            GameObject objeto = new GameObject("Visual");
            objeto.transform.SetParent(transform, false);
            visual = objeto.AddComponent<SpriteRenderer>();
            visual.sprite = spriteVisual;
            visual.color = Color.white;
        }

        void LateUpdate()
        {
            if (visual == null) return;

            // El controlador existente sigue gestionando visibilidad y orden.
            visual.enabled = original.enabled;
            visual.sortingLayerID = original.sortingLayerID;
            visual.sortingOrder = original.sortingOrder;

            float escalaX = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float escalaY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            float escalaMundo = escalaX * anchoRelativo
                / Mathf.Max(0.0001f, spriteVisual.bounds.size.x);

            visual.transform.localScale = new Vector3(
                escalaMundo / escalaX,
                escalaMundo / escalaY,
                1f);

            float posicionY = anclarAlSuelo
                ? -0.5f - spriteVisual.bounds.min.y
                    * visual.transform.localScale.y
                : 0f;

            visual.transform.localPosition = new Vector3(0f, posicionY, 0f);
        }

        void OnDestroy()
        {
            if (original != null) original.color = colorOriginal;
            if (visual != null) Destroy(visual.gameObject);
        }
    }
}

