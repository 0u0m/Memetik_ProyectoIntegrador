using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Musica, ambiente y efectos del juego.
//  - Ambiente: grillos de noche que se van apagando mientras entra el amanecer (con las notas).
//  - Musica: alterna entre las pistas de noche; al abrir la reja cambia a la del final.
//  - Efectos: GestorSonido.Efecto("nombre") desde cualquier script.
public class GestorSonido : MonoBehaviour
{
    public static GestorSonido Instancia { get; private set; }

    [Header("Ambiente")]
    public AudioClip ambienteNoche;
    public AudioClip ambienteAmanecer;
    [Range(0f, 1f)] public float volumenAmbiente = 0.55f;

    [Header("Musica")]
    public AudioClip[] musicaNoche;
    public AudioClip musicaFinal;
    [Range(0f, 1f)] public float volumenMusica = 0.35f;
    [Tooltip("Segundos de fundido entre pistas")]
    public float fundidoMusica = 4f;

    [Header("Efectos (el nombre del archivo es el nombre del efecto)")]
    public AudioClip[] efectos;
    [Range(0f, 1f)] public float volumenEfectos = 0.9f;

    AudioSource noche, amanecer, musA, musB, sfx, ui;
    readonly Dictionary<string, AudioClip> mapa = new Dictionary<string, AudioClip>();
    float mezclaAmanecer;      // 0 = noche, 1 = hora dorada
    bool enFinal;
    int pista;

    AudioSource Fuente(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
        return s;
    }

    void Awake()
    {
        Instancia = this;
        foreach (var c in efectos) if (c != null) mapa[c.name] = c;
        noche = Fuente(true); amanecer = Fuente(true);
        musA = Fuente(false); musB = Fuente(false);
        sfx = Fuente(false);
        ui = Fuente(false); ui.ignoreListenerPause = true;   // suena aunque el juego este en pausa
    }

    void Start()
    {
        if (ambienteNoche) { noche.clip = ambienteNoche; noche.volume = volumenAmbiente; noche.Play(); }
        if (ambienteAmanecer) { amanecer.clip = ambienteAmanecer; amanecer.volume = 0f; amanecer.Play(); }
        if (musicaNoche != null && musicaNoche.Length > 0) StartCoroutine(ListaMusica());
    }

    void Update()
    {
        // el ambiente sigue al amanecer (mismo avance que las notas)
        var prog = ProgresoNotas.Instancia;
        float objetivo = (prog != null && prog.totalNotas > 0) ? prog.Recogidas / (float)prog.totalNotas : 0f;
        mezclaAmanecer = Mathf.MoveTowards(mezclaAmanecer, objetivo, Time.deltaTime * 0.08f);
        if (!enFinal)
        {
            noche.volume = volumenAmbiente * (1f - 0.85f * mezclaAmanecer);
            amanecer.volume = volumenAmbiente * 0.9f * mezclaAmanecer;
        }
    }

    IEnumerator ListaMusica()
    {
        AudioSource actual = musA, otra = musB;
        while (!enFinal)
        {
            var clip = musicaNoche[pista % musicaNoche.Length];
            pista++;
            actual.clip = clip; actual.volume = 0f; actual.Play();
            yield return Fundir(actual, volumenMusica, otra, 0f, fundidoMusica);
            otra.Stop();
            // esperar a que casi termine
            while (!enFinal && actual.isPlaying && actual.time < clip.length - fundidoMusica) yield return null;
            var t = actual; actual = otra; otra = t;
        }
    }

    IEnumerator Fundir(AudioSource sube, float volSube, AudioSource baja, float volBaja, float dur)
    {
        float a0 = sube != null ? sube.volume : 0f, b0 = baja != null ? baja.volume : 0f, t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, dur);
            if (sube != null) sube.volume = Mathf.Lerp(a0, volSube, t);
            if (baja != null) baja.volume = Mathf.Lerp(b0, volBaja, t);
            yield return null;
        }
    }

    /// <summary>Al abrir la reja: se apaga la musica de noche y entra la del final.</summary>
    public static void Final()
    {
        var g = Instancia; if (g == null || g.enFinal) return;
        g.enFinal = true;
        g.StopAllCoroutines();
        g.StartCoroutine(g.Fundir(null, 0f, g.musA, 0f, 2.5f));
        g.StartCoroutine(g.Fundir(null, 0f, g.musB, 0f, 2.5f));
        g.StartCoroutine(g.Fundir(g.amanecer, g.volumenAmbiente * 0.6f, g.noche, 0f, 3f));
        if (g.musicaFinal != null)
        {
            var s = g.Fuente(false);
            s.clip = g.musicaFinal; s.volume = 0f; s.Play();
            g.StartCoroutine(g.Fundir(s, g.volumenMusica * 1.3f, null, 0f, 3f));
        }
    }

    /// <summary>Suena un efecto por su nombre (el nombre del archivo en Assets/Sonidos).</summary>
    public static void Efecto(string nombre, float volumen = 1f, float variarTono = 0f)
    {
        var g = Instancia; if (g == null) return;
        if (!g.mapa.TryGetValue(nombre, out var clip)) return;
        g.sfx.pitch = 1f + (variarTono > 0f ? Random.Range(-variarTono, variarTono) : 0f);
        g.sfx.PlayOneShot(clip, volumen * g.volumenEfectos);
    }

    /// <summary>Sonidos del menu y del diario: se escuchan aunque el juego este en pausa.</summary>
    public static void UI(string nombre, float volumen = 1f)
    {
        var g = Instancia; if (g == null) return;
        if (!g.mapa.TryGetValue(nombre, out var clip)) return;
        g.ui.PlayOneShot(clip, volumen * g.volumenEfectos);
    }

    /// <summary>Elige al azar entre varios efectos (por ejemplo, variantes de un clic).</summary>
    public static void EfectoAlAzar(float volumen, float variarTono, params string[] nombres)
    {
        if (nombres.Length == 0) return;
        Efecto(nombres[Random.Range(0, nombres.Length)], volumen, variarTono);
    }
}
