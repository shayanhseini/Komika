using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SetupPolishedCharacter
{
    private const string FbxPath = "Assets/Models/Player/Character/Character_Model.fbx";
    private const string BodyTexPath = "Assets/Models/Player/Character/Textures/T_Body_Polished.png";
    private const string CapeTexPath = "Assets/Models/Player/Character/Textures/T_Cape_Polished.png";
    private const string RepTexPath = "Assets/Models/Player/Character/Textures/T_Cape_Repaired.png";
    private const string MatDir = "Assets/Models/Player/Character/Materials";
    private const string LegacyBodyMatPath = "Assets/Models/Player/Character/Character_Material.mat";
    private const string ControllerPath = "Assets/Models/Player/Character/Character_Animator.controller";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    static SetupPolishedCharacter()
    {
        EditorApplication.delayCall += () =>
        {
            if (Application.isPlaying)
                return;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
                return;

            Transform visual = player.transform.Find("Character_Visual");
            if (visual == null)
                return;

            Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Body.mat");
            Material capeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Cape.mat");
            Material repMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_CapeRepaired.mat");
            Texture2D repTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RepTexPath);
            bool needsFix = bodyMat == null || capeMat == null || repMat == null || repTex == null || repMat.mainTexture != repTex;

            if (!needsFix)
            {
                foreach (SkinnedMeshRenderer smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.name.Contains("Cape") && (smr.sharedMesh == null || smr.sharedMesh.subMeshCount != 2 || smr.sharedMaterials.Length != 2 || smr.sharedMaterials[0] != capeMat || smr.sharedMaterials[1] != repMat))
                    {
                        needsFix = true;
                        break;
                    }
                    if (smr.name.Contains("Body") && (smr.sharedMaterials.Length != 1 || smr.sharedMaterials[0] != bodyMat))
                    {
                        needsFix = true;
                        break;
                    }
                }
            }

            if (needsFix)
                ApplyInOpenScene();
        };
    }

    [MenuItem("Tools/Komika/Apply Character Comic Face")]
    public static void ApplyInOpenScene()
    {
        ExecuteInternal(openScene: false);
    }

    public static void EnsureApplied()
    {
        Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Body.mat");
        Material capeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_Cape.mat");
        Material repMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_CapeRepaired.mat");
        Texture2D repTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RepTexPath);
        bool needsFix = bodyMat == null || capeMat == null || repMat == null || repTex == null || repMat.mainTexture != repTex;
        if (needsFix)
            ExecuteInternal(openScene: false);
    }

    public static string ExecuteBatch()
    {
        return ExecuteInternal(openScene: true);
    }

    private static string ExecuteInternal(bool openScene)
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(FbxPath) is ModelImporter mi)
        {
            if (mi.animationType != ModelImporterAnimationType.Generic || mi.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.SaveAndReimport();
            }
        }
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        EnsureFolder(MatDir);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");

        Texture2D bodyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BodyTexPath);
        Texture2D capeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CapeTexPath);
        Texture2D repTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RepTexPath);

        Material bodyMat = CreateOrUpdateLitMat($"{MatDir}/Mat_Body.mat", lit, bodyTex, Color.white, 0.14f);
        Material capeMat = CreateOrUpdateLitMat($"{MatDir}/Mat_Cape.mat", lit, capeTex, Color.white, 0.12f);
        Material repMat = CreateOrUpdateLitMat($"{MatDir}/Mat_CapeRepaired.mat", lit, repTex, Color.white, 0.12f);

        // Also update legacy Character_Material.mat so KomikaUIController character selection keeps the new polished face/body!
        Material legacyBodyMat = AssetDatabase.LoadAssetAtPath<Material>(LegacyBodyMatPath);
        if (legacyBodyMat != null && bodyTex != null)
        {
            if (legacyBodyMat.HasProperty("_BaseMap")) legacyBodyMat.SetTexture("_BaseMap", bodyTex);
            if (legacyBodyMat.HasProperty("_MainTex")) legacyBodyMat.SetTexture("_MainTex", bodyTex);
            if (legacyBodyMat.HasProperty("_BumpMap")) legacyBodyMat.SetTexture("_BumpMap", null);
            legacyBodyMat.DisableKeyword("_NORMALMAP");
            if (legacyBodyMat.HasProperty("_BaseColor")) legacyBodyMat.SetColor("_BaseColor", Color.white);
            if (legacyBodyMat.HasProperty("_Smoothness")) legacyBodyMat.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(legacyBodyMat);
        }

        // Open scene only in batchmode; in open Editor operate on the currently open scene
        if (openScene)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            throw new System.InvalidOperationException("Player GameObject not found in GameScene!");

        Transform oldVisual = player.transform.Find("Character_Visual");
        Vector3 oldPos = oldVisual != null ? oldVisual.localPosition : new Vector3(0f, -0.47f, 0f);
        Quaternion oldRot = oldVisual != null ? oldVisual.localRotation : Quaternion.identity;
        Vector3 oldScale = oldVisual != null ? oldVisual.localScale : new Vector3(1.6f, 1.6f, 1.6f);
        int oldSibling = oldVisual != null ? oldVisual.GetSiblingIndex() : 0;

        if (oldVisual != null)
            Object.DestroyImmediate(oldVisual.gameObject);

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        GameObject newVisual = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, player.transform);
        newVisual.name = "Character_Visual";
        newVisual.transform.localPosition = oldPos;
        newVisual.transform.localRotation = oldRot;
        newVisual.transform.localScale = oldScale;
        newVisual.transform.SetSiblingIndex(oldSibling);

        // Assign materials to Body and Cape SkinnedMeshRenderers
        SkinnedMeshRenderer bodySmr = null;
        foreach (SkinnedMeshRenderer smr in newVisual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.name.Contains("Body"))
            {
                smr.sharedMaterials = new[] { bodyMat };
                bodySmr = smr;
            }
            else if (smr.name.Contains("Cape"))
            {
                smr.sharedMaterials = smr.sharedMesh != null && smr.sharedMesh.subMeshCount > 1
                    ? new[] { capeMat, repMat }
                    : new[] { capeMat };
            }
            EditorUtility.SetDirty(smr);
        }

        // Setup Animator on Character_Visual with Avatar from FBX and Character_Animator.controller
        Animator anim = newVisual.GetComponent<Animator>();
        if (anim == null) anim = newVisual.AddComponent<Animator>();
        Avatar fbxAvatar = AssetDatabase.LoadAllAssetsAtPath(FbxPath).OfType<Avatar>().FirstOrDefault();
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        anim.runtimeAnimatorController = ctrl;
        if (fbxAvatar != null) anim.avatar = fbxAvatar;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        EditorUtility.SetDirty(anim);

        // Wire PlayerController & PlayerAnimationController & KomikaUIController
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null)
        {
            var so = new SerializedObject(pc);
            var pSlide = so.FindProperty("slideVisual");
            if (pSlide != null) pSlide.objectReferenceValue = newVisual.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pc);
        }

        PlayerAnimationController pac = player.GetComponent<PlayerAnimationController>();
        if (pac != null)
        {
            var so = new SerializedObject(pac);
            var pAnim = so.FindProperty("animator");
            if (pAnim != null) pAnim.objectReferenceValue = anim;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pac);
        }

        KomikaUIController ui = Object.FindFirstObjectByType<KomikaUIController>(FindObjectsInactive.Include);
        if (ui != null && bodySmr != null)
        {
            var so = new SerializedObject(ui);
            var pRend = so.FindProperty("playerRenderer");
            if (pRend != null) pRend.objectReferenceValue = bodySmr;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ui);
        }

        // Verify all clips inside FBX and AnimatorController
        var clips = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .ToList();
        Debug.Log($"FBX Clips ({clips.Count}): " + string.Join(", ", clips.Select(c => $"{c.name}({c.length:F2}s,loop={c.isLooping})")));

        AnimatorController ac = ctrl as AnimatorController;
        int validStates = 0;
        if (ac != null)
        {
            foreach (var layer in ac.layers)
            {
                foreach (var st in layer.stateMachine.states)
                {
                    bool hasMotion = st.state.motion != null;
                    if (hasMotion) validStates++;
                    Debug.Log($"Animator State '{st.state.name}': motion={(hasMotion ? st.state.motion.name : "NULL")}");
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        if (openScene)
        {
            // Render verification screenshots in batchmode (Front, Back, Run, Slide)
            CaptureAnimationVerificationShots(newVisual, clips);
        }

        string summary = $"POLISHED_CHAR_OK | clips={clips.Count} | validStates={validStates} | avatar={(fbxAvatar != null ? fbxAvatar.name : "NONE")}";
        Debug.Log(summary);
        return summary;
    }

    private static void CaptureAnimationVerificationShots(GameObject characterVisual, List<AnimationClip> clips)
    {
        string outDir = @"C:\Users\Nima\.gemini\antigravity\brain\7b9ba8fe-181b-4459-b89e-1cb7eb5be3d3\scratch\verify_char";
        Directory.CreateDirectory(outDir);

        Camera cam = Camera.main;
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        bool prevCanvas = canvas != null && canvas.gameObject.activeSelf;
        if (canvas != null) canvas.gameObject.SetActive(false);

        Vector3 origCamPos = cam.transform.position;
        Quaternion origCamRot = cam.transform.rotation;

        Vector3 charCenter = characterVisual.transform.position + Vector3.up * 0.9f;

        AnimationMode.StartAnimationMode();
        try
        {
            // 1. Front close-up (Idle)
            AnimationClip idleClip = clips.FirstOrDefault(c => c.name == "Idle_Cycle");
            if (idleClip != null) AnimationMode.SampleAnimationClip(characterVisual, idleClip, 0.2f);
            cam.transform.position = charCenter + new Vector3(0f, 0.35f, 1.45f);
            cam.transform.LookAt(charCenter + Vector3.up * 0.25f);
            RenderPng(cam, Path.Combine(outDir, "Unity_01_Front.png"), 1024, 1024);

            // 2. Back view (Cape emblem & repaired cloth)
            cam.transform.position = charCenter + new Vector3(0f, 0.1f, -2.0f);
            cam.transform.LookAt(charCenter);
            RenderPng(cam, Path.Combine(outDir, "Unity_02_Back.png"), 1024, 1024);

            // 3. Run_Cycle mid-stride side-3/4 view
            AnimationClip runClip = clips.FirstOrDefault(c => c.name == "Run_Cycle");
            if (runClip != null)
            {
                var bindings = AnimationUtility.GetCurveBindings(runClip);
                var distinctPaths = bindings.Select(b => b.path).Distinct().Take(12).ToArray();
                Debug.Log($"Run_Cycle curves={bindings.Length}, paths={string.Join(" | ", distinctPaths)}");
                var rigChild = characterVisual.transform.Find("Character_Rig");
                Debug.Log($"Child paths: direct={string.Join(",", Enumerable.Range(0, characterVisual.transform.childCount).Select(i => characterVisual.transform.GetChild(i).name))}, rigChildren={(rigChild != null ? rigChild.childCount : -1)}");
                // Check if keyframe values actually vary in Run_Cycle
                int nonConstant = 0;
                foreach (var b in bindings)
                {
                    var curve = AnimationUtility.GetEditorCurve(runClip, b);
                    if (curve != null && curve.keys.Length >= 2)
                    {
                        float minV = curve.keys.Min(k => k.value), maxV = curve.keys.Max(k => k.value);
                        if (maxV - minV > 0.01f) nonConstant++;
                    }
                }
                Debug.Log($"Run_Cycle nonConstant curves={nonConstant}/{bindings.Length}");
                AnimationMode.SampleAnimationClip(characterVisual, runClip, runClip.length * 0.35f);
            }
            cam.transform.position = charCenter + new Vector3(1.8f, 0.15f, 1.3f);
            cam.transform.LookAt(charCenter);
            RenderPng(cam, Path.Combine(outDir, "Unity_03_Run.png"), 1024, 1024);

            // 4. Slide mid-pose side view
            AnimationClip slideClip = clips.FirstOrDefault(c => c.name == "Slide");
            if (slideClip != null)
            {
                var bindings = AnimationUtility.GetCurveBindings(slideClip);
                int nc = 0;
                foreach (var b in bindings)
                {
                    var curve = AnimationUtility.GetEditorCurve(slideClip, b);
                    if (curve != null && curve.keys.Length >= 2 && curve.keys.Max(k => k.value) - curve.keys.Min(k => k.value) > 0.01f) nc++;
                }
                Debug.Log($"Slide curves={bindings.Length}, nonConstant={nc}, len={slideClip.length:F2}s");
                AnimationMode.SampleAnimationClip(characterVisual, slideClip, slideClip.length * 0.50f);
                var hips = characterVisual.transform.Find("Character_Rig/Root/Hips");
                Debug.Log($"Slide Hips worldPos={(hips != null ? hips.position.ToString("F2") : "NULL")}, euler={(hips != null ? hips.eulerAngles.ToString("F1") : "NULL")}");
            }
            cam.transform.position = charCenter + new Vector3(2.2f, -0.15f, 1.1f);
            cam.transform.LookAt(charCenter + Vector3.down * 0.35f);
            RenderPng(cam, Path.Combine(outDir, "Unity_04_Slide.png"), 1024, 1024);
        }
        finally
        {
            AnimationMode.StopAnimationMode();
        }
        cam.transform.position = origCamPos;
        cam.transform.rotation = origCamRot;
        if (canvas != null) canvas.gameObject.SetActive(prevCanvas);
    }

    private static void RenderPng(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevT = cam.targetTexture;
        RenderTexture prevA = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = prevT;
        RenderTexture.active = prevA;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }

    private static Material CreateOrUpdateLitMat(string path, Shader shader, Texture2D tex, Color color, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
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
