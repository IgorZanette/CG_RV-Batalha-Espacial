using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Objetos que precisam resetar estado ao sair do pool.
public interface IPoolable
{
    void OnSpawned();
    void OnDespawned();
}

// Object pooling: em vez de Instantiate/Destroy a cada tiro, inimigo ou explosão,
// pede-se um objeto ao pool (Spawn) e devolve-se quando ele sai de cena (Despawn).
public static class Pools
{
    static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    static readonly HashSet<GameObject> active = new HashSet<GameObject>();
    static readonly List<IPoolable> poolableBuffer = new List<IPoolable>();
    static Transform root;

    public static int ActiveCount => active.Count;

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;
        EnsureRoot();

        if (!pools.TryGetValue(prefab, out var pool))
        {
            pool = CreatePool(prefab);
            pools[prefab] = pool;
        }

        var go = pool.Get();
        var po = go.GetComponent<PooledObject>();
        po.inPool = false;
        go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = po.BaseScale; // estado limpo: sem herdar escala da vida anterior
        go.SetActive(true);
        active.Add(go);

        go.GetComponentsInChildren(true, poolableBuffer);
        foreach (var p in poolableBuffer) p.OnSpawned();
        return go;
    }

    public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        if (prefab == null) return null;
        var go = Spawn(prefab.gameObject, position, rotation);
        return go != null ? go.GetComponent<T>() : null;
    }

    public static void Despawn(GameObject go)
    {
        if (go == null) return;
        var po = go.GetComponent<PooledObject>();
        if (po == null || po.prefab == null || !pools.TryGetValue(po.prefab, out var pool))
        {
            Object.Destroy(go); // não veio do pool
            return;
        }
        if (po.inPool) return; // evita devolver o mesmo objeto duas vezes

        po.inPool = true;
        active.Remove(go);
        go.GetComponentsInChildren(true, poolableBuffer);
        foreach (var p in poolableBuffer) p.OnDespawned();
        pool.Release(go);
    }

    // Devolve todos os objetos ativos (fim de partida, volta ao menu).
    public static void DespawnAll()
    {
        var copy = new List<GameObject>(active);
        foreach (var go in copy)
        {
            if (go == null) active.Remove(go);
            else Despawn(go);
        }
        active.Clear();
    }

    static ObjectPool<GameObject> CreatePool(GameObject prefab)
    {
        return new ObjectPool<GameObject>(
            createFunc: () =>
            {
                var go = Object.Instantiate(prefab, root);
                go.name = prefab.name;
                go.SetActive(false);
                var po = go.GetComponent<PooledObject>();
                if (po == null) po = go.AddComponent<PooledObject>();
                po.prefab = prefab;
                po.BaseScale = prefab.transform.localScale;
                return go;
            },
            actionOnGet: null,
            actionOnRelease: go => go.SetActive(false),
            actionOnDestroy: go => { if (go != null) Object.Destroy(go); },
            collectionCheck: false,
            defaultCapacity: 16,
            maxSize: 256);
    }

    static void EnsureRoot()
    {
        if (root != null) return;
        // A cena foi recarregada: os objetos antigos foram destruídos junto com ela
        pools.Clear();
        active.Clear();
        root = new GameObject("[Pools]").transform;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pools.Clear();
        active.Clear();
        root = null;
    }
}
