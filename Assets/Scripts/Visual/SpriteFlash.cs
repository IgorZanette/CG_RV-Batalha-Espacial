using UnityEngine;

// Flash branco ao ser atingido: uma cópia do sprite, desenhada por cima com um
// material que pinta tudo de branco. Mantém a iluminação 2D do sprite original.
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlash : MonoBehaviour, IPoolable
{
    [SerializeField] Material flashMaterial;
    [SerializeField] float duration = 0.08f;

    SpriteRenderer source;
    SpriteRenderer overlay;
    float timeLeft;

    void Awake()
    {
        source = GetComponent<SpriteRenderer>();
        if (flashMaterial == null) flashMaterial = Resources.Load<Material>("Materials/SpriteFlash");
    }

    public void Flash()
    {
        if (AccessibilitySettings.ReduceFlashing || flashMaterial == null) return;
        EnsureOverlay();
        overlay.sprite = source.sprite;
        overlay.flipX = source.flipX;
        overlay.flipY = source.flipY;
        overlay.enabled = true;
        timeLeft = duration;
    }

    void EnsureOverlay()
    {
        if (overlay != null) return;
        var go = new GameObject("Flash");
        go.transform.SetParent(transform, false);
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sharedMaterial = flashMaterial;
        overlay.sortingLayerID = source.sortingLayerID;
        overlay.sortingOrder = source.sortingOrder + 1;
        overlay.enabled = false;
    }

    void Update()
    {
        if (timeLeft <= 0f) return;
        timeLeft -= Time.unscaledDeltaTime; // o flash aparece também durante o hit-stop
        if (timeLeft <= 0f && overlay != null) overlay.enabled = false;
    }

    public void OnSpawned()
    {
        timeLeft = 0f;
        if (overlay != null) overlay.enabled = false;
    }

    public void OnDespawned() { }
}
