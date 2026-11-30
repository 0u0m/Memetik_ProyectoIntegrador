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

    JugadorDoom jugador;
    bool hablando;
    int linea;
    float letras;           // cuantas letras se ven de la linea actual
    int frameInicio;

    public static bool Hablando { get; private set; }

    IEnumerator Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        yield return new WaitForSeconds(esperaInicial);
        // esperar a que nada mas tenga el control (por si acaso)
        while (UIJuego.ocupadoPor != null) yield return null;
        Empezar();
    }

    void Empezar()
    {
        if (lineas == null || lineas.Length == 0) return;
        hablando = Hablando = true;
        linea = 0; letras = 0;
        frameInicio = Time.frameCount;
        UIJuego.ocupadoPor = this;
        if (jugador != null) jugador.bloqueado = true;
        GestorSonido.Efecto("hada_aparece", 0.8f);
    }

    void Terminar()
    {
        hablando = Hablando = false;
        if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
        if (jugador != null) jugador.bloqueado = false;
    }

    void Update()
    {
        if (!hablando) return;
        string actual = lineas[linea];
        letras = Mathf.Min(actual.Length, letras + velocidad * Time.deltaTime);

        if (Time.frameCount == frameInicio) return;
        if (EntradaJugador.Cancelar) { Terminar(); return; }
        if (EntradaJugador.Interactuar)
        {
            if (letras < actual.Length) letras = actual.Length;        // completar la linea
            else if (++linea >= lineas.Length) Terminar();             // fin
            else letras = 0;                                            // siguiente
        }
    }

    void OnGUI()
    {
        if (!hablando) return;
        string actual = lineas[linea];
        string visible = actual.Substring(0, Mathf.Clamp((int)letras, 0, actual.Length));
        string seguir = letras >= actual.Length
            ? (linea < lineas.Length - 1 ? "E  continuar    X  saltar" : "E  comenzar")
            : "";
        UIJuego.Dialogo(nombre, visible, seguir);
    }
}
