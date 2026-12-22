using UnityEngine;

namespace Platybytes.Drones
{
    // Un dron de vigilancia.
    //  - Vive 2,2 segundos desde que aparece.
    //  - Cuando le queda 1 segundo pasa a "a punto de explotar": la luz roja parpadea cada vez más rápido y sale un "!".
    //  - Si se acaba el tiempo, explota (BOOM) y avisa al juego.
    //  - Si el jugador lo mira 0,7 s, el juego llama a Reventar().
    // Movimiento: 0 = quieto, 1 = de lado, 2 = de lado y arriba/abajo.
    public class Dron : MonoBehaviour
    {
        public const float TiempoVida = 2.2f;
        public const float TiempoAviso = 1f;

        static readonly Color ColorCuerpo = new Color32(59, 74, 92, 255);
        static readonly Color ColorBrazo = new Color32(74, 85, 99, 255);
        static readonly Color ColorRotor = new Color32(201, 206, 214, 255);
        static readonly Color ColorLente = new Color32(55, 138, 221, 255);
        static readonly Color ColorNegro = new Color32(30, 30, 30, 255);
        static readonly Color ColorNaranja = new Color32(239, 159, 39, 255);
        static readonly Color ColorRojo = new Color32(226, 75, 74, 255);
        static readonly Color ColorVerde = new Color32(151, 196, 89, 255);

        PetaDrones juego;
        Vector3 centro;
        Vector3 lateral;
        int movimiento;
        float vivo;          // segundos desde que apareció
        float desfase;       // para que no se muevan todos igual
        bool terminado;

        Transform rotorIzq, rotorDer;
        Renderer luz;
        GameObject aviso;

        // ---------------- Crear el dron con formas básicas ----------------

        public static Dron Crear(PetaDrones juego, Vector3 posicion, Vector3 jugador, int movimiento)
        {
            GameObject go = new GameObject("Dron");
            go.transform.position = posicion;
            go.transform.LookAt(jugador);   // la cámara del dron mira al jugador

            // Un solo colisionador grande en la raíz: así es más fácil acertar con la mirada
            SphereCollider col = go.AddComponent<SphereCollider>();
            col.radius = 0.6f;

            Dron d = go.AddComponent<Dron>();
            d.juego = juego;
            d.centro = posicion;
            d.lateral = go.transform.right;
            d.movimiento = movimiento;
            d.desfase = Random.Range(0f, 6f);

            Transform t = go.transform;
            Piezas.Crear(PrimitiveType.Cube, "Cuerpo", t, Vector3.zero, new Vector3(0.5f, 0.3f, 0.4f), ColorCuerpo);
            Piezas.Crear(PrimitiveType.Cube, "Brazos", t, new Vector3(0, 0.12f, 0), new Vector3(1.2f, 0.06f, 0.08f), ColorBrazo);
            Piezas.Crear(PrimitiveType.Cube, "Franja", t, new Vector3(0, -0.09f, 0.2f), new Vector3(0.36f, 0.05f, 0.02f), ColorNaranja);
            Piezas.Crear(PrimitiveType.Sphere, "Camara", t, new Vector3(0, 0.01f, 0.2f), Vector3.one * 0.2f, ColorNegro);
            Piezas.Crear(PrimitiveType.Sphere, "Lente", t, new Vector3(0, 0.01f, 0.27f), Vector3.one * 0.12f, ColorLente);
            Piezas.Crear(PrimitiveType.Cube, "Pata izq", t, new Vector3(-0.15f, -0.22f, 0), new Vector3(0.04f, 0.15f, 0.3f), ColorNegro);
            Piezas.Crear(PrimitiveType.Cube, "Pata der", t, new Vector3(0.15f, -0.22f, 0), new Vector3(0.04f, 0.15f, 0.3f), ColorNegro);
            d.rotorIzq = Piezas.Crear(PrimitiveType.Cylinder, "Rotor izq", t, new Vector3(-0.6f, 0.18f, 0), new Vector3(0.45f, 0.01f, 0.45f), ColorRotor).transform;
            d.rotorDer = Piezas.Crear(PrimitiveType.Cylinder, "Rotor der", t, new Vector3(0.6f, 0.18f, 0), new Vector3(0.45f, 0.01f, 0.45f), ColorRotor).transform;
            d.luz = Piezas.Crear(PrimitiveType.Sphere, "Luz", t, new Vector3(0, 0.2f, 0), Vector3.one * 0.12f, ColorRojo).GetComponent<Renderer>();

            // Aviso "!" encima del dron (escondido hasta que le queda 1 segundo)
            d.aviso = Piezas.Texto("!", ColorRojo, Vector3.zero, 0.03f);
            d.aviso.transform.SetParent(t, false);
            d.aviso.transform.localPosition = new Vector3(0, 0.6f, 0);
            d.aviso.transform.localRotation = Quaternion.Euler(0, 180f, 0);   // que se lea de frente
            d.aviso.SetActive(false);

            return d;
        }

        // ---------------- Cada frame ----------------

        void Update()
        {
            if (terminado) return;
            vivo += Time.deltaTime;

            // Los rotores giran
            rotorIzq.Rotate(0, 1500f * Time.deltaTime, 0);
            rotorDer.Rotate(0, -1500f * Time.deltaTime, 0);

            // Movimiento según la fase de la prueba
            Vector3 posicion = centro;
            if (movimiento >= 1) posicion += lateral * Mathf.Sin(vivo * 3f + desfase) * 0.8f;
            if (movimiento >= 2) posicion += Vector3.up * Mathf.Sin(vivo * 4f + desfase) * 0.5f;
            transform.position = posicion;

            // A punto de explotar: "!" y la luz parpadea cada vez más rápido
            if (vivo >= TiempoVida - TiempoAviso)
            {
                aviso.SetActive(true);
                float progreso = (vivo - (TiempoVida - TiempoAviso)) / TiempoAviso;
                float velocidadParpadeo = Mathf.Lerp(8f, 30f, progreso);
                luz.enabled = Mathf.Sin(vivo * velocidadParpadeo) > 0;
                luz.transform.localScale = Vector3.one * 0.18f;
            }

            // Se acabó el tiempo: explota
            if (vivo >= TiempoVida)
            {
                terminado = true;
                juego.DronExplota(this);
                Explotar();
            }
        }

        // ---------------- Final del dron ----------------

        // El jugador lo ha mirado el tiempo suficiente: se rompe en piezas y sale "+1"
        public void Reventar()
        {
            terminado = true;
            Color[] colores = { ColorCuerpo, ColorRotor, ColorNegro, ColorNaranja, ColorLente };
            for (int i = 0; i < 8; i++)
            {
                GameObject pieza = Piezas.Crear(PrimitiveType.Cube, "Pieza", null,
                    transform.position + Random.insideUnitSphere * 0.2f, Vector3.one * Random.Range(0.08f, 0.18f), colores[i % colores.Length]);
                Efecto e = pieza.AddComponent<Efecto>();
                e.velocidad = Random.insideUnitSphere * 3f + Vector3.up * 2f;
                e.gravedad = true;
                e.vida = 0.8f;
            }

            Efecto texto = Piezas.Texto("+1", ColorVerde, transform.position + Vector3.up * 0.4f, 0.025f).AddComponent<Efecto>();
            texto.velocidad = Vector3.up * 1f;
            texto.vida = 0.8f;
            texto.mirarCamara = true;

            Destroy(gameObject);
        }

        // Se le acabó el tiempo: bola de fuego que crece y "BOOM"
        void Explotar()
        {
            GameObject fuego = Piezas.Crear(PrimitiveType.Sphere, "Explosion", null, transform.position, Vector3.one * 0.4f, ColorNaranja);
            Efecto e = fuego.AddComponent<Efecto>();
            e.crecer = 4f;
            e.vida = 0.3f;

            GameObject centroFuego = Piezas.Crear(PrimitiveType.Sphere, "Explosion centro", null, transform.position, Vector3.one * 0.25f, new Color32(250, 199, 117, 255));
            Efecto e2 = centroFuego.AddComponent<Efecto>();
            e2.crecer = 3f;
            e2.vida = 0.3f;

            Efecto texto = Piezas.Texto("BOOM", ColorNaranja, transform.position + Vector3.up * 0.3f, 0.04f).AddComponent<Efecto>();
            texto.velocidad = Vector3.up * 0.5f;
            texto.vida = 0.7f;
            texto.mirarCamara = true;

            Destroy(gameObject);
        }
    }
}
