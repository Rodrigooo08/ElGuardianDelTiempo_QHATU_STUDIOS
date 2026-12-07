using UnityEngine;

public class BarraAgotamientoBoss : MonoBehaviour
{
    [SerializeField] private CriaturaWazard criatura;
    [Tooltip("Hijo con el fondo y el relleno. Se oculta cuando no hay progreso.")]
    [SerializeField] private GameObject contenedor;
    [SerializeField] private Transform relleno;
    [SerializeField] private float ancho = 2f;
    [SerializeField] private float alto = 0.2f;

    private void Update()
    {
        float progreso = criatura.ProgresoAgotamiento;
        bool visible = progreso > 0f;

        if (contenedor.activeSelf != visible) contenedor.SetActive(visible);
        if (!visible) return;

        relleno.localScale = new Vector3(ancho * progreso, alto, 1f);
        relleno.localPosition = new Vector3(
            -ancho * 0.5f + ancho * progreso * 0.5f,
            relleno.localPosition.y,
            relleno.localPosition.z);
    }
}