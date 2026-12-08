using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PanelMensajeBossUI : MonoBehaviour
{
    [Header("Contenedor (un hijo, NO este mismo objeto)")]
    [SerializeField] private GameObject contenedor;

    [Header("Textos y botón")]
    [SerializeField] private TMP_Text textoTitulo;
    [SerializeField] private TMP_Text textoCuerpo;
    [SerializeField] private Button boton;
    [SerializeField] private TMP_Text textoBoton;

    private Action alConfirmar;

    private void Awake()
    {
        if (!ReferenciasValidas()) return;

        boton.onClick.AddListener(Confirmar);
        contenedor.SetActive(false);
    }

    public void Mostrar(string titulo, string cuerpo, string textoDelBoton, Action alConfirmarAccion)
    {
        textoTitulo.text = titulo;
        textoCuerpo.text = cuerpo;
        textoBoton.text = textoDelBoton;
        alConfirmar = alConfirmarAccion;

        contenedor.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(boton.gameObject);
        }
    }

    public void Ocultar()
    {
        contenedor.SetActive(false);
        alConfirmar = null;

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Confirmar()
    {
        Action accion = alConfirmar;
        Ocultar();
        accion?.Invoke();
    }

    private bool ReferenciasValidas()
    {
        if (contenedor == null || textoTitulo == null || textoCuerpo == null
            || boton == null || textoBoton == null)
        {
            Debug.LogError("PanelMensajeBossUI: faltan referencias en el Inspector.", this);
            return false;
        }
        return true;
    }
}