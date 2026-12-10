using UnityEngine;

public class GestorCombateBoss : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CriaturaWazard criatura;
    [SerializeField] private BarraQuema barraQuema;
    [SerializeField] private GestorQuizBoss gestorQuiz;
    [SerializeField] private GestorArena gestorArena;
    [Tooltip("Opcional: si está, muestra la pantalla de derrota. Si no, reinicia directo.")]
    [SerializeField] private GestorMensajesBoss mensajes;
    [SerializeField] private GameObject portalFinal;
    [Tooltip("El cubo del nivel que lleva a la arena. Se desactiva al ganar.")]
    [SerializeField] private GameObject entradaArenaNivel;

    [Header("Vida")]
    [SerializeField] private int vidaTotal = 3;

    [Header("Derrota")]
    [Tooltip("Si todas las casas se apagan, se espera este tiempo y se muestra la derrota.")]
    [SerializeField] private float esperaAntesDeReiniciar = 1f;

    [Header("Perfil de cada ronda (una fila por ronda)")]
    [SerializeField]
    private PerfilRondaBoss[] perfiles =
    {
        new PerfilRondaBoss
        {
            nombre = "Ronda 1: torre fija",
            movimiento = TipoMovimientoCriatura.Fija,
            velocidad = 0f,
            tiempoPrimerDisparo = 1.5f,
            descanso = 2.5f,
            tiempoAviso = 0.9f,
            disparosPorRafaga = 1,
            pausaEntreDisparos = 0.5f,
            casasMinimasParaMarear = 7,
            segundosParaMarear = 8f,
            saltaHaciaRolly = false
        },
        new PerfilRondaBoss
        {
            nombre = "Ronda 2: patrulla",
            movimiento = TipoMovimientoCriatura.Patrulla,
            velocidad = 3.5f,
            tiempoPrimerDisparo = 1.5f,
            descanso = 2.6f,
            tiempoAviso = 0.8f,
            disparosPorRafaga = 1,
            pausaEntreDisparos = 0.5f,
            casasMinimasParaMarear = 7,
            segundosParaMarear = 11f,
            saltaHaciaRolly = false
        },
        new PerfilRondaBoss
        {
            nombre = "Ronda 3: torre y salto",
            movimiento = TipoMovimientoCriatura.Fija,
            velocidad = 0f,
            tiempoPrimerDisparo = 1.5f,
            descanso = 2.6f,
            tiempoAviso = 0.8f,
            disparosPorRafaga = 1,
            pausaEntreDisparos = 0.5f,
            casasMinimasParaMarear = 7,
            segundosParaMarear = 13f,
            saltaHaciaRolly = true,
            segundosEntreSaltos = 10f,
            enfriamientoDelSalto = 4.5f,
            segundosParaReaccionar = 0.15f
        }
    };

    [Header("Presión extra (errores en el quiz o mareos ignorados)")]
    [SerializeField] private float presionExtraMaxima = 3f;
    [SerializeField] private float presionPorQuizConError = 1f;
    [SerializeField] private float presionPorMareoIgnorado = 0.5f;

    [Header("Cuánto cambia cada punto de presión")]
    [SerializeField] private float reduccionDescansoPorPresion = 0.3f;
    [SerializeField] private float descansoMinimo = 1.4f;
    [SerializeField] private float aumentoVelocidadPorPresion = 0.4f;
    [SerializeField] private float velocidadMaxima = 5f;
    [SerializeField] private float reduccionSaltoPorPresion = 0.5f;
    [SerializeField] private float segundosMinimosEntreSaltos = 6f;
    [SerializeField] private float enfriamientoMinimoDelSalto = 3f;

    [Header("Dificultad adaptativa (según cómo juega el jugador)")]
    [Tooltip("Cuánto sube o baja la presión en cada ronda.")]
    [SerializeField] private float ajusteAdaptativo = 0.5f;
    [Tooltip("Si se marea con este margen (en segundos) sobre el mínimo, el jugador va muy bien y sube la presión.")]
    [SerializeField] private float margenJugadorExperto = 1f;
    [Tooltip("Si tardó más que esta proporción del tiempo objetivo, le cuesta y baja la presión.")]
    [SerializeField] private float proporcionJugadorEnApuros = 0.75f;
    [SerializeField] private float ajusteAdaptativoMinimo = -1f;
    [SerializeField] private float ajusteAdaptativoMaximo = 2f;

    private int rondaActual;
    private float presionExtra;
    private float presionAdaptativa;
    private bool jefeDerrotado;
    private float momentoReinicio = -1f;

    public int VidaTotal => vidaTotal;
    public int VidaRestante { get; private set; }

    private void OnEnable()
    {
        if (!ReferenciasValidas()) return;

        VidaRestante = vidaTotal;
        rondaActual = 0;
        presionExtra = 0f;
        presionAdaptativa = 0f;
        jefeDerrotado = false;
        momentoReinicio = -1f;

        portalFinal.SetActive(false);
        criatura.gameObject.SetActive(true);
        gestorQuiz.EstablecerRonda(0);
        AplicarDificultad();

        gestorQuiz.AlTerminarQuiz += AlTerminarElQuiz;
        criatura.AlRecuperarseSinInteraccion += AlIgnorarElMareo;
        criatura.AlMarearse += AlMarearseLaCriatura;
    }

    private void OnDisable()
    {
        if (gestorQuiz != null) gestorQuiz.AlTerminarQuiz -= AlTerminarElQuiz;

        if (criatura != null)
        {
            criatura.AlRecuperarseSinInteraccion -= AlIgnorarElMareo;
            criatura.AlMarearse -= AlMarearseLaCriatura;
        }

        // Rolly salió de la arena después de ganar: no se puede volver a pelear.
        if (jefeDerrotado && entradaArenaNivel != null)
        {
            entradaArenaNivel.SetActive(false);
        }
    }

    private void Update()
    {
        if (jefeDerrotado || !criatura.EnCombateActivo || barraQuema.TotalCasas == 0)
        {
            momentoReinicio = -1f;
            return;
        }

        // Si queda algo de fuego, todavía no es derrota.
        if (barraQuema.CasasEncendidas > 0)
        {
            momentoReinicio = -1f;
            return;
        }

        if (momentoReinicio < 0f)
        {
            momentoReinicio = Time.time + esperaAntesDeReiniciar;
            return;
        }

        if (Time.time >= momentoReinicio)
        {
            momentoReinicio = -1f;
            Debug.Log("Combate: se apagó todo el fuego.");

            if (mensajes != null) mensajes.MostrarDerrota();
            else gestorArena.ReiniciarArena();
        }
    }

    private void AlTerminarElQuiz(int indiceRonda)
    {
        VidaRestante = Mathf.Max(0, VidaRestante - 1);

        if (gestorQuiz.ErroresDelQuiz > 0)
        {
            SumarPresion(presionPorQuizConError);
        }

        if (VidaRestante <= 0)
        {
            DerrotarJefe();
            return;
        }

        rondaActual = vidaTotal - VidaRestante;
        gestorQuiz.EstablecerRonda(rondaActual);
        AplicarDificultad();

        // Reinicia las casas y la criatura vuelve a atacar.
        criatura.TerminarQuiz();
    }

    private void AlIgnorarElMareo()
    {
        SumarPresion(presionPorMareoIgnorado);
        AplicarDificultad();
    }

    // Compara el tiempo que tardó el jugador con el objetivo de la ronda y ajusta la presión de las siguientes.
    private void AlMarearseLaCriatura(float segundosDePatrulla)
    {
        PerfilRondaBoss perfil = perfiles[Mathf.Clamp(rondaActual, 0, perfiles.Length - 1)];
        float exceso = segundosDePatrulla - perfil.segundosParaMarear;

        if (exceso <= margenJugadorExperto)
        {
            presionAdaptativa += ajusteAdaptativo;
        }
        else if (exceso >= perfil.segundosParaMarear * proporcionJugadorEnApuros)
        {
            presionAdaptativa -= ajusteAdaptativo;
        }

        presionAdaptativa = Mathf.Clamp(presionAdaptativa, ajusteAdaptativoMinimo, ajusteAdaptativoMaximo);

        // Temporal, para ajustar.
        Debug.Log($"Combate: exceso de {exceso:F1} s sobre el objetivo | presión adaptativa ahora {presionAdaptativa:F1}");
    }

    private void SumarPresion(float cantidad)
    {
        presionExtra = Mathf.Min(presionExtra + cantidad, presionExtraMaxima);
    }

    private void AplicarDificultad()
    {
        int indice = Mathf.Clamp(rondaActual, 0, perfiles.Length - 1);
        PerfilRondaBoss perfil = perfiles[indice].Copiar();

        float presion = Mathf.Clamp(presionExtra + presionAdaptativa, ajusteAdaptativoMinimo, presionExtraMaxima);

        perfil.descanso = Mathf.Max(descansoMinimo, perfil.descanso - reduccionDescansoPorPresion * presion);

        if (perfil.movimiento == TipoMovimientoCriatura.Patrulla)
        {
            perfil.velocidad = Mathf.Min(velocidadMaxima, perfil.velocidad + aumentoVelocidadPorPresion * presion);
        }

        if (perfil.saltaHaciaRolly)
        {
            perfil.segundosEntreSaltos = Mathf.Max(
                segundosMinimosEntreSaltos,
                perfil.segundosEntreSaltos - reduccionSaltoPorPresion * presion);

            perfil.enfriamientoDelSalto = Mathf.Max(
                enfriamientoMinimoDelSalto,
                perfil.enfriamientoDelSalto - reduccionSaltoPorPresion * presion);
        }

        criatura.AplicarPerfil(perfil);

        // Temporal, para ajustar: borrarlo cuando la dificultad esté a gusto.
        Debug.Log($"Combate: {perfil.nombre} | presión total {presion:F1} | descanso {perfil.descanso:F2} s | velocidad {perfil.velocidad:F1} | salta: {perfil.saltaHaciaRolly} (enfriamiento {perfil.enfriamientoDelSalto:F1} s, respaldo {perfil.segundosEntreSaltos:F1} s) | mínimo {perfil.casasMinimasParaMarear} casas durante {perfil.segundosParaMarear:F0} s");
    }

    private void DerrotarJefe()
    {
        jefeDerrotado = true;
        criatura.Derrotar();
        portalFinal.SetActive(true);
    }

    private bool ReferenciasValidas()
    {
        if (criatura == null || barraQuema == null || gestorQuiz == null || gestorArena == null
            || portalFinal == null || entradaArenaNivel == null)
        {
            Debug.LogError("GestorCombateBoss: faltan referencias en el Inspector.", this);
            return false;
        }

        if (perfiles == null || perfiles.Length < vidaTotal)
        {
            Debug.LogError("GestorCombateBoss: hace falta un perfil por cada ronda (uno por punto de vida).", this);
            return false;
        }

        foreach (PerfilRondaBoss perfil in perfiles)
        {
            if (perfil == null)
            {
                Debug.LogError("GestorCombateBoss: hay un perfil vacío en la tabla.", this);
                return false;
            }
        }

        return true;
    }
}