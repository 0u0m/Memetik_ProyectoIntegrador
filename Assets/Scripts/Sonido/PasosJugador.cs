using UnityEngine;

// Pasos del jugador: suenan solo al caminar. En la tierra de la plaza suena tierra,
// en el pasto suena pasto (segun la capa del terreno bajo los pies).
[RequireComponent(typeof(CharacterController))]
public class PasosJugador : MonoBehaviour
{
    public AudioClip pasosTierra;
    public AudioClip pasosPasto;
    [Tooltip("Capa del terreno que cuenta como tierra")]
    public TerrainLayer capaTierra;
    [Range(0f, 1f)] public float volumen = 0.5f;
    [Tooltip("Velocidad normal al caminar (para ajustar el ritmo)")]
    public float velocidadNormal = 15f;

    CharacterController cc;
    JugadorDoom jugador;
    AudioSource tierra, pasto;
    Vector3 ultimaPos;
    float mezcla;            // 0 = tierra, 1 = pasto
    float cuanto;            // 0 = quieto, 1 = caminando
    float siguienteRevision;

    AudioSource Crear(AudioClip c)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
        if (c != null) { s.Play(); s.time = Random.Range(0f, c.length * 0.8f); }
        return s;
    }

    void Start()
    {
        cc = GetComponent<CharacterController>();
        jugador = GetComponent<JugadorDoom>();
        tierra = Crear(pasosTierra);
        pasto = Crear(pasosPasto);
        ultimaPos = transform.position;
    }

    void Update()
    {
        Vector3 d = transform.position - ultimaPos; d.y = 0;
        float vel = d.magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
        ultimaPos = transform.position;

        bool camina = vel > 1f && cc.isGrounded && (jugador == null || !jugador.bloqueado);
        cuanto = Mathf.MoveTowards(cuanto, camina ? 1f : 0f, Time.deltaTime * 6f);

        if (Time.time > siguienteRevision) { siguienteRevision = Time.time + 0.25f; mezcla = EsPasto() ? 1f : 0f; }

        float ritmo = Mathf.Clamp(vel / Mathf.Max(1f, velocidadNormal), 0.8f, 1.25f);
        tierra.pitch = pasto.pitch = ritmo;
        tierra.volume = Mathf.MoveTowards(tierra.volume, volumen * cuanto * (1f - mezcla), Time.deltaTime * 3f);
        pasto.volume = Mathf.MoveTowards(pasto.volume, volumen * cuanto * mezcla, Time.deltaTime * 3f);
    }

    bool EsPasto()
    {
        var t = Terrain.activeTerrain;
        if (t == null || capaTierra == null) return false;
        var td = t.terrainData;
        int idx = System.Array.IndexOf(td.terrainLayers, capaTierra);
        if (idx < 0) return false;
        Vector3 p = transform.position - t.transform.position;
        int x = Mathf.Clamp((int)(p.x / td.size.x * td.alphamapWidth), 0, td.alphamapWidth - 1);
        int z = Mathf.Clamp((int)(p.z / td.size.z * td.alphamapHeight), 0, td.alphamapHeight - 1);
        float peso = td.GetAlphamaps(x, z, 1, 1)[0, 0, idx];
        return peso < 0.5f;
    }
}
