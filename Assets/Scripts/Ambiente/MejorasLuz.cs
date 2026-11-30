using System.Collections.Generic;
using UnityEngine;

// Luz de luna en los bordes de casas y pinos. Va en el objeto "Iluminacion_Mejorada":
// mientras ese objeto esta activo, los materiales usan el borde azul de luna;
// si lo desactivas, regresan a sus valores originales.
[ExecuteAlways]
public class MejorasLuz : MonoBehaviour
{
    [System.Serializable]
    public class Original
    {
        public Material material;
        public Color rimColor;
        public float rimAmount;
    }

    public List<Material> materiales = new List<Material>();
    public Color colorLuna = new Color(0.45f, 0.6f, 1f);
    [Range(0f, 1f)] public float cantidadBorde = 0.45f;

    [SerializeField, HideInInspector] List<Original> originales = new List<Original>();
    [SerializeField, HideInInspector] bool aplicado;

    void OnEnable() { Aplicar(); }
    void OnDisable() { Restaurar(); }
    void OnValidate() { if (aplicado && isActiveAndEnabled) { Restaurar(); Aplicar(); } }

    void Aplicar()
    {
        if (aplicado) return;
        originales.Clear();
        foreach (var m in materiales)
        {
            if (m == null || !m.HasProperty("_RimColor") || !m.HasProperty("_RimAmount")) continue;
            originales.Add(new Original { material = m, rimColor = m.GetColor("_RimColor"), rimAmount = m.GetFloat("_RimAmount") });
            m.SetColor("_RimColor", colorLuna);
            m.SetFloat("_RimAmount", Mathf.Max(m.GetFloat("_RimAmount"), cantidadBorde));
        }
        aplicado = true;
    }

    void Restaurar()
    {
        if (!aplicado) return;
        foreach (var o in originales)
        {
            if (o.material == null) continue;
            o.material.SetColor("_RimColor", o.rimColor);
            o.material.SetFloat("_RimAmount", o.rimAmount);
        }
        aplicado = false;
    }
}
