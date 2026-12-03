using UnityEngine;

// Opciones que el jugador cambia en el menu de pausa. Se guardan entre partidas.
public static class OpcionesJuego
{
    const string kVol = "opc_volumen", kSens = "opc_sensibilidad";

    /// <summary>Volumen general (0..1).</summary>
    public static float Volumen
    {
        get => PlayerPrefs.GetFloat(kVol, 1f);
        set { PlayerPrefs.SetFloat(kVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    /// <summary>Multiplicador del giro con el joystick (0.5..1.5).</summary>
    public static float Sensibilidad
    {
        get => PlayerPrefs.GetFloat(kSens, 1f);
        set { PlayerPrefs.SetFloat(kSens, Mathf.Clamp(value, 0.5f, 1.5f)); PlayerPrefs.Save(); }
    }
}
