using UnityEngine;

namespace Platybytes.Drones
{
    // Pequeño efecto que se mueve, crece y desaparece solo: piezas del dron reventado,
    // la bola de la explosión y los textos "+1" y "BOOM".
    public class Efecto : MonoBehaviour
    {
        public Vector3 velocidad;
        public bool gravedad;          // las piezas caen
        public float vida = 1f;        // segundos hasta desaparecer
        public float crecer;           // cuánto crece por segundo (0 = no crece)
        public bool mirarCamara;       // los textos siempre miran al jugador

        Vector3 giro;

        void Start()
        {
            giro = Random.insideUnitSphere * 400f;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (gravedad) velocidad += Physics.gravity * dt;
            transform.position += velocidad * dt;

            if (crecer != 0) transform.localScale += Vector3.one * crecer * dt;

            if (mirarCamara && Camera.main != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position);
            }
            else if (gravedad)
            {
                transform.Rotate(giro * dt);
            }

            vida -= dt;
            if (vida <= 0) Destroy(gameObject);
        }
    }
}
