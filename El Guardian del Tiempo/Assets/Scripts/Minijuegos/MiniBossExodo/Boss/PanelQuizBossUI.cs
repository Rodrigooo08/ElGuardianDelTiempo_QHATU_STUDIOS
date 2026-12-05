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

    [Header("Colores de resultado")]
    [SerializeField] private Color colorCorrecta = new Color(0.6f, 0.9f, 0.6f);
    [SerializeField] private Color colorIncorrecta = new Color(0.95f, 0.55f, 0.55f);

    private Color[] coloresOriginales;

    public event Action<int> AlElegirOpcion;
    public event Action AlContinuar;

    private void Awake()
    {
        if (!ReferenciasValidas()) return;

        coloresOriginales = new Color[botonesOpciones.Length];

        for (int i = 0; i < botonesOpciones.Length; i++)
        {
            Button boton = botonesOpciones[i];
            coloresOriginales[i] = boton.targetGraphic.color;

            // Al deshabilitarse, que el botón no se vea transparente: los colores los controlamos nosotros.
            ColorBlock colores = boton.colors;
            colores.disabledColor = Color.white;
            boton.colors = colores;

            int posicion = i;
            boton.onClick.AddListener(() => AlElegirOpcion?.Invoke(posicion));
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
                botonesOpciones[i].targetGraphic.color = coloresOriginales[i];
            }
        }

        Seleccionar(botonesOpciones[0]);
    }

    public void MostrarResultado(bool acerto, int posicionElegida, int posicionCorrecta, string respuestaCorrecta, string explicacion)
    {
        for (int i = 0; i < botonesOpciones.Length; i++)
        {
            Button boton = botonesOpciones[i];
            boton.interactable = false;

            if (i == posicionCorrecta)
            {
                boton.targetGraphic.color = colorCorrecta;
                textosOpciones[i].text += "  [Correcta]";
            }
            else if (i == posicionElegida)
            {
                boton.targetGraphic.color = colorIncorrecta;
                textosOpciones[i].text += "  [Tu respuesta]";
            }
            else
            {
                boton.targetGraphic.color = Atenuar(coloresOriginales[i]);
            }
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

    private static Color Atenuar(Color color)
    {
        return new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, color.a);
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

        foreach (Button boton in botonesOpciones)
        {
            if (boton == null || boton.targetGraphic == null)
            {
                Debug.LogError("PanelQuizBossUI: cada botón de opción necesita un Target Graphic (su Image).", this);
                return false;
            }
        }

        return true;
    }
}