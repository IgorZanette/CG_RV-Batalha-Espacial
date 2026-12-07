using UnityEngine;

// Fundo que rola e se repete. Com a câmera perspectiva, a camada fica em outro Z e
// é ampliada por depthScale; velocidade e altura são compensadas para manter o visual.
public class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private float moveSpeed;
    [SerializeField] private float manualHeight = 0f;
    [Tooltip("Fator de ampliação aplicado ao mover a camada para o fundo (1 = plano de jogo)")]
    [SerializeField] private float depthScale = 1f;

    private float backgroundImageHeight;
    private float startY;

    void Start()
    {
        Sprite sprite = GetComponent<SpriteRenderer>().sprite;
        backgroundImageHeight = sprite.texture.height / sprite.pixelsPerUnit;
        if (manualHeight > 0f) backgroundImageHeight = manualHeight;
        backgroundImageHeight *= depthScale;
        startY = 0f;
    }

    void Update()
    {
        transform.position += new Vector3(0f, moveSpeed * depthScale * Time.deltaTime, 0f);

        // Quando sair completamente da tela, reposiciona
        if (Mathf.Abs(transform.position.y - startY) - backgroundImageHeight > 0f)
        {
            var p = transform.position;
            transform.position = new Vector3(p.x, startY, p.z);
        }
    }
}
