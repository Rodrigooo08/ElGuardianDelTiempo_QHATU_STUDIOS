using System;
using System.Collections.Generic;
using UnityEngine;

public class GestorQuizBoss : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CriaturaWazard criatura;
    [SerializeField] private PanelQuizBossUI panel;

    [Header("Rolly (se congela durante el quiz)")]
    [SerializeField] private MovimientoRollyArena movimientoRolly;
    [SerializeField] private InteractuadorRolly interactuadorRolly;
    [SerializeField] private Rigidbody2D cuerpoRolly;

    [Header("Datos: una ronda de quiz por cada ronda del boss")]
    [SerializeField] private RondaQuizBoss[] rondas;

    private readonly List<PreguntaBoss> pendientes = new List<PreguntaBoss>();
    private PreguntaBoss preguntaActual;
    private int posicionCorrecta;
    private int totalDeLaTanda;
    private bool quizActivo;
    private bool esperandoContinuar;
    private readonly Dictionary<RondaQuizBoss, HashSet<int>> preguntasYaMostradas =
        new Dictionary<RondaQuizBoss, HashSet<int>>();

    public int IndiceRonda { get; private set; }
    // Cuántas veces se equivocó el jugador en el quiz actual.
    public int ErroresDelQuiz { get; private set; }
    public bool QuizActivo => quizActivo;
    // Lo escuchará DEV-006 (vida del jefe y rondas). Avisa el índice de la ronda que terminó.
    public event Action<int> AlTerminarQuiz;

    private void OnEnable()
    {
        if (!ReferenciasValidas()) return;

        IndiceRonda = 0;
        quizActivo = false;
        esperandoContinuar = false;
        preguntasYaMostradas.Clear();

        criatura.AlIniciarQuiz += IniciarQuiz;
        panel.AlElegirOpcion += ProcesarRespuesta;
        panel.AlContinuar += ProcesarContinuar;
    }

    private void OnDisable()
    {
        if (criatura != null) criatura.AlIniciarQuiz -= IniciarQuiz;

        if (panel != null)
        {
            panel.AlElegirOpcion -= ProcesarRespuesta;
            panel.AlContinuar -= ProcesarContinuar;
        }

        if (quizActivo)
        {
            // La arena se apagó con el quiz abierto: dejamos todo como estaba.
            quizActivo = false;
            panel.Ocultar();
            DescongelarRolly();
        }
    }

    // Para que DEV-006 elija la ronda del quiz.
    public void EstablecerRonda(int indice)
    {
        IndiceRonda = Mathf.Clamp(indice, 0, rondas.Length - 1);
    }

    private void IniciarQuiz()
    {
        if (quizActivo) return;

        RondaQuizBoss ronda = rondas[Mathf.Clamp(IndiceRonda, 0, rondas.Length - 1)];
        if (ronda == null || ronda.bancoDePreguntas == null || ronda.bancoDePreguntas.Length == 0)
        {
            Debug.LogError("GestorQuizBoss: la ronda de quiz no tiene preguntas cargadas.", this);
            criatura.TerminarQuiz();
            return;
        }

        if (!preguntasYaMostradas.TryGetValue(ronda, out HashSet<int> yaMostradas))
        {
            yaMostradas = new HashSet<int>();
            preguntasYaMostradas[ronda] = yaMostradas;
        }

        pendientes.Clear();
        foreach (int indice in ronda.SortearIndices(yaMostradas))
        {
            pendientes.Add(ronda.bancoDePreguntas[indice]);
        }
        totalDeLaTanda = pendientes.Count;

        quizActivo = true;
        ErroresDelQuiz = 0;
        esperandoContinuar = false;

        CongelarRolly();
        MostrarPreguntaActual();
    }

    private void MostrarPreguntaActual()
    {
        preguntaActual = pendientes[0];

        int cantidad = preguntaActual.opciones.Length;
        int[] orden = MezclarOrden(cantidad);

        string[] textos = new string[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            textos[i] = preguntaActual.opciones[orden[i]];
        }

        posicionCorrecta = Array.IndexOf(orden, preguntaActual.indiceCorrecta);

        int aciertos = totalDeLaTanda - pendientes.Count;
        panel.MostrarPregunta(preguntaActual.enunciado, textos, aciertos, totalDeLaTanda);
    }

    private void ProcesarRespuesta(int posicionElegida)
    {
        if (!quizActivo || esperandoContinuar) return;
        esperandoContinuar = true;

        pendientes.RemoveAt(0);

        if (posicionElegida == posicionCorrecta)
        {
            panel.MostrarResultado(true, posicionElegida, posicionCorrecta, "", "");
        }
        else
        {
            ErroresDelQuiz++;
            // Pasa al final de la fila para que vuelva a aparecer.
            pendientes.Add(preguntaActual);
            string respuestaCorrecta = preguntaActual.opciones[preguntaActual.indiceCorrecta];
            panel.MostrarResultado(false, posicionElegida, posicionCorrecta, respuestaCorrecta, preguntaActual.explicacion);
        }
    }

    private void ProcesarContinuar()
    {
        if (!quizActivo || !esperandoContinuar) return;
        esperandoContinuar = false;

        if (pendientes.Count == 0)
        {
            TerminarQuiz();
        }
        else
        {
            MostrarPreguntaActual();
        }
    }

    private void TerminarQuiz()
    {
        quizActivo = false;
        panel.Ocultar();
        DescongelarRolly();

        AlTerminarQuiz?.Invoke(IndiceRonda);

        
    }

    private void CongelarRolly()
    {
        movimientoRolly.enabled = false;
        interactuadorRolly.enabled = false;
        cuerpoRolly.linearVelocity = new Vector2(0f, cuerpoRolly.linearVelocity.y);
    }

    private void DescongelarRolly()
    {
        movimientoRolly.enabled = true;
        interactuadorRolly.enabled = true;
    }

    private static int[] MezclarOrden(int cantidad)
    {
        int[] orden = new int[cantidad];
        for (int i = 0; i < cantidad; i++) orden[i] = i;

        for (int i = cantidad - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int auxiliar = orden[i];
            orden[i] = orden[j];
            orden[j] = auxiliar;
        }
        return orden;
    }

    private bool ReferenciasValidas()
    {
        if (criatura == null || panel == null || movimientoRolly == null
            || interactuadorRolly == null || cuerpoRolly == null
            || rondas == null || rondas.Length == 0)
        {
            Debug.LogError("GestorQuizBoss: faltan referencias en el Inspector.", this);
            return false;
        }
        return true;
    }
}