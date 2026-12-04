using UnityEngine;

// Mece la manta del tendedero con el viento.
// La orilla de arriba (colgada de la cuerda) y el centro (donde cae la sombra) casi no se mueven;
// las orillas de los lados y de abajo ondean.
[RequireComponent(typeof(MeshFilter))]
public class MantaViento : MonoBehaviour
{
    [Tooltip("Cuanto se mueven las orillas (unidades del modelo)")]
    public float fuerza = 0.12f;
    [Tooltip("Que tan rapido ondea")]
    public float velocidad = 1.6f;
    [Tooltip("Tamano de las ondas (mas = ondas mas cortas)")]
    public float ondas = 1.3f;
    [Tooltip("Zona del centro que se queda quieta (0 a 1)")]
    [Range(0f, 0.9f)] public float centroQuieto = 0.45f;

    Mesh malla;
    Vector3[] base0, verts;
    float[] peso, uh, vv;
    int ejeNormal;

    void Start()
    {
        var mf = GetComponent<MeshFilter>();
        if (!mf.sharedMesh.isReadable) { Debug.LogWarning("MantaViento: la malla no es legible (Read/Write)."); enabled = false; return; }
        malla = Instantiate(mf.sharedMesh);
        malla.MarkDynamic();
        mf.mesh = malla;
        base0 = malla.vertices;
        verts = new Vector3[base0.Length];

        // ejes de la manta: el mas delgado es la normal; de los otros dos, el que apunta mas hacia arriba es el vertical
        Vector3 t = malla.bounds.size;
        ejeNormal = t.x <= t.y && t.x <= t.z ? 0 : (t.y <= t.z ? 1 : 2);
        int a = (ejeNormal + 1) % 3, b = (ejeNormal + 2) % 3;
        Vector3 ea = Vector3.zero, eb = Vector3.zero; ea[a] = 1; eb[b] = 1;
        bool aEsVertical = Mathf.Abs(Vector3.Dot(transform.TransformDirection(ea).normalized, Vector3.up)) > Mathf.Abs(Vector3.Dot(transform.TransformDirection(eb).normalized, Vector3.up));
        int ejeV = aEsVertical ? a : b, ejeH = aEsVertical ? b : a;
        Vector3 dirV = Vector3.zero; dirV[ejeV] = 1;
        float signoArriba = Mathf.Sign(Vector3.Dot(transform.TransformDirection(dirV), Vector3.up));

        var c = malla.bounds.center; var e = malla.bounds.extents;
        peso = new float[base0.Length]; uh = new float[base0.Length]; vv = new float[base0.Length];
        for (int i = 0; i < base0.Length; i++)
        {
            float u = (base0[i][ejeH] - c[ejeH]) / Mathf.Max(e[ejeH], 0.0001f);                 // -1..1 de lado a lado
            float v = (base0[i][ejeV] - c[ejeV]) / Mathf.Max(e[ejeV], 0.0001f) * signoArriba;   // -1 abajo .. 1 arriba
            float orilla = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
            float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(centroQuieto, 1f, orilla));
            w *= Mathf.Clamp01((1f - v) * 0.8f);   // la orilla de arriba esta prendida a la cuerda
            peso[i] = w; uh[i] = u; vv[i] = v;
        }
    }

    void Update()
    {
        if (malla == null) return;
        float t = Time.time * velocidad;
        float racha = 0.6f + 0.4f * Mathf.PerlinNoise(t * 0.25f, 3.7f);   // rachas de viento
        for (int i = 0; i < base0.Length; i++)
        {
            Vector3 p = base0[i];
            float o = Mathf.Sin(t + uh[i] * ondas * 3f + vv[i] * ondas * 2f) * 0.7f + Mathf.Sin(t * 1.7f + uh[i] * ondas * 5f) * 0.3f;
            p[ejeNormal] += o * fuerza * racha * peso[i];
            verts[i] = p;
        }
        malla.vertices = verts;
        malla.RecalculateNormals();
        malla.RecalculateBounds();
    }
}
