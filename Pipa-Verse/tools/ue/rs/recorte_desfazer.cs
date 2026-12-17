// [07/10/2026] Desfaz recorte_aplicar.cs (lê tools/malha/unity/recorte_desfazer.json): malhas originais, religa desligados, desfaz recuos.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    var D = JObject.Parse(System.IO.File.ReadAllText(P + "recorte_desfazer.json"));
    var porCaminho = new Dictionary<string, Transform>();
    foreach (var r in GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true)) { var c = Cam(r); if (!porCaminho.ContainsKey(c)) porCaminho[c] = r; }
    int nm = 0, nl = 0, nr = 0; var falha = new List<string>();
    foreach (var kv in (JObject)D["malhas"]) {
        var s = (string)kv.Value; int h = s.LastIndexOf('#'); var arq = s.Substring(0, h); var nome = s.Substring(h + 1);
        var mesh = AssetDatabase.LoadAllAssetsAtPath(arq).OfType<Mesh>().FirstOrDefault(m => m.name == nome);
        if (!mesh || !porCaminho.TryGetValue(kv.Key, out var t)) { falha.Add(kv.Key); continue; }
        t.GetComponent<MeshFilter>().sharedMesh = mesh; var mc = t.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = mesh; nm++;
    }
    foreach (var c in (JArray)D["desligados"]) if (porCaminho.TryGetValue((string)c, out var t)) { t.gameObject.SetActive(true); nl++; }
    foreach (JArray m in (JArray)D["movidos"]) if (porCaminho.TryGetValue((string)m[0], out var t)) { t.position -= new Vector3((float)m[1], 0, (float)m[2]); nr++; }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return $"malhas originais de volta: {nm} (falhas {falha.Count}: {string.Join(",", falha.Take(5))}); religados {nl}; recuos desfeitos {nr}";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
