using UnityEngine;

public class EntradaArena : MonoBehaviour, IInteractuableNivelBoss
{
    [SerializeField] private GestorArena gestorArena;

    public TeclaInteraccion Tecla => TeclaInteraccion.E;

    public bool PuedeInteractuar => gestorArena != null && !gestorArena.EstaEnArena;

    public void Interactuar(GameObject interactuador)
    {
        gestorArena.Entrar();
    }
}