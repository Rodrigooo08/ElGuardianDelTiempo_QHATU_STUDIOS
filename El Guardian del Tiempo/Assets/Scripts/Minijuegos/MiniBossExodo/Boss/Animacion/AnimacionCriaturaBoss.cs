using UnityEngine;

public class AnimacionCriaturaBoss : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer dibujo;
    [Tooltip("El clip de preparación, para ajustar su velocidad al tiempo de aviso.")]
    [SerializeField] private AnimationClip clipPreparacion;

    [Header("Nombres de los estados en el Animator")]
    [SerializeField] private string estadoParada = "Parado";
    [SerializeField] private string estadoPreparar = "Preparando";
    [SerializeField] private string estadoDisparar = "Disparar";
    [SerializeField] private string estadoMareado = "Mareado";

    [Header("Orientación")]
    [SerializeField] private bool girarHaciaElObjetivo = true;
    [SerializeField] private bool dibujoMiraALaDerecha = true;

    private void OnEnable()
    {
        if (animator != null) animator.speed = 1f;
    }

    private void Update()
    {
        if (animator == null) return;

        // Cuando termina el disparo, vuelve sola a Parada.
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (info.shortNameHash == Animator.StringToHash(estadoDisparar) && info.normalizedTime >= 1f)
        {
            Parada();
        }
    }

    public void Parada()
    {
        Reproducir(estadoParada, 1f);
    }

    public void Preparar(float duracionDelAviso, float xObjetivo)
    {
        if (girarHaciaElObjetivo && dibujo != null)
        {
            bool estaALaIzquierda = xObjetivo < transform.position.x;
            dibujo.flipX = dibujoMiraALaDerecha ? estaALaIzquierda : !estaALaIzquierda;
        }

        float rapidez = clipPreparacion != null && duracionDelAviso > 0f
            ? clipPreparacion.length / duracionDelAviso
            : 1f;

        Reproducir(estadoPreparar, rapidez);
    }

    public void Disparar()
    {
        Reproducir(estadoDisparar, 1f);
    }

    public void Marear()
    {
        Reproducir(estadoMareado, 1f);
    }

    private void Reproducir(string nombre, float rapidez)
    {
        if (animator == null) return;
        animator.speed = rapidez;
        animator.Play(Animator.StringToHash(nombre), 0, 0f);
    }
}