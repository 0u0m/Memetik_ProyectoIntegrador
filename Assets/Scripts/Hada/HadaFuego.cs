using UnityEngine;

// El hada: una bola de fuego magica que flota como si estuviera viva
// y cuya luz parpadea como llama.
public class HadaFuego : MonoBehaviour
{
    [Header("Flotar")]
    [Tooltip("Cuanto sube y baja")]
    public float alturaVaiven = 0.5f;
    public float velocidadVaiven = 1.6f;
    [Tooltip("Cuanto se mueve hacia los lados")]
    public float paseo = 0.6f;
    public float velocidadPaseo = 0.7f;

    [Header("Seguir al jugador")]
    public bool seguirJugador = true;
    [Tooltip("Que tan adelante del jugador flota")]
    public float adelante = 8f;
    [Tooltip("Que tan a la derecha (negativo = izquierda)")]
    public float lado = 3.5f;
    [Tooltip("Altura sobre el suelo del jugador (los ojos estan a 5.4)")]
    public float altura = 5f;
    [Tooltip("Segundos que tarda en alcanzarte (mas = mas retraso)")]
    public float retraso = 0.6f;

    [Header("Luz")]
    public Light luz;
    [Tooltip("Que tanto parpadea la luz (0 = nada)")]
    [Range(0f, 1f)] public float parpadeo = 0.25f;
    public float velocidadParpadeo = 9f;
    // brillo de mas (lo usa DialogoHada para que Nix "hable" con su luz)
    [HideInInspector] public float brilloExtra;


    Vector3 posBase, velSeguir;
    float intensidadBase, semilla;
    Transform jugador;
    JugadorDoom jugadorDoom;

    void Start()
    {
        posBase = transform.position;
        semilla = Random.value * 100f;
        if (luz == null) luz = GetComponentInChildren<Light>();
        if (luz != null) intensidadBase = luz.intensity;
        var j = FindFirstObjectByType<JugadorDoom>();
        if (j != null) { jugador = j.transform; jugadorDoom = j; }
    }

    /// <summary>Mueve el punto alrededor del cual flota (para cuando siga al jugador).</summary>
    public void IrA(Vector3 nuevaBase) { posBase = nuevaBase; }

    // --- guiar (lo usa PistaHada) ---
    Vector3 guiaDestino;
    float guiaHasta = -1f;
    public bool Guiando => Time.time < guiaHasta;
    /// <summary>Vuela hacia 'destino' (por delante del jugador) durante unos segundos.</summary>
    public void Guiar(Vector3 destino, float duracion) { guiaDestino = destino; guiaHasta = Time.time + duracion; }
    public void DejarDeGuiar() { guiaHasta = -1f; }

    // velocidad del jugador, para adelantarse a donde camina
    Vector3 velJugador, posJugadorAntes;
    bool hayPosAntes;

    void Update()
    {
        if (seguirJugador && jugador != null)
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            if (hayPosAntes)
            {
                Vector3 v = (jugador.position - posJugadorAntes) / dt; v.y = 0f;
                if (v.magnitude > 40f) v = Vector3.zero;          // teletransporte: ignorar
                velJugador = Vector3.Lerp(velJugador, v, 0.15f);
            }
            posJugadorAntes = jugador.position; hayPosAntes = true;

            // Se queda quieta junto a ti mientras: usas un tablero, la camara viaja a los circulos
            // o la camara mira caer una nota (si siguiera a la camara se columpiaria).
            bool quieta = (jugadorDoom != null && (jugadorDoom.vistaForzada != null || jugadorDoom.mirarA != null))
                          || CamaraNota.EnAnimacion;
            Transform cam = jugadorDoom != null ? jugadorDoom.camara : null;
            if (!quieta)
            {
                Vector3 objetivo;
                if (Guiando)
                {
                    // por delante del jugador, en direccion a lo que falta
                    Vector3 dir = guiaDestino - jugador.position; dir.y = 0f;
                    float dist = dir.magnitude;
                    if (dist < 25f) guiaHasta = -1f;               // ya llegaste
                    objetivo = jugador.position + dir.normalized * Mathf.Min(22f, dist * 0.6f) + Vector3.up * altura;
                }
                else if (cam != null) objetivo = cam.position + cam.forward * adelante + cam.right * lado + cam.up * (altura - jugadorDoom.alturaOjos);
                else objetivo = jugador.position + jugador.forward * adelante + jugador.right * lado + Vector3.up * altura;

                // compensar el retraso: apuntar a donde vas a estar, asi no se queda atras al caminar
                objetivo += velJugador * retraso;

                // que no se meta en el suelo
                var terreno = Terrain.activeTerrain;
                if (terreno != null)
                {
                    float suelo = terreno.SampleHeight(objetivo) + terreno.transform.position.y;
                    objetivo.y = Mathf.Max(objetivo.y, suelo + 2f);
                }
                posBase = Vector3.SmoothDamp(posBase, objetivo, ref velSeguir, Guiando ? retraso * 1.6f : retraso);
            }
        }

        float t = Time.time + semilla;
        Vector3 o = new Vector3(
            (Mathf.PerlinNoise(t * velocidadPaseo, 0.3f) - 0.5f) * 2f * paseo,
            Mathf.Sin(t * velocidadVaiven) * alturaVaiven,
            (Mathf.PerlinNoise(0.7f, t * velocidadPaseo) - 0.5f) * 2f * paseo);
        transform.position = posBase + o;

        if (luz != null)
        {
            float n = Mathf.PerlinNoise(t * velocidadParpadeo, 5.1f);
            luz.intensity = intensidadBase * (1f + (n - 0.5f) * 2f * parpadeo) * (1f + brilloExtra);
        }
    }
}
