using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InteractuadorRolly : MonoBehaviour
{
    [SerializeField] private float radioDeteccion = 1.2f;

    private readonly List<Collider2D> resultados = new List<Collider2D>();
    private ContactFilter2D filtro;
    private float interrumpidoHasta;

    // Los usará la UI más adelante para mostrar "Presioná E" o "Presioná F".
    public IInteractuableNivelBoss CercanoParaE { get; private set; }
    public IInteractuableNivelBoss CercanoParaF { get; private set; }
    public bool TeclaFMantenida
    {
        get
        {
            if (Time.time < interrumpidoHasta) return false;
            bool teclado = Keyboard.current != null && Keyboard.current.fKey.isPressed;
            bool mando = Gamepad.current != null && Gamepad.current.buttonEast.isPressed;
            return teclado || mando;
        }
    }

    private void Awake()
    {
        filtro = new ContactFilter2D();
        filtro.useTriggers = true;
    }

    private void OnDisable()
    {
        CercanoParaE = null;
        CercanoParaF = null;
    }

    private void Update()
    {
         if (Time.time < interrumpidoHasta)
        {
            CercanoParaE = null;
            CercanoParaF = null;
            return;
        }
        BuscarCercanos();

        if (SePresionoE() && CercanoParaE != null)
        {
            CercanoParaE.Interactuar(gameObject);
            return; // la interacción pudo desactivar este objeto
        }

        if (SePresionoF() && CercanoParaF != null)
        {
            CercanoParaF.Interactuar(gameObject);
        }
    }

    private void BuscarCercanos()
    {
        CercanoParaE = null;
        CercanoParaF = null;
        float mejorDistanciaE = float.MaxValue;
        float mejorDistanciaF = float.MaxValue;

        resultados.Clear();
        Physics2D.OverlapCircle(transform.position, radioDeteccion, filtro, resultados);

        foreach (Collider2D colision in resultados)
        {
            IInteractuableNivelBoss interactuable = colision.GetComponentInParent<IInteractuableNivelBoss>();
            if (interactuable == null || !interactuable.PuedeInteractuar) continue;

            float distancia = Vector2.Distance(transform.position, colision.transform.position);

            if (interactuable.Tecla == TeclaInteraccion.E && distancia < mejorDistanciaE)
            {
                mejorDistanciaE = distancia;
                CercanoParaE = interactuable;
            }
            else if (interactuable.Tecla == TeclaInteraccion.F && distancia < mejorDistanciaF)
            {
                mejorDistanciaF = distancia;
                CercanoParaF = interactuable;
            }
        }
    }

    private bool SePresionoE()
    {
        bool teclado = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool mando = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
        return teclado || mando;
    }

    private bool SePresionoF()
    {
        bool teclado = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        bool mando = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        return teclado || mando;
    }
    // La criatura lo usa al empujar a Rolly: durante unos segundos no puede interactuar ni mantener F.
    public void Interrumpir(float segundos)
    {
        interrumpidoHasta = Time.time + segundos;
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radioDeteccion);
    }
}