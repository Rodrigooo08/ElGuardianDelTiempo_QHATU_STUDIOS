using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PanelQuizBossUI : MonoBehaviour
{
    [Header("Contenedor (un hijo, NO este mismo objeto)")]
    [SerializeField] private GameObject contenedor;

    [Header("Textos")]
    [SerializeField] private TMP_Text textoProgreso;
    [SerializeField] private TMP_Text textoEnunciado;

    [Header("Opciones (3)")]
    [SerializeField] private Button[] botonesOpciones;
    [SerializeField] private TMP_Text[] textosOpciones;

    [Header("Resultado")]
    [SerializeField] private GameObject zonaResultado;
    [SerializeField] private TMP_Text textoResultado;
    [SerializeField] private TMP_Text textoExplicacion;
    [SerializeField] private Button botonContinuar;

    public event Action<int> AlElegirOpcion;
    public event Action AlContinuar;

    private void Awake()
    {
        if (!ReferenciasValidas()) return;

        for (int i = 0; i < botonesOpciones.Length; i++)
        {
            int posicion = i;
            botonesOpciones[i].onClick.AddListener(() => AlElegirOpcion?.Invoke(posicion));
        }

        botonContinuar.onClick.AddListener(() => AlContinuar?.Invoke());
        contenedor.SetActive(false);
    }

    public void MostrarPregunta(string enunciado, string[] opciones, int aciertos, int total)
    {
        contenedor.SetActive(true);
        zonaResultado.SetActive(false);

        textoProgreso.text = "Aciertos: " + aciertos + " / " + total;
        textoEnunciado.text = enunciado;

        for (int i = 0; i < botonesOpciones.Length; i++)
        {
            bool existe = i < opciones.Length;
            botonesOpciones[i].gameObject.SetActive(existe);

            if (existe)
            {
                textosOpciones[i].text = opciones[i];
                botonesOpciones[i].interactable = true;
            }
        }

        Seleccionar(botonesOpciones[0]);
    }

    public void MostrarResultado(bool acerto, string respuestaCorrecta, string explicacion)
    {
        foreach (Button boton in botonesOpciones)
        {
            boton.interactable = false;
        }

        zonaResultado.SetActive(true);

        if (acerto)
        {
            textoResultado.text = "¡Correcto!";
            textoExplicacion.gameObject.SetActive(false);
        }
        else
        {
            textoResultado.text = "No es esa. La respuesta correcta es: " + respuestaCorrecta;
            textoExplicacion.text = explicacion;
            textoExplicacion.gameObject.SetActive(true);
        }

        Seleccionar(botonContinuar);
    }

    public void Ocultar()
    {
        contenedor.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Seleccionar(Button boton)
    {
        if (EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(boton.gameObject);
    }

    private bool ReferenciasValidas()
    {
        if (contenedor == null || textoProgreso == null || textoEnunciado == null
            || botonesOpciones == null || botonesOpciones.Length != 3
            || textosOpciones == null || textosOpciones.Length != 3
            || zonaResultado == null || textoResultado == null
            || textoExplicacion == null || botonContinuar == null)
        {
            Debug.LogError("PanelQuizBossUI: faltan referencias en el Inspector (se esperan 3 botones y 3 textos de opciones).", this);
            return false;
        }
        return true;
    }
}