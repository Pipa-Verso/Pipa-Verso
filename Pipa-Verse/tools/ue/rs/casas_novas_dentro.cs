// [17/10/2026] Casas novas — lista (APAGAR=false) ou apaga (APAGAR=true, só vegetação/vasos) o que ficou DENTRO das casas novas.
// Teste: centro do objeto (no chão) dentro da caixa da casa encolhida 0,3 m. Arquivo tools/casas_novas/dentro_apagar.txt = "1" apaga.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/casas_novas/dentro_apagar.txt";
    bool apagar = System.IO.File.Exists(arq) && System.IO.File.ReadAllText(arq).Trim() == "1";
    var cidade = GameObject.Find("ReeloCityBairros"); var raiz = cidade.transform.Find("CasasNovas");
    var casas = new List<(Transform t, Bounds b)>();
    foreach (Transform g in raiz) foreach (Transform c in g) {
        var cols = c.GetComponentsInChildren<MeshCollider>(); if (cols.Length == 0) continue;
        var b = cols[0].bounds; foreach (var k in cols) b.Encapsulate(k.bounds); b.Expand(new Vector3(-0.6f, 0, -0.6f)); casas.Add((c, b));
    }
    var achados = new Dictionary<string, int>(); var lixo = new List<GameObject>();
    string[] veg = { "Arvore", "Arbusto", "Vaso", "Planta", "Mata", "LIB_Arvore", "arvore", "Canteiro_flor" };
    foreach (var r in cidade.GetComponentsInChildren<Renderer>(true)) {
        if (r.transform.IsChildOf(raiz)) continue;
        var p = r.bounds.center; var pe = new Vector3(p.x, r.bounds.min.y + 0.1f, p.z);
        if (r.bounds.size.x > 30 || r.bounds.size.z > 30) continue;   // chão, ruas, morro
        foreach (var (t, b) in casas) {
            if (!b.Contains(pe)) continue;
            var topo = r.transform; while (topo.parent && topo.parent.parent != cidade.transform && topo.parent != cidade.transform) topo = topo.parent;
            string nome = System.Text.RegularExpressions.Regex.Replace(r.gameObject.name, @"[\d\._]+$", "");
            achados[nome] = achados.TryGetValue(nome, out var n) ? n + 1 : 1;
            if (veg.Any(v => r.gameObject.name.StartsWith(v))) lixo.Add(r.gameObject);
            break;
        }
    }
    string s = $"casas {casas.Count}; dentro: " + string.Join(", ", achados.OrderByDescending(k => k.Value).Take(25).Select(k => $"{k.Key}={k.Value}"));
    if (apagar) {
        foreach (var g in lixo.Distinct()) if (g) Object.DestroyImmediate(g);
        var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        s += $"; APAGADOS {lixo.Count} (vegetação/vasos); cena salva";
    }
    return s;
} }
