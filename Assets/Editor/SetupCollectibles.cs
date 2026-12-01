using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCollectibles
{
    private const string ChunkPrefabPath = "Assets/Prefabs/Game/Chunk.prefab";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string MatDir = "Assets/Materials/Collectibles";
    private const string PrefabDir = "Assets/Prefabs/Game";

    public static string ExecuteBatch()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureImports();

        Shader curvedShader = Shader.Find("Komika/Curved World Lit");
        if (curvedShader == null)
            curvedShader = Shader.Find("Universal Render Pipeline/Lit");

        EnsureFolder(MatDir);
        EnsureFolder(PrefabDir);

        Material ilyaMat = CreateTexturedMaterial(
            $"{MatDir}/Mat_IlyaCoin.mat", curvedShader,
            "Assets/Models/Collectibles/Textures/IlyaCoin_node_0_low_albedo.png",
            "Assets/Models/Collectibles/Textures/IlyaCoin_node_0_low_normal.png",
            "Assets/Models/Collectibles/Textures/IlyaCoin_node_0_low_metallic.png",
            new Color(1f, 0.94f, 0.78f), 0.85f, 0.72f);

        Material dotMat = CreateTexturedMaterial(
            $"{MatDir}/Mat_DotCoin.mat", curvedShader,
            "Assets/Models/Collectibles/Textures/DotCoin_coin_coin_albedo.png",
            "Assets/Models/Collectibles/Textures/DotCoin_coin_coin_normal.png",
            null,
            Color.white, 0.55f, 0.65f);

        Material gemRubyMat = CreateSolidMaterial(
            $"{MatDir}/Mat_Gem_Ruby.mat", curvedShader,
            new Color(0.92f, 0.06f, 0.12f), 0.15f, 0.88f, new Color(0.28f, 0.01f, 0.03f));
        Material gemRimMat = CreateSolidMaterial(
            $"{MatDir}/Mat_Gem_Rim.mat", curvedShader,
            new Color(1.00f, 0.36f, 0.08f), 0.25f, 0.82f, new Color(0.20f, 0.05f, 0.01f));
        Material gemGlowMat = CreateSolidMaterial(
            $"{MatDir}/Mat_Gem_Glow.mat", curvedShader,
            Color.white, 0.0f, 0.95f, new Color(0.75f, 0.75f, 0.75f));

        GameObject dotPrefab = CreateCollectiblePrefab(
            $"{PrefabDir}/DotCoin.prefab",
            "Assets/Models/Collectibles/Dot_Coin.fbx",
            CollectibleType.DotCoin, 1, 1.55f,
            new[] { dotMat });

        GameObject ilyaPrefab = CreateCollectiblePrefab(
            $"{PrefabDir}/IlyaCoin.prefab",
            "Assets/Models/Collectibles/Ilya_Coin.fbx",
            CollectibleType.IlyaCoin, 2, 1.65f,
            new[] { ilyaMat });

        GameObject gemPrefab = CreateCollectiblePrefab(
            $"{PrefabDir}/Gem.prefab",
            "Assets/Models/Collectibles/Gem.fbx",
            CollectibleType.Gem, 5, 1.50f,
            new[] { gemRubyMat, gemRimMat, gemGlowMat });

        (int dotCount, int ilyaCount, int gemCount) = PopulateChunkCollectibles(dotPrefab, ilyaPrefab, gemPrefab);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string uiResult = UpgradeKomikaUIFlow.Main();
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        CaptureVerificationScreenshots();

        string report = $"SetupCollectibles OK | Chunk spawns -> DotCoin:{dotCount}, IlyaCoin:{ilyaCount}, Gem:{gemCount} | {uiResult}";
        Debug.Log(report);
        return report;
    }

    public static void CaptureVerificationScreenshots()
    {
        string outDir = @"C:\Users\Nima\.gemini\antigravity\brain\7b9ba8fe-181b-4459-b89e-1cb7eb5be3d3\scratch\verify_shots";
        Directory.CreateDirectory(outDir);

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Capture Menu UI
        CapturePanelScreenshot(outDir, "Verify_01_Menu.png", "Menu Extensions");
        // 2. Capture Gameplay HUD
        CapturePanelScreenshot(outDir, "Verify_02_HUD.png", "Subway HUD");
        // 3. Capture GameOver UI
        CapturePanelScreenshot(outDir, "Verify_03_GameOver.png", "Komika Game Over Panel");

        // 4. Spawn temporary 3D showcase of the 3 prefabs in front of Main Camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            GameObject showcase = new("Collectibles_Showcase_Temp");
            Vector3 basePos = cam.transform.position + cam.transform.forward * 2.7f + Vector3.up * 0.25f;
            Vector3 right = cam.transform.right;

            SpawnPreviewInstance("Assets/Prefabs/Game/IlyaCoin.prefab", showcase.transform, basePos - right * 0.85f, cam.transform);
            SpawnPreviewInstance("Assets/Prefabs/Game/Gem.prefab", showcase.transform, basePos - cam.transform.forward * 0.15f + Vector3.up * 0.45f, cam.transform);
            SpawnPreviewInstance("Assets/Prefabs/Game/DotCoin.prefab", showcase.transform, basePos + right * 0.85f, cam.transform);

            // Hide UI temporarily for clean 3D shot
            Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            bool prevCanvas = canvas != null && canvas.gameObject.activeSelf;
            if (canvas != null) canvas.gameObject.SetActive(false);

            RenderCameraToPng(cam, Path.Combine(outDir, "Verify_04_Models3D.png"), 1280, 720);

            if (canvas != null) canvas.gameObject.SetActive(prevCanvas);
            UnityEngine.Object.DestroyImmediate(showcase);
        }

        Debug.Log("VERIFICATION_SCREENSHOTS_DONE");
    }

    private static void SpawnPreviewInstance(string prefabPath, Transform parent, Vector3 pos, Transform cam)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        inst.transform.position = pos;
        inst.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
        inst.transform.LookAt(cam.position);
        inst.transform.Rotate(0f, 18f, 0f, Space.Self);
    }

    private static void CapturePanelScreenshot(string outDir, string fileName, string panelName)
    {
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform uiRoot = canvas.transform.Find("Komika UI");
        if (uiRoot == null) uiRoot = canvas.transform;

        Camera cam = Camera.main;
        RenderMode prevMode = canvas.renderMode;
        Camera prevWorldCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;
        if (cam != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        string[] panelNames = { "Menu Extensions", "Subway HUD", "Komika Game Over Panel", "Character Selection Panel", "HowToPlay Panel", "Pause Menu Panel" };
        var savedStates = new List<(GameObject go, bool active, float alpha)>();
        foreach (string pn in panelNames)
        {
            Transform t = uiRoot.Find(pn);
            if (t == null) continue;
            CanvasGroup cg = t.GetComponent<CanvasGroup>();
            savedStates.Add((t.gameObject, t.gameObject.activeSelf, cg != null ? cg.alpha : 1f));
            bool target = pn == panelName;
            t.gameObject.SetActive(target);
            if (cg != null) cg.alpha = target ? 1f : 0f;
        }

        Canvas.ForceUpdateCanvases();
        if (cam != null)
            RenderCameraToPng(cam, Path.Combine(outDir, fileName), 1280, 720);

        foreach (var s in savedStates)
        {
            s.go.SetActive(s.active);
            CanvasGroup cg = s.go.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = s.alpha;
        }

        canvas.renderMode = prevMode;
        canvas.worldCamera = prevWorldCam;
        canvas.planeDistance = prevPlaneDist;
    }

    private static void RenderCameraToPng(Camera cam, string filePath, int width, int height)
    {
        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(filePath, tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void ConfigureImports()
    {
        string[] normalPaths =
        {
            "Assets/Models/Collectibles/Textures/IlyaCoin_node_0_low_normal.png",
            "Assets/Models/Collectibles/Textures/DotCoin_coin_coin_normal.png"
        };
        foreach (string p in normalPaths)
        {
            if (AssetImporter.GetAtPath(p) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }

        string[] iconPaths =
        {
            "Assets/UI/Collectibles/Icon_IlyaCoin.png",
            "Assets/UI/Collectibles/Icon_Gem.png",
            "Assets/UI/Collectibles/Icon_DotCoin.png"
        };
        foreach (string p in iconPaths)
        {
            if (AssetImporter.GetAtPath(p) is TextureImporter ti &&
                (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }
    }

    private static Material CreateTexturedMaterial(
        string matPath, Shader shader, string albedoPath, string normalPath, string metallicPath,
        Color tint, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        Texture2D metalTex = string.IsNullOrEmpty(metallicPath) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(metallicPath);

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        if (mat.HasProperty("_BaseMap") && albedo != null) mat.SetTexture("_BaseMap", albedo);
        if (mat.HasProperty("_MainTex") && albedo != null) mat.SetTexture("_MainTex", albedo);
        if (mat.HasProperty("_BumpMap") && normal != null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", 1f);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_MetallicGlossMap") && metalTex != null)
        {
            mat.SetTexture("_MetallicGlossMap", metalTex);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateSolidMaterial(
        string matPath, Shader shader, Color baseColor, float metallic, float smoothness, Color emissionColor)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else
        {
            mat.shader = shader;
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_EmissionColor") && emissionColor.maxColorComponent > 0.001f)
        {
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
        }
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateCollectiblePrefab(
        string prefabPath, string fbxPath, CollectibleType type, int scoreValue, float visualScale, Material[] materials)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
            throw new InvalidOperationException($"Missing FBX: {fbxPath}");

        GameObject root = new(Path.GetFileNameWithoutExtension(prefabPath));
        root.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1.8f, 1.8f, 1.8f);

        root.AddComponent<PooledObject>();

        Coin coin = root.AddComponent<Coin>();
        var coinSo = new SerializedObject(coin);
        coinSo.FindProperty("collectibleType").enumValueIndex = (int)type;
        coinSo.FindProperty("scoreValue").intValue = scoreValue;
        coinSo.ApplyModifiedPropertiesWithoutUndo();

        FloatingObject floater = root.AddComponent<FloatingObject>();
        var floatSo = new SerializedObject(floater);
        floatSo.FindProperty("amplitude").floatValue = 0.1f;
        floatSo.FindProperty("speed").floatValue = 1.2f;
        floatSo.ApplyModifiedPropertiesWithoutUndo();

        SelfRotate rot = root.AddComponent<SelfRotate>();
        var rotSo = new SerializedObject(rot);
        rotSo.FindProperty("rotationSpeed").floatValue = 150f;
        rotSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = new Vector3(visualScale, visualScale, visualScale);

        foreach (MeshRenderer mr in visual.GetComponentsInChildren<MeshRenderer>(true))
            mr.sharedMaterials = materials;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private static (int dot, int ilya, int gem) PopulateChunkCollectibles(
        GameObject dotPrefab, GameObject ilyaPrefab, GameObject gemPrefab)
    {
        GameObject chunkRoot = PrefabUtility.LoadPrefabContents(ChunkPrefabPath);
        int dotCount = 0, ilyaCount = 0, gemCount = 0;

        try
        {
            Coin[] existingCoins = chunkRoot.GetComponentsInChildren<Coin>(true);
            for (int i = 0; i < existingCoins.Length; i++)
            {
                Coin oldCoin = existingCoins[i];
                if (oldCoin == null) continue;

                Transform oldTf = oldCoin.transform;
                Transform parent = oldTf.parent;
                Vector3 localPos = oldTf.localPosition;
                if (localPos.y > 0.5f)
                {
                    UnityEngine.Object.DestroyImmediate(oldCoin.gameObject);
                    continue;
                }
                Quaternion localRot = oldTf.localRotation;
                int siblingIndex = oldTf.GetSiblingIndex();

                GameObject targetPrefab;
                if (i % 9 == 4)
                {
                    targetPrefab = gemPrefab;
                    gemCount++;
                }
                else if (i % 3 == 1)
                {
                    targetPrefab = ilyaPrefab;
                    ilyaCount++;
                }
                else
                {
                    targetPrefab = dotPrefab;
                    dotCount++;
                }

                GameObject replacement = (GameObject)PrefabUtility.InstantiatePrefab(targetPrefab, parent);
                replacement.transform.localPosition = localPos;
                replacement.transform.localRotation = localRot;
                replacement.transform.SetSiblingIndex(siblingIndex);
                replacement.SetActive(oldCoin.gameObject.activeSelf);

                UnityEngine.Object.DestroyImmediate(oldCoin.gameObject);
            }

            PrefabUtility.SaveAsPrefabAsset(chunkRoot, ChunkPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(chunkRoot);
        }

        return (dotCount, ilyaCount, gemCount);
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
