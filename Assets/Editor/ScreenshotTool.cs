using System.IO;
using UnityEditor;
using UnityEngine;

// Captura a câmera principal junto com a UI (útil para revisar o layout sem abrir o Game view).
public static class ScreenshotTool
{
    public static string Capture(string path, int width = 1280, int height = 720)
    {
        var cam = Camera.main;
        var canvasGo = GameObject.Find("Canvas");
        var canvas = canvasGo != null ? canvasGo.GetComponent<Canvas>() : null;
        RenderMode oldMode = RenderMode.ScreenSpaceOverlay;
        string oldLayer = null;
        int oldOrder = 0;
        if (canvas != null)
        {
            oldMode = canvas.renderMode;
            oldLayer = canvas.sortingLayerName;
            oldOrder = canvas.sortingOrder;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingLayerName = "Effects";
            canvas.sortingOrder = 1000;
        }

        var rt = new RenderTexture(width, height, 24);
        var oldTarget = cam.targetTexture;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = oldTarget;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);

        if (canvas != null)
        {
            canvas.renderMode = oldMode;
            canvas.worldCamera = null;
            canvas.sortingLayerName = oldLayer;
            canvas.sortingOrder = oldOrder;
        }
        return path;
    }
}
