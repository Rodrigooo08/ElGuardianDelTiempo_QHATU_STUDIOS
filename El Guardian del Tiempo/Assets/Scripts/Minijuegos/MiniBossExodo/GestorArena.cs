using UnityEngine;
using UnityEngine.Events;

public class GestorArena : MonoBehaviour
{
    [Header("Mundo del nivel")]
    [SerializeField] private GameObject rollyNivel;
    [SerializeField] private GameObject camaraNivel;

    [Header("Arena")]
    [SerializeField] private GameObject arenaRaiz;
    [SerializeField] private Transform rollyArena;
    [SerializeField] private Transform puntoAparicion;

    [Header("Ajustes")]
    [SerializeField] private float esperaEntreTransiciones = 0.3f;

    [Header("Eventos (opcional)")]
    [SerializeField] private UnityEvent alEntrar;
    [SerializeField] private UnityEvent alSalir;

    private float proximaTransicionPermitida;

    public bool EstaEnArena { get; private set; }

    // Para mostrar el tutorial del mini boss una sola vez por sesión.
    public bool TutorialVisto { get; set; }

    private void Awake()
    {
        if (!ReferenciasValidas()) return;
        arenaRaiz.SetActive(false);
    }

    public void Entrar()
    {
        if (EstaEnArena || Time.unscaledTime < proximaTransicionPermitida) return;
        if (!ReferenciasValidas()) return;

        proximaTransicionPermitida = Time.unscaledTime + esperaEntreTransiciones;
        EstaEnArena = true;

        // Primero se apaga lo del nivel para no tener dos AudioListener a la vez.
        rollyNivel.SetActive(false);
        camaraNivel.SetActive(false);

        arenaRaiz.SetActive(true);
        ColocarRollyArenaEnAparicion();

        alEntrar.Invoke();
    }

    public void Salir()
    {
        if (!EstaEnArena || Time.unscaledTime < proximaTransicionPermitida) return;
        if (!ReferenciasValidas()) return;

        proximaTransicionPermitida = Time.unscaledTime + esperaEntreTransiciones;
        EstaEnArena = false;

        arenaRaiz.SetActive(false);

        camaraNivel.SetActive(true);
        rollyNivel.SetActive(true);

        alSalir.Invoke();
    }
    // Derrota en el mini boss: se apaga y se vuelve a encender la arena, y Rolly vuelve a empezar.
    public void ReiniciarArena()
    {
        if (!EstaEnArena || !ReferenciasValidas()) return;

        arenaRaiz.SetActive(false);
        arenaRaiz.SetActive(true);
        ColocarRollyArenaEnAparicion();
    }

    private void ColocarRollyArenaEnAparicion()
    {
        rollyArena.position = puntoAparicion.position;

        if (rollyArena.TryGetComponent(out Rigidbody2D cuerpo))
        {
            cuerpo.linearVelocity = Vector2.zero;
        }
    }

    private bool ReferenciasValidas()
    {
        if (rollyNivel == null || camaraNivel == null || arenaRaiz == null
            || rollyArena == null || puntoAparicion == null)
        {
            Debug.LogError("GestorArena: faltan referencias en el Inspector.", this);
            return false;
        }
        return true;
    }
}