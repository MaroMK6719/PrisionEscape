using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Platybytes.Drones
{
    // 6.3 Peta Drones VR
    // El preso está en el tejado de la prisión y lo vigilan drones. El móvil va en un visor tipo Cardboard.
    //  - Se mira moviendo la cabeza (giroscopio). La pantalla se parte en dos: una imagen por ojo.
    //  - Para reventar un dron hay que mantener la mirilla encima 0,7 segundos.
    //  - Sale un dron cada 2,2 segundos, 15 en total (33 segundos de prueba). Nunca hay dos a la vez.
    //    Siempre aparecen por delante o a los lados.
    //  - Cada dron vive 2,2 segundos. Cada 3 drones que explotan, se pierde una vida.
    //  - Se supera llegando al final con al menos una vida.
    //
    // En el ordenador (sin giroscopio) se mira con el ratón.
    public class PetaDrones : MonoBehaviour
    {
        // ---------------- Ajustes de diseño (GDD 6.3) ----------------
        public const int TotalDrones = 15;
        const float Intervalo = Dron.TiempoVida; // segundos entre drones: lo mismo que vive cada dron
        const float TiempoMirada = 0.7f;         // segundos mirando un dron para reventarlo
        const float MargenMirada = 0.2f;         // segundos que se puede salir del dron sin perder la carga
        const float AnguloMaximo = 90f;          // los drones salen como mucho a 90° de donde mira el jugador
        const float DistanciaMin = 4f;           // metros
        const float DistanciaMax = 6f;
        const int ExplosionesPorVida = 3;
        const float SeparacionOjos = 0.064f;     // metros entre las dos cámaras
        const float CampoVision = 80f;           // grados de cada ojo
        const float SensibilidadRaton = 0.15f;

        static readonly Color Amarillo = new Color32(255, 201, 60, 255);
        static readonly Color Rojo = new Color32(230, 57, 70, 255);
        static readonly Color Naranja = new Color32(239, 159, 39, 255);
        static readonly Color Cielo = new Color32(27, 23, 64, 255);

        enum Fase { Instruccion, Jugando, Terminado }

        Fase fase = Fase.Instruccion;
        Transform cabeza;
        AttitudeSensor giroscopio;
        bool calibrado;
        float giroInicial;
        float giroRaton, inclinacionRaton;

        float tiempoPartida;
        int puntos, abatidos, explosiones, aparecidos;
        bool puedeReintentar;
        readonly List<Dron> drones = new List<Dron>();

        // Mirada
        Dron objetivo;
        float carga;
        float sinMirar;

        // HUD
        Font fuente;
        Text textoPuntos, textoTiempo, textoVidas, textoDrones, textoBoom, textoMensaje, flechaIzq, flechaDer;
        Image anilloCarga;

        // ---------------- Inicio ----------------

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;   // en el visor el móvil va en horizontal
            Screen.sleepTimeout = SleepTimeout.NeverSleep;           // que no se apague la pantalla dentro del visor
            if (ConexionPetaDrones.Vidas <= 0) ConexionPetaDrones.Vidas = ConexionPetaDrones.VidasMaximas;
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CrearEscenario();
            CrearCabeza();
            CrearHud();
            EncenderGiroscopio();
            ActualizarHud();
            StartCoroutine(Partida());
        }

        IEnumerator Partida()
        {
            // Instrucción corta al estilo WarioWare (GDD, apartado 4)
            textoMensaje.text = "¡REVIENTA!";
            textoMensaje.color = Amarillo;
            yield return new WaitForSeconds(1.5f);
            textoMensaje.text = "";
            fase = Fase.Jugando;

            // Un dron cada 2,2 segundos. Si el jugador lo revienta antes, el siguiente espera a su turno.
            // También se espera a que el anterior haya terminado, para que nunca haya dos a la vez.
            while (aparecidos < TotalDrones && fase == Fase.Jugando)
            {
                SacarDron();
                float salida = Time.time;
                while ((Time.time - salida < Intervalo || drones.Count > 0) && fase == Fase.Jugando) yield return null;
            }

            if (fase == Fase.Jugando) Terminar(true);
        }

        void Update()
        {
            MoverCabeza();

            if (fase == Fase.Jugando)
            {
                tiempoPartida += Time.deltaTime;
                Mirar();
                ActualizarFlechas();
            }
            else if (fase == Fase.Terminado)
            {
                ComprobarReintento();
            }

            ActualizarHud();
        }

        // ---------------- Cabeza: dos cámaras y giroscopio ----------------

        void CrearCabeza()
        {
            Camera vieja = Camera.main;
            if (vieja != null) Destroy(vieja.gameObject);

            cabeza = new GameObject("Cabeza").transform;
            cabeza.position = new Vector3(0, 1.6f, 0);   // altura de los ojos
            cabeza.gameObject.AddComponent<AudioListener>();

            // Una cámara por ojo, cada una en media pantalla y un poco separadas
            CrearOjo("Ojo izquierdo", -SeparacionOjos / 2f, new Rect(0, 0, 0.5f, 1));
            CrearOjo("Ojo derecho", SeparacionOjos / 2f, new Rect(0.5f, 0, 0.5f, 1));
        }

        void CrearOjo(string nombre, float x, Rect zona)
        {
            GameObject go = new GameObject(nombre);
            go.transform.SetParent(cabeza, false);
            go.transform.localPosition = new Vector3(x, 0, 0);

            Camera cam = go.AddComponent<Camera>();
            cam.rect = zona;
            cam.fieldOfView = CampoVision;
            cam.nearClipPlane = 0.05f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Cielo;
            if (x < 0) go.tag = "MainCamera";
        }

        void EncenderGiroscopio()
        {
            giroscopio = AttitudeSensor.current;
            if (giroscopio != null) InputSystem.EnableDevice(giroscopio);
        }

        void MoverCabeza()
        {
            if (giroscopio != null && giroscopio.enabled)
            {
                Quaternion q = giroscopio.attitude.ReadValue();
                if (q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0) return;   // el sensor aún no ha enviado datos

                // Conversión típica del giroscopio de Android a los ejes de Unity (móvil en horizontal).
                // Si al probarlo la vista va al revés, es aquí donde hay que tocar.
                Quaternion rotacion = Quaternion.Euler(90f, 0, 0) * new Quaternion(q.x, q.y, -q.z, -q.w);

                // La primera lectura marca "delante": así el jugador empieza mirando al centro de la escena
                if (!calibrado)
                {
                    giroInicial = rotacion.eulerAngles.y;
                    calibrado = true;
                }
                cabeza.rotation = Quaternion.Euler(0, -giroInicial, 0) * rotacion;
            }
            else
            {
                // En el ordenador se mira con el ratón
                Mouse raton = Mouse.current;
                if (raton != null)
                {
                    Vector2 movimiento = raton.delta.ReadValue();
                    giroRaton += movimiento.x * SensibilidadRaton;
                    inclinacionRaton = Mathf.Clamp(inclinacionRaton - movimiento.y * SensibilidadRaton, -80f, 80f);
                }
                cabeza.rotation = Quaternion.Euler(inclinacionRaton, giroRaton, 0);
            }
        }

        // ---------------- Drones ----------------

        void SacarDron()
        {
            // Por delante o a los lados, nunca a la espalda
            float giro = cabeza.eulerAngles.y + Random.Range(-AnguloMaximo, AnguloMaximo);
            float altura = Random.Range(-5f, 30f);
            float distancia = Random.Range(DistanciaMin, DistanciaMax);
            Vector3 direccion = Quaternion.Euler(-altura, giro, 0) * Vector3.forward;
            Vector3 posicion = cabeza.position + direccion * distancia;

            // Dificultad: drones 1-5 quietos, 6-10 de lado, 11-15 de lado y en vertical
            int movimiento = 0;
            if (aparecidos >= 10) movimiento = 2;
            else if (aparecidos >= 5) movimiento = 1;

            drones.Add(Dron.Crear(this, posicion, cabeza.position, movimiento));
            aparecidos++;
        }

        // Rayo desde el centro de la vista: si toca un dron, se va cargando la mirilla
        void Mirar()
        {
            Dron mirado = null;
            RaycastHit golpe;
            if (Physics.Raycast(cabeza.position, cabeza.forward, out golpe, 50f))
            {
                mirado = golpe.collider.GetComponentInParent<Dron>();
            }

            if (mirado != null)
            {
                if (mirado != objetivo)
                {
                    objetivo = mirado;
                    carga = 0;
                }
                carga += Time.deltaTime;
                sinMirar = 0;
                if (carga >= TiempoMirada) Reventar(objetivo);
            }
            else
            {
                // Pequeño margen para no perder la carga al seguir a un dron que se mueve
                sinMirar += Time.deltaTime;
                if (sinMirar > MargenMirada)
                {
                    objetivo = null;
                    carga = 0;
                }
            }

            anilloCarga.fillAmount = carga / TiempoMirada;
        }

        void Reventar(Dron d)
        {
            drones.Remove(d);
            puntos++;
            abatidos++;
            d.Reventar();
            objetivo = null;
            carga = 0;
        }

        // Lo llama el dron cuando se le acaba el tiempo
        public void DronExplota(Dron d)
        {
            drones.Remove(d);
            if (d == objetivo)
            {
                objetivo = null;
                carga = 0;
            }

            explosiones++;
            if (explosiones >= ExplosionesPorVida)
            {
                explosiones = 0;
                ConexionPetaDrones.PerderVida();
                if (ConexionPetaDrones.Vidas <= 0) Terminar(false);
            }
        }

        // Flecha roja en el lado por el que hay un dron fuera de la vista
        void ActualizarFlechas()
        {
            bool izquierda = false, derecha = false;
            Vector3 delante = cabeza.forward;
            delante.y = 0;

            foreach (Dron d in drones)
            {
                if (d == null) continue;
                Vector3 hacia = d.transform.position - cabeza.position;
                hacia.y = 0;
                float angulo = Vector3.SignedAngle(delante, hacia, Vector3.up);
                if (angulo < -35f) izquierda = true;
                else if (angulo > 35f) derecha = true;
            }

            flechaIzq.enabled = izquierda;
            flechaDer.enabled = derecha;
        }

        // ---------------- Final ----------------

        void Terminar(bool superado)
        {
            if (fase == Fase.Terminado) return;
            fase = Fase.Terminado;

            foreach (Dron d in drones) if (d != null) Destroy(d.gameObject);
            drones.Clear();
            flechaIzq.enabled = false;
            flechaDer.enabled = false;
            anilloCarga.fillAmount = 0;

            textoMensaje.text = (superado ? "¡SUPERADO!" : "¡PILLADO!") + "\n<size=34>Puntos: " + puntos + "</size>";
            textoMensaje.color = superado ? Amarillo : Rojo;
            StartCoroutine(Final(superado));
        }

        IEnumerator Final(bool superado)
        {
            yield return new WaitForSeconds(2.5f);

            if (ConexionPetaDrones.HayPartidaConectada)
            {
                ConexionPetaDrones.Terminar(superado, puntos);   // el flujo de la partida carga la siguiente escena
            }
            else
            {
                textoMensaje.text += "\n<size=26>Toca la pantalla para repetir</size>";
                puedeReintentar = true;
            }
        }

        // Solo cuando se prueba el minijuego suelto
        void ComprobarReintento()
        {
            if (!puedeReintentar) return;

            bool toque = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (toque || clic)
            {
                ConexionPetaDrones.Vidas = ConexionPetaDrones.VidasMaximas;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        // ---------------- Escenario: tejado de la prisión de noche ----------------

        void CrearEscenario()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.35f, 0.45f);

            GameObject luzGo = new GameObject("Luz de la luna");
            Light luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 0.8f;
            luzGo.transform.rotation = Quaternion.Euler(50f, -30f, 0);

            Transform escena = new GameObject("Tejado").transform;
            Color grisSuelo = new Color32(95, 94, 90, 255);
            Color oscuro = new Color32(44, 44, 42, 255);
            Color edificio = new Color32(40, 36, 70, 255);

            // Suelo del tejado
            Piezas.Crear(PrimitiveType.Plane, "Suelo", escena, Vector3.zero, new Vector3(3f, 1f, 3f), grisSuelo);

            // Valla en círculo alrededor del jugador
            int postes = 36;
            float radio = 9f;
            for (int i = 0; i < postes; i++)
            {
                float a = i * Mathf.PI * 2f / postes;
                float b = (i + 1) * Mathf.PI * 2f / postes;
                Vector3 p1 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radio;
                Vector3 p2 = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radio;
                float largo = Vector3.Distance(p1, p2);

                Piezas.Crear(PrimitiveType.Cube, "Poste", escena, p1 + Vector3.up * 0.7f, new Vector3(0.1f, 1.4f, 0.1f), oscuro);
                for (int alto = 0; alto < 2; alto++)
                {
                    GameObject barra = Piezas.Crear(PrimitiveType.Cube, "Barra", escena, (p1 + p2) / 2f + Vector3.up * (0.6f + alto * 0.7f),
                        new Vector3(0.05f, 0.05f, largo), oscuro);
                    barra.transform.rotation = Quaternion.LookRotation(p2 - p1);
                }
            }

            // Torres de vigilancia con foco
            Torre(escena, new Vector3(-12f, 0, 12f));
            Torre(escena, new Vector3(14f, 0, 8f));
            Torre(escena, new Vector3(4f, 0, -16f));

            // Resto de la prisión al fondo
            Piezas.Crear(PrimitiveType.Cube, "Edificio", escena, new Vector3(-5f, 4f, 25f), new Vector3(14f, 8f, 6f), edificio);
            Piezas.Crear(PrimitiveType.Cube, "Edificio", escena, new Vector3(18f, 3f, 20f), new Vector3(10f, 6f, 6f), edificio);
            Piezas.Crear(PrimitiveType.Cube, "Edificio", escena, new Vector3(-22f, 5f, -5f), new Vector3(6f, 10f, 14f), edificio);

            // Luna
            Piezas.Crear(PrimitiveType.Sphere, "Luna", escena, new Vector3(25f, 30f, 40f), Vector3.one * 5f, new Color32(241, 239, 232, 255));
        }

        void Torre(Transform padre, Vector3 posicion)
        {
            Color gris = new Color32(68, 68, 65, 255);
            Piezas.Crear(PrimitiveType.Cube, "Torre", padre, posicion + Vector3.up * 3f, new Vector3(1.2f, 6f, 1.2f), gris);
            Piezas.Crear(PrimitiveType.Cube, "Caseta", padre, posicion + Vector3.up * 6.5f, new Vector3(2f, 1f, 2f), new Color32(44, 44, 42, 255));
            Piezas.Crear(PrimitiveType.Sphere, "Foco", padre, posicion + Vector3.up * 6.5f, Vector3.one * 0.6f, Amarillo);
        }

        // ---------------- HUD flotante a 2 metros ----------------

        void CrearHud()
        {
            GameObject go = new GameObject("HUD");
            go.transform.SetParent(cabeza, false);
            go.transform.localPosition = new Vector3(0, 0, 2f);
            go.transform.localScale = Vector3.one * 0.0025f;   // 600 x 400 píxeles = 1,5 x 1 metros

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 400);
            Transform hud = go.transform;

            // Panel de arriba: puntos a la izquierda, tiempo en el centro y vidas a la derecha (igual que el resto de minijuegos)
            Caja(hud, new Color(0, 0, 0, 0.6f), new Vector2(0, 160), new Vector2(560, 90), null);
            textoPuntos = Texto(hud, 30, TextAnchor.MiddleLeft, Amarillo, new Vector2(-150, 180), new Vector2(240, 40));
            textoTiempo = Texto(hud, 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0, 180), new Vector2(120, 40));
            textoVidas = Texto(hud, 30, TextAnchor.MiddleRight, Rojo, new Vector2(150, 180), new Vector2(240, 40));
            textoDrones = Texto(hud, 24, TextAnchor.MiddleLeft, Color.white, new Vector2(-150, 140), new Vector2(240, 36));
            textoBoom = Texto(hud, 24, TextAnchor.MiddleRight, Naranja, new Vector2(150, 140), new Vector2(240, 36));

            // Mirilla: anillo gris de fondo, anillo amarillo que se va llenando y punto central
            Caja(hud, new Color(1, 1, 1, 0.35f), Vector2.zero, new Vector2(60, 60), Circulo(0.18f));
            anilloCarga = Caja(hud, Amarillo, Vector2.zero, new Vector2(60, 60), Circulo(0.18f));
            anilloCarga.type = Image.Type.Filled;
            anilloCarga.fillMethod = Image.FillMethod.Radial360;
            anilloCarga.fillOrigin = (int)Image.Origin360.Top;
            anilloCarga.fillClockwise = true;
            anilloCarga.fillAmount = 0;
            Caja(hud, Color.white, Vector2.zero, new Vector2(8, 8), Circulo(1f));

            // Flechas de drones fuera de la vista
            flechaIzq = Texto(hud, 90, TextAnchor.MiddleCenter, Rojo, new Vector2(-250, 0), new Vector2(80, 120));
            flechaIzq.text = "<";
            flechaDer = Texto(hud, 90, TextAnchor.MiddleCenter, Rojo, new Vector2(250, 0), new Vector2(80, 120));
            flechaDer.text = ">";
            flechaIzq.enabled = false;
            flechaDer.enabled = false;

            // Mensajes grandes ("¡REVIENTA!", "¡SUPERADO!", "¡PILLADO!")
            textoMensaje = Texto(hud, 56, TextAnchor.MiddleCenter, Amarillo, new Vector2(0, -100), new Vector2(560, 200));
            textoMensaje.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
        }

        void ActualizarHud()
        {
            textoPuntos.text = puntos + " PTS";

            // Cuenta atrás: 15 drones x 2,2 segundos = 33 segundos
            int segundos = Mathf.CeilToInt(Mathf.Max(0, TotalDrones * Intervalo - tiempoPartida));
            textoTiempo.text = (segundos / 60) + ":" + (segundos % 60).ToString("00");

            string vidas = "";
            for (int i = 0; i < ConexionPetaDrones.VidasMaximas; i++) vidas += i < ConexionPetaDrones.Vidas ? "●" : "○";
            textoVidas.text = vidas;

            textoDrones.text = "DRONES " + abatidos + "/" + TotalDrones;

            string boom = "BOOM ";
            for (int i = 0; i < ExplosionesPorVida; i++) boom += i < explosiones ? "●" : "○";
            textoBoom.text = boom;
        }

        // ---------------- Ayudas para la interfaz ----------------

        Text Texto(Transform padre, int tamano, TextAnchor alineacion, Color color, Vector2 posicion, Vector2 medida)
        {
            Text t = new GameObject("Texto", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(padre, false);
            t.font = fuente;
            t.fontSize = tamano;
            t.fontStyle = FontStyle.Bold;
            t.alignment = alineacion;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.rectTransform.anchoredPosition = posicion;
            t.rectTransform.sizeDelta = medida;
            return t;
        }

        Image Caja(Transform padre, Color color, Vector2 posicion, Vector2 medida, Sprite forma)
        {
            Image img = new GameObject("Caja", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(padre, false);
            img.color = color;
            img.sprite = forma;
            img.raycastTarget = false;
            img.rectTransform.anchoredPosition = posicion;
            img.rectTransform.sizeDelta = medida;
            return img;
        }

        // Dibuja un círculo (grosor 1) o un anillo (grosor menor que 1) en una textura
        static Sprite Circulo(float grosor)
        {
            int n = 128;
            Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float radio = n / 2f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radio, radio)) / radio;
                    bool dentro = d <= 1f && d >= 1f - grosor;
                    tex.SetPixel(x, y, dentro ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
