using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Teatro de sombras: unas piezas de fierro estan tiradas en la mesa junto al quinque.
// Presionas A: las piezas flotan y quedan girando juntas entre el quinque y la manta.
// Con el joystick giras la escultura; cuando la sombra forma la llave, se acomoda sola,
// brilla y la nota sale de la manta.
public class AcertijoSombra : MonoBehaviour
{
    [Header("Partes (se llenan solas si estan vacias)")]
    public Transform escultura;          // grupo de piezas; gira sobre su pivote (el gancho)
    public Transform tapaMesa;           // donde descansan las piezas al inicio
    public Transform farol;              // para no dejar piezas encima del quinque
    public Light luz;                    // spot del quinque que hace la sombra
    public Renderer manta;

    [Header("Acertijo")]
    [Tooltip("Grados de giro con que empieza (0 = ya resuelto)")]
    public float anguloInicial = 115f;
    [Tooltip("Que tan cerca (en grados) se acomoda sola")]
    public float tolerancia = 8f;
    [Tooltip("Grados por segundo al girar con el joystick")]
    public float velocidadGiro = 70f;
    public float distanciaUso = 16f;

    [Header("Al resolverlo")]
    [Tooltip("Nota que sale de la manta (opcional)")]
    public NotaColgante nota;

    [Header("Vista mientras juegas (relativa al quinque)")]
    [Tooltip("Negativo = hacia la manta. Lado grande = las piezas se ven revueltas y solo la sombra revela la forma")]
    public float vistaAtras = -2f, vistaLado = 6f, vistaAltura = 1.8f;

    public bool Resuelto { get; private set; }

    enum Estado { EnMesa, Volando, Flotando, Activo, Resolviendo, Listo }
    Estado estado = Estado.EnMesa;

    class Pieza { public Transform t; public Vector3 posLocal; public Quaternion rotLocal; public Vector3 posMesa; public Quaternion rotMesa; }
    readonly List<Pieza> piezas = new List<Pieza>();
    JugadorDoom jugador;
    Transform vista;
    float giro, intensidadBase, destello;
    Vector3 centroMesa;
    bool mostrarAviso;

    void Start()
    {
        jugador = FindFirstObjectByType<JugadorDoom>();
        if (escultura == null) escultura = transform.Find("Escultura");
        if (tapaMesa == null) tapaMesa = transform.Find("Mesa/Mesa_Tapa");
        if (farol == null) farol = transform.Find("Farol");
        if (luz == null && farol != null) { var l = farol.Find("Luz_Quinque"); if (l) luz = l.GetComponent<Light>(); }
        if (manta == null) { var m = transform.Find("Tendedero/Manta"); if (m) manta = m.GetComponent<Renderer>(); }
        if (luz != null) intensidadBase = luz.intensity;

        // guardar la pose resuelta de cada pieza (relativa a la escultura)
        foreach (Transform t in escultura)
        {
            if (t.GetComponent<Renderer>() == null) continue;
            piezas.Add(new Pieza { t = t, posLocal = t.localPosition, rotLocal = t.localRotation });
        }
        escultura.localRotation = Quaternion.Euler(0f, anguloInicial, 0f);
        giro = anguloInicial;

        // la nota se esconde hasta que salga de la manta
        if (nota != null) foreach (var r in nota.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

        // tirar las piezas sobre la mesa
        var rnd = new System.Random(11);
        var tapa = tapaMesa.GetComponent<Renderer>().bounds;
        float radio = Mathf.Min(tapa.extents.x, tapa.extents.z) * 0.72f;
        Vector3 centro = tapa.center; float alto = tapa.max.y;
        centroMesa = centro;
        Vector3 pFarol = farol != null ? farol.position : centro;
        var usados = new List<Vector3>();
        foreach (var p in piezas)
        {
            var r = p.t.GetComponent<Renderer>();
            var mesh = p.t.GetComponent<MeshFilter>().sharedMesh;
            Vector3 e = Vector3.Scale(mesh.bounds.size, p.t.lossyScale);
            // el eje mas delgado apunta hacia arriba (la pieza queda acostada)
            Vector3 eje = e.x <= e.y && e.x <= e.z ? Vector3.right : (e.y <= e.z ? Vector3.up : Vector3.forward);
            Vector3 ejeMundo = p.t.rotation * eje;
            float yaw = (float)rnd.NextDouble() * 360f;
            Quaternion rot = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.FromToRotation(ejeMundo, Vector3.up) * p.t.rotation;

            Vector3 pos = centro;
            for (int intento = 0; intento < 40; intento++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * radio;
                pos = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d;
                bool ok = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pFarol.x, pFarol.z)) > radio * 0.45f;
                foreach (var u in usados) if (Vector3.Distance(u, pos) < radio * 0.3f) ok = false;
                if (ok) break;
            }
            usados.Add(pos);
            p.t.SetParent(transform, true);
            p.t.rotation = rot;
            p.t.position = pos;
            var b = r.bounds;
            p.t.position += new Vector3(pos.x - b.center.x, alto - b.min.y + 0.01f, pos.z - b.center.z);
            p.posMesa = p.t.position; p.rotMesa = p.t.rotation;
        }

        // punto de vista: a un lado del quinque, mirando la manta
        vista = new GameObject("VistaSombra").transform;
        vista.SetParent(transform, true);
        Vector3 fl = luz != null ? luz.transform.position : pFarol;
        Vector3 mc = manta != null ? manta.bounds.center : escultura.position;
        Vector3 dir = fl - mc; dir.y = 0f; dir.Normalize();
        Vector3 lado = Vector3.Cross(Vector3.up, dir);
        vista.position = fl + dir * vistaAtras + lado * vistaLado + Vector3.up * vistaAltura;
        vista.rotation = Quaternion.LookRotation(mc + Vector3.up * 0.7f - vista.position, Vector3.up);
    }

    float Error => Mathf.Abs(Mathf.DeltaAngle(giro, 0f));

    void Update()
    {
        if (jugador == null) return;

        // "caliente / frio": el quinque brilla mas entre mas cerca de la llave
        if (luz != null)
        {
            float cerca = (estado == Estado.Activo || estado == Estado.Flotando) ? 1f - Mathf.Clamp01(Error / 90f) : (Resuelto ? 1f : 0f);
            destello = Mathf.MoveTowards(destello, 0f, Time.deltaTime * 1.5f);
            luz.intensity = intensidadBase * (0.9f + 0.35f * cerca * cerca + destello * 2.5f);
        }

        // las piezas flotando respiran un poquito
        if (estado == Estado.Flotando || estado == Estado.Activo || estado == Estado.Listo)
            escultura.localRotation = Quaternion.Euler(0f, giro, 0f);

        switch (estado)
        {
            case Estado.EnMesa:
            case Estado.Flotando:
                Vector3 d = centroMesa - jugador.transform.position; d.y = 0f;
                mostrarAviso = UIJuego.ocupadoPor == null && d.magnitude < distanciaUso && Vector3.Angle(jugador.transform.forward, d) < 75f;
                if (mostrarAviso && EntradaJugador.Interactuar) Entrar();
                break;
            case Estado.Activo:
                if (EntradaJugador.Cancelar) { Salir(); estado = Estado.Flotando; break; }
                float g = EntradaJugador.Girar;
                if (Mathf.Abs(g) > 0.15f)
                {
                    giro = Mathf.Repeat(giro + g * velocidadGiro * Time.deltaTime, 360f);
                    if (Error < tolerancia) StartCoroutine(Resolver());
                }
                break;
        }
    }

    void Entrar()
    {
        mostrarAviso = false;
        UIJuego.ocupadoPor = this;
        jugador.bloqueado = true;
        jugador.vistaForzada = vista;
        // Nix se hace a un lado para no tapar la manta
        var hada = FindFirstObjectByType<HadaFuego>();
        if (hada != null) hada.IrA(vista.position + vista.right * 4.5f - vista.forward * 2f + Vector3.up * 1.2f);
        if (estado == Estado.EnMesa) StartCoroutine(Volar());
        else estado = Estado.Activo;
    }

    void Salir()
    {
        if (UIJuego.ocupadoPor == this) UIJuego.ocupadoPor = null;
        jugador.bloqueado = false;
        jugador.vistaForzada = null;
    }

    // las piezas se levantan de la mesa una por una y van a su lugar en la escultura
    IEnumerator Volar()
    {
        estado = Estado.Volando;
        GestorSonido.Efecto("circulo_encender", 0.8f);
        var hada = FindFirstObjectByType<HadaFuego>();
        if (hada != null) hada.brilloExtra = 0.8f;
        yield return new WaitForSeconds(0.6f);

        float dur = 1.7f, separacion = 0.16f;
        float total = dur + separacion * piezas.Count;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            for (int i = 0; i < piezas.Count; i++)
            {
                var p = piezas[i];
                float k = Mathf.Clamp01((t - i * separacion) / dur);
                float s = Mathf.SmoothStep(0f, 1f, k);
                Vector3 destino = escultura.TransformPoint(p.posLocal);
                Quaternion rotDestino = escultura.rotation * p.rotLocal;
                p.t.position = Vector3.Lerp(p.posMesa, destino, s) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.6f;
                p.t.rotation = Quaternion.Slerp(p.rotMesa, rotDestino, s) * Quaternion.Euler(0f, (1f - s) * 360f * (i % 2 == 0 ? 1f : -1f), 0f);
            }
            yield return null;
        }
        foreach (var p in piezas)
        {
            p.t.SetParent(escultura, true);
            p.t.localPosition = p.posLocal; p.t.localRotation = p.rotLocal;
        }
        if (hada != null) hada.brilloExtra = 0f;
        GestorSonido.Efecto("panel_tecla", 0.6f);
        estado = Estado.Activo;
    }

    IEnumerator Resolver()
    {
        estado = Estado.Resolviendo;
        // imán: termina de acomodarse sola
        float g0 = Mathf.DeltaAngle(0f, giro);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            giro = Mathf.Lerp(g0, 0f, Mathf.SmoothStep(0f, 1f, t));
            escultura.localRotation = Quaternion.Euler(0f, giro, 0f);
            yield return null;
        }
        giro = 0f; escultura.localRotation = Quaternion.identity;
        Resuelto = true;
        destello = 1f;
        GestorSonido.Efecto("tablero_correcto");
        yield return new WaitForSeconds(1.4f);

        Salir();
        estado = Estado.Listo;
        // la nota sale de la manta (del centro de la sombra) y cae
        if (nota != null && manta != null)
        {
            nota.gameObject.SetActive(true);
            foreach (var r in nota.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
            Vector3 hacia = (luz != null ? luz.transform.position : vista.position) - manta.bounds.center; hacia.y = 0f;
            nota.transform.SetParent(null, true);
            var rn = nota.GetComponent<Renderer>();
            Vector3 off = rn != null ? nota.transform.position - rn.bounds.center : Vector3.zero;
            nota.transform.position = manta.bounds.center + hacia.normalized * 0.6f + Vector3.up * 0.8f + off;
            nota.Liberar();
        }
        else GestorSonido.Efecto("tablero_resuelto");
    }

    void OnGUI()
    {
        if (mostrarAviso) UIJuego.Aviso(estado == Estado.EnMesa ? "Presiona  A  para tocar las piezas" : "Presiona  A  para girar las piezas");
        if (estado == Estado.Activo) UIJuego.Ayuda("Joystick ← →: girar las piezas     B: salir");
    }
}
