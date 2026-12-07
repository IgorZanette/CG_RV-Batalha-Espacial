using UnityEngine;

// Usado pelos prefabs de explosão: o último quadro da animação dispara um
// Animation Event que chama DestroyGameObject() para remover a explosão.
public class Destroyer : MonoBehaviour
{
    void DestroyGameObject()
    {
        Destroy (gameObject);
    }
}
