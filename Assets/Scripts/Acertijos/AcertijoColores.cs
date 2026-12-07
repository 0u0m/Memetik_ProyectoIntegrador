using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Quinques de colores: 5 quinques en fila sobre una mesa, cada uno con su color y su nota.
// Presionas A frente a la mesa: Nix enciende un patron y tu lo repites
// (joystick ← → para elegir quinque, A para encenderlo). Rondas de 3, 4 y 5.
// Si fallas, se apagan con un soplido y se repite la misma ronda.
public class AcertijoColores : MonoBehaviour
{
    [Header("Partes (las arma el editor)")]
    [Tooltip("De izquierda a derecha, vistos desde donde se para el jugador")]
    public List<Transform> quinques = new List<Transform>();
    public Color[] colores = {
        new Color(1f, 0.22f, 0.18f), new Color(1f, 0.78f, 0.15f), new Color(0.3f, 1f, 0.35f),
        new Color(0.25f, 0.55f, 1f), new Color(0.78f, 0.35f, 1f) };
    [Tooltip("Una nota por quinque, en el mismo orden")]
    public AudioClip[] tonos;
    public Transform vista;          // donde se pone la camara mientras juegas

    [Header("Acertijo")]
    public int[] rondas = { 3, 4, 5 };
    public float distanciaUso = 14f;
    [Tooltip("Segundos que dura encendido cada quinque cuando Nix muestra el patron")]
    public float tiempoLuz = 0.55f, pausa = 0.22f;
    [Tooltip("Brillo del vidrio apagado (para que se distinga el color)")]
    public float brilloApagado = 0.12f;
    public float volumen = 0.8f;

    [Header("Al resolverlo")]
    [Tooltip("Nota que aparece al resolverlo (opcional)")]
    public NotaColgante nota;
    [Tooltip("Jaula sobre la mesa con la nota adentro: al resolverlo se eleva y desaparece (opcional)")]
    public Transform jaula;

    public bool Resuelto { get; private set; }

    enum Estado { Esperando, Mostrando, Turno, Fallo, Resolviendo, Listo }
    Estado estado = Estado.Esperando;

    class Quinque
    {
        public Transform t; public Vector3 centro;
        public Light luz; public float luzBase;
        public readonly List<Renderer> vidrios = new List<Renderer>();
        public readonly List<Renderer> velas = new List<Renderer>();
        public readonly List<Color> emVela = new List<Color>();
        public float nivel, objetivo;
    }
    readonly List<Quinque> lista = new List<Quinque>();
    JugadorDoom jugador;
    AudioSource fuente;
    MaterialPropertyBlock mpb;
    int[] secuencia;
    int ronda, paso, cursor;
    bool mostrarAviso, yaExplico;
    Vector3 centroMesa;

    void Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        mpb = new MaterialPropertyBlock();
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0.6f; fuente.minDistance = 8f; fuente.maxDistance = 80f;

        var bm = new Bounds(transform.position, Vector3.zero); bool hay = false;
        foreach (var q in quinques)
        {
            if (q == null) continue;
            var c = new Quinque { t = q };
            foreach (var p in q.GetComponentsInChildren<FarolParpadeo>(true)) p.enabled = false;
            var l = q.Find("Brillo_Quinque");
            c.luz = l != null ? l.GetComponent<Light>() : q.GetComponentInChildren<Light>(true);
            if (c.luz != null) c.luzBase = c.luz.intensity;
            var b = new Bounds(q.position, Vector3.zero); bool p0 = true;
            foreach (var r in q.GetComponentsInChildren<Renderer>(true))
            {
                if (p0) { b = r.bounds; p0 = false; } else b.Encapsulate(r.bounds);
                var m = r.sharedMaterial; if (m == null) continue;
                if (m.name.Contains("Vidrio")) c.vidrios.Add(r);
                else if (m.name.Contains("Vela")) { c.velas.Add(r); c.emVela.Add(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black); }
            }
            c.centro = b.center;
            if (!hay) { bm = b; hay = true; } else bm.Encapsulate(b);
            lista.Add(c);
        }
        centroMesa = bm.center;
        if (vista == null) vista = transform.Find("Vista");

        var rnd = new System.Random();
        int largo = 0; foreach (var r in rondas) largo = Mathf.Max(largo, r);
        secuencia = new int[largo];
        for (int i = 0; i < largo; i++)
        {
            int n; do { n = rnd.Next(lista.Count); } while (i > 0 && n == secuencia[i - 1]);
            secuencia[i] = n;
        }

        // sin jaula la nota se esconde hasta resolverlo; con jaula se ve adentro como premio
        if (nota != null && jaula == null) foreach (var r in nota.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
    }

    void Update()
    {
        // brillo de cada quinque
        for (int i = 0; i < lista.Count; i++)
        {
            var q = lista[i];
            q.nivel = Mathf.MoveTowards(q.nivel, q.objetivo, Time.deltaTime * 8f);
            Aplicar(q, colores[i % colores.Length]);
        }
        if (jugador == null) return;

        switch (estado)
        {
            case Estado.Esperando:
            {
                Vector3 d = centroMesa - jugador.transform.position; d.y = 0f;
                mostrarAviso = !Resuelto && UIJuego.ocupadoPor == null && !jugador.bloqueado
                               && d.magnitude < distanciaUso && Vector3.Angle(jugador.transform.forward, d) < 75f;
                if (mostrarAviso && EntradaJugador.Interactuar) Entrar();
                break;
            }
            case Estado.Mostrando:
            case Estado.Fallo:
                if (EntradaJugador.Cancelar) Salir();
                break;
            case Estado.Turno:
            {
                if (EntradaJugador.Cancelar) { Salir(); break; }
                int dx = EntradaJugador.DireccionBajada.x;
                if (dx != 0)
                {
                    cursor = Mathf.Clamp(cursor + dx, 0, lista.Count - 1);
                    GestorSonido.UI("ui_mover", 0.5f);
                }
                for (int i = 0; i < lista.Count; i++) if (lista[i].objetivo < 0.9f) lista[i].objetivo = i == cursor ? 0.35f : 0f;
                if (EntradaJugador.Interactuar) Tocar(cursor);
                break;
            }
        }
    }

    void Aplicar(Quinque q, Color col)
    {
        float n = q.nivel;
        float parpadeo = n > 0.01f ? 0.92f + 0.08f * Mathf.PerlinNoise(Time.time * 7f, q.centro.x) : 1f;
        if (q.luz != null)
        {
            q.luz.enabled = n > 0.01f;
            q.luz.color = col;
            q.luz.intensity = q.luzBase * 1.6f * n * parpadeo;
        }
        Color em = col * Mathf.Lerp(brilloApagado, 3f, n) * parpadeo;
        foreach (var r in q.vidrios)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", em);
            mpb.SetColor("_BaseColor", Color.Lerp(Color.white, col, 0.55f));
            r.SetPropertyBlock(mpb);
        }
        for (int i = 0; i < q.velas.Count; i++)
        {
            var r = q.velas[i];
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", q.emVela[i] * n * parpadeo);
            r.SetPropertyBlock(mpb);
        }
    }

    void Entrar()
    {
        mostrarAviso = false;
        UIJuego.ocupadoPor = this;
        jugador.bloqueado = true;
        if (vista != null) jugador.vistaForzada = vista;
        var hada = FindFirstObjectByType<HadaFuego>();
        if (hada != null && vista != null) hada.IrA(vista.position - vista.right * 6f + vista.up * 3f - vista.forward * 2f);
        if (!yaExplico) { yaExplico = true; Decir("Mira bien los colores que enciendo... y repítelos en el mismo orden."); }
        ronda = 0;
        StartCoroutine(Mostrar(1.4f));
    }

    // detener = false cuando se llama desde Resolver (si no, se cortaria a si mismo y no abriria la jaula)
    void Salir(bool detener = true)
    {
        if (detener) StopAllCoroutines();
        foreach (var q in lista) q.objetivo = 0f;
        if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
        jugador.bloqueado = false;
        jugador.vistaForzada = null;
        if (!Resuelto) estado = Estado.Esperando;
    }

    IEnumerator Mostrar(float espera)
    {
        estado = Estado.Mostrando;
        foreach (var q in lista) q.objetivo = 0f;
        yield return new WaitForSeconds(espera);
        int largo = rondas[ronda];
        for (int i = 0; i < largo; i++)
        {
            int k = secuencia[i];
            lista[k].objetivo = 1f; Sonar(k);
            yield return new WaitForSeconds(tiempoLuz);
            lista[k].objetivo = 0f;
            yield return new WaitForSeconds(pausa);
        }
        paso = 0;
        cursor = lista.Count / 2;
        estado = Estado.Turno;
    }

    void Tocar(int k)
    {
        StartCoroutine(Destello(k));
        Sonar(k);
        if (k != secuencia[paso]) { StartCoroutine(Fallar()); return; }
        paso++;
        if (paso < rondas[ronda]) return;

        // ronda completa
        ronda++;
        if (ronda >= rondas.Length) StartCoroutine(Resolver());
        else { GestorSonido.Efecto("panel_tecla", 0.6f); StartCoroutine(Mostrar(1.1f)); }
    }

    IEnumerator Destello(int k)
    {
        lista[k].objetivo = 1f;
        yield return new WaitForSeconds(0.3f);
        if (estado == Estado.Turno || estado == Estado.Mostrando) lista[k].objetivo = 0f;
    }

    IEnumerator Fallar()
    {
        estado = Estado.Fallo;
        yield return new WaitForSeconds(0.25f);
        GestorSonido.Efecto("panel_error", 0.7f);
        // todos titubean y se apagan con un soplido
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            foreach (var q in lista) { q.objetivo = Random.Range(0f, 0.7f) * (1f - t / 0.8f); q.nivel = q.objetivo; }
            yield return null;
        }
        foreach (var q in lista) q.objetivo = 0f;
        StartCoroutine(Mostrar(1.2f));
    }

    IEnumerator Resolver()
    {
        estado = Estado.Resolviendo;
        Resuelto = true;
        yield return new WaitForSeconds(0.5f);
        // se encienden uno por uno con su nota, y quedan prendidos
        for (int i = 0; i < lista.Count; i++)
        {
            lista[i].objetivo = 1f; Sonar(i);
            yield return new WaitForSeconds(0.18f);
        }
        GestorSonido.Efecto("tablero_correcto");
        yield return new WaitForSeconds(1.4f);

        Salir(false);
        estado = Estado.Listo;
        foreach (var q in lista) q.objetivo = 1f;
        Decir("¡Lo recordaste! Las luces cantaron completas.");

        if (jaula != null) yield return StartCoroutine(AbrirJaula());

        if (nota != null && jaula != null) nota.LiberarEnSuSitio();   // se queda flotando en la mesa
        else if (nota != null)
        {
            nota.gameObject.SetActive(true);
            foreach (var r in nota.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            nota.transform.SetParent(null, true);
            nota.transform.position = centroMesa + Vector3.up * 4f;
            nota.Liberar();
        }
        else GestorSonido.Efecto("tablero_resuelto");
    }

    // la jaula se levanta girando y se desvanece; la nota queda libre
    IEnumerator AbrirJaula()
    {
        foreach (var c in jaula.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var pi in jaula.GetComponentsInChildren<PuntoDeInteres>()) pi.enabled = false;
        GestorSonido.Efecto("porton_abrir", 0.5f);
        Vector3 p0 = jaula.position, s0 = jaula.localScale;
        Quaternion r0 = jaula.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            float e = t * t;
            jaula.position = p0 + Vector3.up * e * 5f;
            jaula.rotation = r0 * Quaternion.Euler(0f, e * 160f, 0f);
            jaula.localScale = s0 * (1f - e);
            yield return null;
        }
        jaula.gameObject.SetActive(false);
    }


    void Sonar(int k)
    {
        if (tonos != null && k < tonos.Length && tonos[k] != null) fuente.PlayOneShot(tonos[k], volumen);
    }

    void Decir(string texto)
    {
        var p = FindFirstObjectByType<PistaHada>();
        if (p != null) p.Decir(texto);
    }

    void OnGUI()
    {
        if (mostrarAviso) UIJuego.Aviso("Presiona  A  para tocar los quinqués");
        if (estado == Estado.Mostrando) UIJuego.Ayuda("Mira el patrón...     B: salir");
        if (estado == Estado.Turno)
            UIJuego.Ayuda("Joystick ← →: elegir quinqué     A: encender     B: salir     (" + paso + "/" + rondas[ronda] + ")");
    }
}
