using System.Collections;
using UnityEngine;
using UnityEngine.Video;

// Intro: video de la habitacion -> los ojos se cierran (parpados pesados) ->
// negro -> los ojos se abren parpadeando ya en el pueblo -> empieza Nix.
// X = saltar el video.
public class IntroVideo : MonoBehaviour
{
    public VideoClip video;
    [Tooltip("Segundos antes del final del video en que empiezan a cerrarse los ojos")]
    public float cierreAntesDelFinal = 3.2f;
    [Tooltip("Tiempo en negro con los ojos cerrados")]
    public float tiempoDormido = 1.3f;
    [Tooltip("Desactivar para probar el juego sin ver la intro")]
    public bool reproducir = true;

    [Header("Sonido")]
    [Tooltip("Pista sincronizada con el video (pasos, puerta, caida, transporte)")]
    public AudioClip sonido;
    [Tooltip("Jules respira de golpe al abrir los ojos en el pueblo")]
    public AudioClip sonidoDespertar;
    [Range(0f, 1f)] public float volumenIntro = 0.9f;
    AudioSource fuenteIntro, fuenteDespertar;

    public static bool EnIntro { get; private set; }

    VideoPlayer vp;
    RenderTexture rt;
    Texture2D negro, parpado;
    JugadorDoom jugador;
    bool mostrarVideo;
    float apertura = 1f;      // 1 = ojos abiertos, 0 = cerrados
    bool saltar;

    void Awake()
    {
        if (!reproducir || video == null) { enabled = false; return; }
        EnIntro = true;
        UIJuego.ocupadoPor = this;                 // Nix espera a que termine la intro
        negro = new Texture2D(1, 1); negro.SetPixel(0, 0, Color.black); negro.Apply();
        parpado = CrearParpado();
        apertura = 0f;                             // empieza en negro hasta que el video este listo
    }

    IEnumerator Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        if (jugador != null) jugador.bloqueado = true;
        AudioListener.volume = 0f;                 // el pueblo no se escucha durante el video

        rt = new RenderTexture((int)video.width, (int)video.height, 0);
        vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.clip = video;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        vp.isLooping = false;
        vp.Prepare();
        while (!vp.isPrepared) yield return null;

        mostrarVideo = true;
        apertura = 1f;
        vp.Play();
        // el pueblo esta en silencio (AudioListener.volume = 0), estas fuentes lo ignoran
        fuenteIntro = NuevaFuente(); fuenteDespertar = NuevaFuente();
        if (sonido != null) { fuenteIntro.clip = sonido; fuenteIntro.volume = volumenIntro * OpcionesJuego.Volumen; fuenteIntro.Play(); }

        // esperar hasta el momento de cerrar los ojos (o que lo salten)
        float largo = (float)video.length;
        while (!saltar && vp.time < largo - cierreAntesDelFinal && (vp.isPlaying || vp.time < 0.1f))
            yield return null;

        if (saltar) { StartCoroutine(BajarIntro(0.5f)); yield return Animar(apertura, 0f, 0.5f); }
        else
        {
            // parpados pesados: casi se duerme, abre, y se cierra del todo
            yield return Animar(1f, 0.35f, 0.7f);
            yield return Animar(0.35f, 0.75f, 0.5f);
            yield return Animar(0.75f, 0.12f, 0.7f);
            yield return Animar(0.12f, 0.4f, 0.45f);
            yield return Animar(0.4f, 0f, 0.85f);
        }

        // dormido: quitar el video, ya estamos en el pueblo
        vp.Stop();
        mostrarVideo = false;
        yield return new WaitForSeconds(tiempoDormido);

        // despertar en el pueblo: parpadeos al abrir y el sonido vuelve
        StartCoroutine(SubirSonido(3f));
        if (sonidoDespertar != null) fuenteDespertar.PlayOneShot(sonidoDespertar, volumenIntro * OpcionesJuego.Volumen);
        yield return Animar(0f, 0.35f, 0.7f);
        yield return Animar(0.35f, 0.1f, 0.3f);
        yield return Animar(0.1f, 0.7f, 0.6f);
        yield return Animar(0.7f, 0.5f, 0.25f);
        yield return Animar(0.5f, 1f, 0.9f);

        Terminar();
    }

    IEnumerator Animar(float de, float a, float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            apertura = Mathf.Lerp(de, a, Mathf.SmoothStep(0, 1, t / dur));
            yield return null;
        }
        apertura = a;
    }

    AudioSource NuevaFuente()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.spatialBlend = 0f;
        s.ignoreListenerVolume = true; s.ignoreListenerPause = true;
        return s;
    }

    IEnumerator BajarIntro(float dur)
    {
        if (fuenteIntro == null) yield break;
        float v0 = fuenteIntro.volume;
        for (float t = 0; t < dur; t += Time.deltaTime) { fuenteIntro.volume = Mathf.Lerp(v0, 0f, t / dur); yield return null; }
        fuenteIntro.Stop();
    }

    IEnumerator SubirSonido(float dur)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            AudioListener.volume = t / dur * OpcionesJuego.Volumen;
            yield return null;
        }
        AudioListener.volume = OpcionesJuego.Volumen;
    }

    void Update()
    {
        if (mostrarVideo && !saltar && vp != null && vp.isPlaying && EntradaJugador.Cancelar)
            saltar = true;
    }

    void LateUpdate()
    {
        // mantener la pista pegada al video (si se desfasa mas de 0.12 s, se acomoda)
        if (mostrarVideo && !saltar && fuenteIntro != null && fuenteIntro.isPlaying && vp != null && vp.isPlaying)
        {
            float tv = (float)vp.time;
            if (tv < fuenteIntro.clip.length && Mathf.Abs(fuenteIntro.time - tv) > 0.12f) fuenteIntro.time = tv;
        }
    }


    void Terminar()
    {
        EnIntro = false;
        apertura = 1f;
        AudioListener.volume = OpcionesJuego.Volumen;
        if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
        if (jugador != null) jugador.bloqueado = false;   // DialogoHada lo vuelve a bloquear al hablar
        if (rt != null) rt.Release();
        enabled = false;
    }

    void OnDisable()
    {
        if (EnIntro) { EnIntro = false; AudioListener.volume = OpcionesJuego.Volumen; }
    }

    void OnGUI()
    {
        if (!EnIntro) return;
        GUI.depth = -2000;
        var pantalla = new Rect(0, 0, Screen.width, Screen.height);

        if (mostrarVideo && rt != null)
        {
            GUI.DrawTexture(pantalla, negro);
            GUI.DrawTexture(pantalla, rt, ScaleMode.ScaleAndCrop, false);
            if (apertura > 0.98f && vp != null && vp.isPlaying)
            {
                var estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, fontSize = Mathf.Max(12, Screen.height / 45) };
                estilo.normal.textColor = new Color(1, 1, 1, 0.45f);
                GUI.Label(new Rect(0, 0, Screen.width - 20, Screen.height - 14), "B  saltar", FuentesJuego.Usar(estilo, FuentesJuego.Tipo.Texto));
            }
        }
        DibujarParpados();
    }

    void DibujarParpados()
    {
        if (apertura >= 0.999f) return;
        float w = Screen.width, h = Screen.height;
        if (apertura <= 0.001f) { GUI.DrawTexture(new Rect(0, 0, w, h), negro); return; }

        // la abertura es un ojo (elipse suave); arriba y abajo, negro
        float alto = h * 1.35f * apertura;
        float ancho = w * 1.5f;
        var ojo = new Rect((w - ancho) * 0.5f, (h - alto) * 0.5f, ancho, alto);
        GUI.DrawTexture(ojo, parpado);
        if (ojo.y > 0) GUI.DrawTexture(new Rect(0, 0, w, ojo.y + 1), negro);
        if (ojo.yMax < h) GUI.DrawTexture(new Rect(0, ojo.yMax - 1, w, h - ojo.yMax + 1), negro);
    }

    // Textura: negro con un hueco eliptico de borde suave en el centro
    static Texture2D CrearParpado()
    {
        int W = 256, H = 128;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);           // 1 = borde de la elipse
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d));
                px[y * W + x] = new Color32(0, 0, 0, (byte)(a * 255));
            }
        t.SetPixels32(px); t.Apply();
        return t;
    }
}
