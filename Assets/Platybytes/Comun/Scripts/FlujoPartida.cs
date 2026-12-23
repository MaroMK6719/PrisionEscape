using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Platybytes.Drones;
using Platybytes.Guardias;
using Platybytes.Llave;
using Platybytes.Minijuegos;
using Platybytes.PrisonRun;

namespace Platybytes.Comun
{
    // Lleva la partida completa: el orden de las pruebas, las 3 vidas compartidas y los puntos totales.
    //
    // Orden de la historia (GDD): Menú -> 1. Press the Button! (abrir la celda) -> 2. Rescata la llave (llave del tejado)
    // -> 3. Peta Drones VR (drones del perímetro) -> 4. Mata Guardias AR (torre de control) -> 5. Prison Run (huida) -> Menú.
    // Prison Run (Lluís) tiene una sola vida: si te pillan ahí, la fuga termina aunque queden vidas.
    //
    // Al acabar cada prueba aparece una pantalla intermedia con la historia y botones para seguir,
    // reintentar o VOLVER AL MENÚ. También sale al probar una prueba suelta desde el menú.
    // Si se abre la escena de un minijuego directamente en el editor, esto no existe y el minijuego funciona solo.
    public class FlujoPartida : MonoBehaviour
    {
        // Nombres de las escenas (tienen que estar en Build Profiles > Scene List)
        public const string EscenaMenu = "Menu";
        public const string EscenaPressTheButton = "PressTheButton";
        public const string EscenaRescataLaLlave = "RescataLaLlave";
        public const string EscenaPetaDrones = "PetaDrones";
        public const string EscenaMataGuardias = "MataGuardias";
        public const string EscenaPetaDrones = "PetaDrones";
        public const string EscenaPrisonRun = "PrisonRun";

        // Orden de la partida
        static readonly string[] Orden = { EscenaPressTheButton, EscenaRescataLaLlave, EscenaPetaDrones, EscenaMataGuardias, EscenaPrisonRun };

        // Texto de la historia que se lee ANTES de cada prueba (pantallas intermedias del GDD)
        static readonly Dictionary<string, string> Historia = new Dictionary<string, string>
        {
            { EscenaRescataLaLlave, "La puerta de la celda se abre sin hacer ruido.\nYa estás en el pasillo: ahora necesitas la llave del tejado." },
            { EscenaPetaDrones, "¡Tienes la llave!\nAl salir al tejado, los drones de vigilancia patrullan el perímetro. Derríbalos con la mirada." },
            { EscenaMataGuardias, "Los drones han caído.\nDesde la torre de control, los guardias del patio te buscan. Noquéalos antes de que disparen." },
            { EscenaPrisonRun, "La torre se ha quedado sin vigilancia.\nSolo queda una cosa: correr." },
        };

        public const int VidasIniciales = 3;
        const string ClaveRecord = "PrisonEscape.Record";

        static readonly Color Fondo = new Color(0.12f, 0.12f, 0.12f, 0.94f);
        static readonly Color Amarillo = new Color32(255, 201, 60, 255);
        static readonly Color Rojo = new Color32(230, 57, 70, 255);
        static readonly Color Gris = new Color32(58, 63, 71, 255);
        static readonly Color Oscuro = new Color32(30, 30, 30, 255);

        // Resultado de la última partida, para que lo enseñe el menú
        public static bool HayResultado;
        public static bool UltimaFugaConseguida;
        public static int UltimosPuntos;
        public static bool UltimoRecordNuevo;

        public static int Record
        {
            get { return PlayerPrefs.GetInt(ClaveRecord, 0); }
        }

        static FlujoPartida instancia;

        bool modoPrueba;      // true = una prueba suelta desde el menú (no hay partida)
        int vidas;
        int puntos;
        bool pantallaAbierta;

        // ---------------- Desde el menú ----------------

        static FlujoPartida Crear(bool prueba)
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("Flujo de la partida");
                instancia = go.AddComponent<FlujoPartida>();
                DontDestroyOnLoad(go);
            }
            instancia.modoPrueba = prueba;
            instancia.vidas = VidasIniciales;
            instancia.puntos = 0;
            return instancia;
        }

        public static void EmpezarPartida()
        {
            Crear(false);
            HayResultado = false;
            Cargar(Orden[0]);
        }

        // Abre un minijuego suelto (modo de prueba): al acabar se puede reintentar o volver al menú
        public static void ProbarMinijuego(string escena)
        {
            Crear(true);
            Cargar(escena);
        }

        static void Cargar(string escena)
        {
            // El laberinto y los drones se ponen solos en horizontal; todo lo demás va en vertical
            if (escena != EscenaRescataLaLlave && escena != EscenaPetaDrones) Screen.orientation = ScreenOrientation.Portrait;
            if (instancia != null) instancia.pantallaAbierta = false;
            SceneManager.LoadScene(escena);
        }

        static string Siguiente(string escena)
        {
            int i = System.Array.IndexOf(Orden, escena);
            if (i < 0 || i + 1 >= Orden.Length) return null;
            return Orden[i + 1];
        }

        // ---------------- Conexión con los minijuegos ----------------

        void OnEnable()
        {
            SceneManager.sceneLoaded += AlCargarEscena;
            ConexionPartida.AlTerminar += AlTerminarRescataLaLlave;
            ConexionPetaDrones.AlTerminar += AlTerminarPetaDrones;
            ConexionMataGuardias.AlTerminar += AlTerminarMataGuardias;
            ConexionPrisonRun.AlTerminar += AlTerminarPrisonRun;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            ConexionPartida.AlTerminar -= AlTerminarRescataLaLlave;
            ConexionPetaDrones.AlTerminar -= AlTerminarPetaDrones;
            ConexionMataGuardias.AlTerminar -= AlTerminarMataGuardias;
            ConexionPrisonRun.AlTerminar -= AlTerminarPrisonRun;
        }

        void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            // Cada minijuego recibe las vidas que le quedan al jugador
            if (escena.name == EscenaPressTheButton)
            {
                // El minijuego de Víctor avisa con el evento Finished al enseñar su resultado
                PressTheButtonGame juego = FindFirstObjectByType<PressTheButtonGame>();
                if (juego != null) juego.Finished += AlTerminarPressTheButton;
                else Debug.LogWarning("FlujoPartida: no encuentro PressTheButtonGame en la escena " + escena.name);
            }
            else if (escena.name == EscenaRescataLaLlave) ConexionPartida.Vidas = vidas;
            else if (escena.name == EscenaPetaDrones) ConexionPetaDrones.Vidas = vidas;
            else if (escena.name == EscenaMataGuardias) ConexionMataGuardias.Vidas = vidas;
        }

        // Press the Button! no lleva vidas propias: un fallo quita una vida aquí
        void AlTerminarPressTheButton(bool gano, int puntosPrueba)
        {
            int vidasDespues = gano ? vidas : vidas - 1;
            PruebaTerminada(EscenaPressTheButton, gano, puntosPrueba, vidasDespues);
        }

        void AlTerminarRescataLaLlave(bool superado, int puntosPrueba)
        {
            PruebaTerminada(EscenaRescataLaLlave, superado, puntosPrueba, ConexionPartida.Vidas);
        }

        void AlTerminarPetaDrones(bool superado, int puntosPrueba)
        {
            PruebaTerminada(EscenaPetaDrones, superado, puntosPrueba, ConexionPetaDrones.Vidas);
        }

        void AlTerminarMataGuardias(bool superado, int puntosPrueba)
        {
            PruebaTerminada(EscenaMataGuardias, superado, puntosPrueba, ConexionMataGuardias.Vidas);
        }

        // Prison Run no da puntos y tiene una sola vida: si te pillan, se acaba la fuga
        void AlTerminarPrisonRun(bool superado)
        {
            PruebaTerminada(EscenaPrisonRun, superado, 0, superado ? vidas : 0);
        }

        // ---------------- Pantalla al acabar cada prueba ----------------

        void PruebaTerminada(string escena, bool superado, int puntosPrueba, int vidasRestantes)
        {
            if (pantallaAbierta) return;
            pantallaAbierta = true;

            if (modoPrueba)
            {
                MostrarPantalla(superado ? "¡SUPERADO!" : "¡PILLADO!", superado ? Amarillo : Rojo,
                    "Puntos: " + puntosPrueba,
                    new Opcion("REINTENTAR", () => ProbarMinijuego(escena), true),
                    new Opcion("MENÚ", VolverAlMenu, false));
                return;
            }

            vidas = Mathf.Max(0, vidasRestantes);
            puntos += puntosPrueba;
            string marcador = "\n\n<size=44>Vidas: " + Vidas() + "     Puntos: " + puntos + "</size>";

            if (superado)
            {
                string siguiente = Siguiente(escena);
                if (siguiente == null)
                {
                    MostrarPantalla("¡HAS ESCAPADO!", Amarillo, "Has superado todas las pruebas de la fuga." + marcador,
                        new Opcion("MENÚ", () => TerminarPartida(true), true));
                }
                else
                {
                    MostrarPantalla("¡PRUEBA SUPERADA!", Amarillo, Historia[siguiente] + marcador,
                        new Opcion("SIGUIENTE PRUEBA", () => Cargar(siguiente), true),
                        new Opcion("MENÚ", VolverAlMenu, false));
                }
            }
            else if (vidas > 0)
            {
                MostrarPantalla("¡PILLADO!", Rojo, "Los guardias casi te atrapan. Puedes volver a intentarlo." + marcador,
                    new Opcion("REINTENTAR", () => Cargar(escena), true),
                    new Opcion("MENÚ", VolverAlMenu, false));
            }
            else
            {
                string motivo = escena == EscenaPrisonRun
                    ? "Te han cazado en plena huida y vuelves a la celda."
                    : "Te has quedado sin vidas y vuelves a la celda.";
                MostrarPantalla("¡FUGA FALLIDA!", Rojo, motivo + marcador,
                    new Opcion("MENÚ", () => TerminarPartida(false), true));
            }
        }

<<<<<<< Updated upstream
        string Vidas()
        {
            string texto = "";
            for (int i = 0; i < VidasIniciales; i++) texto += i < vidas ? "●" : "○";
            return texto;
=======

        // Prueba 3: Mata Guardias AR
        void AlTerminarMataGuardias(bool superado, int puntosPrueba)
        {
            vidas = ConexionMataGuardias.Vidas;
            puntos += puntosPrueba;

            if (superado)
            {
                Cargar(EscenaPetaDrones); // siguiente prueba
            }
            else if (vidas > 0)
            {
                Cargar(EscenaMataGuardias);
            }
            else
            {
                TerminarPartida(false);
            }
        }


        void AlTerminarPetaDrones(bool superado, int puntosPrueba)
        {
            vidas = ConexionMataGuardias.Vidas;
            puntos += puntosPrueba;

            if (superado)
            {
                Cargar(EscenaPrisonRun);
            }
            else if (vidas > 0)
            {
                Cargar(EscenaPetaDrones);
            }
            else
            {
                TerminarPartida(false);
            }
>>>>>>> Stashed changes
        }

        // Abandona la partida (o la prueba suelta) sin guardar resultado
        void VolverAlMenu()
        {
            HayResultado = false;
            instancia = null;
            Destroy(gameObject);
            Cargar(EscenaMenu);
        }

        void TerminarPartida(bool fuga)
        {
            HayResultado = true;
            UltimaFugaConseguida = fuga;
            UltimosPuntos = puntos;
            UltimoRecordNuevo = puntos > Record;
            if (UltimoRecordNuevo)
            {
                PlayerPrefs.SetInt(ClaveRecord, puntos);
                PlayerPrefs.Save();
            }

            instancia = null;
            Destroy(gameObject);
            Cargar(EscenaMenu);
        }

        // ---------------- Construcción de la pantalla ----------------

        struct Opcion
        {
            public string etiqueta;
            public UnityAction accion;
            public bool principal;

            public Opcion(string etiqueta, UnityAction accion, bool principal)
            {
                this.etiqueta = etiqueta;
                this.accion = accion;
                this.principal = principal;
            }
        }

        // Se dibuja encima del minijuego (en su escena: desaparece sola al cargar la siguiente)
        void MostrarPantalla(string titulo, Color colorTitulo, string texto, params Opcion[] opciones)
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            bool horizontal = Screen.width > Screen.height;
            GameObject go = new GameObject("Pantalla entre pruebas");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // por encima de cualquier HUD de los minijuegos
            CanvasScaler escalador = go.AddComponent<CanvasScaler>();
            escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalador.referenceResolution = horizontal ? new Vector2(1920, 1080) : new Vector2(1080, 1920);
            escalador.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            Transform raiz = go.transform;

            // Fondo que tapa el juego y bloquea los toques
            Image fondo = new GameObject("Fondo", typeof(RectTransform)).AddComponent<Image>();
            fondo.transform.SetParent(raiz, false);
            fondo.color = Fondo;
            fondo.rectTransform.anchorMin = Vector2.zero;
            fondo.rectTransform.anchorMax = Vector2.one;
            fondo.rectTransform.offsetMin = Vector2.zero;
            fondo.rectTransform.offsetMax = Vector2.zero;

            float y = horizontal ? 330 : 560;
            Texto(raiz, titulo, horizontal ? 110 : 120, colorTitulo, new Vector2(0, y), new Vector2(1600, 170));
            Texto(raiz, texto, 50, Color.white, new Vector2(0, horizontal ? 90 : 190), new Vector2(horizontal ? 1500 : 940, 420));

            float yBoton = horizontal ? -200 : -260;
            float paso = horizontal ? 170 : 220;
            float ancho = horizontal ? 640 : 760;
            for (int i = 0; i < opciones.Length; i++)
            {
                Opcion o = opciones[i];
                Vector2 pos = horizontal && opciones.Length == 2
                    ? new Vector2(i == 0 ? -350 : 350, yBoton)    // en horizontal, botones uno al lado del otro
                    : new Vector2(0, yBoton - i * paso);
                Boton(raiz, o.etiqueta, o.principal ? Amarillo : Gris, o.principal ? Oscuro : Color.white, pos, new Vector2(ancho, 170), o.accion);
            }
        }

        static Text Texto(Transform padre, string contenido, int tamano, Color color, Vector2 posicion, Vector2 medida)
        {
            Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(padre, false);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = contenido;
            t.fontSize = tamano;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.rectTransform.anchoredPosition = posicion;
            t.rectTransform.sizeDelta = medida;
            return t;
        }

        static void Boton(Transform padre, string etiqueta, Color colorFondo, Color colorTexto, Vector2 posicion, Vector2 medida, UnityAction alPulsar)
        {
            Image img = new GameObject("Boton " + etiqueta, typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(padre, false);
            img.color = colorFondo;
            img.rectTransform.anchoredPosition = posicion;
            img.rectTransform.sizeDelta = medida;
            Button b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(alPulsar);
            Text t = Texto(img.transform, etiqueta, 60, colorTexto, Vector2.zero, medida);
            t.rectTransform.anchoredPosition = Vector2.zero;
        }
    }
}
