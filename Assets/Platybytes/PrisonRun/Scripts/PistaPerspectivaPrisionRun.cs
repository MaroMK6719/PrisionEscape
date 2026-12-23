using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PistaPerspectivaPrisonRun : MonoBehaviour
    {
        [Header("Forma de la carretera")]
        [SerializeField] float anchoCercano = 4.8f;
        [SerializeField] float alturaInferior = -6f;
        [SerializeField] float alturaCercana = -2f;
        [SerializeField] float alturaHorizonte = 4.2f;

        [Range(0.05f, 1f)]
        [SerializeField] float escalaLejana = 0.15f;

        SpriteRenderer fondo;
        Sprite spriteOriginal;
        Sprite spriteGenerado;

        readonly LineRenderer[] separadores = new LineRenderer[2];

        public float AlturaHorizonte => alturaHorizonte;
        public float AlturaCercana => alturaCercana;
        public float AlturaInferior => alturaInferior;
        public Sprite SpriteBase => spriteOriginal;

        public float EscalaEnAltura(float altura)
        {
            float progreso = Mathf.InverseLerp(
                alturaCercana, alturaHorizonte, altura);

            return Mathf.Lerp(1f, escalaLejana, progreso);
        }

        void Awake()
        {
            fondo = GetComponent<SpriteRenderer>();
            spriteOriginal = fondo.sprite;

            if (spriteOriginal == null)
            {
                Debug.LogError(
                    "La carretera necesita un sprite Square.", this);

                enabled = false;
                return;
            }

            CrearCarretera();
            
            //CrearSeparador(-anchoCercano / 6f, 0);
            //CrearSeparador(anchoCercano / 6f, 1);
        }

        void CrearCarretera()
        {
            // Trabajamos sobre una copia para conservar el sprite original.
            spriteGenerado = Instantiate(spriteOriginal);

            float mitad = anchoCercano / 2f;
            float mitadLejana = mitad * escalaLejana;

            Vector2[] vertices =
            {
                ConvertirAPixeles(-mitad, alturaInferior),
                ConvertirAPixeles(mitad, alturaInferior),

                ConvertirAPixeles(-mitad, alturaCercana),
                ConvertirAPixeles(mitad, alturaCercana),

                ConvertirAPixeles(-mitadLejana, alturaHorizonte),
                ConvertirAPixeles(mitadLejana, alturaHorizonte)
            };

            ushort[] triangulos =
            {
                0, 2, 1,
                1, 2, 3,
                2, 4, 3,
                3, 4, 5
            };

            spriteGenerado.OverrideGeometry(vertices, triangulos);
            fondo.sprite = spriteGenerado;
        }

        Vector2 ConvertirAPixeles(float x, float y)
        {
            Vector3 local = transform.InverseTransformPoint(
                new Vector3(x, y, transform.position.z));

            return new Vector2(
                local.x * spriteOriginal.pixelsPerUnit
                    + spriteOriginal.pivot.x,

                local.y * spriteOriginal.pixelsPerUnit
                    + spriteOriginal.pivot.y);
        }

        void CrearSeparador(float posicionX, int indice)
        {
            GameObject objeto = new GameObject(
                "SeparadorPerspectiva_" + indice);

            // Evitamos heredar la escala de la carretera.
            objeto.transform.SetParent(transform.parent, false);

            LineRenderer linea = objeto.AddComponent<LineRenderer>();
            separadores[indice] = linea;

            linea.useWorldSpace = true;
            linea.sharedMaterial = fondo.sharedMaterial;
            linea.sortingLayerID = fondo.sortingLayerID;
            linea.sortingOrder = 1;

            linea.startColor = Color.white;
            linea.endColor = Color.white;

            linea.startWidth = 0.04f;
            linea.endWidth = 0.04f * escalaLejana;

            linea.positionCount = 3;

            linea.SetPosition(0,
                new Vector3(posicionX, alturaInferior, 0f));

            linea.SetPosition(1,
                new Vector3(posicionX, alturaCercana, 0f));

            linea.SetPosition(2,
                new Vector3(
                    posicionX * escalaLejana,
                    alturaHorizonte,
                    0f));
        }

        void OnDestroy()
        {
            if (fondo != null && spriteOriginal != null)
                fondo.sprite = spriteOriginal;

            if (spriteGenerado != null)
                Destroy(spriteGenerado);

            foreach (LineRenderer linea in separadores)
            {
                if (linea != null)
                    Destroy(linea.gameObject);
            }
        }
    }
}