using System.Collections.Generic;
using UnityEngine;

// Si el jugador pasa un rato sin avanzar (sin resolver tableros ni recoger notas),
// Nix vuela hacia lo que le falta mas cercano y le dice algo.
// Va en el objeto del hada, junto a HadaFuego.
public class PistaHada : MonoBehaviour
{
    [Tooltip("Segundos que el jugador debe quedarse quieto (sin caminar) para que Nix ayude sola")]
    public float segundosQuieto = 20f;
    [Tooltip("Si se mueve mas que esto (unidades por segundo) ya no cuenta como quieto")]
    public float velocidadQuieto = 1.5f;
    [Tooltip("Cuanto tiempo vuela guiando")]
    public float duracionGuia = 12f;
    public float duracionMensaje = 5f;

    HadaFuego hada;
    Transform jugador;
    readonly List<NotaColgante> notas = new List<NotaColgante>();
    readonly List<AcertijoTablero> tableros = new List<AcertijoTablero>();
    PanelPalabra panel;
    PortonFinal porton;
    PortalFin portal;

    float ultimoAvance, mensajeHasta = -1f;
    Vector3 posAntes;
    int estadoAntes = -1;
    string mensaje;
    GUIStyle sNombre, sTexto;
    Texture2D fondo;

    void Start()
    {
        hada = GetComponent<HadaFuego>();
        var j = FindFirstObjectByType<JugadorDoom>(); if (j != null) jugador = j.transform;
        notas.AddRange(FindObjectsByType<NotaColgante>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        tableros.AddRange(FindObjectsByType<AcertijoTablero>(FindObjectsSortMode.None));
        panel = FindFirstObjectByType<PanelPalabra>();
        porton = FindFirstObjectByType<PortonFinal>();
        portal = FindFirstObjectByType<PortalFin>();
        ultimoAvance = Time.time;
    }

    int Estado()
    {
        int e = 0;
        foreach (var n in notas) e += (n.Recogida ? 10 : 0) + (n.Liberada ? 1 : 0);
        if (porton != null && porton.Abierto) e += 1000;
        return e;
    }

    void Update()
    {
        if (hada == null || jugador == null) return;

        // mientras camina, el contador vuelve a cero: solo ayuda si te quedas quieto
        Vector3 d = jugador.position - posAntes; d.y = 0f;
        if (d.magnitude / Mathf.Max(Time.deltaTime, 0.0001f) > velocidadQuieto) ultimoAvance = Time.time;
        posAntes = jugador.position;

        // la intro, el final y el dialogo no cuentan
        if (IntroVideo.EnIntro || PortalFin.Terminado || DialogoHada.Hablando) { ultimoAvance = Time.time; return; }

        int e = Estado();
        if (e != estadoAntes)
        {
            if (estadoAntes >= 0) hada.DejarDeGuiar();   // avanzaste: ya no hace falta guiar
            estadoAntes = e; ultimoAvance = Time.time;
        }

        // mientras usas algo (tablero, nota, menu...) el reloj no corre
        if (UIJuego.ocupadoPor != null) { ultimoAvance = Time.time; return; }

        if (!hada.Guiando && Time.time - ultimoAvance > segundosQuieto)
        {
            DarPista();
            ultimoAvance = Time.time;
        }
    }

    /// <summary>Nix ayuda ahora (lo usa la opcion del menu de pausa).</summary>
    public void PedirPista()
    {
        if (!DarPista())
        {
            mensaje = "Por ahora no siento nada... sigue explorando.";
            mensajeHasta = Time.time + duracionMensaje;
        }
        ultimoAvance = Time.time;
    }

    /// <summary>Nix dice algo arriba de la pantalla (lo usan los fantasmas, por ejemplo).</summary>
    public void Decir(string texto)
    {
        mensaje = texto;
        mensajeHasta = Time.time + duracionMensaje;
    }

    bool DarPista()
    {
        if (!Objetivo(out Vector3 destino, out string texto)) return false;
        hada.Guiar(destino, duracionGuia);
        mensaje = texto;
        mensajeHasta = Time.time + duracionMensaje;
        GestorSonido.Efecto("nix_pista", 0.6f);
        return true;
    }

    static Vector3 Centro(Component c)
    {
        var r = c.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : c.transform.position;
    }

    // lo que falta mas cercano al jugador
    bool Objetivo(out Vector3 destino, out string texto)
    {
        Vector3 mejorPos = Vector3.zero; string mejorTxt = null;
        float mejor = float.MaxValue;
        Vector3 p = jugador.position;

        void Probar(Vector3 pos, string t)
        {
            float d = Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(p.x, 0, p.z));
            if (d < mejor) { mejor = d; mejorPos = pos; mejorTxt = t; }
        }

        foreach (var n in notas)
        {
            if (n.Recogida) continue;
            if (n.Liberada)
            {
                Probar(Centro(n), n.sueltaDesdeElInicio ? "Siento una nota escondida cerca... ¡sígueme!" : "Una nota te espera por aquí. ¡Ven!");
            }
            else
            {
                // la nota la guarda el teatro de sombras
                AcertijoSombra sombra = null;
                foreach (var s in FindObjectsByType<AcertijoSombra>(FindObjectsSortMode.None)) if (s.nota == n && !s.Resuelto) sombra = s;
                if (sombra != null) { Probar(Centro(sombra), "Esas piezas viejas junto al farol esconden algo... mira su sombra."); continue; }
                // la nota la guarda la mesa de quinques de colores
                AcertijoColores colores = null;
                foreach (var c in FindObjectsByType<AcertijoColores>(FindObjectsSortMode.None)) if (c.nota == n && !c.Resuelto) colores = c;
                if (colores != null) { Probar(colores.transform.position, "Esos quinqués de colores cantan una canción... repítela y verás."); continue; }
                // la nota sigue en su jaula: llevarte al tablero que la libera
                AcertijoTablero tab = null; float dt = float.MaxValue; Vector3 cn = Centro(n);
                foreach (var t in tableros)
                {
                    if (t.Resuelto) continue;
                    float d = Vector3.Distance(t.transform.position, cn);
                    if (d < dt) { dt = d; tab = t; }
                }
                if (tab != null) Probar(tab.transform.position, "Hay un tablero que aún no resuelves. Sígueme...");
            }
        }

        if (mejorTxt == null && porton != null && !porton.Abierto && panel != null)
            Probar(panel.transform.position, "Ya tienes las cinco notas. Escribe la palabra en el panel del portón.");
        if (mejorTxt == null && porton != null && porton.Abierto && portal != null)
            Probar(portal.transform.position, "El portal está abierto... ¡crúzalo antes del amanecer!");

        destino = mejorPos; texto = mejorTxt;
        return texto != null;
    }

    void OnGUI()
    {
        if (Time.time > mensajeHasta || string.IsNullOrEmpty(mensaje) || UIJuego.ocupadoPor != null) return;
        if (sTexto == null)
        {
            fondo = new Texture2D(1, 1); fondo.SetPixel(0, 0, new Color(0.03f, 0.05f, 0.12f, 0.82f)); fondo.Apply();
            sNombre = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            sNombre.normal.textColor = new Color(0.55f, 0.82f, 1f);
            sTexto = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
            sTexto.normal.textColor = new Color(0.95f, 0.95f, 1f);
        }
        float h = Screen.height;
        FuentesJuego.Usar(sNombre, FuentesJuego.Tipo.Titulo); FuentesJuego.Usar(sTexto, FuentesJuego.Tipo.Texto);
        sNombre.fontSize = FuentesJuego.Tam((int)(h / 40), FuentesJuego.Tipo.Titulo); sTexto.fontSize = (int)(h / 40);
        float k = Mathf.Clamp01((mensajeHasta - Time.time) / 0.5f);   // se desvanece al final
        float w = Mathf.Min(h * 1.1f, Screen.width - 40), alto = h * 0.075f;
        var r = new Rect((Screen.width - w) * 0.5f, h * 0.12f, w, alto);
        var g = GUI.color; GUI.color = new Color(1, 1, 1, k);
        GUI.DrawTexture(r, fondo);
        GUI.Label(new Rect(r.x + h * 0.025f, r.y, h * 0.08f, alto), "Nix", sNombre);
        GUI.Label(new Rect(r.x + h * 0.1f, r.y, w - h * 0.12f, alto), mensaje, sTexto);
        GUI.color = g;
    }
}
