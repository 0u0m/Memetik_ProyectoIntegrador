using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menu de pausa (boton D), diario de notas (boton C) y los papeles de arriba.
// Todo se maneja con joystick + A (elegir) + B (regresar).
public class MenuPausa : MonoBehaviour
{
    enum Pantalla { Nada, Menu, Diario }
    Pantalla pantalla = Pantalla.Nada;
    bool diarioDesdeMenu;

    readonly string[] opciones = { "Continuar", "Pedir ayuda a Nix", "Diario", "Volumen", "Sensibilidad", "Reiniciar", "Salir" };
    int sel, selNota, confirmar = -1;
    int liberarEnFrame = -1;
    bool ocupadoAntes;

    JugadorDoom jugador;
    float giroBase;
    readonly List<NotaColgante> notas = new List<NotaColgante>();
    readonly List<AcertijoTablero> tableros = new List<AcertijoTablero>();
    PortonFinal porton;
    Transform panelPalabra, fuente, portal;

    // diario: 0 = notas, 1 = mapa
    int pestana;
    Texture2D texMapa, texFlecha;
    Rect mundoMapa;          // zona del mundo (x, z) que cubre el mapa
    const float AspectoMapa = 1.45f;   // ancho / alto del mapa en la pagina

    // HUD
    int recogidasVistas;
    float destello = -10f;
    Texture2D texPapel, texPapelVacio, px;
    GUIStyle sTitulo, sOpcion, sOpcionSel, sChico, sTexto, sLetras, sLista, sListaSel, sContador;

    void Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        if (jugador != null) giroBase = jugador.velocidadGiro;
        AplicarOpciones();

        notas.AddRange(FindObjectsByType<NotaColgante>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        notas.Sort((a, b) => Numero(a).CompareTo(Numero(b)));

        px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply();
        texPapel = CrearPapel(true);
        texPapelVacio = CrearPapel(false);

        tableros.AddRange(FindObjectsByType<AcertijoTablero>(FindObjectsSortMode.None));
        tableros.Sort((a, b) => string.Compare(a.name, b.name));
        porton = FindFirstObjectByType<PortonFinal>();
        var pp = FindFirstObjectByType<PanelPalabra>(); if (pp != null) panelPalabra = pp.transform;
        var pf = FindFirstObjectByType<PortalFin>(); if (pf != null) portal = pf.transform;
        var f = GameObject.Find("Fuente"); if (f != null) fuente = f.transform;
        CrearMapa();
        texFlecha = CrearFlecha();
    }

    void AplicarOpciones()
    {
        if (jugador != null) jugador.velocidadGiro = giroBase * OpcionesJuego.Sensibilidad;
        if (!IntroVideo.EnIntro && !PortalFin.Terminado) AudioListener.volume = OpcionesJuego.Volumen;
    }

    static int Numero(NotaColgante n)
    {
        var m = Regex.Match(n.titulo ?? "", @"\d+");
        return m.Success ? int.Parse(m.Value) : 99;
    }

    static string Letras(NotaColgante n)
    {
        var sb = new System.Text.StringBuilder();
        foreach (Match m in Regex.Matches(n.texto ?? "", @"<color=[^>]*>(.*?)</color>"))
            foreach (char c in m.Groups[1].Value) if (char.IsLetter(c)) sb.Append(char.ToUpper(c));
        return sb.ToString();
    }

    bool PuedeAbrir => !ocupadoAntes && UIJuego.ocupadoPor == null && !IntroVideo.EnIntro
                       && !PortalFin.Terminado && !CamaraNota.EnAnimacion;

    void Update()
    {
        // liberar el control un frame despues de cerrar (para que la A no recoja una nota)
        if (liberarEnFrame >= 0 && Time.frameCount >= liberarEnFrame)
        {
            liberarEnFrame = -1;
            if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
            if (jugador != null) jugador.bloqueado = false;
        }

        switch (pantalla)
        {
            case Pantalla.Nada:
                if (EntradaJugador.Pausa && PuedeAbrir) AbrirMenu();
                else if (EntradaJugador.Notas && PuedeAbrir) AbrirDiario(false);
                break;
            case Pantalla.Menu: ControlMenu(); break;
            case Pantalla.Diario: ControlDiario(); break;
        }

        // destello cuando entra una nota nueva
        var prog = ProgresoNotas.Instancia;
        int r = prog != null ? prog.Recogidas : 0;
        if (r > recogidasVistas) { recogidasVistas = r; destello = Time.unscaledTime; }
    }

    void LateUpdate() { ocupadoAntes = UIJuego.ocupadoPor != null; }

    // ---------------- abrir / cerrar ----------------
    void Tomar()
    {
        liberarEnFrame = -1;
        UIJuego.ocupadoPor = this;
        if (jugador != null) jugador.bloqueado = true;
    }

    void AbrirMenu()
    {
        Tomar();
        pantalla = Pantalla.Menu; sel = 0; confirmar = -1;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        GestorSonido.UI("menu_abrir", 0.7f);
    }

    void AbrirDiario(bool desdeMenu)
    {
        if (!desdeMenu) Tomar();
        diarioDesdeMenu = desdeMenu;
        pantalla = Pantalla.Diario;
        selNota = 0;
        for (int i = 0; i < notas.Count; i++) if (notas[i].Recogida) { selNota = i; }
        GestorSonido.UI("diario_hoja", 0.8f);
    }

    void Cerrar()
    {
        pantalla = Pantalla.Nada;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        liberarEnFrame = Time.frameCount + 1;
        GestorSonido.UI("menu_cerrar", 0.6f);
    }

    // ---------------- menu ----------------
    void ControlMenu()
    {
        var d = EntradaJugador.DireccionBajada;
        if (d.y != 0) { sel = (sel - d.y + opciones.Length) % opciones.Length; confirmar = -1; GestorSonido.UI("ui_mover", 0.5f); }

        if (d.x != 0)
        {
            if (opciones[sel] == "Volumen" || opciones[sel] == "Sensibilidad") GestorSonido.UI("ui_mover", 0.5f);
            if (opciones[sel] == "Volumen") { OpcionesJuego.Volumen = Mathf.Round((OpcionesJuego.Volumen + d.x * 0.1f) * 10f) / 10f; AplicarOpciones(); }
            if (opciones[sel] == "Sensibilidad") { OpcionesJuego.Sensibilidad = Mathf.Round((OpcionesJuego.Sensibilidad + d.x * 0.1f) * 10f) / 10f; AplicarOpciones(); }
        }

        if (EntradaJugador.Cancelar || EntradaJugador.Pausa) { Cerrar(); return; }
        if (!EntradaJugador.Interactuar) return;
        GestorSonido.UI("ui_aceptar", 0.6f);

        switch (opciones[sel])
        {
            case "Continuar": Cerrar(); break;
            case "Pedir ayuda a Nix":
                Cerrar();
                var pista = FindFirstObjectByType<PistaHada>();
                if (pista != null) pista.PedirPista();
                break;
            case "Diario": AbrirDiario(true); break;
            case "Reiniciar":
                if (confirmar != sel) { confirmar = sel; break; }
                Time.timeScale = 1f; AudioListener.pause = false; UIJuego.ocupadoPor = null;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                break;
            case "Salir":
                if (confirmar != sel) { confirmar = sel; break; }
                Application.Quit();
#if UNITY_EDITOR
                Time.timeScale = 1f; AudioListener.pause = false;
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                break;
        }
    }

    // ---------------- diario ----------------
    void ControlDiario()
    {
        var d = EntradaJugador.DireccionBajada;
        if (d.x != 0) { int antes = pestana; pestana = d.x > 0 ? 1 : 0; if (pestana != antes) GestorSonido.UI("diario_hoja", 0.6f); }
        if (pestana == 0 && d.y != 0 && notas.Count > 0) { selNota = (selNota - d.y + notas.Count) % notas.Count; GestorSonido.UI("ui_mover", 0.5f); }

        bool salir = EntradaJugador.Cancelar || EntradaJugador.Notas || (!diarioDesdeMenu && EntradaJugador.Pausa);
        if (!salir) return;
        if (diarioDesdeMenu) { pantalla = Pantalla.Menu; GestorSonido.UI("ui_mover", 0.5f); return; }
        Cerrar();
    }

    // ---------------- dibujo ----------------
    void Estilos()
    {
        if (sTitulo != null) return;
        sTitulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sTitulo.normal.textColor = new Color(1f, 0.92f, 0.7f);
        sOpcion = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft };
        sOpcion.normal.textColor = new Color(0.8f, 0.84f, 0.95f);
        sOpcionSel = new GUIStyle(sOpcion) { fontStyle = FontStyle.Bold };
        sOpcionSel.normal.textColor = new Color(0.55f, 0.85f, 1f);
        sChico = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        sChico.normal.textColor = new Color(0.75f, 0.8f, 0.92f, 0.85f);
        sTexto = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = true, alignment = TextAnchor.UpperLeft };
        sTexto.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
        sLetras = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
        sLetras.normal.textColor = new Color(1f, 0.95f, 0.85f);
        sLista = new GUIStyle(sOpcion);
        sListaSel = new GUIStyle(sOpcionSel);
        sContador = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        sContador.normal.textColor = new Color(1f, 0.95f, 0.85f, 0.9f);
        sObjetivo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        sObjetivo.normal.textColor = new Color(1f, 0.93f, 0.75f, 0.95f);
        sMapa = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sMapa.normal.textColor = new Color(0.25f, 0.18f, 0.12f);

        // tipografias del juego
        FuentesJuego.Usar(sTitulo, FuentesJuego.Tipo.Titulo);
        foreach (var s in new[] { sOpcion, sOpcionSel, sChico, sLista, sListaSel, sContador, sObjetivo, sMapa }) FuentesJuego.Usar(s, FuentesJuego.Tipo.Texto);
        FuentesJuego.Usar(sLetras, FuentesJuego.Tipo.Subtitulo);
        FuentesJuego.Usar(sTexto, FuentesJuego.Tipo.Nota);
    }

    GUIStyle sMapa;

    void Caja(Rect r, Color c) { var g = GUI.color; GUI.color = c; GUI.DrawTexture(r, px); GUI.color = g; }

    void OnGUI()
    {
        if (px == null) return;
        Estilos();
        float h = Screen.height;
        sTitulo.fontSize = FuentesJuego.Tam((int)(h / 16), FuentesJuego.Tipo.Titulo); sOpcion.fontSize = sOpcionSel.fontSize = (int)(h / 30);
        sChico.fontSize = (int)(h / 48); sTexto.fontSize = FuentesJuego.Tam((int)(h / 38), FuentesJuego.Tipo.Nota); sLetras.fontSize = (int)(h / 22);
        sLista.fontSize = sListaSel.fontSize = (int)(h / 36); sContador.fontSize = (int)(h / 40);
        sObjetivo.fontSize = (int)(h / 42); sMapa.fontSize = (int)(h / 50);

        GUI.depth = -500;
        if (!IntroVideo.EnIntro && !PortalFin.Terminado) DibujarPapeles();
        if (pantalla == Pantalla.Menu) DibujarMenu();
        else if (pantalla == Pantalla.Diario) DibujarDiario();
    }

    void DibujarPapeles()
    {
        var prog = ProgresoNotas.Instancia;
        int total = prog != null ? prog.totalNotas : 5, r = prog != null ? prog.Recogidas : 0;
        float h = Screen.height, s = h / 18f, sep = s * 0.28f;
        float ancho = total * s * 0.8f + (total - 1) * sep;
        float x0 = Screen.width - ancho - h * 0.03f, y0 = h * 0.03f;
        float t = Time.unscaledTime - destello;
        for (int i = 0; i < total; i++)
        {
            bool tiene = i < r;
            var rect = new Rect(x0 + i * (s * 0.8f + sep), y0, s * 0.8f, s);
            if (tiene && i == r - 1 && t < 1.2f)
            {
                float k = 1f - t / 1.2f;
                float crece = 1f + 0.35f * Mathf.Sin(Mathf.Min(t, 0.5f) / 0.5f * Mathf.PI) ;
                var c = rect.center; rect.width *= crece; rect.height *= crece; rect.center = c;
                var glow = new Rect(rect.x - s * 0.3f, rect.y - s * 0.3f, rect.width + s * 0.6f, rect.height + s * 0.6f);
                Caja(glow, new Color(1f, 0.85f, 0.5f, 0.35f * k));
            }
            GUI.DrawTexture(rect, tiene ? texPapel : texPapelVacio);
        }
        GUI.Label(new Rect(x0 - h * 0.12f, y0, h * 0.11f, s), r + "/" + total, sContador);

        // objetivo actual, debajo de los papeles
        string obj = null;   // sin objetivo en pantalla
        if (!string.IsNullOrEmpty(obj) && pantalla == Pantalla.Nada)
        {
            var ro = new Rect(Screen.width - h * 0.75f - h * 0.03f, y0 + s * 1.15f, h * 0.75f, h * 0.04f);
            var g = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(ro.x + 1.5f, ro.y + 1.5f, ro.width, ro.height), obj, sObjetivo);
            GUI.color = g; GUI.Label(ro, obj, sObjetivo);
        }
    }

    GUIStyle sObjetivo;

    /// <summary>Que le toca hacer al jugador ahora.</summary>
    string Objetivo()
    {
        var prog = ProgresoNotas.Instancia;
        if (prog == null) return null;
        if (porton != null && porton.Abierto) return "Cruza el portal antes del amanecer";
        if (prog.Recogidas >= prog.totalNotas) return "Escribe la palabra secreta en el panel del portón";
        foreach (var n in notas) if (n.Liberada && !n.Recogida && !n.sueltaDesdeElInicio) return "Recoge la nota que cayó";
        int res = 0; foreach (var t in tableros) if (t.Resuelto) res++;
        if (res < tableros.Count) return "Resuelve los tableros (" + res + "/" + tableros.Count + ")";
        return "Busca las notas escondidas (" + prog.Recogidas + "/" + prog.totalNotas + ")";
    }

    void DibujarMenu()
    {
        float w = Screen.width, h = Screen.height;
        Caja(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 0.72f));
        float pw = Mathf.Min(h * 0.75f, w - 60), ph = h * 0.72f;
        var p = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
        Caja(p, new Color(0.04f, 0.06f, 0.12f, 0.92f));
        Caja(new Rect(p.x, p.y, p.width, 3), new Color(0.55f, 0.85f, 1f, 0.8f));
        GUI.Label(new Rect(p.x, p.y + ph * 0.03f, pw, ph * 0.14f), "Pausa", sTitulo);

        float fila = ph * 0.093f, y = p.y + ph * 0.19f;
        for (int i = 0; i < opciones.Length; i++)
        {
            var rr = new Rect(p.x + pw * 0.12f, y + i * fila, pw * 0.76f, fila * 0.85f);
            bool s = i == sel;
            if (s) Caja(new Rect(rr.x - pw * 0.04f, rr.y, rr.width + pw * 0.08f, rr.height), new Color(0.55f, 0.85f, 1f, 0.12f));
            string txt = opciones[i];
            if (confirmar == i) txt += "   ¿Seguro? (A)";
            GUI.Label(rr, (s ? "›  " : "   ") + txt, s ? sOpcionSel : sOpcion);
            if (txt == "Volumen") Barra(rr, OpcionesJuego.Volumen, 0f, 1f, s);
            if (txt == "Sensibilidad") Barra(rr, OpcionesJuego.Sensibilidad, 0.5f, 1.5f, s);
        }
        GUI.Label(new Rect(p.x, p.yMax - ph * 0.09f, pw, ph * 0.06f), "Joystick: moverse     A: elegir     B: regresar", sChico);
    }

    void Barra(Rect fila, float v, float min, float max, bool sel)
    {
        int n = 10, llenos = Mathf.RoundToInt(Mathf.InverseLerp(min, max, v) * n);
        float bw = fila.width * 0.045f, bh = fila.height * 0.45f, x = fila.xMax - n * bw * 1.35f, y = fila.center.y - bh * 0.5f;
        for (int i = 0; i < n; i++)
            Caja(new Rect(x + i * bw * 1.35f, y, bw, bh), i < llenos
                ? (sel ? new Color(0.55f, 0.85f, 1f) : new Color(0.75f, 0.8f, 0.9f))
                : new Color(1f, 1f, 1f, 0.15f));
    }

    void DibujarDiario()
    {
        float w = Screen.width, h = Screen.height;
        Caja(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.05f, 0.75f));
        float pw = Mathf.Min(h * 1.5f, w - 60), ph = h * 0.86f;
        var p = new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph);
        Caja(p, new Color(0.05f, 0.06f, 0.1f, 0.94f));
        Caja(new Rect(p.x, p.y, p.width, 3), new Color(1f, 0.85f, 0.5f, 0.8f));
        GUI.Label(new Rect(p.x, p.y + ph * 0.015f, pw, ph * 0.09f), "Diario", sTitulo);

        // pestanas
        float tw = pw * 0.18f, ty = p.y + ph * 0.105f, th = ph * 0.055f;
        for (int i = 0; i < 2; i++)
        {
            var tr = new Rect(p.center.x + (i == 0 ? -tw - 6 : 6), ty, tw, th);
            bool s = pestana == i;
            Caja(tr, s ? new Color(1f, 0.85f, 0.5f, 0.22f) : new Color(1f, 1f, 1f, 0.05f));
            var est = new GUIStyle(s ? sListaSel : sLista) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(tr, i == 0 ? "Notas" : "Mapa", est);
        }

        if (pestana == 0) DibujarNotas(p, pw, ph);
        else DibujarMapa(new Rect(p.x + pw * 0.02f, p.y + ph * 0.17f, pw * 0.96f, ph * 0.75f));

        string ayuda = pestana == 0
            ? "Joystick ↑↓: elegir nota     → Mapa     " + (diarioDesdeMenu ? "B: regresar" : "B o C: cerrar")
            : "← Notas     " + (diarioDesdeMenu ? "B: regresar" : "B o C: cerrar");
        GUI.Label(new Rect(p.x, p.yMax - ph * 0.065f, pw, ph * 0.05f), ayuda, sChico);
    }

    void DibujarNotas(Rect p, float pw, float ph)
    {
        // lista de notas
        float lx = p.x + pw * 0.04f, ly = p.y + ph * 0.2f, lw = pw * 0.28f, fila = ph * 0.085f;
        for (int i = 0; i < notas.Count; i++)
        {
            var n = notas[i]; bool s = i == selNota;
            var rr = new Rect(lx, ly + i * fila, lw, fila * 0.85f);
            if (s) Caja(rr, new Color(1f, 0.85f, 0.5f, 0.12f));
            string nombre = "Nota " + Numero(n);
            GUI.Label(new Rect(rr.x + 10, rr.y, rr.width - 10, rr.height), (s ? "› " : "  ") + nombre + (n.Recogida ? "" : "   ???"), s ? sListaSel : sLista);
        }

        // contenido
        var cr = new Rect(p.x + pw * 0.36f, p.y + ph * 0.2f, pw * 0.6f, ph * 0.5f);
        Caja(cr, new Color(0.93f, 0.88f, 0.76f, 0.08f));
        if (notas.Count > 0)
        {
            var n = notas[selNota];
            string cuerpo = n.Recogida
                ? "<b>" + n.titulo + "</b>\n\n" + n.texto
                : "<i>Todavía no encuentras esta nota.</i>";
            GUI.Label(new Rect(cr.x + 20, cr.y + 16, cr.width - 40, cr.height - 32), cuerpo, sTexto);
        }

        // letras de la palabra
        var palabra = new System.Text.StringBuilder();
        foreach (var n in notas)
        {
            string l = Letras(n);
            foreach (char c in l) palabra.Append(n.Recogida ? "<color=#E5383B>" + c + "</color>  " : "_  ");
        }
        GUI.Label(new Rect(p.x, p.y + ph * 0.73f, pw, ph * 0.09f), palabra.ToString().TrimEnd(), sLetras);
        GUI.Label(new Rect(p.x, p.y + ph * 0.82f, pw, ph * 0.045f), "Letras encontradas", sChico);
    }

    // ===================== mapa =====================
    static IEnumerable<Transform> Casas()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Casa_") && t.parent != null && !t.parent.name.StartsWith("Casa_")) yield return t;
    }

    static Bounds Limites(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 4f);
        var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
        return b;
    }

    Vector2 AlMapa(Vector3 mundo, Rect r)
    {
        float u = (mundo.x - mundoMapa.xMin) / mundoMapa.width, v = (mundo.z - mundoMapa.yMin) / mundoMapa.height;
        return new Vector2(r.x + u * r.width, r.yMax - v * r.height);
    }

    // el mapa se pinta una vez al empezar, con las casas, la fuente, faroles y el porton
    void CrearMapa()
    {
        var casas = new List<Bounds>();
        foreach (var c in Casas()) casas.Add(Limites(c));
        if (casas.Count == 0) return;
        var todo = casas[0];
        foreach (var b in casas) todo.Encapsulate(b);
        if (porton != null) todo.Encapsulate(Limites(porton.transform));
        float ancho = Mathf.Max(todo.size.x + 40f, (todo.size.z + 40f) * AspectoMapa);
        float alto = ancho / AspectoMapa;
        mundoMapa = new Rect(todo.center.x - ancho * 0.5f, todo.center.z - alto * 0.5f, ancho, alto);

        const int N = 512;
        texMapa = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var c32 = new Color32[N * N];
        var rnd = new System.Random(7);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // papel viejo con manchas suaves y borde mas oscuro
                float n = Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 0.06f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.03f;
                float bx = Mathf.Min(x, N - 1 - x) / (float)N, by = Mathf.Min(y, N - 1 - y) / (float)N;
                float borde = Mathf.Clamp01(Mathf.Min(bx, by) * 9f);
                var col = new Color(0.86f, 0.78f, 0.6f) * (0.9f + n) * Mathf.Lerp(0.72f, 1f, borde);
                col.a = 1f;
                c32[y * N + x] = col;
            }
        void Rect(Bounds b, Color relleno, Color linea)
        {
            int x0 = Mathf.RoundToInt((b.min.x - mundoMapa.xMin) / mundoMapa.width * N), x1 = Mathf.RoundToInt((b.max.x - mundoMapa.xMin) / mundoMapa.width * N);
            int y0 = Mathf.RoundToInt((b.min.z - mundoMapa.yMin) / mundoMapa.height * N), y1 = Mathf.RoundToInt((b.max.z - mundoMapa.yMin) / mundoMapa.height * N);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(N - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++)
                    c32[y * N + x] = (x - x0 < 2 || x1 - x < 2 || y - y0 < 2 || y1 - y < 2) ? linea : relleno;
        }
        void Circ(Vector3 p, float radio, Color col)
        {
            float cx = (p.x - mundoMapa.xMin) / mundoMapa.width * N, cy = (p.z - mundoMapa.yMin) / mundoMapa.height * N;
            float rx = radio / mundoMapa.width * N, ry = radio / mundoMapa.height * N;   // circulo real aunque el mapa sea rectangular
            for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (x >= 0 && y >= 0 && x < N && y < N && dx * dx + dy * dy <= 1f) c32[y * N + x] = col;
                }
        }
        // plaza de la fuente
        if (fuente != null) { Circ(fuente.position, 34f, new Color(0.8f, 0.7f, 0.52f)); Circ(fuente.position, 14f, new Color(0.35f, 0.55f, 0.7f)); }
        foreach (var b in casas) Rect(b, new Color(0.62f, 0.45f, 0.33f), new Color(0.38f, 0.26f, 0.18f));
        if (porton != null) Rect(Limites(porton.transform), new Color(0.55f, 0.55f, 0.58f), new Color(0.3f, 0.3f, 0.33f));
        var faroles = GameObject.Find("Faroles");
        if (faroles != null) foreach (Transform t in faroles.transform) Circ(t.position, 2.6f, new Color(0.95f, 0.75f, 0.3f));
        texMapa.SetPixels32(c32); texMapa.Apply();
    }

    void DibujarMapa(Rect zona)
    {
        // mapa limpio: solo el pueblo y donde estas tu, sin nombres ni marcas
        if (texMapa == null) return;
        float an = Mathf.Min(zona.width, zona.height * AspectoMapa), al = an / AspectoMapa;
        var r = new Rect(zona.center.x - an * 0.5f, zona.center.y - al * 0.5f, an, al);
        GUI.DrawTexture(r, texMapa);
        float m = al / 40f;
        // solo los puntos de los tableros, sin nombres
        if (texPunto == null) texPunto = CrearPunto();
        foreach (var t in tableros)
        {
            var c = AlMapa(t.transform.position, r);
            GUI.DrawTexture(new Rect(c.x - m * 0.7f, c.y - m * 0.7f, m * 1.4f, m * 1.4f), texPunto);
        }
        if (jugador != null)
        {
            var c = AlMapa(jugador.transform.position, r);
            Vector3 f = jugador.transform.forward;
            float ang = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            var antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, c);
            GUI.DrawTexture(new Rect(c.x - m * 1.1f, c.y - m * 1.1f, m * 2.2f, m * 2.2f), texFlecha);
            GUI.matrix = antes;
        }
    }

    void Etiqueta(Vector2 c, string t)
    {
        var r = new Rect(c.x - 80, c.y - 10, 160, 20);
        GUI.Label(r, t, sMapa);
    }

    void LeyendaFila(Rect f, Color? color, Texture2D icono, string texto)
    {
        float s = Mathf.Min(f.height * 0.6f, 26f);
        var ic = new Rect(f.x, f.center.y - s * 0.5f, s, s);
        if (icono != null) GUI.DrawTexture(ic, icono);
        else if (color.HasValue) Caja(ic, color.Value);
        GUI.Label(new Rect(f.x + s * 1.6f, f.y, f.width - s * 1.6f, f.height), texto, sLista);
    }

    Texture2D texPunto;

    // punto redondo para marcar los tableros en el mapa
    static Texture2D CrearPunto()
    {
        const int N = 32;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var c = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                c[y * N + x] = d > 0.48f ? Color.clear : d > 0.36f ? new Color(0.2f, 0.12f, 0.08f) : new Color(0.15f, 0.45f, 0.7f);
            }
        t.SetPixels(c); t.Apply();
        return t;
    }

    // flecha del jugador (apunta hacia arriba)
    static Texture2D CrearFlecha()
    {
        const int N = 48;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var c = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N - 0.5f, v = (y + 0.5f) / N;    // v = 1 arriba
                float ancho = (1f - v) * 0.42f;                             // triangulo
                bool dentro = v > 0.08f && v < 0.95f && Mathf.Abs(u) < ancho && !(v < 0.32f && Mathf.Abs(u) < (0.32f - v) * 1.1f);
                bool borde = dentro && (v < 0.13f || v > 0.9f || Mathf.Abs(u) > ancho - 0.06f);
                c[y * N + x] = dentro ? (borde ? new Color(0.15f, 0.05f, 0.05f) : new Color(0.9f, 0.2f, 0.18f)) : Color.clear;
            }
        t.SetPixels(c); t.Apply();
        return t;
    }

    // papel con esquina doblada (lleno o solo contorno)
    static Texture2D CrearPapel(bool lleno)
    {
        int W = 40, H = 50, dob = 11;
        var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var c = new Color[W * H];
        var papel = new Color(0.96f, 0.9f, 0.76f, 1f);
        var borde = new Color(1f, 0.95f, 0.85f, lleno ? 1f : 0.55f);
        var linea = new Color(0.55f, 0.45f, 0.35f, 1f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int yt = H - 1 - y; // desde arriba
                bool fuera = x > W - 1 - dob && yt < dob && (x - (W - 1 - dob)) > yt; // esquina cortada
                Color col = Color.clear;
                if (!fuera)
                {
                    bool esBorde = x < 2 || y < 2 || x > W - 3 || yt < 2 || (x - (W - 1 - dob)) >= yt - 1 && x > W - 1 - dob && yt < dob;
                    if (lleno)
                    {
                        col = papel;
                        if (yt > 16 && yt < H - 8 && x > 7 && x < W - 7 && (yt - 16) % 7 == 0) col = linea;
                        if (x > W - 1 - dob && yt < dob && (x - (W - 1 - dob)) >= yt - 1) col = new Color(0.8f, 0.72f, 0.58f, 1f);
                        if (esBorde) col = Color.Lerp(col, new Color(0.6f, 0.5f, 0.38f, 1f), 0.6f);
                    }
                    else if (esBorde) col = borde;
                    else col = new Color(1f, 1f, 1f, 0.06f);
                }
                c[y * W + x] = col;
            }
        t.SetPixels(c); t.Apply();
        return t;
    }

    void OnDisable()
    {
        if (pantalla == Pantalla.Menu) { Time.timeScale = 1f; AudioListener.pause = false; }
    }
}
