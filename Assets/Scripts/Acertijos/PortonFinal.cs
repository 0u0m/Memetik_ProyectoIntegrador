using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// El porton de regreso: 5 circulos que se encienden (uno por nota) y, con las 5,
// las rejas se abren y aparece la luz del portal. ProgresoNotas lo avisa.
public class PortonFinal : MonoBehaviour
{
    [Header("Circulos (en orden)")]
    public List<Renderer> circulos = new List<Renderer>();
    public Color[] colores = {
        Color.white, Color.white, Color.white, Color.white, Color.white
    };

    [Header("Rejas")]
    public Transform hojaIzq;
    public Transform hojaDer;
    [Tooltip("Cuanto giran al abrirse")]
    public float anguloApertura = 100f;
    public float duracionApertura = 2.5f;
    [Tooltip("Sentido de giro de cada hoja (1 o -1). Si una abre hacia afuera, cambia su signo")]
    public float signoIzq = -1f;
    public float signoDer = 1f;

    [Header("Shader de los circulos")]
    [Tooltip("Asignado en el Inspector para que Unity lo incluya en el build. Shader.Find solo encuentra shaders que algun material usa.")]
    public Shader shaderCirculo;

    [Header("Portal")]
    public Renderer portal;     // plano detras de la reja (opcional)
    public Light luzPortal;     // luz blanca (opcional)

    int encendidos = 0;
    readonly List<Material> mats = new List<Material>();
    Quaternion izq0, der0;

void Awake()
    {
        // primero lo que no depende del shader (si algo falla abajo, la reja igual puede abrir)
        if (hojaIzq != null) izq0 = hojaIzq.localRotation;
        if (hojaDer != null) der0 = hojaDer.localRotation;
        if (luzPortal != null) luzPortal.intensity = 0f;
        if (portal != null) portal.enabled = false;

        // instancia de material por circulo, para animar cada uno por separado
        var sh = shaderCirculo != null ? shaderCirculo : Shader.Find("Porton/Circulo Nota");
        if (sh == null)
        {
            Debug.LogError("[PortonFinal] Falta el shader 'Porton/Circulo Nota': asignalo en 'Shader Circulo'.");
            return;
        }
        for (int i = 0; i < circulos.Count; i++)
        {
            if (circulos[i] == null) { mats.Add(null); continue; }
            var m = new Material(sh);
            m.SetColor("_Color", colores[i % colores.Length]);
            m.SetColor("_Apagado", new Color(0.04f, 0.04f, 0.05f));
            m.SetFloat("_Intensidad", 6f);
            m.SetFloat("_Encendido", 0f);
            circulos[i].material = m;
            mats.Add(m);
        }
    }

    // Lo llama ProgresoNotas cada vez que recoges una nota
// Lo llama ProgresoNotas cada vez que recoges una nota: solo enciende circulos.
    // La reja se abre con el panel de la palabra secreta (AbrirPorton).
    public void NotaRecogida(int totalRecogidas)
    {
        int meta = Mathf.Min(totalRecogidas, circulos.Count);
        // esperar a que la camara ya muestre el arco (despues del fundido a negro)
        var cn = FindFirstObjectByType<CamaraNota>();
        float retraso = (cn != null && cn.isActiveAndEnabled) ? cn.TiempoHastaVerArco + 0.3f : 0f;
        while (encendidos < meta) StartCoroutine(EncenderLuego(encendidos++, retraso));
    }

    public bool Abierto { get; private set; }

    /// <summary>Abre la reja y enciende el portal (lo llama el panel de la palabra secreta).</summary>
    public void AbrirPorton()
    {
        if (Abierto) return;
        Abierto = true;
        GestorSonido.Final();
        GestorSonido.Efecto("porton_abrir", 0.9f);
        StartCoroutine(Abrir());
    }

    IEnumerator Encender(int i)
    {
        if (i >= mats.Count || mats[i] == null) yield break;
        GestorSonido.Efecto("circulo_encender");
        float t = 0f;
        while (t < 1f) { t += Time.deltaTime / 0.8f; mats[i].SetFloat("_Encendido", Mathf.SmoothStep(0, 1, t)); yield return null; }
        mats[i].SetFloat("_Encendido", 1f);
    }

    IEnumerator Abrir()
    {
        yield return new WaitForSeconds(0.5f);
        if (portal != null) portal.enabled = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracionApertura;
            float e = Mathf.SmoothStep(0, 1, t);
            if (hojaIzq != null) hojaIzq.localRotation = izq0 * Quaternion.Euler(0, signoIzq * anguloApertura * e, 0);
            if (hojaDer != null) hojaDer.localRotation = der0 * Quaternion.Euler(0, signoDer * anguloApertura * e, 0);
            if (luzPortal != null) luzPortal.intensity = Mathf.Lerp(0f, 12f, e);
            yield return null;
        }
    }


IEnumerator EncenderLuego(int i, float retraso)
    {
        if (retraso > 0f) yield return new WaitForSeconds(retraso);
        yield return Encender(i);
    }
}
