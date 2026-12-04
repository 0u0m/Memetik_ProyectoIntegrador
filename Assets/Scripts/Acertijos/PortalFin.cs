using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Va en el plano del Portal. Cuando el porton ya esta abierto y el jugador lo cruza:
// fundido a blanco (la luz del portal), luego negro con "Fin".
//  E = volver a jugar   Esc = salir
// (Temporal hasta que este la escena final del animador.)
public class PortalFin : MonoBehaviour
{
    public PortonFinal porton;
    public string titulo = "Fin";
    public string subtitulo = "Lograste volver antes del amanecer.";
    public string creditos = "Mémeti'k Estudio";
    public float duracionBlanco = 1.6f;
    public float duracionNegro = 1.2f;

    public static bool Terminado { get; private set; }

    Texture2D px;
    float blanco, negro, texto;
    bool puedeSeguir;
    JugadorDoom jugador;

    void Awake()
    {
        Terminado = false;
        px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply();
        if (porton == null) porton = GetComponentInParent<PortonFinal>();
    }

    void OnTriggerEnter(Collider otro)
    {
        if (Terminado || porton == null || !porton.Abierto) return;
        jugador = otro.GetComponentInParent<JugadorDoom>();
        if (jugador == null) return;
        StartCoroutine(Final());
    }

    IEnumerator Final()
    {
        Terminado = true;
        GestorSonido.Efecto("portal_cruzar", 0.9f);
        jugador.bloqueado = true;
        UIJuego.ocupadoPor = this;
        float vol0 = AudioListener.volume;

        // la luz del portal lo cubre todo
        for (float t = 0; t < duracionBlanco; t += Time.deltaTime)
        {
            blanco = Mathf.SmoothStep(0, 1, t / duracionBlanco);
            yield return null;
        }
        blanco = 1;
        yield return new WaitForSeconds(0.4f);

        // de blanco a negro, el sonido se apaga
        for (float t = 0; t < duracionNegro; t += Time.deltaTime)
        {
            float k = t / duracionNegro;
            negro = Mathf.SmoothStep(0, 1, k);
            AudioListener.volume = Mathf.Lerp(vol0, 0f, k);
            yield return null;
        }
        negro = 1; AudioListener.volume = 0f;

        // aparece el texto
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { texto = t / 1.2f; yield return null; }
        texto = 1;
        yield return new WaitForSeconds(1f);
        puedeSeguir = true;
    }

    float ladoAntes;
    Transform jug;

    void Update()
    {
        // respaldo del trigger: si el jugador paso de un lado al otro del portal dentro del hueco
        if (!Terminado && porton != null && porton.Abierto)
        {
            if (jug == null) { var jd = FindFirstObjectByType<JugadorDoom>(); if (jd != null) { jug = jd.transform; jugador = jd; } }
            if (jug != null)
            {
                Vector3 lp = transform.InverseTransformPoint(jug.position);
                float lado = Mathf.Sign(lp.z);
                bool dentroHueco = Mathf.Abs(lp.x) < 0.55f;
                if (dentroHueco && ladoAntes != 0f && lado != ladoAntes) StartCoroutine(Final());
                ladoAntes = lado;
            }
        }

        if (!puedeSeguir) return;
        if (EntradaJugador.Interactuar)
        {
            AudioListener.volume = OpcionesJuego.Volumen;
            Terminado = false;
            UIJuego.ocupadoPor = null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else if (EntradaJugador.Cancelar)
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }

    void OnGUI()
    {
        if (!Terminado) return;
        GUI.depth = -3000;
        var r = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = new Color(1, 1, 1, blanco); GUI.DrawTexture(r, px);
        GUI.color = new Color(0, 0, 0, negro); GUI.DrawTexture(r, px);
        if (texto <= 0) { GUI.color = Color.white; return; }

        float h = Screen.height;
        var grande = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = (int)(h / 9), fontStyle = FontStyle.Bold };
        var medio = new GUIStyle(grande) { fontSize = (int)(h / 32), fontStyle = FontStyle.Normal };
        var chico = new GUIStyle(medio) { fontSize = (int)(h / 45) };
        grande.normal.textColor = medio.normal.textColor = chico.normal.textColor = Color.white;
        FuentesJuego.Usar(grande, FuentesJuego.Tipo.Titulo); grande.fontSize = FuentesJuego.Tam(grande.fontSize, FuentesJuego.Tipo.Titulo);
        FuentesJuego.Usar(medio, FuentesJuego.Tipo.Texto); FuentesJuego.Usar(chico, FuentesJuego.Tipo.Texto);

        GUI.color = new Color(1, 1, 1, texto);
        GUI.Label(new Rect(0, h * 0.30f, Screen.width, h * 0.18f), titulo, grande);
        GUI.Label(new Rect(0, h * 0.48f, Screen.width, h * 0.07f), subtitulo, medio);
        GUI.color = new Color(0.7f, 0.75f, 0.9f, texto * 0.8f);
        GUI.Label(new Rect(0, h * 0.56f, Screen.width, h * 0.06f), creditos, chico);
        if (puedeSeguir)
        {
            GUI.color = new Color(1, 1, 1, 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f));
            GUI.Label(new Rect(0, h * 0.80f, Screen.width, h * 0.06f), "A  volver a jugar        B  salir", chico);
        }
        GUI.color = Color.white;
    }
}
