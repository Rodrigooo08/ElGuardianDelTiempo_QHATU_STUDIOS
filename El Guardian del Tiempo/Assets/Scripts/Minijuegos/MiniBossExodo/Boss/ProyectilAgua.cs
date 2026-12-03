using UnityEngine;

public class ProyectilAgua : MonoBehaviour
{
    [SerializeField] private float velocidad = 10f;

    private CasaQuemable objetivo;

    public void Lanzar(CasaQuemable casaObjetivo)
    {
        objetivo = casaObjetivo;
    }

    private void Update()
    {
        if (objetivo == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 destino = objetivo.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);

        if ((transform.position - destino).sqrMagnitude < 0.01f)
        {
            objetivo.Apagar();
            Destroy(gameObject);
        }
    }

    private void OnDisable()
    {
        Destroy(gameObject);
    }
}