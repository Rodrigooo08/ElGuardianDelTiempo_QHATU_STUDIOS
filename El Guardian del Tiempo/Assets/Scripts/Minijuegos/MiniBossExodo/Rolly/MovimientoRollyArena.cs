using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class MovimientoRollyArena : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidad = 7f;

    [Header("Salto")]
    [SerializeField] private float fuerzaSalto = 14f;
    [SerializeField] private float tiempoCoyote = 0.12f;
    [SerializeField] private float tiempoBufferSalto = 0.12f;
    [SerializeField] private float multiplicadorSaltoCorto = 2.5f;

    [Header("Suelo")]
    [SerializeField] private Transform detectorSuelo;
    [SerializeField] private float radioSuelo = 0.15f;
    [SerializeField] private LayerMask capaSuelo;

    private Rigidbody2D cuerpo;
    private float direccionHorizontal;
    private float contadorCoyote;
    private float contadorBuffer;
    private bool saltoMantenido;
    private float empujadoHasta;
    // Datos de solo lectura para la animación.
    public bool EnSuelo { get; private set; }
    public float DireccionHorizontal => direccionHorizontal;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
    }

    private void OnDisable()
    {
        // Evita que Rolly quede "corriendo solo" si se desactiva con una tecla apretada.
        direccionHorizontal = 0f;
        saltoMantenido = false;
        contadorBuffer = 0f;
    }

    private void Update()
    {
        LeerEntrada();

        EnSuelo = EstaEnSuelo();
        contadorCoyote = EnSuelo ? tiempoCoyote : contadorCoyote - Time.deltaTime;

        if (contadorBuffer > 0f && contadorCoyote > 0f && Time.time >= empujadoHasta)
        {
            cuerpo.linearVelocity = new Vector2(cuerpo.linearVelocity.x, fuerzaSalto);
            contadorBuffer = 0f;
            contadorCoyote = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (Time.time < empujadoHasta) return;
        cuerpo.linearVelocity = new Vector2(direccionHorizontal * velocidad, cuerpo.linearVelocity.y);

        // Salto variable: si suelta el botón mientras sube, cae más rápido.
        if (cuerpo.linearVelocity.y > 0f && !saltoMantenido)
        {
            cuerpo.linearVelocity += Vector2.up * Physics2D.gravity.y
                * (multiplicadorSaltoCorto - 1f) * cuerpo.gravityScale * Time.fixedDeltaTime;
        }
    }

    private void LeerEntrada()
    {
        float horizontal = 0f;
        bool saltoPresionado = false;
        bool saltoSostenido = false;

        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) horizontal += 1f;
            if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) horizontal -= 1f;

            saltoPresionado |= teclado.spaceKey.wasPressedThisFrame
                            || teclado.wKey.wasPressedThisFrame
                            || teclado.upArrowKey.wasPressedThisFrame;

            saltoSostenido |= teclado.spaceKey.isPressed
                           || teclado.wKey.isPressed
                           || teclado.upArrowKey.isPressed;
        }

        Gamepad mando = Gamepad.current;
        if (mando != null)
        {
            float palanca = mando.leftStick.x.ReadValue();
            if (Mathf.Abs(palanca) > 0.2f) horizontal = palanca;

            saltoPresionado |= mando.buttonSouth.wasPressedThisFrame;
            saltoSostenido |= mando.buttonSouth.isPressed;
        }

        direccionHorizontal = Mathf.Clamp(horizontal, -1f, 1f);
        saltoMantenido = saltoSostenido;

        if (saltoPresionado) contadorBuffer = tiempoBufferSalto;
    }

    private bool EstaEnSuelo()
    {
        return Physics2D.OverlapCircle(detectorSuelo.position, radioSuelo, capaSuelo);
    }
    // La usa la criatura al aterrizar: durante unos instantes Rolly no controla su velocidad.
    public void Empujar(Vector2 velocidad, float duracion)
    {
        empujadoHasta = Time.time + duracion;
        cuerpo.linearVelocity = velocidad;
        contadorBuffer = 0f;
    }
    // Sirve para diseñar la arena con distancias reales (calcula con salto mantenido, en terreno llano).
    [ContextMenu("Mostrar alcance de salto")]
    private void MostrarAlcanceDeSalto()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        float gravedad = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
        float altura = (fuerzaSalto * fuerzaSalto) / (2f * gravedad);
        float tiempoEnAire = 2f * fuerzaSalto / gravedad;
        float distancia = velocidad * tiempoEnAire;
        Debug.Log($"Altura máxima: {altura:F2} u | Distancia horizontal máxima: {distancia:F2} u");
    }
}