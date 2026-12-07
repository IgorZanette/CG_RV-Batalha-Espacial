using UnityEngine;

// Devolve o objeto ao pool depois de um tempo (explosões feitas com partículas).
public class AutoDespawn : MonoBehaviour
{
    [SerializeField] float lifetime = 1f;

    float timer;

    void OnEnable() => timer = lifetime;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f) Pools.Despawn(gameObject);
    }
}
