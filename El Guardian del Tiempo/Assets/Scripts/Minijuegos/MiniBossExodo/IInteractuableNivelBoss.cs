using UnityEngine;

public enum TeclaInteraccion
{
    E,
    F
}

public interface IInteractuableNivelBoss
{
    TeclaInteraccion Tecla { get; }
    bool PuedeInteractuar { get; }
    void Interactuar(GameObject interactuador);
}