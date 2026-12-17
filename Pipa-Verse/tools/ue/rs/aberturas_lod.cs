// [07/10/2026] Desempenho das aberturas dos assets (Centro ficou com 19 mil janelas × 2500 triângulos): devolve a janela/porta
// procedural original (malha de antes, do aberturas_desfazer_<bairro>.json) e põe as peças dos assets de cada prédio num filho
// "Aberturas_LOD" com LODGroup: de perto aparecem as janelas/portas/vasos dos assets (2 cm na frente da procedural, cobrindo-a);
// de longe (prédio < 10 % da tela) somem e fica a procedural, que é leve. Bairros: Praca, Parque, Centro.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    var cidade = GameObject.Find("ReeloCityBairros"); var log = "";
    var porCam = new Dictionary<string, Transform>();
    foreach (var t in cidade.GetComponentsInChildren<Transform>(true)) { var c = Cam(t); if (!porCam.ContainsKey(c)) porCam[c] = t; }
    foreach (var b in new[] { "Bairro_Praca", "Bairro_Parque", "Bairro_Centro" }) {
        var arq = P + "aberturas_desfazer_" + b + ".json"; if (!System.IO.File.Exists(arq)) continue;
        var D = JObject.Parse(System.IO.File.ReadAllText(arq)); int nm = 0, ng = 0;
        foreach (var kv in (JObject)D["malhas"]) {
            if (!porCam.TryGetValue(kv.Key, out var t)) continue;
            var s = (string)kv.Value; int h = s.LastIndexOf('#');
            var orig = AssetDatabase.LoadAllAssetsAtPath(s.Substring(0, h)).OfType<Mesh>().FirstOrDefault(m => m.name == s.Substring(h + 1)); if (!orig) continue;
            t.GetComponent<MeshFilter>().sharedMesh = orig; var mc = t.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = orig; nm++;
            var pecas = t.Cast<Transform>().Where(c => c.name.EndsWith("_asset")).ToList(); if (pecas.Count == 0) continue;
            var g = new GameObject("Aberturas_LOD"); g.transform.SetParent(t, false);
            foreach (var p in pecas) p.SetParent(g.transform, true);
            var rs = g.GetComponentsInChildren<Renderer>();
            var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.10f, rs) }); lod.RecalculateBounds(); ng++;
        }
        log += $"{b}: malhas devolvidas {nm}, grupos LOD {ng}; ";
    }
    // casas das quadras novas: janelas/portas/vasos de cada casa num LODGroup (somem quando a casa < 4 % da tela)
    var cq = cidade.transform.Find("CasasQuadrasNovas"); int nc = 0;
    if (cq) foreach (Transform casa in cq) {
        if (casa.Find("Aberturas_LOD")) continue;
        var pecas = casa.Cast<Transform>().Where(c => c.name == "Janela" || c.name == "Porta" || c.name == "Vaso").ToList(); if (pecas.Count == 0) continue;
        var g = new GameObject("Aberturas_LOD"); g.transform.SetParent(casa, false); foreach (var p in pecas) p.SetParent(g.transform, true);
        var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.04f, g.GetComponentsInChildren<Renderer>()) }); lod.RecalculateBounds(); nc++;
    }
    log += $"casas novas com LOD: {nc}";
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cidade.scene);
    return log;
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
