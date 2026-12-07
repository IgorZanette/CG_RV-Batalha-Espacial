using UnityEngine;

// O movimento vem do Rigidbody2D (velocidade definida em PlayerControl.ShootBullet);
// este script só remove o tiro ao sair da tela ou ao acertar algo.
public class PlayerBullet : MonoBehaviour
{
    void Update()
    {
        // Destroi se sair da tela
        Vector2 screenPos = Camera.main.WorldToViewportPoint(transform.position);
        if (screenPos.x < 0 || screenPos.x > 1 || screenPos.y < 0 || screenPos.y > 1)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("EnemyShipTag") || col.CompareTag("AsteroidEntityTag"))
        {
            Destroy(gameObject);
        }
    }
}
