using UnityEngine;
using UnityEngine.Rendering;

namespace Platybytes.Guardias
{
    // Colorea las piezas del juego con un material que funcione con el render que use el proyecto.
    // Sin esto, con el render clásico (Built-In) y el paquete de URP instalado, las piezas salen en magenta.
    public static class Materiales
    {
        static Material baseClasica;

        public static void Pintar(GameObject go, Color color)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r == null) return;

            if (GraphicsSettings.currentRenderPipeline == null)
            {
                // Render clásico: material Standard guardado en Resources (así se incluye en el APK)
                if (baseClasica == null) baseClasica = Resources.Load<Material>("MataGuardiasBase");
                if (baseClasica != null) r.material = new Material(baseClasica);
            }
            // Con URP se usa el material por defecto de la forma, que ya es de URP
            r.material.color = color;
        }
    }
}
