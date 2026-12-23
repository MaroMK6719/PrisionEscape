using UnityEngine;

namespace Platybytes.PrisonRun
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioPrisonRun : MonoBehaviour
    {
        [SerializeField] PartidaPrisonRun partida;
        [SerializeField] AudioClip musica;

        [Range(0f, 1f)]
        [SerializeField] float volumenMusica = 0.4f;

        [Range(1f, 1.2f)]
        [SerializeField] float pitchFinal = 1.1f;

        AudioSource fuente;

        void Awake()
        {
            fuente = GetComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = true;
            fuente.spatialBlend = 0f;
            fuente.clip = musica;
            fuente.volume = volumenMusica;
        }

        void Start()
        {
            if (partida == null || musica == null)
            {
                Debug.LogError("Asigna la partida y la musica.", this);
                enabled = false;
            }
        }

        void Update()
        {
            fuente.volume = volumenMusica;

            if (partida.Jugando)
            {
                fuente.pitch = Mathf.Lerp(1f, pitchFinal, partida.Progreso);
                if (!fuente.isPlaying) fuente.Play();
            }
            else if (fuente.isPlaying)
            {
                fuente.Stop();
            }
        }

        void OnDisable()
        {
            if (fuente != null) fuente.Stop();
        }
    }
}

