using UnityEngine;

// Las tipografias del juego, en un solo lugar (va en el objeto Interfaz).
// Para cambiar una fuente: arrastra otro .ttf al campo que quieras. Si un campo
// esta vacio, ese texto usa la letra normal de Unity.
public class FuentesJuego : MonoBehaviour
{
    [Tooltip("Titulos grandes: Pausa, Diario, Fin, nombre de Nix")]
    public Font titulos;
    [Tooltip("Titulos de las notas y del panel de la palabra")]
    public Font subtitulos;
    [Tooltip("Menu, dialogos, avisos y ayudas")]
    public Font texto;
    [Tooltip("Texto de las notas (escrito a mano)")]
    public Font notas;

    [Tooltip("Las fuentes manuscritas se ven mas chicas: aumento de tamano para Titulos y Notas")]
    public float escalaManuscrita = 1.25f;

    public static FuentesJuego Instancia { get; private set; }

    public enum Tipo { Titulo, Subtitulo, Texto, Nota }

    void Awake() { Instancia = this; }

    /// <summary>Le pone la fuente del tipo indicado a un estilo (y agranda si es manuscrita).</summary>
    public static GUIStyle Usar(GUIStyle s, Tipo t)
    {
        var f = Instancia != null ? Instancia : FindFirstObjectByType<FuentesJuego>();
        if (f == null || s == null) return s;
        Font fuente = t == Tipo.Titulo ? f.titulos : t == Tipo.Subtitulo ? f.subtitulos : t == Tipo.Nota ? f.notas : f.texto;
        if (fuente == null) return s;
        s.font = fuente;
        return s;
    }

    /// <summary>Tamano ajustado: las manuscritas (titulos y notas) un poco mas grandes.</summary>
    public static int Tam(int tam, Tipo t)
    {
        var f = Instancia != null ? Instancia : FindFirstObjectByType<FuentesJuego>();
        if (f == null) return tam;
        bool manuscrita = (t == Tipo.Titulo && f.titulos != null) || (t == Tipo.Nota && f.notas != null);
        return manuscrita ? Mathf.RoundToInt(tam * f.escalaManuscrita) : tam;
    }
}
