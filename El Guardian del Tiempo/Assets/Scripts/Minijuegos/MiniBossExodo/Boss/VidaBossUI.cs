using UnityEngine;

public class VidaBossUI : MonoBehaviour
{
    [SerializeField] private GestorCombateBoss combate;
    [Tooltip("Un relleno por cada punto de vida. Se apagan al perder vida.")]
    [SerializeField] private GameObject[] rellenos;

    private int ultimaVidaMostrada = -1;

    private void OnEnable()
    {
        ultimaVidaMostrada = -1;
    }

    private void Update()
    {
        if (combate == null || combate.VidaRestante == ultimaVidaMostrada) return;

        ultimaVidaMostrada = combate.VidaRestante;

        for (int i = 0; i < rellenos.Length; i++)
        {
            rellenos[i].SetActive(i < ultimaVidaMostrada);
        }
    }
}