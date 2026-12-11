using UnityEngine;

public class AnimacionRollyBoss : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MovimientoRollyArena movimiento;
    [SerializeField] private Rigidbody2D cuerpo;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer dibujo;

    [Header("Nombres de los estados en el Animator")]
    [SerializeField] private string estadoParada = "Parada";
    [SerializeField] private string estadoCorrer = "Correr";
    [SerializeField] private string estadoSalto = "Salto";
    [SerializeField] private string estadoCaida = "Caida";

    [SerializeField] private bool dibujoMiraALaDerecha = true;

    private int estadoActual;

    private void OnEnable()
    {
        estadoActual = 0; // obliga a reproducir de nuevo al reactivarse
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        float direccion = movimiento.DireccionHorizontal;

        if (Mathf.Abs(direccion) > 0.1f)
        {
            bool vaALaIzquierda = direccion < 0f;
            dibujo.flipX = dibujoMiraALaDerecha ? vaALaIzquierda : !vaALaIzquierda;
        }

        // Si todavía está subiendo, es salto aunque el detector aún toque el suelo.
        bool subiendo = cuerpo.linearVelocity.y > 0.01f;
        bool cayendo = !movimiento.EnSuelo && cuerpo.linearVelocity.y < -0.01f;

        if (subiendo) Reproducir(estadoSalto);
        else if (cayendo) Reproducir(estadoCaida);
        else if (!movimiento.EnSuelo) Reproducir(estadoSalto); // en el punto más alto del salto (velocidad ~ 0)
        else if (Mathf.Abs(direccion) > 0.1f) Reproducir(estadoCorrer);
        else Reproducir(estadoParada);
    }

    private void Reproducir(string nombre)
    {
        int estado = Animator.StringToHash(nombre);
        if (estado == estadoActual) return; // evita reiniciar el clip en cada frame

        estadoActual = estado;
        animator.Play(estado, 0, 0f);
    }
}