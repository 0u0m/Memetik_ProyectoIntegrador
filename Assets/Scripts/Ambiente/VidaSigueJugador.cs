using UnityEngine;

// Mueve el emisor (hojas, etc.) para que siempre este alrededor del jugador.
// Las particulas ya emitidas se quedan donde nacieron (simulacion en mundo).
public class VidaSigueJugador : MonoBehaviour
{
    public float alturaSobreSuelo = 1.2f;
    Transform jugador;

    void Start()
    {
        var j = GameObject.Find("Jugador");
        if (j != null) jugador = j.transform; else enabled = false;
    }

    void LateUpdate()
    {
        var p = jugador.position;
        var t = Terrain.activeTerrain;
        if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
        transform.position = p + Vector3.up * alturaSobreSuelo;
    }
}
