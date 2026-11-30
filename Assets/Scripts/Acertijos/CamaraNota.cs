using System.Collections;
using UnityEngine;

// Cuando recoges una nota: la pantalla se funde a negro, aparece el arco del porton,
// se ve encenderse el circulo y con otro fundido regresa al jugador. Lo dispara ProgresoNotas.
public class CamaraNota : MonoBehaviour
{
    public Transform puntoMira;     // hacia donde mira la camara (los circulos del arco)
    [Tooltip("Segundos que tarda en oscurecerse / aclararse la pantalla")]
    public float duracionFundido = 0.6f;
    [Tooltip("Segundos que se queda viendo el arco")]
    public float duracionMirando = 2.5f;
    public float alturaVuelo = 2f;
    [Tooltip("A que distancia se queda la camara del punto que mira")]
    public float distancia = 30f;
    public Color colorFundido = Color.black;

    JugadorDoom jugador;
    Transform cam;
    bool ocupada;
    float opacidad;          // 0 = se ve todo, 1 = pantalla negra
    Transform vistaArco;     // punto fijo frente al arco (el jugador le presta la camara)
    Texture2D tex;

    /// <summary>True mientras dura la escena del arco (el hada se queda quieta).</summary>
    public static bool EnAnimacion { get; private set; }

    /// <summary>Segundos desde que se recoge la nota hasta que ya se ve el arco.</summary>
    public float TiempoHastaVerArco => duracionFundido * 2f + 0.15f;

    void Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        if (jugador != null) cam = jugador.camara;
        tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        vistaArco = new GameObject("VistaArco").transform;
        vistaArco.SetParent(transform, false);
    }

    public void Mostrar()
    {
        if (!ocupada && isActiveAndEnabled) StartCoroutine(Escena());
    }

    IEnumerator Escena()
    {
        if (cam == null || puntoMira == null) yield break;
        ocupada = true;
        EnAnimacion = true;
        jugador.bloqueado = true;
        jugador.vistaForzada = null; jugador.mirarA = null;

        // donde se pone la camara: frente al arco, del lado de donde viene el jugador
        Vector3 dir = cam.position - puntoMira.position; dir.y = 0; dir.Normalize();
        Vector3 miraPos = puntoMira.position + dir * distancia + Vector3.up * alturaVuelo;
        Quaternion miraRot = Quaternion.LookRotation((puntoMira.position - miraPos).normalized, Vector3.up);

        // 1) a negro
        yield return Fundir(0f, 1f);
        // 2) corte: la camara ya esta frente al arco
        vistaArco.SetPositionAndRotation(miraPos, miraRot);
        jugador.vistaForzada = vistaArco;   // el jugador mantiene la camara aqui
        cam.SetPositionAndRotation(miraPos, miraRot);
        yield return new WaitForSeconds(0.15f);
        // 3) se aclara y se ve encenderse el circulo
        yield return Fundir(1f, 0f);
        yield return new WaitForSeconds(duracionMirando);
        // 4) a negro otra vez
        yield return Fundir(0f, 1f);
        // 5) corte: de regreso a los ojos del jugador
        jugador.vistaForzada = null;
        cam.localPosition = new Vector3(0f, jugador.alturaOjos, 0f);
        cam.localRotation = Quaternion.identity;
        yield return new WaitForSeconds(0.15f);
        // 6) se aclara
        yield return Fundir(1f, 0f);

        jugador.bloqueado = false;
        ocupada = false;
        EnAnimacion = false;
    }

    IEnumerator Fundir(float desde, float hasta)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, duracionFundido);
            opacidad = Mathf.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        opacidad = hasta;
    }

    void OnGUI()
    {
        if (opacidad <= 0f || tex == null) return;
        GUI.depth = -1000; // encima de todo lo demas
        var c = colorFundido; c.a = opacidad;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tex);
        GUI.color = Color.white;
    }
}
