using UnityEngine;

// Usado pelos prefabs de explosão: o último quadro da animação dispara um
// Animation Event que chama DestroyGameObject() para devolver a explosão ao pool.
public class Destroyer : MonoBehaviour
{
    void DestroyGameObject()
    {
        Pools.Despawn(gameObject);
    }
}
