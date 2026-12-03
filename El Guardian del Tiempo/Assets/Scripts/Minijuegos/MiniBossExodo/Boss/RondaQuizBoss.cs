using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PreguntaBoss
{
    [TextArea(2, 4)] public string enunciado;
    public string[] opciones = new string[3];
    [Range(0, 2)] public int indiceCorrecta;
    [TextArea(2, 5)] public string explicacion;
}

[CreateAssetMenu(menuName = "Rolly/Boss Exodo/Ronda de quiz")]
public class RondaQuizBoss : ScriptableObject
{
    public string id;
    public int preguntasPorTanda = 3;
    public PreguntaBoss[] bancoDePreguntas;

    // Devuelve un grupo al azar del banco, sin repetir preguntas dentro del mismo grupo.
    public List<PreguntaBoss> SortearTanda()
    {
        List<PreguntaBoss> copia = new List<PreguntaBoss>(bancoDePreguntas);

        for (int i = copia.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            PreguntaBoss auxiliar = copia[i];
            copia[i] = copia[j];
            copia[j] = auxiliar;
        }

        int cantidad = Mathf.Min(preguntasPorTanda, copia.Count);
        return copia.GetRange(0, cantidad);
    }

    private void OnValidate()
    {
        if (bancoDePreguntas == null) return;

        for (int i = 0; i < bancoDePreguntas.Length; i++)
        {
            PreguntaBoss pregunta = bancoDePreguntas[i];
            if (pregunta.opciones == null || pregunta.opciones.Length != 3)
            {
                Debug.LogWarning($"RondaQuizBoss '{name}': la pregunta {i + 1} debe tener exactamente 3 opciones.", this);
            }
        }

        if (bancoDePreguntas.Length < preguntasPorTanda)
        {
            Debug.LogWarning($"RondaQuizBoss '{name}': hay menos preguntas ({bancoDePreguntas.Length}) que las pedidas por tanda ({preguntasPorTanda}).", this);
        }
    }
}