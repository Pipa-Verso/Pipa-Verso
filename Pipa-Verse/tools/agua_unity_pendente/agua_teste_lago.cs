// Monta a cena Assets/PipaVerse/Agua/TesteLago/TesteLago.unity (05/10/2026): lago do Parque Solto exportado do Blender
// (lago_parque.glb), material PipaVerse/AguaLago, colisores no fundo/paredes/mureta/ilha/terreno, sol e o teste automático.
// Não mexe na ReeloCity. Uso: tools/rs.sh agua_teste_lago.cs 600   (arg "play" no nome do arquivo de flag entra em Play)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    const string P = "Assets/PipaVerse/Agua/";
    public static string Run() {
        var log = new System.Text.StringBuilder();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        // texturas da água
        var ti = (TextureImporter)AssetImporter.GetAtPath(P + "Texturas/AguaNormal.png");
        if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
        var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(P + "Texturas/AguaNormal.png");
        // material
        var sh = Shader.Find("PipaVerse/AguaLago");
        if (sh == null) return "shader PipaVerse/AguaLago não compilou";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(P + "AguaLago.mat");
        if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, P + "AguaLago.mat"); }
        mat.shader = sh; mat.SetTexture("_MapaNormal", nrm); EditorUtility.SetDirty(mat);
        // cena
        var cena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(P + "TesteLago/lago_parque.glb");
        if (prefab == null) return "glb não importou";
        var raiz = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        raiz.name = "Lago_parque";
        int cols = 0; GameObject agua = null;
        foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
            var go = mf.gameObject;
            if (go.name.StartsWith("Lago_agua")) { agua = go; continue; }
            if (go.name.Contains("Arbusto") || go.name.Contains("planta") || go.name.Contains("Palmeira") || go.name.Contains("Arvore")) continue;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols++;
        }
        if (agua == null) return "Lago_agua não encontrado no glb";
        agua.GetComponent<MeshRenderer>().sharedMaterial = mat;
        agua.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        agua.AddComponent<PipaVerse.AguaLago>();
        // sol de fim de tarde (como as imagens de referência)
        var luz = Object.FindFirstObjectByType<Light>();
        luz.transform.rotation = Quaternion.Euler(38, -35, 0); luz.intensity = 1.6f; luz.color = new Color(1f, 0.92f, 0.8f); luz.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        var cam = Camera.main; var b = agua.GetComponent<Renderer>().bounds;
        cam.transform.position = b.center + new Vector3(-14, 9, -16); cam.transform.LookAt(b.center);
        new GameObject("TesteLago").AddComponent<PipaVerse.TesteLago>();
        // sonda de reflexo sobre o lago (reflexo do entorno na água)
        var sonda = new GameObject("Sonda_reflexo_lago").AddComponent<ReflectionProbe>();
        sonda.transform.position = b.center + Vector3.up * 2f; sonda.size = new Vector3(80, 30, 80); sonda.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        sonda.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake; sonda.resolution = 256;
        System.IO.Directory.CreateDirectory(P + "TesteLago");
        EditorSceneManager.SaveScene(cena, P + "TesteLago/TesteLago.unity");
        log.AppendLine($"cena salva; colisores {cols}; água {agua.name} bounds {b.center} {b.size}; vértices água {agua.GetComponent<MeshFilter>().sharedMesh.vertexCount}");
        EditorApplication.isPlaying = true;
        log.AppendLine("entrando em Play");
        return log.ToString();
    }
}
