// T11 (20/10/2026) — postes da rede elétrica que ficaram DENTRO da pista nova da rua curvada da Laje Nova (agentes_20-10/T11/postes_plano.json):
// leva cada poste para 4,1 m do eixo (mesmo lado, sem girar), com o pé na superfície real da calçada (raio para baixo no ponto novo),
// e deforma junto os fios (RE_Fiacao/Fios_RE_<a>_<b>: peso linear ao longo do vão) e o ramal (RE_Ramais/Ramal_RE_<id>: peso 1 no poste -> 0 na casa).
// As malhas deformadas viram assets novos em Assets/PipaVerse/Cenario/RedeEletrica/T11/. Fora do Play. ARG: ver | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  static float D2(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "aplicar"; var log = new List<string>();
    var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T11/";
    var plano = JArray.Parse(System.IO.File.ReadAllText(D + "postes_plano.json"));
    var re = GameObject.Find("ReeloCityBairros/RedeEletrica").transform; var cena = re.gameObject.scene;
    var pastaA = "Assets/PipaVerse/Cenario/RedeEletrica/T11"; if (aplicar && !AssetDatabase.IsValidFolder(pastaA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "T11");
    var posAntes = new Dictionary<string, Vector3>(); var delta = new Dictionary<string, Vector3>();
    foreach (JObject e in plano) {
      var go = GameObject.Find((string)e["raiz"]); if (!go) { log.Add("não achei " + e["raiz"]); continue; }
      var t = go.transform; var alvo = new Vector3((float)e["para"][0], 0, (float)e["para"][2]);
      // pé na superfície real (ignora o próprio poste e coisas finas)
      float y = float.NaN; string sup = "-";
      foreach (var h in Physics.RaycastAll(alvo + Vector3.up * 40, Vector3.down, 80, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
        if (h.collider.transform.IsChildOf(t)) continue; var c = Cam(h.collider.transform);
        if (c.Contains("Calcada") || c.Contains("Asfalto") || c.Contains("Patamar") || c.Contains("Chao") || c.Contains("MalhaViaria")) { y = h.point.y; sup = h.collider.name; break; } }
      if (float.IsNaN(y)) { log.Add($"{t.name}: sem chão no alvo, pulei"); continue; }
      if (!sup.Contains("Calcada")) log.Add($"AVISO {t.name}: alvo cai em '{sup}' (não é calçada)");
      // pé do poste: menor y dos vértices relativos ao pivô
      float pe = float.MaxValue; foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) pe = Mathf.Min(pe, mf.transform.TransformPoint(v).y);
      var d = new Vector3(alvo.x - t.position.x, y - pe, alvo.z - t.position.z);
      posAntes[t.name.Replace("Poste_RE_", "")] = t.position; delta[t.name.Replace("Poste_RE_", "")] = d;
      log.Add($"{t.name}: {t.position} -> {t.position + d} (sobre {sup}, Δ {d})");
      if (aplicar) { Undo.RecordObject(t, "T11"); t.position += d; EditorUtility.SetDirty(t); }
    }
    // fios e ramais
    int nm = 0;
    foreach (Transform grupo in new[] { re.Find("RE_Fiacao"), re.Find("RE_Ramais") }) {
      if (!grupo) continue;
      foreach (Transform obj in grupo) {
        var ids = System.Text.RegularExpressions.Regex.Matches(obj.name, @"\d{4}").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).ToList();
        var mov = ids.Where(i => delta.ContainsKey(i)).ToList(); if (mov.Count == 0) continue;
        bool ramal = obj.name.StartsWith("Ramal");
        // posição (antes) dos postes do vão
        Vector3 PosDe(string id) { if (posAntes.TryGetValue(id, out var p)) return p; var o = re.Find("RE_Postes/Poste_RE_" + id); return o ? o.position : Vector3.zero; }
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>()) {
          if (!mf.sharedMesh) continue; var src = mf.sharedMesh; var V = src.vertices; var W = new Vector3[V.Length];
          float Lr = 0; if (ramal) { var p0 = PosDe(ids[0]); foreach (var v in V) Lr = Mathf.Max(Lr, D2(mf.transform.TransformPoint(v), p0)); }
          for (int i = 0; i < V.Length; i++) {
            var w = mf.transform.TransformPoint(V[i]); var dd = Vector3.zero;
            if (ramal) { var p0 = PosDe(ids[0]); float k = 1f - Mathf.Clamp01(D2(w, p0) / Mathf.Max(Lr, 0.01f)); dd = delta[ids[0]] * k; }
            else { var a = PosDe(ids[0]); var b = PosDe(ids[1]); float da = D2(w, a), db = D2(w, b); float ka = db / Mathf.Max(da + db, 1e-4f);
              if (delta.ContainsKey(ids[0])) dd += delta[ids[0]] * ka; if (delta.ContainsKey(ids[1])) dd += delta[ids[1]] * (1 - ka); }
            W[i] = mf.transform.InverseTransformPoint(w + dd);
          }
          nm++; log.Add($"  malha {Cam(mf.transform).Replace("ReeloCityBairros/RedeEletrica/", "")} ({V.Length} v) acompanha {string.Join("+", mov)}");
          if (aplicar) {
            var nova = Object.Instantiate(src); nova.name = src.name + "_T11"; nova.vertices = W; nova.RecalculateBounds();
            var caminho = pastaA + "/" + mf.gameObject.name.Replace("/", "_") + "_T11.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(caminho)) AssetDatabase.DeleteAsset(caminho);
            AssetDatabase.CreateAsset(nova, caminho); Undo.RecordObject(mf, "T11"); mf.sharedMesh = nova; EditorUtility.SetDirty(mf);
          }
        }
      }
    }
    if (aplicar) { AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      int n115 = System.IO.File.ReadLines(System.IO.Path.GetFullPath(cena.path)).Count(l => l.StartsWith("--- !u!115")); log.Add($"salva={ok} !u!115={n115}"); }
    System.IO.File.WriteAllText(D + (aplicar ? "postes_aplicar_log.txt" : "postes_ver_log.txt"), string.Join("\n", log));
    return $"{delta.Count} postes, {nm} malhas | " + string.Join(" | ", log.Take(12));
  }
}
