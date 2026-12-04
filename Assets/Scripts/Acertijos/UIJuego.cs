using UnityEngine;

// Textos simples en pantalla (avisos y lectura de notas).
// Es provisional: despues se puede cambiar por una UI con el estilo del juego.
public static class UIJuego
{
    static GUIStyle aviso, ayuda, panelTitulo, panelTexto, dialogoNombre, dialogoTexto, dialogoSeguir;
    static Texture2D fondoDialogo;
    static Texture2D fondo;

    // Solo un objeto a la vez puede "tomar" el control (tablero, nota...)
    public static Object ocupadoPor;

    static void Estilos()
    {
        if (aviso != null) return;
        fondo = new Texture2D(1, 1); fondo.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.12f, 0.82f)); fondo.Apply();
        aviso = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
        aviso.normal.textColor = new Color(1f, 0.92f, 0.7f);
        ayuda = new GUIStyle(aviso) { fontSize = 16, fontStyle = FontStyle.Normal };
        ayuda.normal.textColor = new Color(0.85f, 0.9f, 1f);
        panelTitulo = new GUIStyle(aviso) { fontSize = 26, alignment = TextAnchor.UpperCenter };
        panelTexto = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, alignment = TextAnchor.UpperLeft, richText = true };
        panelTexto.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
        // dialogo del hada
        fondoDialogo = new Texture2D(1, 1); fondoDialogo.SetPixel(0, 0, new Color(0.03f, 0.05f, 0.12f, 0.88f)); fondoDialogo.Apply();
        dialogoNombre = new GUIStyle(aviso) { fontSize = 22, alignment = TextAnchor.MiddleLeft };
        dialogoNombre.normal.textColor = new Color(0.55f, 0.82f, 1f);
        dialogoTexto = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, alignment = TextAnchor.UpperLeft, richText = true };
        dialogoTexto.normal.textColor = new Color(0.95f, 0.95f, 1f);
        dialogoSeguir = new GUIStyle(ayuda) { fontSize = 15, alignment = TextAnchor.LowerRight };

        // tipografias del juego (FuentesJuego, en el objeto Interfaz)
        var T = FuentesJuego.Tipo.Texto;
        FuentesJuego.Usar(aviso, T); FuentesJuego.Usar(ayuda, T); FuentesJuego.Usar(dialogoTexto, T); FuentesJuego.Usar(dialogoSeguir, T);
        FuentesJuego.Usar(panelTitulo, FuentesJuego.Tipo.Subtitulo);
        FuentesJuego.Usar(panelTexto, FuentesJuego.Tipo.Nota); panelTexto.fontSize = FuentesJuego.Tam(panelTexto.fontSize, FuentesJuego.Tipo.Nota);
        FuentesJuego.Usar(dialogoNombre, FuentesJuego.Tipo.Titulo); dialogoNombre.fontSize = FuentesJuego.Tam(dialogoNombre.fontSize, FuentesJuego.Tipo.Titulo);
    }

    public static void Aviso(string texto)
    {
        Estilos();
        var r = new Rect(Screen.width * 0.5f - 300, Screen.height - 120, 600, 44);
        GUI.DrawTexture(r, fondo);
        GUI.Label(r, texto, aviso);
    }

    public static void Ayuda(string texto)
    {
        Estilos();
        var r = new Rect(Screen.width * 0.5f - 360, Screen.height - 56, 720, 34);
        GUI.DrawTexture(r, fondo);
        GUI.Label(r, texto, ayuda);
    }

    public static void Panel(string titulo, string texto)
    {
        Estilos();
        float w = Mathf.Min(720, Screen.width - 80), h = Mathf.Min(460, Screen.height - 160);
        var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f - 30, w, h);
        GUI.DrawTexture(r, fondo);
        GUI.Label(new Rect(r.x, r.y + 24, r.width, 40), titulo, panelTitulo);
        GUI.Label(new Rect(r.x + 40, r.y + 84, r.width - 80, r.height - 110), texto, panelTexto);
    }


/// <summary>Cuadro de dialogo abajo de la pantalla (nombre + texto + indicacion para seguir).</summary>
    public static void Dialogo(string nombre, string texto, string seguir, Color colorNombre)
    {
        Estilos();
        var antes = dialogoNombre.normal.textColor;
        dialogoNombre.normal.textColor = colorNombre;
        Dialogo(nombre, texto, seguir);
        dialogoNombre.normal.textColor = antes;
    }

    public static void Dialogo(string nombre, string texto, string seguir)
    {
        Estilos();
        float w = Mathf.Min(900, Screen.width - 60), h = 170;
        var r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 30, w, h);
        GUI.DrawTexture(r, fondoDialogo);
        GUI.Label(new Rect(r.x + 28, r.y + 12, r.width - 56, 32), nombre, dialogoNombre);
        GUI.Label(new Rect(r.x + 28, r.y + 50, r.width - 56, r.height - 80), texto, dialogoTexto);
        if (!string.IsNullOrEmpty(seguir))
            GUI.Label(new Rect(r.x + 28, r.y + r.height - 34, r.width - 56, 26), seguir, dialogoSeguir);
    }
}
