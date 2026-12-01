using UnityEngine;

// Provisoria: se reemplaza por el portal final cuando esté DEV-006.
public class SalidaArenaProvisional : MonoBehaviour, IInteractuableNivelBoss
{
    [SerializeField] private GestorArena gestorArena;

    public TeclaInteraccion Tecla => TeclaInteraccion.E;

    public bool PuedeInteractuar => gestorArena != null && gestorArena.EstaEnArena;

    public void Interactuar(GameObject interactuador)
    {
        gestorArena.Salir();
    }
}