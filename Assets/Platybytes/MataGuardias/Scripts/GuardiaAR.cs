using UnityEngine;
using UnityEngine.UI;

namespace Platybytes.Guardias
{
    // Un guardia del patio en miniatura. Camina, avisa con "!" y dispara si no lo noqueas a tiempo.
    // Se construye con formas simples (low-poly, colores lisos), como pide el GDD.
    public class GuardiaAR : MonoBehaviour
    {
        enum Estado { Caminando, Avisando, Noqueado }

        // Tamaño del guardia: 1 = unos 9 cm de alto; 2.2 = unos 20 cm, bien visible sobre una mesa
        public const float Escala = 2.2f;

        MataGuardias juego;
        Vector3 centroPatio;
        float radioPatio;
        bool esJefe;
        int toquesRestantes;
        float tiempoAntesDeAvisar;
        float tiempoDeAviso;
        float velocidad;

        Estado estado = Estado.Caminando;
        float reloj;
        Vector3 destino;
        Text textoAviso;
        Transform cuerpo;

        public bool EstaActivo
        {
            get { return estado != Estado.Noqueado; }
        }

        // ---------------- Creación ----------------

        public static GuardiaAR Crear(MataGuardias juego, Vector3 posicion, Vector3 centroPatio, float radioPatio,
                                      bool esJefe, float tiempoAntesDeAvisar, float tiempoDeAviso)
        {
            GameObject go = new GameObject(esJefe ? "Jefe de turno" : "Guardia");
            go.transform.position = posicion;
            go.transform.localScale = Vector3.one * Escala; // todo el guardia (y su "!") se ve más grande
            GuardiaAR g = go.AddComponent<GuardiaAR>();
            g.juego = juego;
            g.centroPatio = centroPatio;
            g.radioPatio = radioPatio;
            g.esJefe = esJefe;
            g.toquesRestantes = esJefe ? 2 : 1;
            g.tiempoAntesDeAvisar = tiempoAntesDeAvisar;
            g.tiempoDeAviso = tiempoDeAviso;
            g.velocidad = esJefe ? 0.06f : 0.1f; // metros por segundo (se mueven: cuesta más acertar)
            g.ConstruirModelo();
            g.ElegirDestino();
            return g;
        }

        void ConstruirModelo()
        {
            float escala = esJefe ? 1.25f : 1f;
            cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(transform, false);
            cuerpo.localScale = Vector3.one * escala;

            Color uniforme = esJefe ? new Color32(62, 90, 51, 255) : UIRapida.Verde;
            Pieza(PrimitiveType.Capsule, new Vector3(0, 0.03f, 0), new Vector3(0.035f, 0.03f, 0.035f), uniforme);           // cuerpo
            Pieza(PrimitiveType.Sphere, new Vector3(0, 0.07f, 0), Vector3.one * 0.025f, new Color32(242, 201, 160, 255));   // cabeza
            Pieza(PrimitiveType.Cylinder, new Vector3(0, 0.084f, 0), new Vector3(0.028f, 0.004f, 0.028f), new Color32(40, 55, 35, 255)); // gorra
            Pieza(PrimitiveType.Cube, new Vector3(0, 0.082f, 0.014f), new Vector3(0.02f, 0.003f, 0.012f), new Color32(40, 55, 35, 255)); // visera
            if (esJefe)
            {
                // El jefe lleva una banda roja en la gorra para distinguirlo sin depender solo del tamaño
                Pieza(PrimitiveType.Cylinder, new Vector3(0, 0.079f, 0), new Vector3(0.029f, 0.002f, 0.029f), UIRapida.Rojo);
            }

            // Un único colisionador grande en la raíz: más fácil de tocar con el dedo
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.center = new Vector3(0, 0.05f * escala, 0);
            col.radius = 0.06f * escala;
        }

        void Pieza(PrimitiveType tipo, Vector3 posicion, Vector3 escala, Color color)
        {
            GameObject p = GameObject.CreatePrimitive(tipo);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(cuerpo, false);
            p.transform.localPosition = posicion;
            p.transform.localScale = escala;
            Materiales.Pintar(p, color);
        }

        // ---------------- Comportamiento ----------------

        void Update()
        {
            reloj += Time.deltaTime;

            if (estado == Estado.Caminando)
            {
                Vector3 hacia = destino - transform.position;
                hacia.y = 0;
                if (hacia.magnitude < 0.01f)
                {
                    ElegirDestino();
                }
                else
                {
                    transform.position += hacia.normalized * velocidad * Time.deltaTime;
                    transform.rotation = Quaternion.LookRotation(hacia.normalized);
                }

                if (reloj >= tiempoAntesDeAvisar) EmpezarAviso();
            }
            else if (estado == Estado.Avisando)
            {
                // Se gira hacia el jugador y el "!" late cada vez más rápido
                MirarAlJugador();
                float progreso = reloj / tiempoDeAviso;
                textoAviso.color = progreso < 0.6f ? UIRapida.Amarillo : UIRapida.Rojo;
                textoAviso.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Abs(Mathf.Sin(reloj * (6f + progreso * 10f))));

                if (reloj >= tiempoDeAviso)
                {
                    juego.GuardiaDispara(this);
                    Destroy(gameObject);
                }
            }
        }

        void ElegirDestino()
        {
            Vector2 aleatorio = Random.insideUnitCircle * radioPatio * 0.8f;
            destino = centroPatio + new Vector3(aleatorio.x, 0, aleatorio.y);
        }

        void EmpezarAviso()
        {
            estado = Estado.Avisando;
            reloj = 0f;
            textoAviso = UIRapida.TextoFlotante(transform, "!", UIRapida.Amarillo, 0.13f);
        }

        void MirarAlJugador()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 hacia = cam.transform.position - transform.position;
            hacia.y = 0;
            if (hacia.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(hacia);
        }

        // Devuelve true si este toque lo deja noqueado
        public bool RecibirToque()
        {
            if (estado == Estado.Noqueado) return false;

            toquesRestantes--;
            if (toquesRestantes > 0)
            {
                // El jefe aguanta un toque: da un saltito y retrasa un poco su disparo
                cuerpo.localPosition = new Vector3(0, 0.01f, 0);
                Invoke(nameof(BajarCuerpo), 0.1f);
                return false;
            }

            Noquear();
            return true;
        }

        public void Noquear()
        {
            if (estado == Estado.Noqueado) return;
            estado = Estado.Noqueado;
            if (textoAviso != null) Destroy(textoAviso.transform.parent.gameObject);
            Destroy(GetComponent<Collider>());

            // Cae de espaldas y aparece un "¡KO!" de dibujos animados
            cuerpo.localRotation = Quaternion.Euler(-80f, 0, 0);
            cuerpo.localPosition = new Vector3(0, 0.02f, 0);
            UIRapida.TextoFlotante(transform, "¡KO!", UIRapida.Amarillo, 0.09f);
            Destroy(gameObject, 0.9f);
        }

        void BajarCuerpo()
        {
            if (cuerpo != null && estado != Estado.Noqueado) cuerpo.localPosition = Vector3.zero;
        }

        public int Puntos
        {
            get { return esJefe ? 2 : 1; }
        }
    }
}
