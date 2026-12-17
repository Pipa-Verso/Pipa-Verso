// [17/10/2026] Casas novas — COLOCA as casas aprovadas no Blender (plano_quadras_FINAL_2026-10-17 + plano_bairros_APROVADO) em
// ReeloCityBairros/CasasNovas/{Quadras,Praca,LajeNova}: um prefab .glb por casa (Assets/PipaVerse/Cenario/CasasNovas),
// parede na variante de cor (material próprio em CasasNovas/Materiais, textura repintada ou cor), MeshCollider nas peças
// sólidas, static, LODGroup (some de longe). Em lotes: tools/casas_novas/casas_novas_ini.txt (0 = recomeça e apaga CasasNovas).
// Posição: plano X,Y = Unity x,z; quadras assentam no chão por raio; bairros usam a cota do plano. Giro = -(yaw + DELTA).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
using Newtonsoft.Json.Linq;
public static class Script {
  static readonly Dictionary<GameObject, float> baseCache = new Dictionary<GameObject, float>();
  /// <summary>Altura (no espaço do prefab) onde o CORPO do modelo encosta no chão: para cada célula de 0,5 m da planta o
  /// fundo da geometria; a base é o 10º percentil (peça solta que ocupa menos de 10% da planta não define a base).</summary>
  static float BaseCorpo(GameObject pf) {
    if (baseCache.TryGetValue(pf, out var b0)) return b0;
    var fundo = new Dictionary<long, float>(); const float C = 0.5f;
    foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true)) {
      if (!mf.sharedMesh) continue; var M = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
      var vs = mf.sharedMesh.vertices; var ts = mf.sharedMesh.triangles; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
      for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 a = vs[ts[k]], bb = vs[ts[k + 1]], c = vs[ts[k + 2]]; float ymin = Mathf.Min(a.y, bb.y, c.y);
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, bb.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, bb.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, bb.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, bb.z, c.z) / C);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
        for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = ((long)ix << 32) ^ (uint)iz; if (!fundo.TryGetValue(kk, out var f) || ymin < f) fundo[kk] = ymin; } }
    }
    var fs = fundo.Values.OrderBy(v => v).ToList(); float r = fs.Count > 0 ? Mathf.Max(0f, fs[Mathf.FloorToInt(0.10f * (fs.Count - 1))]) : 0f;
    baseCache[pf] = r; return r;
  }
  public static string Run() {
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
        // 05/11/2026 (Q2, casas flutuando): o pivô do .glb fica no vértice mais baixo do arquivo, que em alguns modelos é uma peça
        // solta (Praca_Casa1: grade de janela WindowsBar caída na origem → corpo 0,48 m acima; Mecanica: props → prédio 0,84 m
        // acima). A cota/raio dá o CHÃO; desconta a base do corpo do modelo (10º percentil do fundo por célula de 0,5 m da planta).
        y -= BaseCorpo(pf);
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
