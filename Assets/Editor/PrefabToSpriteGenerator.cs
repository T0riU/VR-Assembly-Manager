#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class PrefabToSpriteRenderer
{
    [MenuItem("Tools/Render Sprite From Prefab (HQ)")]
    static void RenderSelectedPrefab()
    {
        var prefab = Selection.activeObject as GameObject;

        if (prefab == null)
        {
            Debug.LogError("Select a prefab!");
            return;
        }

        Render(prefab);
    }

    public static void Render(GameObject prefab)
    {
        // --- SCENE SETUP ---
        var tempGO = Object.Instantiate(prefab);
        tempGO.transform.position = Vector3.zero;
        tempGO.transform.rotation = Quaternion.identity;

        // --- BOUNDS ---
        var bounds = CalculateBounds(tempGO);

        // --- CAMERA ---
        var camGO = new GameObject("PreviewCamera");
        var cam = camGO.AddComponent<Camera>();
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.orthographic = false;

        float size = bounds.extents.magnitude;
        cam.transform.position = bounds.center + new Vector3(1, 1, -2) * size;
        cam.transform.LookAt(bounds.center);

        // --- LIGHT ---
        var lightGO = new GameObject("PreviewLight");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(50, 30, 0);

        // --- RENDER TEXTURE ---
        int res = 512;
        RenderTexture rt = new RenderTexture(res, res, 24);
        cam.targetTexture = rt;

        // --- RENDER ---
        cam.Render();

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
        tex.Apply();

        // --- SAVE ---
        string path = AssetDatabase.GetAssetPath(prefab);
        string folder = Path.GetDirectoryName(path);
        string filePath = Path.Combine(folder, prefab.name + "_icon.png");

        File.WriteAllBytes(filePath, tex.EncodeToPNG());

        AssetDatabase.Refresh();

        // --- IMPORT AS SPRITE ---
        var importer = (TextureImporter)AssetImporter.GetAtPath(filePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        // --- CLEANUP ---
        Object.DestroyImmediate(tempGO);
        Object.DestroyImmediate(camGO);
        Object.DestroyImmediate(lightGO);
        RenderTexture.active = null;
        rt.Release();

        Debug.Log($"[PrefabRenderer] Sprite created: {filePath}");
    }

    static Bounds CalculateBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds(go.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers)
            bounds.Encapsulate(r.bounds);

        return bounds;
    }
}
#endif