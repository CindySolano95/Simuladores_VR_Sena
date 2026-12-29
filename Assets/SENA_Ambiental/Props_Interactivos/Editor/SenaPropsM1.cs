using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// Módulo 1 · Props abribles (nevera, frasco) y estación de reposición (mesa + caja).
/// Solo modelos, materiales y prefabs: sin colliders, animaciones ni mecánicas.
public static class SenaPropsM1
{
    const string Dir = "Assets/SENA_Ambiental/Props_Interactivos";
    const string Old = "Assets/SENA_Ambiental/Models/Materials/";
    const string ScenePath = "Assets/SENA_Ambiental/Scenes/Zona_Ambiental_SENA_VR.unity";
    const string Out = @"C:\Users\maseq\Downloads\sena VR unity";

    [System.Serializable] class Pose { public string name; public float[] p, q; public Vector3 P => new Vector3(p[0], p[1], p[2]); public Quaternion Q => new Quaternion(q[0], q[1], q[2], q[3]); }
    [System.Serializable] class Poses { public Pose[] estacion, lab; public Pose raiz; }
    static readonly Dictionary<string, string> PrefabOf = new Dictionary<string, string> {
        {"Kit_08_Nevera_Icopor","Nevera_Abrible"},{"Repo_08_Nevera_Icopor","Nevera_Abrible"},{"Kit_03_Frasco_Ambar","Frasco_Muestra"},{"Repo_03_Frasco_Ambar","Frasco_Muestra"},
        {"Repo_Mesa","Mesa_Reposicion"},{"Repo_Caja","Caja_Reposicion"},{"Repo_09_Multiparametro_Cargado","Repuesto_Multiparametro"},{"Repo_04_Guantes_Nitrilo","Repuesto_Guantes"},
        {"Repo_06_Planilla","Repuesto_Planilla"},{"Repo_02_Esfero","Repuesto_Esfero"} };
    static string PF(string n) => $"{Dir}/Prefabs/PF_{n}.prefab";
    static Poses Load() => JsonUtility.FromJson<Poses>(File.ReadAllText(Dir + "/colocacion.json"));

    // ---------- importar y armar prefabs (solo hace falta en el proyecto de origen) ----------
    static void Import()
    {
        foreach (var d in new[] { "Materiales", "Prefabs" }) Directory.CreateDirectory($"{Dir}/{d}");
        AssetDatabase.Refresh();
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + "/Texturas" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g); var ti = (TextureImporter)AssetImporter.GetAtPath(p); bool n = p.Contains("_Normal");
            ti.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.mipmapEnabled = true; ti.anisoLevel = 4;
            if (p.Contains("Rotulo") || p.Contains("Etiqueta")) { ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; }
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6, compressionQuality = 50 });
            ti.SaveAndReimport();
        }
        Mat("Nevera_Abrible", 0.12f); Mat("Mesa_Reposicion", 0.4f); Mat("Caja_Reposicion", 0.45f); Mat("Rotulo_Reposicion", 0.35f); Mat("Frasco_Etiqueta", 0.2f); Mat("Frasco_Tapa", 0.5f);
        Glass("Frasco_Vidrio_Ambar", new Color(0.40f, 0.165f, 0.015f, 0.70f), 0.92f, 3001); Glass("Frasco_Agua", new Color(0.22f, 0.28f, 0.26f, 0.72f), 0.9f, 3000);
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir + "/Modelos" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g); var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            mi.globalScale = 1; mi.useFileScale = true; mi.bakeAxisConversion = false; mi.importCameras = mi.importLights = mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.preserveHierarchy = true; mi.isReadable = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.SaveAndReimport();
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().ToArray())
            {
                var mine = AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/Materiales/{m.name}.mat") ?? AssetDatabase.LoadAssetAtPath<Material>(Old + m.name + ".mat");
                if (mine) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(m), mine); else Debug.LogError("PROPS sin material " + m.name + " en " + p);
            }
            mi.SaveAndReimport();
            var name = Path.GetFileNameWithoutExtension(p).Substring(3);
            var src = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
            // raíz limpia (0,0,0) con las piezas como hijas: una pieza por mesh
            var root = new GameObject("PF_" + name); src.transform.SetParent(root.transform, false);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.lightProbeUsage = LightProbeUsage.BlendProbes; r.receiveGI = ReceiveGI.LightProbes; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                if (r.name.Contains("Agua")) { r.shadowCastingMode = ShadowCastingMode.Off; r.gameObject.SetActive(false); }
                var b = r.bounds; Debug.Log($"PROPS {name}/{r.name} pos={r.transform.position:F4} rot={r.transform.eulerAngles:F1} esc={r.transform.lossyScale:F3} min={b.min:F3} max={b.max:F3} tris={r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name + ":" + m.shader.name : "NULL"))}");
            }
            PrefabUtility.SaveAsPrefabAsset(root, PF(name)); Object.DestroyImmediate(root);
        }
        var ps = Load(); var st = new GameObject("PF_Estacion_Reposicion");
        foreach (var x in ps.estacion) Put(x, st.transform, true);
        PrefabUtility.SaveAsPrefabAsset(st, PF("Estacion_Reposicion")); Object.DestroyImmediate(st);
        AssetDatabase.SaveAssets();
    }
    static Material New(string n)
    {
        var path = $"{Dir}/Materiales/M_{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.enableInstancing = true; m.SetFloat("_Metallic", 0); return m;
    }
    static void Mat(string n, float smooth)
    {
        var m = New(n); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Texturas/T_{n}_BaseColor.png")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", smooth);
        var nm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Texturas/T_{n}_Normal.png"); if (nm) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
    }
    static void Glass(string n, Color c, float smooth, int queue)
    {
        var m = New(n); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = queue; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m);
    }

    // ---------- colocar en la escena abierta ----------
    static GameObject Put(Pose x, Transform parent, bool local)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PF(PrefabOf[x.name]))); go.name = x.name; go.transform.SetParent(parent, false);
        if (local) { go.transform.localPosition = x.P; go.transform.localRotation = x.Q; } else go.transform.SetPositionAndRotation(x.P, x.Q);
        return go;
    }
    [MenuItem("SENA/Módulo 1/Colocar props abribles y estación de reposición")]
    public static void Place()
    {
        if (GameObject.Find("Props_Interactivos_M1")) { Debug.LogWarning("PROPS: ya están en la escena (Props_Interactivos_M1); no se cambió nada."); return; }
        var all = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var ps = Load(); var root = new GameObject("Props_Interactivos_M1").transform;
        foreach (var x in ps.lab)
        {
            // el prop anterior queda apagado y fuera de la build, por si tiene componentes que pasar al nuevo
            foreach (var t in all.Where(t => t && t.name == x.name)) { t.name += "_anterior"; t.gameObject.tag = "EditorOnly"; t.gameObject.SetActive(false); }
            Put(x, root, false);
        }
        var st = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PF("Estacion_Reposicion"))); st.name = "Estacion_Reposicion"; st.transform.SetParent(root, false);
        st.transform.SetPositionAndRotation(ps.raiz.P, ps.raiz.Q);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); Debug.Log("PROPS colocados");
    }

    // ---------- proceso completo en el proyecto de origen ----------
    public static void Run()
    {
        Import();
        EditorSceneManager.OpenScene(ScenePath);
        var prev = GameObject.Find("Props_Interactivos_M1"); if (prev) Object.DestroyImmediate(prev);
        Place();
        var ls = LightmapSettings.lightmaps.Length;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); Debug.Log("PROPS escena guardada; lightmaps=" + ls);
        Preview();
        EditorSceneManager.OpenScene(ScenePath);
        AssetDatabase.ExportPackage(new[] { Dir }, Out + @"\SENA_VR_Modulo1_Props_Interactivos.unitypackage", ExportPackageOptions.Recurse);
        Debug.Log("PROPS_DONE");
    }
    /// Prueba en otro proyecto: coloca los props sin guardar y revisa que no falte nada.
    public static void Verificar()
    {
        EditorSceneManager.OpenScene(ScenePath); Place(); var root = GameObject.Find("Props_Interactivos_M1"); int bad = 0, n = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) { n++; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || r.sharedMaterials.Any(m => !m || m.shader.name != "Universal Render Pipeline/Lit" )) { bad++; Debug.LogError("PROPS malo " + r.name); } }
        Debug.Log($"PROPS_VERIF piezas={n} malas={bad} lightmaps={LightmapSettings.lightmaps.Length}");
    }
    static void Preview()
    {
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
        var go = new GameObject("_cam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.02f; cam.farClipPlane = 900; var rt = new RenderTexture(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        void Shot(string n, Vector3 p, Vector3 t, float fov)
        {
            cam.fieldOfView = fov; go.transform.position = p; go.transform.LookAt(t); cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); File.WriteAllBytes($@"{Out}\unity_logs\props_{n}.png", tex.EncodeToPNG()); RenderTexture.active = null;
        }
        for (int i = 0; i < 3; i++) Shot("0_calentamiento", new Vector3(10, 1.6f, 22.6f), new Vector3(7.4f, 0.8f, 24.6f), 65);
        Shot("1_rio_general", new Vector3(10, 1.6f, 22.6f), new Vector3(7.4f, 0.8f, 24.6f), 65);
        Shot("2_rio_anillo", new Vector3(7.7f, 1.6f, 24.5f), new Vector3(6.88f, 0.9f, 24.35f), 70);
        Shot("3_lab_cerrado", new Vector3(3.6f, 1.55f, 1.75f), new Vector3(3.75f, 0.95f, 2.65f), 60);
        var root = GameObject.Find("Props_Interactivos_M1").transform; Transform F(string a, string b) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == a && t.parent == root).GetComponentsInChildren<Transform>(true).First(t => t.name == b);
        F("Kit_08_Nevera_Icopor", "Kit_08_Nevera_Tapa").Rotate(100, 0, 0, Space.Self);
        var tapa = F("Kit_03_Frasco_Ambar", "Kit_03_Frasco_Tapa"); tapa.localPosition += new Vector3(0.09f, -0.1478f, -0.03f);
        Shot("4_lab_abierto", new Vector3(3.8f, 1.5f, 1.85f), new Vector3(3.95f, 0.95f, 2.6f), 50);
        Shot("5_frasco_abierto", new Vector3(3.56f, 1.13f, 2.53f), new Vector3(3.54f, 0.98f, 2.84f), 45);
        F("Kit_03_Frasco_Ambar", "Kit_03_Frasco_Agua").gameObject.SetActive(true);
        Shot("6_frasco_agua", new Vector3(3.56f, 1.13f, 2.53f), new Vector3(3.54f, 0.98f, 2.84f), 45);
    }
}
