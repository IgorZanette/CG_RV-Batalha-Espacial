using UnityEngine;

// Planetas e estrelas decorativos que descem devagar ao fundo.
public class CelestialBody : MonoBehaviour
{
    [Header("Velocidade de descida")]
    public float speed = 2f;

    SpriteRenderer sr;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        transform.position += Vector3.down * speed * Time.deltaTime;

        // Limite inferior no plano Z deste objeto (ele pode estar ao fundo, com câmera perspectiva)
        float minY = ScreenBounds.Get(transform.position.z).yMin;
        float extent = sr != null ? sr.bounds.extents.y : 0f;
        if (transform.position.y < minY - extent) Destroy(gameObject);
    }
}
