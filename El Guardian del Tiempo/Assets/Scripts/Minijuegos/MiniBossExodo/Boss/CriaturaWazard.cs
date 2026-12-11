using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EstadoCriatura
{
    Patrullando,
    Mareada,
    EnQuiz,
    Derrotada,
    Saltando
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
    [SerializeField] private GameObject marcadorSalto;
    [SerializeField] private AnimacionCriaturaBoss animacion;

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
    [SerializeField] private float duracionMareo = 10f;
    [SerializeField] private float alturaMareada = 1.5f;
    [SerializeField] private float velocidadVertical = 6f;

    [Header("Salto de interrupción")]
    [Tooltip("Círculo que marca dónde va a caer. Un sprite circular de 1 unidad de diámetro, desactivado.")]
    [SerializeField] private float tiempoAvisoSalto = 1f;
    [SerializeField] private float velocidadDeSalto = 16f;
    [SerializeField] private float radioDeImpacto = 1.8f;
    [SerializeField] private float empujeHorizontal = 9f;
    [SerializeField] private float empujeVertical = 6f;
    [SerializeField] private float duracionDelEmpuje = 0.4f;
    [Tooltip("Segundos que Rolly no puede mantener F después de ser empujado.")]
    [SerializeField] private float interrupcionDeEncendido = 1f;
    [SerializeField] private float tiempoRecuperacionSalto = 0.8f;

    [Header("Aspecto provisional")]
    [SerializeField] private Color colorNormal = new Color(0.55f, 0.35f, 0.8f);
    [SerializeField] private Color colorAviso = new Color(0.4f, 0.9f, 1f);
    [SerializeField] private Color colorMareada = new Color(0.75f, 0.85f, 0.3f);
    [SerializeField] private Color colorAvisoSalto = new Color(1f, 0.4f, 0.4f);

    private int direccion = 1;
    private float tiempoSobreUmbral;
    private bool haAterrizado;
    private bool seMueve = true;
    private bool saltaHaciaRolly;
    private float segundosEntreSaltos = 8f;
    private float enfriamientoDelSalto = 4.5f;
    private float segundosParaReaccionar = 0.15f;
    private float momentoInicioPatrulla;
    private Vector3 posicionTorre;
    private Coroutine rutinaActiva;
    private Coroutine rutinaSalto;
    private MovimientoRollyArena movimientoRolly;
    private readonly List<CasaQuemable> objetivosDeLaRafaga = new List<CasaQuemable>();
    private readonly List<CasaQuemable> candidatas = new List<CasaQuemable>();

    public EstadoCriatura Estado { get; private set; }

    // Lo escuchará el quiz.
    public event Action AlIniciarQuiz;

    // Se avisa cuando el mareo termina sin que Rolly haya interactuado.
    public event Action AlRecuperarseSinInteraccion;

    // Se avisa al marearse, con los segundos de patrulla que llevó. El director lo usa para adaptar la dificultad.
    public event Action<float> AlMarearse;

    public TeclaInteraccion Tecla => TeclaInteraccion.E;

    public bool PuedeInteractuar => Estado == EstadoCriatura.Mareada && haAterrizado;

    // La pelea sigue en marcha (no está mareada, ni en quiz, ni derrotada).
    public bool EnCombateActivo =>
        Estado == EstadoCriatura.Patrullando || Estado == EstadoCriatura.Saltando;

    // De 0 a 1: cuánto falta para que se maree. La usa la barra de agotamiento.
    public float ProgresoAgotamiento =>
        EnCombateActivo && tiempoParaMarear > 0f
            ? Mathf.Clamp01(tiempoSobreUmbral / tiempoParaMarear)
            : 0f;

    private void Awake()
    {
        // La posición en que la dejaste en el editor es su torre.
        posicionTorre = transform.localPosition;
    }

    private void OnEnable()
    {
        if (barraQuema == null || prefabProyectil == null || marcadorObjetivo == null
            || dibujo == null || interactuadorRolly == null || cartelInteraccion == null
            || marcadorSalto == null)
        {
            Debug.LogError("CriaturaWazard: faltan referencias en el Inspector.", this);
            return;
        }

        interactuadorRolly.TryGetComponent(out movimientoRolly);

        Estado = EstadoCriatura.Patrullando;
        haAterrizado = false;
        tiempoSobreUmbral = 0f;
        momentoInicioPatrulla = Time.time;

        transform.localPosition = new Vector3(posicionTorre.x, alturaNormal, posicionTorre.z);

        RestaurarAspecto();
        cartelInteraccion.SetActive(false);
        marcadorSalto.SetActive(false);

        rutinaActiva = StartCoroutine(RutinaPrincipal());
        ActualizarRutinaDeSalto();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        rutinaActiva = null;
        rutinaSalto = null;

        if (marcadorObjetivo != null) marcadorObjetivo.SetActive(false);
        if (cartelInteraccion != null) cartelInteraccion.SetActive(false);
        if (marcadorSalto != null) marcadorSalto.SetActive(false);
    }

    private void Update()
    {
        // La barra también avanza mientras la criatura salta, para que el salto no regale tiempo.
        if (!EnCombateActivo) return;

        if (barraQuema.CasasEncendidas >= casasMinimasParaMarear)
        {
            tiempoSobreUmbral += Time.deltaTime;

            // Si se llena en pleno salto, se marea apenas vuelva a su torre.
            if (Estado == EstadoCriatura.Patrullando && tiempoSobreUmbral >= tiempoParaMarear)
            {
                IniciarMareo();
            }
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
            && object.ReferenceEquals(interactuadorRolly.CercanoParaE, this);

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
        saltaHaciaRolly = perfil.saltaHaciaRolly;
        segundosEntreSaltos = perfil.segundosEntreSaltos;
        enfriamientoDelSalto = perfil.enfriamientoDelSalto;
        segundosParaReaccionar = perfil.segundosParaReaccionar;
        ActualizarRutinaDeSalto();
    }

    public void Interactuar(GameObject interactuador)
    {
        if (!PuedeInteractuar) return;

        if (rutinaActiva != null) StopCoroutine(rutinaActiva);
        Estado = EstadoCriatura.EnQuiz;
        cartelInteraccion.SetActive(false);

        AlIniciarQuiz?.Invoke();
    }

    // Lo llama el director del combate al terminar el quiz.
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
        if (rutinaSalto != null) StopCoroutine(rutinaSalto);

        Estado = EstadoCriatura.Derrotada;
        haAterrizado = false;

        // Provisorio: más adelante irá una animación de derrota.
        gameObject.SetActive(false);
    }

    private void IniciarMareo()
    {
        if (rutinaActiva != null) StopCoroutine(rutinaActiva);
        if (rutinaSalto != null)
        {
            StopCoroutine(rutinaSalto);
            rutinaSalto = null;
        }

        Estado = EstadoCriatura.Mareada;
        haAterrizado = false;
        marcadorObjetivo.SetActive(false);
        if (animacion != null) animacion.Marear();
        dibujo.color = colorMareada;
        barraQuema.PermitirEncendido(false);

        float segundosDePatrulla = Time.time - momentoInicioPatrulla;

        // Temporal, para ajustar la dificultad.
        Debug.Log($"Combate: la criatura se marea tras {segundosDePatrulla:F1} s de patrulla.");
        AlMarearse?.Invoke(segundosDePatrulla);

        rutinaActiva = StartCoroutine(RutinaMareo());
    }

    private IEnumerator RutinaMareo()
    {
        Vector3 abajo = new Vector3(transform.localPosition.x, alturaMareada, transform.localPosition.z);
        yield return DesplazarHacia(abajo, velocidadVertical);
        haAterrizado = true;

        float finDelMareo = Time.time + duracionMareo;
        while (Time.time < finDelMareo) yield return null;

        // Se acabó el mareo sin que Rolly interactuara.
        haAterrizado = false;
        yield return DesplazarHacia(DestinoDeVuelta(), velocidadVertical);
        AlRecuperarseSinInteraccion?.Invoke();
        VolverAPatrullar();
    }

    private IEnumerator RutinaRecuperacion()
    {
        haAterrizado = false;
        yield return DesplazarHacia(DestinoDeVuelta(), velocidadVertical);
        VolverAPatrullar();
    }

    // A su torre si es de las que no se mueven; si patrulla, sube desde donde está.
    private Vector3 DestinoDeVuelta()
    {
        float x = seMueve ? transform.localPosition.x : posicionTorre.x;
        return new Vector3(x, alturaNormal, posicionTorre.z);
    }

    private IEnumerator DesplazarHacia(Vector3 destinoLocal, float rapidez)
    {
        while ((transform.localPosition - destinoLocal).sqrMagnitude > 0.0001f)
        {
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, destinoLocal, rapidez * Time.deltaTime);
            yield return null;
        }
        transform.localPosition = destinoLocal;
    }

    private IEnumerator DesplazarHaciaMundo(Vector3 destino, float rapidez)
    {
        while ((transform.position - destino).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, destino, rapidez * Time.deltaTime);
            yield return null;
        }
        transform.position = destino;
    }

    private void VolverAPatrullar()
    {
        Estado = EstadoCriatura.Patrullando;
        tiempoSobreUmbral = 0f;
        momentoInicioPatrulla = Time.time;
        barraQuema.PermitirEncendido(true);
        RestaurarAspecto();

        rutinaActiva = StartCoroutine(RutinaPrincipal());
        ActualizarRutinaDeSalto();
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

    // ---- Salto de interrupción ----

    private void ActualizarRutinaDeSalto()
    {
        if (rutinaSalto != null)
        {
            StopCoroutine(rutinaSalto);
            rutinaSalto = null;
        }

        if (saltaHaciaRolly && Estado == EstadoCriatura.Patrullando && isActiveAndEnabled)
        {
            rutinaSalto = StartCoroutine(RutinaSalto());
        }
    }

    private IEnumerator RutinaSalto()
    {
        float momentoUltimoSalto = Time.time;
        float segundosEncendiendo = 0f;

        while (true)
        {
            // Espera el momento de saltar: cuando Rolly empieza a encender una casa,
            // o como respaldo si pasa demasiado tiempo sin saltar.
            bool saltar = false;
            while (!saltar)
            {
                float desdeElUltimoSalto = Time.time - momentoUltimoSalto;

                bool encendiendo = interactuadorRolly.TeclaFMantenida
                    && interactuadorRolly.CercanoParaF != null;
                segundosEncendiendo = encendiendo ? segundosEncendiendo + Time.deltaTime : 0f;

                bool reaccion = segundosParaReaccionar > 0f
                    && desdeElUltimoSalto >= enfriamientoDelSalto
                    && segundosEncendiendo >= segundosParaReaccionar;
                bool respaldo = desdeElUltimoSalto >= segundosEntreSaltos;

                saltar = reaccion || respaldo;
                if (!saltar) yield return null;
            }

            // Deja de disparar agua mientras salta.
            if (rutinaActiva != null) StopCoroutine(rutinaActiva);
            Estado = EstadoCriatura.Saltando;
            marcadorObjetivo.SetActive(false);
            if (animacion != null) animacion.Parada();

            // 1. Aviso: se fija dónde está Rolly y se marca el lugar.
            Vector3 destino = interactuadorRolly.transform.position;
            destino.z = transform.position.z;

            dibujo.color = colorAvisoSalto;
            marcadorSalto.transform.position = destino;
            marcadorSalto.transform.localScale = Vector3.one * (radioDeImpacto * 2f);
            marcadorSalto.SetActive(true);
            yield return new WaitForSeconds(tiempoAvisoSalto);

            // 2. Se lanza hacia ese lugar.
            yield return DesplazarHaciaMundo(destino, velocidadDeSalto);

            // 3. Impacto.
            marcadorSalto.SetActive(false);
            AplicarImpacto();
            dibujo.color = colorNormal;
            yield return new WaitForSeconds(tiempoRecuperacionSalto);

            // 4. Vuelve a su torre y retoma el ataque.
            yield return DesplazarHaciaMundo(PosicionDeLaTorreEnMundo(), velocidadDeSalto * 0.6f);
            Estado = EstadoCriatura.Patrullando;
            rutinaActiva = StartCoroutine(RutinaPrincipal());

            momentoUltimoSalto = Time.time;
            segundosEncendiendo = 0f;
        }
    }

    private void AplicarImpacto()
    {
        Vector2 posicionRolly = interactuadorRolly.transform.position;
        Vector2 posicionCriatura = transform.position;

        if (Vector2.Distance(posicionRolly, posicionCriatura) > radioDeImpacto) return;

        float sentido = posicionRolly.x >= posicionCriatura.x ? 1f : -1f;

        if (movimientoRolly != null)
        {
            movimientoRolly.Empujar(new Vector2(sentido * empujeHorizontal, empujeVertical), duracionDelEmpuje);
        }

        interactuadorRolly.Interrumpir(interrupcionDeEncendido);
    }

    private Vector3 PosicionDeLaTorreEnMundo()
    {
        Vector3 local = new Vector3(posicionTorre.x, alturaNormal, posicionTorre.z);
        return transform.parent != null ? transform.parent.TransformPoint(local) : local;
    }

    // ---- Movimiento y disparo ----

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
        if (animacion != null) animacion.Preparar(tiempoAviso, objetivo.transform.position.x);
    }

    private void Disparar(CasaQuemable objetivo)
    {
        RestaurarAspecto();

        ProyectilAgua proyectil = Instantiate(prefabProyectil, transform.position, Quaternion.identity, transform.parent);
        proyectil.Lanzar(objetivo);
        if (animacion != null) animacion.Disparar();
    }

    private void RestaurarAspecto()
    {
        dibujo.color = colorNormal;
        marcadorObjetivo.SetActive(false);
    }

    // Ayuda visual del editor: muestra dónde aterriza la criatura cuando se marea.
    private void OnDrawGizmosSelected()
    {
        Vector3 puntoLocal = new Vector3(transform.localPosition.x, alturaMareada, transform.localPosition.z);
        Vector3 puntoMundo = transform.parent != null ? transform.parent.TransformPoint(puntoLocal) : puntoLocal;

        Gizmos.color = colorMareada;
        Gizmos.DrawWireCube(puntoMundo, Vector3.one * 2f);
    }
}