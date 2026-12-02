using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BarraQuemaUI : MonoBehaviour
{
    [SerializeField] private BarraQuema barraQuema;
    [SerializeField] private Slider barra;
    [SerializeField] private TMP_Text texto;

    private void OnEnable()
    {
        if (barraQuema == null) return;
        barraQuema.AlCambiarPorcentaje += Actualizar;
        Actualizar(barraQuema.Porcentaje);
    }

    private void OnDisable()
    {
        if (barraQuema != null) barraQuema.AlCambiarPorcentaje -= Actualizar;
    }

    private void Actualizar(float porcentaje)
    {
        if (barra != null) barra.value = porcentaje / 100f;
        if (texto != null) texto.text = "Quema: " + Mathf.RoundToInt(porcentaje) + "%";
    }
}