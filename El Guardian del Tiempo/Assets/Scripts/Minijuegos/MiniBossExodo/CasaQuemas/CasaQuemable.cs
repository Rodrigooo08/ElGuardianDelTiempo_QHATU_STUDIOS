using System;
using UnityEngine;

public class CasaQuemable : MonoBehaviour, IInteractuableNivelBoss
{
    [Header("Aspecto provisional")]
    [SerializeField] private SpriteRenderer dibujo;
    [SerializeField] private Color colorApagada = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] private Color colorEncendida = new Color(1f, 0.45f, 0.1f);

    [Header("Reglas")]
    [SerializeField] private float esperaParaReencender = 2f;

    private float momentoReencendidoPermitido;

    public bool EstaEncendida { get; private set; }

    public event Action<CasaQuemable> AlCambiarEstado;

    public TeclaInteraccion Tecla => TeclaInteraccion.F;

    public bool PuedeInteractuar => !EstaEncendida && Time.time >= momentoReencendidoPermitido;

    private void Awake()
    {
        AplicarAspecto();
    }

    public void Interactuar(GameObject interactuador)
    {
        Encender();
    }

    public void Encender()
    {
        if (EstaEncendida) return;
        EstaEncendida = true;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    // La va a usar la criatura de Wazard (DEV-003).
    public void Apagar()
    {
        if (!EstaEncendida) return;
        EstaEncendida = false;
        momentoReencendidoPermitido = Time.time + esperaParaReencender;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    // Deja la casa como al principio, sin espera.
    public void Reiniciar()
    {
        EstaEncendida = false;
        momentoReencendidoPermitido = 0f;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    private void AplicarAspecto()
    {
        if (dibujo != null)
        {
            dibujo.color = EstaEncendida ? colorEncendida : colorApagada;
        }
    }
}