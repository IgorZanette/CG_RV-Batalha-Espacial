using UnityEngine;

// Marca um objeto criado pelo pool e guarda de qual prefab ele veio.
public class PooledObject : MonoBehaviour
{
    internal GameObject prefab;
    internal bool inPool;
    public Vector3 BaseScale { get; internal set; } = Vector3.one;
}
