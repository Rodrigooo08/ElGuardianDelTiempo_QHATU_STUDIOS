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
    public List<int> SortearIndices(HashSet<int> yaMostradas)
    {
        List<int> noVistas = new List<int>();
        List<int> vistas = new List<int>();

        for (int i = 0; i < bancoDePreguntas.Length; i++)
        {
            if (yaMostradas.Contains(i)) vistas.Add(i);
            else noVistas.Add(i);
        }

        Mezclar(noVistas);
        Mezclar(vistas);

        int cantidad = Mathf.Min(preguntasPorTanda, bancoDePreguntas.Length);
        List<int> elegidas = new List<int>();

        for (int i = 0; i < noVistas.Count && elegidas.Count < cantidad; i++)
        {
            elegidas.Add(noVistas[i]);
        }

        if (elegidas.Count < cantidad)
        {
            // Ya se mostraron casi todas: empieza un ciclo nuevo y se completa con las vistas.
            yaMostradas.Clear();
            for (int i = 0; i < vistas.Count && elegidas.Count < cantidad; i++)
            {
                elegidas.Add(vistas[i]);
            }
        }

        foreach (int indice in elegidas)
        {
            yaMostradas.Add(indice);
        }

        return elegidas;
    }

    private static void Mezclar(List<int> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int auxiliar = lista[i];
            lista[i] = lista[j];
            lista[j] = auxiliar;
        }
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