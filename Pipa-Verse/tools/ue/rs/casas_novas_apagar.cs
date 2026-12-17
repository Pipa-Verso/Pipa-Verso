// [17/10/2026] Casas novas — APAGA as casas genéricas antigas (ordem do Eduardo: "apague as casas antigas para que não
// fique nada pesando"): ReeloCityBairros/CasasQuadrasNovas, Bairro_Praca/Casa_### e os Predio_* da Laje Nova trocados
// (plano_bairros_APROVADO), os ramais de luz desses prédios e as janelas/portas/vasos instanciados em cima deles
// (AberturasInstanciadas.Dados). Malhas/materiais em Assets/PipaVerse/Cenario que ficarem sem uso em nenhuma cena são apagados.
// Antes: cópia da cena e dos .bytes em PipaVerse-Unity63/Backups/cena_antes_casas_novas_1710/. Salva a cena no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "D:/Pipa Verse/Pipa-Verse/tools/casas_novas/";
    const string BK = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Backups/cena_antes_casas_novas_1710/";
    var cena = EditorSceneManager.GetActiveScene();
    if (cena.isDirty) return "ERRO: cena com mudanças não salvas (não é minha) — não mexo";
    System.IO.Directory.CreateDirectory(BK);
    var raizProj = System.IO.Path.GetDirectoryName(Application.dataPath).Replace("\\", "/") + "/";
    System.IO.File.Copy(raizProj + cena.path, BK + System.IO.Path.GetFileName(cena.path), true);
    var log = new System.Text.StringBuilder();
    var cidade = GameObject.Find("ReeloCityBairros");
    var apagar = new List<GameObject>();
    var q = cidade.transform.Find("CasasQuadrasNovas"); if (q) apagar.Add(q.gameObject);
    var pr = cidade.transform.Find("Bairro_Praca");
    apagar.AddRange(pr.Cast<Transform>().Where(t => Regex.IsMatch(t.name, @"^Casa_\d+$")).Select(t => t.gameObject));
    var ln = cidade.transform.Find("Bairro_LajeNova");
    var trocar = new HashSet<string>(JObject.Parse(System.IO.File.ReadAllText(T + "plano_bairros_APROVADO_2026-10-16.json"))["lotes"]
        .Where(l => ((string)l["g"]).StartsWith("VL")).Select(l => (string)l["nome"]));
    var predios = ln.Cast<Transform>().Where(t => trocar.Contains(t.name)).Select(t => t.gameObject).ToList();
    apagar.AddRange(predios);
    log.Append($"quadras={(q ? q.childCount : 0)} praça={apagar.Count - predios.Count - (q ? 1 : 0)} laje={predios.Count}/{trocar.Count}; ");
    // caixas (mundo) de cada casa apagada, para limpar o que estava preso nela
    var caixas = new List<Bounds>();
    foreach (var g in apagar) {
        var filhos = g == (q ? q.gameObject : null) ? g.transform.Cast<Transform>().Select(t => t.gameObject) : new[] { g };
        foreach (var c in filhos) {
            var rs = c.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            b.Expand(new Vector3(1.2f, 0.6f, 1.2f)); caixas.Add(b);
        }
    }
    bool Dentro(Vector3 p) => caixas.Any(b => b.Contains(p));
    // ramais de luz da Laje Nova que iam para os prédios trocados
    var caixasLaje = predios.Select(g => { var rs = g.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); b.Expand(2f); return b; }).ToList();
    var ramais = ln.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Ramal_LN")).Select(t => t.gameObject)
        .Where(g => { var r = g.GetComponent<Renderer>(); return r && caixasLaje.Any(b => b.Intersects(r.bounds)); }).ToList();
    apagar.AddRange(ramais); log.Append($"ramais={ramais.Count}; ");
    // janelas/portas/vasos instanciados sobre as casas apagadas
    foreach (var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c && c.GetType().Name == "AberturasInstanciadas")) {
        var so = new SerializedObject(comp); var dados = so.FindProperty("Dados").objectReferenceValue as TextAsset; var pecas = so.FindProperty("Pecas");
        if (!dados) continue;
        var caminho = AssetDatabase.GetAssetPath(dados); var b = dados.bytes; int p = 0, tirados = 0, total = 0;
        System.IO.File.Copy(raizProj + caminho, BK + System.IO.Path.GetFileName(caminho), true);
        var saida = new System.IO.MemoryStream(); var w = new System.IO.BinaryWriter(saida);
        for (int k = 0; k < pecas.arraySize && p < b.Length; k++) {
            int n = System.BitConverter.ToInt32(b, p); p += 4;
            var manter = new List<byte[]>();
            for (int i = 0; i < n; i++) {
                var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64); p += 64; total++;
                var pos = new Vector3(System.BitConverter.ToSingle(bloco, 12), System.BitConverter.ToSingle(bloco, 28), System.BitConverter.ToSingle(bloco, 44));
                if (Dentro(pos)) tirados++; else manter.Add(bloco);
            }
            w.Write(manter.Count); foreach (var bl in manter) w.Write(bl);
        }
        w.Flush(); System.IO.File.WriteAllBytes(raizProj + caminho, saida.ToArray());
        AssetDatabase.ImportAsset(caminho);
        log.Append($"{comp.name}: tiradas {tirados}/{total}; ");
    }
    // malhas e materiais usados pelas casas apagadas (candidatos a apagar do disco)
    var cand = new HashSet<string>();
    foreach (var g in apagar) {
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) cand.Add(AssetDatabase.GetAssetPath(mf.sharedMesh));
        foreach (var mr in g.GetComponentsInChildren<Renderer>(true)) foreach (var m in mr.sharedMaterials) if (m) cand.Add(AssetDatabase.GetAssetPath(m));
    }
    foreach (var g in apagar) if (g) Object.DestroyImmediate(g);
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    // ainda usados nesta cena ou em outra cena do projeto?
    var usados = new HashSet<string>(AssetDatabase.GetDependencies(cena.path, true));
    foreach (var outra in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => x != cena.path))
        foreach (var d in AssetDatabase.GetDependencies(outra, true)) usados.Add(d);
    int apagados = 0; long bytes = 0;
    foreach (var c in cand.Where(c => !string.IsNullOrEmpty(c) && c.StartsWith("Assets/PipaVerse/Cenario/") && !usados.Contains(c) && !c.Contains("/CasasNovas/"))) {
        bytes += new System.IO.FileInfo(raizProj + c).Length;
        if (AssetDatabase.DeleteAsset(c)) apagados++;
    }
    log.Append($"arquivos sem uso apagados={apagados} ({bytes / 1048576f:F1} MB); candidatos={cand.Count}; cena salva");
    return log.ToString();
} }
