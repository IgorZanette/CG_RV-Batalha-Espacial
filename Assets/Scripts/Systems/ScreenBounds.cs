using UnityEngine;

// Limites visíveis de um plano Z, para câmera ortográfica ou perspectiva sem inclinação.
// Com câmera perspectiva, ViewportToWorldPoint(new Vector2(...)) usa distância zero
// e devolve a posição da própria câmera; por isso todo limite de tela passa por aqui.
public static class ScreenBounds
{
    static Camera cam;
    static int cachedFrame = -1;
    static Rect cachedPlay;

    public static Camera Camera
    {
        get
        {
            if (cam == null) cam = Camera.main; // não use ??= com objetos Unity (null "falso")
            return cam;
        }
    }

    // Limites do plano de jogo (z = 0), calculados uma vez por frame.
    public static Rect Get()
    {
        if (cachedFrame != Time.frameCount)
        {
            cachedPlay = Get(0f);
            cachedFrame = Time.frameCount;
        }
        return cachedPlay;
    }

    public static Rect Get(float planeZ)
    {
        var c = Camera;
        if (c == null) return new Rect(-5.7f, -3.2f, 11.4f, 6.4f);
        float dist = planeZ - c.transform.position.z;
        Vector3 min = c.ViewportToWorldPoint(new Vector3(0f, 0f, dist));
        Vector3 max = c.ViewportToWorldPoint(new Vector3(1f, 1f, dist));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    public static bool IsBelow(Vector3 pos, float margin = 0.5f) => pos.y < Get().yMin - margin;

    public static bool IsOutside(Vector3 pos, float margin = 0.5f)
    {
        var b = Get();
        return pos.x < b.xMin - margin || pos.x > b.xMax + margin || pos.y < b.yMin - margin || pos.y > b.yMax + margin;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cam = null;
        cachedFrame = -1;
    }
}
