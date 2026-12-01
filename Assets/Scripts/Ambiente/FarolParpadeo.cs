using System.Collections;
using UnityEngine;

// Farol que falla de vez en cuando: parpadea unos instantes y vuelve a la normalidad.
// Va en la luz del farol; tambien hace parpadear su "charco" de luz si lo encuentra.
public class FarolParpadeo : MonoBehaviour
{
    [Tooltip("Segundos entre fallas (al azar entre estos dos)")]
    public Vector2 cadaCuanto = new Vector2(6f, 20f);
    [Tooltip("Cuanto dura cada falla")]
    public Vector2 duracion = new Vector2(0.4f, 1.4f);
    [Range(0f, 1f)] public float minimo = 0.05f;

    Light luz, charco;
    float baseLuz, baseCharco;

    void Start()
    {
        luz = GetComponent<Light>();
        if (luz == null) { enabled = false; return; }
        baseLuz = luz.intensity;
        // buscar el charco de luz (spot) justo debajo
        float mejor = 4f;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l == luz || l.type != LightType.Spot) continue;
            float d = Vector3.Distance(l.transform.position, luz.transform.position);
            if (d < mejor) { mejor = d; charco = l; }
        }
        if (charco != null) baseCharco = charco.intensity;
        StartCoroutine(Ciclo());
    }

    void Poner(float k)
    {
        luz.intensity = baseLuz * k;
        if (charco != null) charco.intensity = baseCharco * k;
    }

    IEnumerator Ciclo()
    {
        yield return new WaitForSeconds(Random.Range(0f, cadaCuanto.y));
        while (true)
        {
            float fin = Time.time + Random.Range(duracion.x, duracion.y);
            while (Time.time < fin)
            {
                Poner(Random.value < 0.5f ? Random.Range(minimo, 0.35f) : Random.Range(0.7f, 1.05f));
                yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
            }
            Poner(1f);
            yield return new WaitForSeconds(Random.Range(cadaCuanto.x, cadaCuanto.y));
        }
    }

    void OnDisable() { if (luz != null) Poner(1f); }
}
