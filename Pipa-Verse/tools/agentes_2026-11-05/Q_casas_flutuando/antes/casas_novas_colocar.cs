// [17/10/2026] Casas novas — COLOCA as casas aprovadas no Blender (plano_quadras_FINAL_2026-10-17 + plano_bairros_APROVADO) em
// ReeloCityBairros/CasasNovas/{Quadras,Praca,LajeNova}: um prefab .glb por casa (Assets/PipaVerse/Cenario/CasasNovas),
// parede na variante de cor (material próprio em CasasNovas/Materiais, textura repintada ou cor), MeshCollider nas peças
// sólidas, static, LODGroup (some de longe). Em lotes: tools/casas_novas/casas_novas_ini.txt (0 = recomeça e apaga CasasNovas).
// Posição: plano X,Y = Unity x,z; quadras assentam no chão por raio; bairros usam a cota do plano. Giro = -(yaw + DELTA).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "D:/Pipa Verse/Pipa-Verse/tools/casas_novas/";
    const string A = "Assets/PipaVerse/Cenario/CasasNovas/"; const int LOTE = 120;
    float delta = float.Parse(System.IO.File.ReadAllText(T + "casas_teste_delta.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
    int ini = int.Parse(System.IO.File.ReadAllText(T + "casas_novas_ini.txt").Trim());
    var lista = new List<(JToken c, string grupo)>();
    foreach (var c in JObject.Parse(System.IO.File.ReadAllText(T + "plano_quadras_FINAL_2026-10-17.json"))["casas"]) lista.Add((c, "Quadras"));
    foreach (var c in JObject.Parse(System.IO.File.ReadAllText(T + "plano_bairros_APROVADO_2026-10-16.json"))["casas"])
        lista.Add((c, ((string)c["grupo"]).StartsWith("PR") ? "Praca" : "LajeNova"));
    var var_ = JObject.Parse(System.IO.File.ReadAllText(T.Replace("tools/casas_novas/", "PipaVerse-Unity63/") + A + "casas_variantes.json"));
    var cidade = GameObject.Find("ReeloCityBairros");
    var raiz = cidade.transform.Find("CasasNovas");
    if (ini == 0 && raiz) { Object.DestroyImmediate(raiz.gameObject); raiz = null; }
    if (!raiz) { raiz = new GameObject("CasasNovas").transform; raiz.SetParent(cidade.transform, false); }
    Transform Grupo(string n) { var t = raiz.Find(n); if (!t) { t = new GameObject(n).transform; t.SetParent(raiz, false); } return t; }
    // material de parede de cada variante (criado uma vez)
    System.IO.Directory.CreateDirectory(T.Replace("tools/casas_novas/", "PipaVerse-Unity63/") + A + "Materiais");
    var cacheMat = new Dictionary<string, Material>();
    Material Variante(string modelo, int k, Material baseM) {
        string chave = $"{modelo}_v{k}"; if (cacheMat.TryGetValue(chave, out var m)) return m;
        string cam = A + "Materiais/" + chave + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(cam);
        if (!m) {
            m = new Material(baseM) { name = chave };
            var v = var_[modelo]["variantes"][k.ToString()];
            if (v["imagem"] != null) {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(A + (string)v["imagem"]);
                foreach (var p in new[] { "_BaseMap", "baseColorTexture", "_MainTex" }) if (m.HasProperty(p)) m.SetTexture(p, tex);
            } else {
                ColorUtility.TryParseHtmlString((string)v["cor"], out var cor);
                foreach (var p in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, cor);
            }
            AssetDatabase.CreateAsset(m, cam);
        }
        cacheMat[chave] = m; return m;
    }
    string[] decor = { "Fer_forg", "Bark", "Bodhi", "Glass", "GLASS", "couch", "Sofa", "Puff", "Bonfire", "Materiais.012", "Materiais.015", "Materiais.016", "Tanque" };
    if (ini == 0) foreach (var mdl in var_.Properties().Select(x => x.Name).Concat(new[] { "Galpao", "Loterica", "Mecanica", "Predio1", "Praca_Casa2" }).Distinct())
        foreach (var suf in new[] { "", "_LOD1" }) AssetDatabase.ImportAsset(A + mdl + suf + ".glb", ImportAssetOptions.ForceUpdate);
    int fim = Mathf.Min(lista.Count, ini + LOTE), cols = 0;
    Physics.SyncTransforms();
    for (int i = ini; i < fim; i++) {
        var (c, grupo) = lista[i]; string modelo = (string)c["modelo"]; int cor = (int)c["cor"];
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(A + modelo + ".glb");
        if (!pf) return $"ERRO: {modelo}.glb não importado";
        float x = (float)c["x"], z = (float)c["y"], y;
        if (grupo == "Quadras") {
            y = 0.13f;
            var hits = Physics.RaycastAll(new Vector3(x, 60, z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
            foreach (var h in hits) if (!h.transform.IsChildOf(raiz)) { y = h.point.y; break; }
        } else y = (float)c["z"];
        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, Grupo(grupo));
        g.name = $"CasaNova_{grupo}_{i:0000}_{modelo}" + (cor > 0 ? $"_c{cor}" : "");
        g.transform.position = new Vector3(x, y, z);
        g.transform.rotation = Quaternion.Euler(0, -((float)c["yaw"] + delta), 0);
        var rs = g.GetComponentsInChildren<MeshRenderer>(true);
        // versão de longe (_LOD1) com os MESMOS materiais da de perto (não carrega as texturas duplicadas do _LOD1.glb)
        var pf1 = AssetDatabase.LoadAssetAtPath<GameObject>(A + modelo + "_LOD1.glb"); MeshRenderer[] rs1 = new MeshRenderer[0];
        if (pf1) {
            var g1 = (GameObject)PrefabUtility.InstantiatePrefab(pf1, g.transform); g1.name = "Longe";
            g1.transform.localPosition = Vector3.zero; g1.transform.localRotation = Quaternion.identity; g1.transform.localScale = Vector3.one;
            var porNome = rs.SelectMany(r => r.sharedMaterials).Where(m => m).GroupBy(m => m.name).ToDictionary(x => x.Key, x => x.First());
            rs1 = g1.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in rs1) r.sharedMaterials = r.sharedMaterials.Select(m => m && porNome.TryGetValue(m.name, out var m0) ? m0 : m).ToArray();
        }
        if (cor > 0 && var_[modelo] != null) {
            string parede = (string)var_[modelo]["material"];
            foreach (var r in rs.Concat(rs1)) {
                var ms = r.sharedMaterials; bool mudou = false;
                for (int k = 0; k < ms.Length; k++) if (ms[k] && ms[k].name == parede) { ms[k] = Variante(modelo, cor, ms[k]); mudou = true; }
                if (mudou) r.sharedMaterials = ms;
            }
        }
        foreach (var r in rs1) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        foreach (var r in rs) {
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            if (r.sharedMaterials.Any(m => m && decor.Any(d => m.name.Contains(d)))) continue;
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
            if (!r.GetComponent<MeshCollider>()) { r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; cols++; }
        }
        var lod = g.AddComponent<LODGroup>();
        lod.SetLODs(rs1.Length > 0 ? new[] { new LOD(0.22f, rs), new LOD(0.012f, rs1) } : new[] { new LOD(0.012f, rs) }); lod.RecalculateBounds();
    }
    System.IO.File.WriteAllText(T + "casas_novas_ini.txt", fim < lista.Count ? fim.ToString() : "FIM");
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return $"casas {ini}..{fim - 1} de {lista.Count}; colisores {cols}; próximo={(fim < lista.Count ? fim.ToString() : "FIM")}; cena salva";
} }
