using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EstadoCriatura
{
    Patrullando,
    Mareada,
    EnQuiz,
    Derrotada
}

public class CriaturaWazard : MonoBehaviour, IInteractuableNivelBoss
{
    [Header("Referencias")]
    [SerializeField] private BarraQuema barraQuema;
    [SerializeField] private ProyectilAgua prefabProyectil;
    [SerializeField] private GameObject marcadorObjetivo;
    [SerializeField] private SpriteRenderer dibujo;
    [SerializeField] private InteractuadorRolly interactuadorRolly;
    [SerializeField] private GameObject cartelInteraccion;

    [Header("Movimiento (posición local dentro de la arena)")]
    [SerializeField] private float limiteIzquierdo = -7f;
    [SerializeField] private float limiteDerecho = 7f;
    [SerializeField] private float velocidad = 3f;
    [SerializeField] private float alturaNormal = 8f;

    [Header("Disparo")]
    [SerializeField] private float tiempoAviso = 0.8f;
    [SerializeField] private float tiempoDescanso = 3f;
    [Tooltip("Espera hasta el primer ataque, al empezar la pelea o al volver tras el quiz.")]
    [SerializeField] private float tiempoPrimerDisparo = 1.5f;
    [SerializeField] private int disparosPorRafaga = 1;
    [SerializeField] private float pausaEntreDisparos = 0.5f;
    [SerializeField] private float alturaMarcador = 1.2f;

    [Header("Mareo")]
    [Tooltip("Casas encendidas que hay que mantener para que avance el agotamiento. Lo fija el perfil de la ronda.")]
    [SerializeField] private int casasMinimasParaMarear = 7;
    [SerializeField] private float tiempoParaMarear = 8f;
    [Tooltip("Qué tan rápido se vacía el agotamiento al perder fuego (2 = el doble de rápido de lo que se llena).")]
    [SerializeField] private float velocidadDeVaciado = 2f;
    [SerializeField] private float duracionMareo = 12f;
    [SerializeField] private float alturaMareada = 1.5f;
    [SerializeField] private float velocidadVertical = 6f;

    [Header("Aspecto provisional")]
    [SerializeField] private Color colorNormal = new Color(0.55f, 0.35f, 0.8f);
    [SerializeField] private Color colorAviso = new Color(0.4f, 0.9f, 1f);
    [SerializeField] private Color colorMareada = new Color(0.75f, 0.85f, 0.3f);

    private int direccion = 1;
    private bool seMueve = true;
    private float tiempoSobreUmbral;
    private bool haAterrizado;
    private float momentoInicioPatrulla;
    private Coroutine rutinaActiva;
    private readonly List<CasaQuemable> objetivosDeLaRafaga = new List<CasaQuemable>();
    private readonly List<CasaQuemable> candidatas = new List<CasaQuemable>();

    public EstadoCriatura Estado { get; private set; }

    // Lo escuchará el quiz (DEV-005).
    public event Action AlIniciarQuiz;
    // Se avisa cuando el mareo termina sin que Rolly haya interactuado.
    public event Action AlRecuperarseSinInteraccion;

    public TeclaInteraccion Tecla => TeclaInteraccion.E;

    public bool PuedeInteractuar => Estado == EstadoCriatura.Mareada && haAterrizado;
    // De 0 a 1: cuánto falta para que se maree. La usa la barra de agotamiento.
    public float ProgresoAgotamiento =>
        Estado == EstadoCriatura.Patrullando && tiempoParaMarear > 0f
            ? Mathf.Clamp01(tiempoSobreUmbral / tiempoParaMarear)
            : 0f;

    private void OnEnable()
    {
        if (barraQuema == null || prefabProyectil == null || marcadorObjetivo == null
            || dibujo == null || interactuadorRolly == null || cartelInteraccion == null)
        {
            Debug.LogError("CriaturaWazard: faltan referencias en el Inspector.", this);
            return;
        }

        Estado = EstadoCriatura.Patrullando;
        haAterrizado = false;
        tiempoSobreUmbral = 0f;

        Vector3 posicion = transform.localPosition;
        posicion.y = alturaNormal;
        transform.localPosition = posicion;

        RestaurarAspecto();
        cartelInteraccion.SetActive(false);
        momentoInicioPatrulla = Time.time;
        rutinaActiva = StartCoroutine(RutinaPrincipal());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (marcadorObjetivo != null) marcadorObjetivo.SetActive(false);
        if (cartelInteraccion != null) cartelInteraccion.SetActive(false);
    }

    private void Update()
    {
        if (Estado != EstadoCriatura.Patrullando) return;

        if (barraQuema.CasasEncendidas >= casasMinimasParaMarear)
        {
            tiempoSobreUmbral += Time.deltaTime;
            if (tiempoSobreUmbral >= tiempoParaMarear) IniciarMareo();
        }
        else
        {
            // Se vacía de a poco, más rápido de lo que se llena.
            tiempoSobreUmbral = Mathf.Max(0f, tiempoSobreUmbral - Time.deltaTime * velocidadDeVaciado);
        }
    }

    private void LateUpdate()
    {
        // Se hace después del Update del interactuador, así el cartel coincide con lo que E puede activar.
        bool mostrarCartel = PuedeInteractuar
            && interactuadorRolly.CercanoParaE == (IInteractuableNivelBoss)this;

        if (cartelInteraccion.activeSelf != mostrarCartel)
        {
            cartelInteraccion.SetActive(mostrarCartel);
        }
    }

    // La llama el director del combate al empezar cada ronda.
    public void AplicarPerfil(PerfilRondaBoss perfil)
    {
        seMueve = perfil.movimiento != TipoMovimientoCriatura.Fija;
        velocidad = perfil.velocidad;
        tiempoPrimerDisparo = perfil.tiempoPrimerDisparo;
        tiempoDescanso = perfil.descanso;
        tiempoAviso = perfil.tiempoAviso;
        disparosPorRafaga = Mathf.Max(1, perfil.disparosPorRafaga);
        pausaEntreDisparos = perfil.pausaEntreDisparos;
        casasMinimasParaMarear = perfil.casasMinimasParaMarear;
        tiempoParaMarear = perfil.segundosParaMarear;
    }

    public void Interactuar(GameObject interactuador)
    {
        if (!PuedeInteractuar) return;

        if (rutinaActiva != null) StopCoroutine(rutinaActiva);
        Estado = EstadoCriatura.EnQuiz;
        cartelInteraccion.SetActive(false);

        Debug.Log("CriaturaWazard: quiz iniciado .");
        AlIniciarQuiz?.Invoke();
    }

    // Lo llamará el quiz al terminar (DEV-005/006). Por ahora se puede probar desde el menú.
    [ContextMenu("Probar: terminar quiz")]
    public void TerminarQuiz()
    {
        if (Estado != EstadoCriatura.EnQuiz) return;

        barraQuema.ReiniciarCasas();
        rutinaActiva = StartCoroutine(RutinaRecuperacion());
    }
    // La llama el director del combate cuando se acaba la vida del jefe.
    public void Derrotar()
    {
        if (rutinaActiva != null) StopCoroutine(rutinaActiva);

        Estado = EstadoCriatura.Derrotada;
        haAterrizado = false;

        // Provisorio: más adelante irá una animación de derrota.
        gameObject.SetActive(false);
    }
    private void IniciarMareo()
    {
        if (rutinaActiva != null) StopCoroutine(rutinaActiva);

        Estado = EstadoCriatura.Mareada;
        barraQuema.PermitirEncendido(false);
        Debug.Log($"Combate: la criatura se marea tras {Time.time - momentoInicioPatrulla:F1} s de patrulla.");
        haAterrizado = false;
        marcadorObjetivo.SetActive(false);
        dibujo.color = colorMareada;

        rutinaActiva = StartCoroutine(RutinaMareo());
    }

    private IEnumerator RutinaMareo()
    {
        yield return DesplazarVerticalmente(alturaMareada);
        haAterrizado = true;

        float finDelMareo = Time.time + duracionMareo;
        while (Time.time < finDelMareo) yield return null;

        // Se acabó el mareo sin que Rolly interactuara.
        haAterrizado = false;
        yield return DesplazarVerticalmente(alturaNormal);
        AlRecuperarseSinInteraccion?.Invoke();
        VolverAPatrullar();
    }

    private IEnumerator RutinaRecuperacion()
    {
        haAterrizado = false;
        yield return DesplazarVerticalmente(alturaNormal);
        VolverAPatrullar();
    }

    private IEnumerator DesplazarVerticalmente(float alturaDestino)
    {
        while (!Mathf.Approximately(transform.localPosition.y, alturaDestino))
        {
            Vector3 posicion = transform.localPosition;
            posicion.y = Mathf.MoveTowards(posicion.y, alturaDestino, velocidadVertical * Time.deltaTime);
            transform.localPosition = posicion;
            yield return null;
        }
    }

    private void VolverAPatrullar()
    {
        barraQuema.PermitirEncendido(true);
        Estado = EstadoCriatura.Patrullando;
        tiempoSobreUmbral = 0f;
        momentoInicioPatrulla = Time.time;
        RestaurarAspecto();
        rutinaActiva = StartCoroutine(RutinaPrincipal());
    }

    private IEnumerator RutinaPrincipal()
    {
        float espera = tiempoPrimerDisparo; // el primer ataque llega antes que los siguientes
        while (true)
        {
            float finDeLaEspera = Time.time + espera;
            while (Time.time < finDeLaEspera)
            {
                Mover();
                yield return null;
            }
            espera = tiempoDescanso;

            objetivosDeLaRafaga.Clear();
            for (int i = 0; i < disparosPorRafaga; i++)
            {
                CasaQuemable objetivo = ElegirObjetivo();
                if (objetivo == null) break;

                objetivosDeLaRafaga.Add(objetivo);
                Avisar(objetivo);
                yield return new WaitForSeconds(tiempoAviso);

                Disparar(objetivo);
                if (i < disparosPorRafaga - 1) yield return new WaitForSeconds(pausaEntreDisparos);
            }

            yield return null; // evita un bucle sin pausa si el descanso es 0
        }
    }

    private void Mover()
    {
        if (!seMueve) return;
        Vector3 posicion = transform.localPosition;
        posicion.x += direccion * velocidad * Time.deltaTime;

        if (posicion.x >= limiteDerecho)
        {
            posicion.x = limiteDerecho;
            direccion = -1;
        }
        else if (posicion.x <= limiteIzquierdo)
        {
            posicion.x = limiteIzquierdo;
            direccion = 1;
        }

        transform.localPosition = posicion;
    }

    private CasaQuemable ElegirObjetivo()
    {
        candidatas.Clear();
        foreach (CasaQuemable casa in barraQuema.Casas)
        {
            if (casa.EstaEncendida && !objetivosDeLaRafaga.Contains(casa))
            {
                candidatas.Add(casa);
            }
        }

        if (candidatas.Count == 0) return null;
        return candidatas[UnityEngine.Random.Range(0, candidatas.Count)];
    }

    private void Avisar(CasaQuemable objetivo)
    {
        dibujo.color = colorAviso;
        marcadorObjetivo.transform.position = objetivo.transform.position + Vector3.up * alturaMarcador;
        marcadorObjetivo.SetActive(true);
    }

    private void Disparar(CasaQuemable objetivo)
    {
        RestaurarAspecto();

        ProyectilAgua proyectil = Instantiate(prefabProyectil, transform.position, Quaternion.identity, transform.parent);
        proyectil.Lanzar(objetivo);
    }

    private void RestaurarAspecto()
    {
        dibujo.color = colorNormal;
        marcadorObjetivo.SetActive(false);
    }
}