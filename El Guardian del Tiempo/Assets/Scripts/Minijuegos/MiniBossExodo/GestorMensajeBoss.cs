using System.Collections;
using UnityEngine;

public class GestorMensajesBoss : MonoBehaviour
{
    [Header("Paneles")]
    [SerializeField] private PanelMensajeBossUI panelTutorial;
    [SerializeField] private PanelMensajeBossUI panelDerrota;

    [Header("Referencias")]
    [SerializeField] private GestorArena gestorArena;
    [SerializeField] private MovimientoRollyArena movimientoRolly;
    [SerializeField] private InteractuadorRolly interactuadorRolly;
    [SerializeField] private Rigidbody2D cuerpoRolly;

    [Header("Tutorial (solo la primera vez)")]
    [SerializeField] private string tituloTutorial = "Que no se borre el sacrificio";
    [TextArea(5, 10)]
    [SerializeField]
    private string cuerpoTutorial =
        "Wazard quiere apagar el fuego del Éxodo Jujeño y borrar el sacrificio del pueblo.\n\n" +
        "- Mantené F cerca de una casa apagada para encenderla.\n" +
        "- Mantené el fuego alto y la criatura se agotará.\n" +
        "- Cuando se maree, acercate y apretá E para responder.";
    [SerializeField] private string textoBotonTutorial = "Empezar";

    [Header("Derrota")]
    [SerializeField] private string tituloDerrota = "Se apagó todo el fuego";
    [TextArea(3, 6)]
    [SerializeField]
    private string cuerpoDerrota =
        "Wazard logró apagar todas las casas. ¡Que no se pierda la memoria del pueblo!\n\nVolvé a intentarlo.";
    [SerializeField] private string textoBotonDerrota = "Reintentar";

    private float escalaDeTiempoPrevia = 1f;
    private bool mostrandoMensaje;

    private void OnEnable()
    {
        if (!ReferenciasValidas()) return;
        StartCoroutine(MostrarTutorialSiCorresponde());
    }

    private void OnDisable()
    {
        if (!mostrandoMensaje) return;

        // La arena se apagó con un mensaje abierto: dejamos todo como estaba.
        panelTutorial.Ocultar();
        panelDerrota.Ocultar();
        Descongelar();
    }

    public void MostrarDerrota()
    {
        if (mostrandoMensaje) return;

        Congelar();
        panelDerrota.Mostrar(tituloDerrota, cuerpoDerrota, textoBotonDerrota, AlConfirmarDerrota);
    }

    private IEnumerator MostrarTutorialSiCorresponde()
    {
        // Espera un cuadro para que todos los objetos de la arena terminen de activarse.
        yield return null;

        if (gestorArena.TutorialVisto) yield break;

        Congelar();
        panelTutorial.Mostrar(tituloTutorial, cuerpoTutorial, textoBotonTutorial, AlCerrarTutorial);
    }

    private void AlCerrarTutorial()
    {
        gestorArena.TutorialVisto = true;
        Descongelar();
    }

    private void AlConfirmarDerrota()
    {
        Descongelar();
        gestorArena.ReiniciarArena();
    }

    private void Congelar()
    {
        if (mostrandoMensaje) return;
        mostrandoMensaje = true;

        escalaDeTiempoPrevia = Time.timeScale;
        Time.timeScale = 0f;

        movimientoRolly.enabled = false;
        interactuadorRolly.enabled = false;
        cuerpoRolly.linearVelocity = new Vector2(0f, cuerpoRolly.linearVelocity.y);
    }

    private void Descongelar()
    {
        if (!mostrandoMensaje) return;
        mostrandoMensaje = false;

        Time.timeScale = escalaDeTiempoPrevia;

        movimientoRolly.enabled = true;
        interactuadorRolly.enabled = true;
    }

    private bool ReferenciasValidas()
    {
        if (panelTutorial == null || panelDerrota == null || gestorArena == null
            || movimientoRolly == null || interactuadorRolly == null || cuerpoRolly == null)
        {
            Debug.LogError("GestorMensajesBoss: faltan referencias en el Inspector.", this);
            return false;
        }
        return true;
    }
}