using UnityEngine;
using UnityEngine.Rendering;

namespace Platybytes.Drones
{
    // Ayudas para construir los objetos del juego con formas básicas de Unity (cubos, esferas, cilindros).
    // Más adelante se pueden cambiar por modelos low-poly sin tocar la lógica del juego.
    public static class Piezas
    {
        static Material baseClasica;
        static Font fuente;

        // Crea una forma básica, sin colisionador, colgada de "padre" y pintada de un color
        public static GameObject Crear(PrimitiveType tipo, string nombre, Transform padre, Vector3 posicion, Vector3 escala, Color color)
        {
            GameObject p = GameObject.CreatePrimitive(tipo);
            p.name = nombre;
            Object.Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(padre, false);
            p.transform.localPosition = posicion;
            p.transform.localScale = escala;
            Pintar(p, color);
            return p;
        }

        // Igual que en Mata Guardias: con el render clásico se usa un material guardado en Resources
        // para que no salga en magenta en el móvil.
        public static void Pintar(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;

            if (GraphicsSettings.currentRenderPipeline == null)
            {
                if (baseClasica == null) baseClasica = Resources.Load<Material>("PetaDronesBase");
                if (baseClasica != null) r.material = new Material(baseClasica);
            }
            r.material.color = color;
        }

        // Texto en 3D (para "+1", "BOOM" y el "!" de los drones)
        public static GameObject Texto(string texto, Color color, Vector3 posicion, float tamano)
        {
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("Texto " + texto);
            go.transform.position = posicion;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = fuente;
            go.GetComponent<MeshRenderer>().material = fuente.material;
            tm.text = texto;
            tm.color = color;
            tm.fontSize = 80;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = tamano;
            tm.anchor = TextAnchor.MiddleCenter;
            return go;
        }
    }
}
