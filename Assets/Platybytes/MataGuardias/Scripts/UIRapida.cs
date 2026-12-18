using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Platybytes.Guardias
{
    // Ayudas para construir la interfaz por código (HUD, mensajes y textos flotantes sobre los guardias).
    public static class UIRapida
    {
        public static readonly Color Oscuro = new Color32(30, 30, 30, 255);
        public static readonly Color Amarillo = new Color32(255, 201, 60, 255);
        public static readonly Color Rojo = new Color32(230, 57, 70, 255);
        public static readonly Color Verde = new Color32(107, 142, 90, 255);
        public static readonly Color Naranja = new Color32(242, 140, 40, 255);

        static Font fuente;

        public static Font Fuente
        {
            get
            {
                if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return fuente;
            }
        }

        public static Canvas CanvasPantalla()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            GameObject go = new GameObject("Canvas HUD");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler escalador = go.AddComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = new Vector2(1080, 1920);
            escalador.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Image Caja(Transform padre, Color color, Vector2 ancla, Vector2 posicion, Vector2 medida)
        {
            Image img = new GameObject("Caja", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(padre, false);
            img.color = color;
            img.raycastTarget = false;
            Colocar(img.rectTransform, ancla, posicion, medida);
            return img;
        }

        public static Image PantallaCompleta(Transform padre, Color color)
        {
            Image img = new GameObject("Fondo", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(padre, false);
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        public static Text Texto(Transform padre, string contenido, int tamano, Color color, Vector2 ancla, Vector2 posicion, Vector2 medida, TextAnchor alineacion = TextAnchor.MiddleCenter)
        {
            Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(padre, false);
            t.font = Fuente;
            t.text = contenido;
            t.fontSize = tamano;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = alineacion;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Colocar(t.rectTransform, ancla, posicion, medida);

            // Contorno oscuro: se lee sobre la imagen de la cámara
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Oscuro;
            o.effectDistance = new Vector2(3, -3);
            return t;
        }

        public static Button Boton(Transform padre, string etiqueta, Color fondo, Color colorTexto, Vector2 posicion, Vector2 medida, UnityAction alPulsar)
        {
            Image img = new GameObject("Boton " + etiqueta, typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(padre, false);
            img.color = fondo;
            Colocar(img.rectTransform, new Vector2(0.5f, 0.5f), posicion, medida);
            Button b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(alPulsar);
            Texto(img.transform, etiqueta, 64, colorTexto, new Vector2(0.5f, 0.5f), Vector2.zero, medida);
            return b;
        }

        static void Colocar(RectTransform rt, Vector2 ancla, Vector2 posicion, Vector2 medida)
        {
            rt.anchorMin = ancla;
            rt.anchorMax = ancla;
            rt.pivot = ancla;
            rt.anchoredPosition = posicion;
            rt.sizeDelta = medida;
        }

        // Texto flotante en el mundo 3D (el "!" de aviso, "¡BOOM!", las estrellas al noquear).
        // Siempre mira a la cámara.
        public static Text TextoFlotante(Transform padre, string contenido, Color color, float altura)
        {
            GameObject go = new GameObject("Texto flotante");
            go.transform.SetParent(padre, false);
            go.transform.localPosition = new Vector3(0, altura, 0);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(200, 100);
            rt.localScale = Vector3.one * 0.0006f; // 200 x 0.0006 = 12 cm de ancho
            go.AddComponent<MirarCamara>();

            Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(go.transform, false);
            t.font = Fuente;
            t.text = contenido;
            t.fontSize = 80;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.sizeDelta = rt.sizeDelta;
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Oscuro;
            o.effectDistance = new Vector2(4, -4);
            return t;
        }
    }

    // Gira el objeto para que siempre mire a la cámara
    public class MirarCamara : MonoBehaviour
    {
        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
