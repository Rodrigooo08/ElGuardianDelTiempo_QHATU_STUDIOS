using System;
using UnityEngine;

public class CasaQuemable : MonoBehaviour, IInteractuableNivelBoss
{
    [Header("Aspecto provisional")]
    [SerializeField] private SpriteRenderer dibujo;
    [SerializeField] private Color colorApagada = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] private Color colorEncendida = new Color(1f, 0.45f, 0.1f);

    [Header("Reglas")]
    [Tooltip("Segundos que hay que mantener F para encenderla.")]
    [SerializeField] private float tiempoParaEncender = 1.2f;
    [Tooltip("Espera después de que el agua la apaga, antes de poder empezar a encenderla.")]
    [SerializeField] private float esperaParaReencender = 0.5f;

    [Header("Barra de encendido (opcional)")]
    [SerializeField] private GameObject barraProgreso;
    [SerializeField] private Transform relleno;
    [SerializeField] private float anchoBarra = 1.2f;
    [SerializeField] private float altoBarra = 0.15f;

    private float momentoReencendidoPermitido;
    private float segundosMantenidos;
    private InteractuadorRolly encendedor;

    public bool EstaEncendida { get; private set; }

    // La criatura lo apaga mientras está mareada: no se puede encender mientras tanto.
    public bool EncendidoPermitido { get; set; } = true;

    public float ProgresoEncendido =>
        tiempoParaEncender > 0f ? Mathf.Clamp01(segundosMantenidos / tiempoParaEncender) : 0f;

    public event Action<CasaQuemable> AlCambiarEstado;

    public TeclaInteraccion Tecla => TeclaInteraccion.F;

    public bool PuedeInteractuar =>
        EncendidoPermitido && !EstaEncendida && Time.time >= momentoReencendidoPermitido;

    private void Awake()
    {
        AplicarAspecto();
        ActualizarBarra();
    }

    private void OnDisable()
    {
        CancelarEncendido();
    }

    private void Update()
    {
        if (encendedor == null) return;

        bool sigueEncendiendo = encendedor.isActiveAndEnabled
           && EncendidoPermitido
           && encendedor.TeclaFMantenida
           && object.ReferenceEquals(encendedor.CercanoParaF, this)
           && !EstaEncendida;

        if (!sigueEncendiendo)
        {
            CancelarEncendido();
            return;
        }

        segundosMantenidos += Time.deltaTime;
        ActualizarBarra();

        if (segundosMantenidos >= tiempoParaEncender)
        {
            CancelarEncendido();
            Encender();
        }
    }

    public void Interactuar(GameObject interactuador)
    {
        if (!PuedeInteractuar || encendedor != null) return;

        if (tiempoParaEncender <= 0f)
        {
            Encender();
            return;
        }

        if (interactuador.TryGetComponent(out InteractuadorRolly rolly))
        {
            encendedor = rolly;
            segundosMantenidos = 0f;
            ActualizarBarra();
        }
    }

    public void Encender()
    {
        if (EstaEncendida) return;
        EstaEncendida = true;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    // La usa la criatura de Wazard.
    public void Apagar()
    {
        if (!EstaEncendida) return;
        EstaEncendida = false;
        momentoReencendidoPermitido = Time.time + esperaParaReencender;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    // Deja la casa encendida, como al empezar la pelea o una ronda.
    public void ReiniciarEncendida()
    {
        CancelarEncendido();
        EncendidoPermitido = true;
        EstaEncendida = true;
        momentoReencendidoPermitido = 0f;
        AplicarAspecto();
        AlCambiarEstado?.Invoke(this);
    }

    private void CancelarEncendido()
    {
        encendedor = null;
        segundosMantenidos = 0f;
        ActualizarBarra();
    }

    private void AplicarAspecto()
    {
        if (dibujo != null)
        {
            dibujo.color = EstaEncendida ? colorEncendida : colorApagada;
        }
    }

    private void ActualizarBarra()
    {
        if (barraProgreso == null || relleno == null) return;

        bool visible = encendedor != null;
        barraProgreso.SetActive(visible);
        if (!visible) return;

        float progreso = ProgresoEncendido;
        relleno.localScale = new Vector3(anchoBarra * progreso, altoBarra, 1f);
        relleno.localPosition = new Vector3(
            -anchoBarra * 0.5f + anchoBarra * progreso * 0.5f,
            relleno.localPosition.y,
            relleno.localPosition.z);
    }
}