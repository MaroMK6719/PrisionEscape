using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if PLATYBYTES_AR
using Unity.XR.CoreUtils;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#endif

namespace Platybytes.Guardias
{
    // 6.4 Mata Guardias AR
    // A través de la cámara, una mesa o el suelo se convierte en el patio de la prisión en miniatura.
    // Van apareciendo guardias: si les sale un "!" encima, van a disparar. Tócalos antes para noquearlos.
    //  - Guardia normal: 1 toque, 1 punto.   - Jefe de turno: 2 toques, 2 puntos.
    //  - Pellizco con dos dedos: granada de gas que noquea a todos (un solo uso).
    // Se supera aguantando hasta el final del tiempo con vidas. Cada disparo quita una vida global.
    //
    // Dos modos:
    //  - AR (móvil con ARCore y AR Foundation instalado): se toca una superficie real para colocar el patio.
    //  - Simulación (editor de Unity, o móvil sin AR): el patio aparece sobre una mesa virtual.
    //    En el ordenador: clic = tocar, tecla G o clic derecho = granada de gas.
    public class MataGuardias : MonoBehaviour
    {
        // ---------------- Ajustes de diseño (GDD 6.4) ----------------
        const float Duracion = 45f;
        const float RadioPatio = 0.25f;            // metros
        const float IntervaloInicial = 1.2f;       // segundos entre guardias al principio
        const float IntervaloFinal = 0.45f;        // ... y al final
        const int MaxGuardiasInicial = 3;          // guardias a la vez al principio
        const int MaxGuardiasFinal = 7;            // ... y al final
        const float ProbJefeInicial = 0.1f;        // probabilidad de jefe al principio
        const float ProbJefeFinal = 0.5f;          // ... y al final
        const float AvisoInicial = 1.2f;           // segundos que dura el "!" antes del disparo
        const float AvisoFinal = 0.6f;

        enum Fase { Colocando, Instruccion, Jugando, Terminado }

        Fase fase = Fase.Colocando;
        bool modoAR;
        Camera camara;
        Vector3 centroPatio;
        float tiempoRestante = Duracion;
        float relojAparicion;
        int puntos;
        bool gasDisponible = true;
        float distanciaInicialPellizco;
        readonly List<GuardiaAR> guardias = new List<GuardiaAR>();

        // HUD
        Canvas canvas;
        Text textoPuntos, textoTiempo, textoVidas, textoAyuda, textoGas, textoMensaje;
        Image panelMensaje, destello;

#if PLATYBYTES_AR
        ARRaycastManager raycastManager;
        static readonly List<ARRaycastHit> impactos = new List<ARRaycastHit>();
        GameObject indicador;
        float relojColocacion;
        Button botonSinAR;
        const float EsperaBotonSinAR = 8f;   // segundos buscando mesa antes de ofrecer jugar sin AR
#endif

        // ---------------- Inicio ----------------

        IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            if (ConexionMataGuardias.Vidas <= 0) ConexionMataGuardias.Vidas = ConexionMataGuardias.VidasMaximas;

            AsegurarLuz();
            CrearHud();

            // Decidir el modo: AR solo en el móvil, con AR Foundation y si el dispositivo lo admite
            yield return ComprobarAR();

            if (modoAR)
            {
                textoAyuda.text = "Apunta a una mesa o al suelo,\nmueve un poco el móvil y toca la pantalla\npara colocar el patio";
            }
            else
            {
                PrepararSimulacion();
                ColocarPatio(Vector3.zero);
            }
            ActualizarHud();
        }

        IEnumerator ComprobarAR()
        {
            modoAR = false;
#if PLATYBYTES_AR
            raycastManager = FindFirstObjectByType<ARRaycastManager>();
            if (!Application.isEditor && raycastManager != null)
            {
                if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability)
                {
                    yield return ARSession.CheckAvailability();
                }
                modoAR = ARSession.state != ARSessionState.Unsupported && ARSession.state != ARSessionState.None;
            }

            if (modoAR)
            {
                camara = Camera.main;
                CrearIndicador();
            }
            else
            {
                ApagarAR();
            }
#endif
            yield break;
        }

#if PLATYBYTES_AR
        // Sin AR: se apagan la sesión y el XR Origin para usar la cámara de la simulación
        void ApagarAR()
        {
            ARSession sesion = FindFirstObjectByType<ARSession>();
            if (sesion != null) sesion.gameObject.SetActive(false);
            XROrigin origen = FindFirstObjectByType<XROrigin>();
            if (origen != null) origen.gameObject.SetActive(false);
        }

        // Si la cámara no arranca o no se encuentra ninguna mesa, se puede seguir jugando sobre la mesa virtual
        void CambiarASimulacion()
        {
            modoAR = false;
            if (indicador != null) indicador.SetActive(false);
            if (botonSinAR != null) Destroy(botonSinAR.gameObject);
            ApagarAR();
            PrepararSimulacion();
            ColocarPatio(Vector3.zero);
        }
#endif

        void PrepararSimulacion()
        {
            GameObject go = new GameObject("Camara simulacion");
            go.tag = "MainCamera";
            camara = go.AddComponent<Camera>();
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = new Color32(35, 38, 43, 255);
            camara.nearClipPlane = 0.01f;
            camara.fieldOfView = 60f;
            go.transform.position = new Vector3(0, 0.42f, -0.48f);
            go.transform.LookAt(new Vector3(0, 0, 0.04f));

            // Mesa virtual de madera bajo el patio
            GameObject mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa virtual";
            mesa.transform.position = new Vector3(0, -0.02f, 0.1f);
            mesa.transform.localScale = new Vector3(1.2f, 0.04f, 0.9f);
            mesa.GetComponent<Renderer>().material.color = new Color32(122, 86, 56, 255);
            Destroy(mesa.GetComponent<Collider>());
        }

        void AsegurarLuz()
        {
            if (FindFirstObjectByType<Light>() != null) return;
            Light luz = new GameObject("Luz").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.1f;
            luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        // Patio de la prisión en miniatura: suelo de hormigón y un muro bajo alrededor
        void ColocarPatio(Vector3 centro)
        {
            centroPatio = centro;

            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            suelo.name = "Patio";
            suelo.transform.position = centro + new Vector3(0, 0.001f, 0);
            suelo.transform.localScale = new Vector3(RadioPatio * 2f, 0.001f, RadioPatio * 2f);
            suelo.GetComponent<Renderer>().material.color = new Color32(217, 217, 217, 255);
            Destroy(suelo.GetComponent<Collider>());

            for (int i = 0; i < 16; i++)
            {
                float angulo = i * Mathf.PI * 2f / 16f;
                GameObject muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
                muro.name = "Muro";
                muro.transform.position = centro + new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo)) * RadioPatio + new Vector3(0, 0.01f, 0);
                muro.transform.rotation = Quaternion.Euler(0, -angulo * Mathf.Rad2Deg, 0);
                muro.transform.localScale = new Vector3(0.008f, 0.02f, RadioPatio * 0.42f);
                muro.GetComponent<Renderer>().material.color = UIRapida.Oscuro;
                Destroy(muro.GetComponent<Collider>());
            }

#if PLATYBYTES_AR
            if (indicador != null) indicador.SetActive(false);
#endif
            textoAyuda.text = "Toca a los guardias antes de que disparen.\nPellizca con dos dedos: granada de gas (1 uso)";
            StartCoroutine(SecuenciaInstruccion());
        }

        IEnumerator SecuenciaInstruccion()
        {
            fase = Fase.Instruccion;
            MostrarMensaje("¡NOQUEA!", UIRapida.Amarillo);
            yield return new WaitForSeconds(1.2f);
            OcultarMensaje();
            fase = Fase.Jugando;
            relojAparicion = 0.5f; // el primer guardia sale enseguida
        }

        // ---------------- Bucle ----------------

        void Update()
        {
            if (fase == Fase.Colocando)
            {
#if PLATYBYTES_AR
                if (modoAR) ActualizarColocacion();
#endif
                return;
            }
            if (fase != Fase.Jugando) return;

            tiempoRestante -= Time.deltaTime;
            if (tiempoRestante <= 0f)
            {
                tiempoRestante = 0f;
                ActualizarHud();
                Terminar(true); // ha aguantado: prueba superada
                return;
            }

            AparecerGuardias();
            LeerToques();
            ActualizarHud();
        }

        float Dificultad()
        {
            return Mathf.Clamp01(1f - tiempoRestante / Duracion);
        }

        void AparecerGuardias()
        {
            guardias.RemoveAll(g => g == null || !g.EstaActivo);

            relojAparicion -= Time.deltaTime;
            float d = Dificultad();
            int maximo = Mathf.RoundToInt(Mathf.Lerp(MaxGuardiasInicial, MaxGuardiasFinal, d));
            if (relojAparicion > 0f || guardias.Count >= maximo) return;

            relojAparicion = Mathf.Lerp(IntervaloInicial, IntervaloFinal, d);
            Vector2 punto = Random.insideUnitCircle * RadioPatio * 0.75f;
            Vector3 posicion = centroPatio + new Vector3(punto.x, 0, punto.y);
            bool jefe = Random.value < Mathf.Lerp(ProbJefeInicial, ProbJefeFinal, d);
            float antesDeAvisar = Random.Range(0.8f, 2.2f) * Mathf.Lerp(1f, 0.5f, d);
            float aviso = Mathf.Lerp(AvisoInicial, AvisoFinal, d) * (jefe ? 1.15f : 1f);
            guardias.Add(GuardiaAR.Crear(this, posicion, centroPatio, RadioPatio, jefe, antesDeAvisar, aviso));
        }

        // ---------------- Entrada: toques, clics y pellizco ----------------

        void LeerToques()
        {
            Touchscreen pantalla = Touchscreen.current;
            if (pantalla != null)
            {
                int dedos = 0;
                Vector2 dedo1 = Vector2.zero, dedo2 = Vector2.zero;
                foreach (var toque in pantalla.touches)
                {
                    if (!toque.isInProgress) continue;
                    if (dedos == 0) dedo1 = toque.position.ReadValue();
                    else if (dedos == 1) dedo2 = toque.position.ReadValue();
                    dedos++;
                }

                if (dedos >= 2)
                {
                    // Pellizco: los dos dedos se acercan
                    float distancia = Vector2.Distance(dedo1, dedo2);
                    if (distanciaInicialPellizco <= 0f) distanciaInicialPellizco = distancia;
                    else if (distancia < distanciaInicialPellizco * 0.6f) LanzarGas();
                }
                else
                {
                    distanciaInicialPellizco = 0f;
                    if (dedos == 1 && pantalla.primaryTouch.press.wasPressedThisFrame)
                    {
                        Tocar(pantalla.primaryTouch.position.ReadValue());
                    }
                }
            }

            // En el ordenador: clic izquierdo = tocar, clic derecho o tecla G = gas
            Mouse raton = Mouse.current;
            if (raton != null && pantalla == null)
            {
                if (raton.leftButton.wasPressedThisFrame) Tocar(raton.position.ReadValue());
                if (raton.rightButton.wasPressedThisFrame) LanzarGas();
            }
            Keyboard teclado = Keyboard.current;
            if (teclado != null && teclado.gKey.wasPressedThisFrame) LanzarGas();
        }

        void Tocar(Vector2 posicionPantalla)
        {
            if (camara == null) return;
            Ray rayo = camara.ScreenPointToRay(posicionPantalla);
            if (Physics.Raycast(rayo, out RaycastHit impacto, 20f))
            {
                GuardiaAR guardia = impacto.collider.GetComponentInParent<GuardiaAR>();
                if (guardia != null && guardia.RecibirToque())
                {
                    puntos += guardia.Puntos;
                    Vibrar();
                }
            }
        }

        void LanzarGas()
        {
            if (!gasDisponible || fase != Fase.Jugando) return;
            gasDisponible = false;
            distanciaInicialPellizco = 0f;

            foreach (GuardiaAR g in guardias)
            {
                if (g != null && g.EstaActivo)
                {
                    puntos += g.Puntos;
                    g.Noquear();
                }
            }
            StartCoroutine(EfectoGas());
            Vibrar();
        }

        // Nube de humo: bolitas grises que se expanden desde el centro del patio
        IEnumerator EfectoGas()
        {
            List<Transform> bolas = new List<Transform>();
            for (int i = 0; i < 12; i++)
            {
                GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(b.GetComponent<Collider>());
                b.GetComponent<Renderer>().material.color = new Color32(170, 190, 160, 255);
                b.transform.position = centroPatio + new Vector3(0, 0.03f, 0);
                bolas.Add(b.transform);
            }

            float t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                float p = t / 0.8f;
                for (int i = 0; i < bolas.Count; i++)
                {
                    float angulo = i * Mathf.PI * 2f / bolas.Count;
                    bolas[i].position = centroPatio + new Vector3(Mathf.Cos(angulo), 0.15f, Mathf.Sin(angulo)) * (RadioPatio * p) + new Vector3(0, 0.03f, 0);
                    bolas[i].localScale = Vector3.one * Mathf.Lerp(0.03f, 0.09f, p) * (1f - p * 0.5f);
                }
                yield return null;
            }
            foreach (Transform b in bolas) Destroy(b.gameObject);
        }

        // ---------------- Avisos de los guardias ----------------

        public void GuardiaDispara(GuardiaAR guardia)
        {
            if (fase != Fase.Jugando) return;

            // "¡BOOM!" de dibujos animados donde estaba el guardia
            GameObject boom = new GameObject("Boom");
            boom.transform.position = guardia.transform.position;
            UIRapida.TextoFlotante(boom.transform, "¡BOOM!", UIRapida.Rojo, 0.08f);
            Destroy(boom, 0.8f);

            ConexionMataGuardias.PerderVida();
            StartCoroutine(Destellar());
            Vibrar();
            ActualizarHud();

            if (ConexionMataGuardias.Vidas <= 0) Terminar(false);
        }

        // ---------------- Final ----------------

        void Terminar(bool superado)
        {
            if (fase == Fase.Terminado) return;
            fase = Fase.Terminado;
            foreach (GuardiaAR g in guardias) if (g != null) Destroy(g.gameObject);
            guardias.Clear();
            StartCoroutine(SecuenciaFinal(superado));
        }

        IEnumerator SecuenciaFinal(bool superado)
        {
            MostrarMensaje(superado ? "¡SUPERADO!" : "¡PILLADO!", superado ? UIRapida.Amarillo : UIRapida.Rojo);
            yield return new WaitForSeconds(1.8f);

            if (ConexionMataGuardias.HayPartidaConectada)
            {
                ConexionMataGuardias.Terminar(superado, puntos);
            }
            else
            {
                // Modo de prueba: resumen y botón para reintentar
                textoMensaje.text = (superado ? "¡SUPERADO!" : "¡PILLADO!") + "\n\n<size=60>Puntos: " + puntos + "</size>";
                UIRapida.Boton(panelMensaje.transform, "REINTENTAR", UIRapida.Amarillo, UIRapida.Oscuro, new Vector2(0, -400), new Vector2(620, 170), () =>
                {
                    ConexionMataGuardias.Vidas = ConexionMataGuardias.VidasMaximas;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                });
            }
        }

        // ---------------- HUD ----------------

        void CrearHud()
        {
            canvas = UIRapida.CanvasPantalla();
            Transform raiz = canvas.transform;

            // Franja superior oscura semitransparente: se lee bien sobre la imagen de la cámara (GDD, apartado 4)
            UIRapida.Caja(raiz, new Color(0.12f, 0.12f, 0.12f, 0.6f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1080, 150));
            textoPuntos = UIRapida.Texto(raiz, "", 56, UIRapida.Amarillo, new Vector2(0f, 1f), new Vector2(40, -40), new Vector2(360, 70), TextAnchor.MiddleLeft);
            textoTiempo = UIRapida.Texto(raiz, "", 64, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(300, 70));
            textoVidas = UIRapida.Texto(raiz, "", 56, UIRapida.Rojo, new Vector2(1f, 1f), new Vector2(-40, -40), new Vector2(360, 70), TextAnchor.MiddleRight);

            // Ayuda y granada abajo
            UIRapida.Caja(raiz, new Color(0.12f, 0.12f, 0.12f, 0.6f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1080, 260));
            textoAyuda = UIRapida.Texto(raiz, "", 40, Color.white, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1000, 160));
            textoAyuda.supportRichText = true;
            textoGas = UIRapida.Texto(raiz, "", 40, UIRapida.Verde, new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(1000, 60));

            destello = UIRapida.PantallaCompleta(raiz, new Color(0.9f, 0.22f, 0.27f, 0f));
            destello.raycastTarget = false;

            panelMensaje = UIRapida.PantallaCompleta(raiz, new Color(0.12f, 0.12f, 0.12f, 0.7f));
            textoMensaje = UIRapida.Texto(panelMensaje.transform, "", 150, UIRapida.Amarillo, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(1000, 600));
            textoMensaje.supportRichText = true;
            panelMensaje.gameObject.SetActive(false);
        }

        void ActualizarHud()
        {
            textoPuntos.text = puntos + " pts";
            textoTiempo.text = Mathf.CeilToInt(tiempoRestante).ToString();
            textoTiempo.color = tiempoRestante <= 10f ? UIRapida.Rojo : Color.white;

            // Vidas como círculos llenos y vacíos (no solo color)
            string vidas = "";
            for (int i = 0; i < ConexionMataGuardias.VidasMaximas; i++)
            {
                vidas += i < ConexionMataGuardias.Vidas ? "●" : "○";
            }
            textoVidas.text = vidas;
            textoGas.text = gasDisponible ? "Granada de gas: 1" : "Granada de gas: usada";
            textoGas.color = gasDisponible ? new Color(0.65f, 0.9f, 0.55f) : new Color(0.6f, 0.6f, 0.6f);
        }

        void MostrarMensaje(string texto, Color color)
        {
            panelMensaje.gameObject.SetActive(true);
            panelMensaje.transform.SetAsLastSibling();
            textoMensaje.text = texto;
            textoMensaje.color = color;
        }

        void OcultarMensaje()
        {
            panelMensaje.gameObject.SetActive(false);
        }

        // Destello rojo suave al perder una vida (sin parpadeos rápidos, por fotosensibilidad)
        IEnumerator Destellar()
        {
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                destello.color = new Color(0.9f, 0.22f, 0.27f, 0.35f * (1f - t / 0.5f));
                yield return null;
            }
            destello.color = new Color(0.9f, 0.22f, 0.27f, 0f);
        }

        static void Vibrar()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        // ---------------- Colocación del patio en AR ----------------

#if PLATYBYTES_AR
        void CrearIndicador()
        {
            indicador = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicador.name = "Indicador";
            Destroy(indicador.GetComponent<Collider>());
            indicador.transform.localScale = new Vector3(RadioPatio * 2f, 0.001f, RadioPatio * 2f);
            indicador.GetComponent<Renderer>().material.color = UIRapida.Amarillo;
            indicador.SetActive(false);
        }

        void ActualizarColocacion()
        {
            // Diagnóstico en pantalla: si la cámara sale en negro, aquí se ve por qué
            relojColocacion += Time.deltaTime;
            string estado = ARSession.state.ToString();
            if (ARSession.state == ARSessionState.SessionInitializing) estado += " (" + ARSession.notTrackingReason + ")";
            textoAyuda.text = "Apunta a una mesa o al suelo,\nmueve un poco el móvil y toca la pantalla\npara colocar el patio\n<size=30>Estado AR: " + estado + "</size>";

            if (botonSinAR == null && relojColocacion > EsperaBotonSinAR)
            {
                botonSinAR = UIRapida.Boton(canvas.transform, "JUGAR SIN AR", new Color(0.23f, 0.25f, 0.28f, 0.95f), Color.white,
                    new Vector2(0, -560), new Vector2(620, 140), CambiarASimulacion);
            }

            // Se busca una superficie en el centro de la pantalla
            Vector2 centro = new Vector2(Screen.width / 2f, Screen.height / 2f);
            bool hay = raycastManager.Raycast(centro, impactos, TrackableType.PlaneWithinPolygon);
            indicador.SetActive(hay);
            if (!hay) return;

            Pose pose = impactos[0].pose;
            indicador.transform.position = pose.position;

            bool toque = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            if (toque)
            {
                if (botonSinAR != null) Destroy(botonSinAR.gameObject);
                ColocarPatio(pose.position);
            }
        }
#endif
    }
}
