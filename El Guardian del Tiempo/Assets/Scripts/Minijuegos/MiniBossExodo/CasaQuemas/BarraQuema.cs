using System;
using System.Collections.Generic;
using UnityEngine;

public class BarraQuema : MonoBehaviour
{
    [SerializeField] private CasaQuemable[] casas;

    // Porcentaje de 0 a 100.
    public float Porcentaje { get; private set; }
    public int CasasEncendidas { get; private set; }
    public int TotalCasas => casas != null ? casas.Length : 0;

    public IReadOnlyList<CasaQuemable> Casas => casas;

    public event Action<float> AlCambiarPorcentaje;

    private void OnEnable()
    {
        if (casas == null || casas.Length == 0)
        {
            Debug.LogError("BarraQuema: no hay casas asignadas en el Inspector.", this);
            return;
        }

        foreach (CasaQuemable casa in casas)
        {
            casa.AlCambiarEstado += AlCambiarEstadoDeCasa;
        }

        ReiniciarCasas();
    }

    private void OnDisable()
    {
        if (casas == null) return;

        foreach (CasaQuemable casa in casas)
        {
            if (casa != null) casa.AlCambiarEstado -= AlCambiarEstadoDeCasa;
        }
    }

    public void ReiniciarCasas()
    {
        foreach (CasaQuemable casa in casas)
        {
            casa.ReiniciarEncendida();
        }
        Recalcular();
    }

    private void AlCambiarEstadoDeCasa(CasaQuemable casa)
    {
        Recalcular();
    }

    private void Recalcular()
    {
        int encendidas = 0;
        foreach (CasaQuemable casa in casas)
        {
            if (casa.EstaEncendida) encendidas++;
        }
        CasasEncendidas = encendidas;
        Porcentaje = 100f * encendidas / casas.Length;
        AlCambiarPorcentaje?.Invoke(Porcentaje);
    }

    // Simula a la criatura para probar sin ella: clic derecho en el componente, mientras corre el juego.
    [ContextMenu("Probar: apagar una casa al azar")]
    private void ApagarUnaCasaAlAzar()
    {
        List<CasaQuemable> encendidas = new List<CasaQuemable>();
        foreach (CasaQuemable casa in casas)
        {
            if (casa.EstaEncendida) encendidas.Add(casa);
        }

        if (encendidas.Count == 0) return;
        encendidas[UnityEngine.Random.Range(0, encendidas.Count)].Apagar();
    }
    // Mientras la criatura está mareada no se pueden encender casas.
    public void PermitirEncendido(bool permitido)
    {
        foreach (CasaQuemable casa in casas)
        {
            casa.EncendidoPermitido = permitido;
        }
    }
}