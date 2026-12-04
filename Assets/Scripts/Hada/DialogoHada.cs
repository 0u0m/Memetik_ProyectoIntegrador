using System.Collections;
using UnityEngine;

// Lo que dice el hada (Nix) al empezar el juego.
//  E = avanzar (si el texto se esta escribiendo, lo completa)
//  X = saltar todo el dialogo
public class DialogoHada : MonoBehaviour
{
    public string nombre = "Nix";
    [Tooltip("Segundos antes de que el hada empiece a hablar")]
    public float esperaInicial = 1.5f;
    [Tooltip("Letras por segundo")]
    public float velocidad = 40f;

    [TextArea(2, 5)]
    public string[] lineas =
    {
        "Has llegado a k´eltik un pueblo fantasma...",
        "Mi nombre es Nix y mi misión es ayudarte.",
        "No tienes mucho tiempo. Debes encontrar la palabra clave que abre el portal para volver al mundo real.",
        "Pero ten cuidado, porque cuando amanezca, quedarás atrapado aquí para siempre.",
        "¡Apresúrate! La noche está por terminar..."
    };

    [Header("Antes de Nix: habla Jules (el protagonista)")]
    public string nombreProta = "Jules";
    [TextArea(2, 5)]
    public string[] lineasProta =
    {
        "...¿Qué pasó?",
        "¿Dónde estoy? Esto no es mi cuarto...",
        "¿Qué hago aquí?"
    };

    JugadorDoom jugador;
    bool hablando;
    int TotalLineas => (lineasProta != null ? lineasProta.Length : 0) + lineas.Length;
    bool EsProta(int i) => lineasProta != null && i < lineasProta.Length;
    string Linea(int i) => EsProta(i) ? lineasProta[i] : lineas[i - (lineasProta != null ? lineasProta.Length : 0)];
    int linea;
    float letras;           // cuantas letras se ven de la linea actual
    int frameInicio;

    [Header("Presentacion de Nix")]
    [Tooltip("El hada (si esta vacio la busca en este objeto)")]
    public HadaFuego hada;
    [Tooltip("Segundos que tarda Nix en llegar volando cuando aparece")]
    public float duracionLlegada = 1.6f;
    [Tooltip("Que tanto brilla Nix mientras habla (0 = nada)")]
    public float brilloAlHablar = 0.8f;

    [Tooltip("Volumen de los blips de voz (0 = sin voz)")]
    [Range(0f, 1f)] public float volumenVoz = 0.35f;
    int lineaVoz = -1, proximaVoz;

    Transform hadaT;
    bool llegando;
    float tLlegada;
    Vector3 desde, hasta;

    void MostrarHada(bool ver)
    {
        if (hada == null) return;
        foreach (var r in hada.GetComponentsInChildren<Renderer>(true)) r.enabled = ver;
        foreach (var l in hada.GetComponentsInChildren<Light>(true)) l.enabled = ver;
        foreach (var p in hada.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (ver) p.Play();
            else p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // Nix llega volando desde lejos y la camara voltea a verla: asi se entiende que ella es la que habla
    void AparecerNix()
    {
        GestorSonido.Efecto("hada_aparece", 0.8f);
        if (hada == null || jugador == null) { MostrarHada(true); return; }
        Transform j = jugador.transform;
        Vector3 ojos = j.position + Vector3.up * jugador.alturaOjos;
        hasta = ojos + j.forward * 9f + j.right * 1.2f - Vector3.up * 0.3f;
        desde = ojos + j.forward * 40f + j.right * 18f + Vector3.up * 14f;
        hada.IrA(desde);
        hada.transform.position = desde;
        MostrarHada(true);
        jugador.mirarA = hadaT;
        llegando = true;
        tLlegada = 0f;
    }

    void AnimarNix(bool escribiendo)
    {
        if (hada == null) return;
        if (llegando)
        {
            tLlegada += Time.deltaTime / Mathf.Max(0.1f, duracionLlegada);
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tLlegada));
            hada.IrA(Vector3.Lerp(desde, hasta, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 4f);   // llega en arco
            if (tLlegada >= 1f) llegando = false;
        }
        // mientras Nix habla, su luz late al ritmo de las letras
        bool habla = escribiendo && !EsProta(linea);
        float objetivo = habla ? brilloAlHablar * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 14f))) : 0f;
        hada.brilloExtra = Mathf.Lerp(hada.brilloExtra, objetivo, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    public static bool Hablando { get; private set; }

    IEnumerator Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        // si primero habla Jules, Nix no se ve hasta que llega volando
        if (hada == null) hada = GetComponent<HadaFuego>();
        if (TotalLineas > 0 && EsProta(0)) MostrarHada(false);
        yield return new WaitForSeconds(esperaInicial);
        // esperar a que nada mas tenga el control (por si acaso)
        while (UIJuego.ocupadoPor != null) yield return null;
        Empezar();
    }

    void Empezar()
    {
        if (TotalLineas == 0) return;
        hablando = Hablando = true;
        linea = 0; letras = 0;
        frameInicio = Time.frameCount;
        UIJuego.ocupadoPor = this;
        if (jugador != null) jugador.bloqueado = true;
        if (hada == null) hada = GetComponent<HadaFuego>();
        if (hada != null) hadaT = hada.transform;
        if (!EsProta(0)) AparecerNix();
        else MostrarHada(false);   // mientras habla Jules, Nix todavia no aparece
    }

    void Terminar()
    {
        hablando = Hablando = false;
        if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
        if (jugador != null) { jugador.bloqueado = false; if (hadaT != null && jugador.mirarA == hadaT) jugador.mirarA = null; }
        llegando = false;
        MostrarHada(true);
        if (hada != null) hada.brilloExtra = 0f;
    }

    void Update()
    {
        if (!hablando) return;
        string actual = Linea(linea);
        AnimarNix(letras < actual.Length);
        letras = Mathf.Min(actual.Length, letras + velocidad * Time.deltaTime);
        // "voz": un blip cada 3 letras mientras se escribe (Nix agudo, Jules grave)
        if (lineaVoz != linea) { lineaVoz = linea; proximaVoz = 0; }
        int vis = (int)letras;
        if (vis >= proximaVoz && vis < actual.Length)
        {
            proximaVoz = vis + 3;
            if (actual[vis] != ' ') GestorSonido.Efecto(EsProta(linea) ? "jules_voz" : "nix_voz", volumenVoz, 0.12f);
        }


        if (Time.frameCount == frameInicio) return;
        if (EntradaJugador.Cancelar) { Terminar(); return; }
        if (EntradaJugador.Interactuar)
        {
            if (letras < actual.Length) letras = actual.Length;        // completar la linea
            else if (++linea >= TotalLineas) Terminar();               // fin
            else
            {
                letras = 0;                                             // siguiente
                if (EsProta(linea - 1) && !EsProta(linea)) AparecerNix();   // aparece Nix
            }
        }
    }

    void OnGUI()
    {
        if (!hablando) return;
        string actual = Linea(linea);
        string visible = actual.Substring(0, Mathf.Clamp((int)letras, 0, actual.Length));
        string seguir = letras >= actual.Length
            ? (linea < TotalLineas - 1 ? "A  continuar    B  saltar" : "A  comenzar")
            : "";
        if (EsProta(linea)) UIJuego.Dialogo(nombreProta, visible, seguir, new Color(1f, 0.78f, 0.45f));
        else UIJuego.Dialogo(nombre, visible, seguir);
    }
}
