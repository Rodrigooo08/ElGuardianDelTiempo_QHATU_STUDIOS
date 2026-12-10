using UnityEngine;

public enum TipoMovimientoCriatura
{
    Fija,
    Patrulla
}

[System.Serializable]
public class PerfilRondaBoss
{
    public string nombre = "Ronda";
    public TipoMovimientoCriatura movimiento = TipoMovimientoCriatura.Patrulla;

    [Tooltip("Solo se usa si la criatura patrulla.")]
    public float velocidad = 3f;

    public float tiempoPrimerDisparo = 1.5f;
    public float descanso = 2.5f;
    public float tiempoAviso = 0.8f;
    public int disparosPorRafaga = 1;
    public float pausaEntreDisparos = 0.5f;

    [Tooltip("Casas encendidas que hay que mantener para que avance el agotamiento.")]
    public int casasMinimasParaMarear = 7;

    [Tooltip("Segundos que hay que mantenerlas para que se maree.")]
    public float segundosParaMarear = 8f;

    [Tooltip("Si es verdad, la criatura salta hacia Rolly.")]
    public bool saltaHaciaRolly = false;

    [Tooltip("Salto de respaldo: si pasan tantos segundos sin saltar, salta igual.")]
    public float segundosEntreSaltos = 10f;

    [Tooltip("Mínimo de segundos entre un salto y el siguiente.")]
    public float enfriamientoDelSalto = 4.5f;

    [Tooltip("Segundos que Rolly lleva manteniendo F cerca de una casa para que la criatura salte. 0 = solo salta por tiempo.")]
    public float segundosParaReaccionar = 0.15f;

    public PerfilRondaBoss Copiar()
    {
        return (PerfilRondaBoss)MemberwiseClone();
    }
}