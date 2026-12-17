// [19/10/2026] Conserto do zigue-zague (Eduardo: "triângulos misturando as malhas e texturas" na calçada): a 1ª divisão por bairro
// usava o centro de CADA triângulo na caixa do bairro, e a borda da caixa passava no meio de calçadas compridas.
// Agora: CALÇADA = cada pedaço contínuo (vértices soldados por posição, 1 cm) inteiro num bairro só (o do centro do pedaço);
// ASFALTO = cada triângulo vai para o bairro da VIA mais próxima (eixos de malha_viaria.json; a via é do bairro onde fica o
// meio dela), então a troca de textura só acontece atravessando a rua no cruzamento, nunca ao longo dela. Fora do Play; salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  static readonly (string n, float x0, float x1, float z0, float z1)[] CX = {
    ("Vila", -95, 90, -110, 74), ("LajeNova", -180, 160, 208, 439), ("Centro", 203, 539, 208, 534), ("Arena", 199, 542, -105, 168) };
  static string Bairro(float x, float z) { foreach (var b in CX) if (x >= b.x0 && x <= b.x1 && z >= b.z0 && z <= b.z1) return b.n; return ""; }
  static int Achar(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string MATS = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/";
    Material L(string n) => AssetDatabase.LoadAssetAtPath<Material>(MATS + n + ".mat");
    var mAsf = new Dictionary<string, Material> { { "Vila", L("Rua_Asfalto_Vila") }, { "Centro", L("Rua_Asfalto_Centro") }, { "LajeNova", L("Rua_Asfalto_LajeNova") }, { "", L("Rua_Asfalto") } };
    var mCal = new Dictionary<string, Material> { { "Vila", L("Rua_Calcada_Vila") }, { "LajeNova", L("Rua_Calcada_LajeNova") }, { "Centro", L("Rua_Calcada_Centro") }, { "Arena", L("Rua_Calcada_Arena") }, { "", L("Rua_Calcada") } };
    if (mAsf.Values.Concat(mCal.Values).Any(m => !m)) return "ERRO: material Rua_* faltando";
    // eixos das vias, amostrados a cada ~2 m, com o bairro do meio da via
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var amostras = new List<(Vector2 p, string b)>();
    foreach (var e in (JArray)J["_eixos"]) {
      var pts = ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList(); if (pts.Count < 2) continue;
      float tot = 0; for (int i = 1; i < pts.Count; i++) tot += Vector2.Distance(pts[i - 1], pts[i]);
      float acc = 0; Vector2 meio = pts[0];
      for (int i = 1; i < pts.Count; i++) { float d = Vector2.Distance(pts[i - 1], pts[i]); if (acc + d >= tot / 2) { meio = Vector2.Lerp(pts[i - 1], pts[i], (tot / 2 - acc) / Mathf.Max(d, 1e-4f)); break; } acc += d; }
      var b = Bairro(meio.x, meio.y); if (b == "Arena") b = "";
      for (int i = 1; i < pts.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(pts[i - 1], pts[i]) / 2f)); for (int k = 0; k <= n; k++) amostras.Add((Vector2.Lerp(pts[i - 1], pts[i], k / (float)n), b)); }
    }
    // grade para achar a amostra mais próxima rápido
    var grade = new Dictionary<(int, int), List<int>>(); const float C = 20f;
    for (int i = 0; i < amostras.Count; i++) { var key = (Mathf.FloorToInt(amostras[i].p.x / C), Mathf.FloorToInt(amostras[i].p.y / C)); if (!grade.TryGetValue(key, out var l)) grade[key] = l = new List<int>(); l.Add(i); }
    string ViaMaisPerto(Vector2 q) {
      int gx = Mathf.FloorToInt(q.x / C), gz = Mathf.FloorToInt(q.y / C); float melhor = float.MaxValue; string b = "";
      for (int r = 0; r < 6; r++) { for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) { if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue; if (!grade.TryGetValue((gx + dx, gz + dz), out var l)) continue; foreach (var i in l) { float d = (amostras[i].p - q).sqrMagnitude; if (d < melhor) { melhor = d; b = amostras[i].b; } } } if (melhor < (r * C) * (r * C)) break; }
      return b;
    }
    var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("MalhaViaria"); if (!raiz) return "ERRO: sem MalhaViaria";
    var log = new System.Text.StringBuilder();
    foreach (Transform t in raiz) {
      var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); if (!mr || !mf || !mf.sharedMesh) continue;
      var m0 = mr.sharedMaterials[0]; bool asf = mAsf.Values.Contains(m0), cal = mCal.Values.Contains(m0);
      if (!asf && !cal) continue;
      var mesh = mf.sharedMesh; var V = mesh.vertices; int nsub = mesh.subMeshCount;
      var parede = mesh.GetTriangles(nsub - 1); var paredeMat = mr.sharedMaterials[nsub - 1];
      var topo = new List<int>(); for (int s = 0; s < nsub - 1; s++) topo.AddRange(mesh.GetTriangles(s));
      int nt = topo.Count / 3; var reg = new string[nt];
      if (asf) {
        for (int i = 0; i < nt; i++) { var c = (V[topo[3 * i]] + V[topo[3 * i + 1]] + V[topo[3 * i + 2]]) / 3f; c = t.TransformPoint(c); reg[i] = ViaMaisPerto(new Vector2(c.x, c.z)); }
      } else {
        // pedaços contínuos: solda por posição (1 cm) e une triângulos que dividem vértice
        var id = new Dictionary<(int, int, int), int>(); var vid = new int[topo.Count];
        for (int i = 0; i < topo.Count; i++) { var v = V[topo[i]]; var k = (Mathf.RoundToInt(v.x * 100), Mathf.RoundToInt(v.y * 100), Mathf.RoundToInt(v.z * 100)); if (!id.TryGetValue(k, out var n)) id[k] = n = id.Count; vid[i] = n; }
        var pai = Enumerable.Range(0, id.Count).ToArray();
        for (int i = 0; i < nt; i++) { int a = Achar(pai, vid[3 * i]); for (int q = 1; q < 3; q++) { int b2 = Achar(pai, vid[3 * i + q]); if (a != b2) pai[b2] = a; } }
        var soma = new Dictionary<int, (Vector3 s, float a)>(); var comp = new int[nt]; var areaB = new Dictionary<(int, string), float>();
        for (int i = 0; i < nt; i++) {
          comp[i] = Achar(pai, vid[3 * i]); Vector3 p0 = V[topo[3 * i]], p1 = V[topo[3 * i + 1]], p2 = V[topo[3 * i + 2]];
          float ar = Vector3.Cross(p1 - p0, p2 - p0).magnitude * 0.5f; var c = (p0 + p1 + p2) / 3f;
          soma[comp[i]] = soma.TryGetValue(comp[i], out var sv) ? (sv.s + c * ar, sv.a + ar) : (c * ar, ar);
          var cw = t.TransformPoint(c); var bb = Bairro(cw.x, cw.z); var key = (comp[i], bb); areaB[key] = (areaB.TryGetValue(key, out var ab) ? ab : 0f) + ar;
        }
        // o pedaço só é do bairro se >= 80% da área dele estiver dentro do bairro (o anel de fora da cidade fica no "restante")
        var bairroComp = soma.ToDictionary(k => k.Key, k => { var m = areaB.Where(x => x.Key.Item1 == k.Key).OrderByDescending(x => x.Value).First(); return m.Value >= 0.8f * k.Value.a ? m.Key.Item2 : ""; });
        for (int i = 0; i < nt; i++) reg[i] = bairroComp[comp[i]];
        log.Append($"[{t.name}: {soma.Count} pedaços] ");
      }
      var grupos = new Dictionary<string, List<int>>();
      for (int i = 0; i < nt; i++) { if (!grupos.TryGetValue(reg[i], out var l)) grupos[reg[i]] = l = new List<int>(); l.Add(topo[3 * i]); l.Add(topo[3 * i + 1]); l.Add(topo[3 * i + 2]); }
      // rua pequena: tudo no bairro da maioria (sem lasca)
      if (topo.Count < 3000 && grupos.Count > 1) { var maior = grupos.OrderByDescending(g => g.Value.Count).First().Key; grupos = new Dictionary<string, List<int>> { { maior, topo } }; }
      var chaves = grupos.Keys.OrderBy(k => k).ToList();
      mesh.subMeshCount = chaves.Count + 1;
      for (int s = 0; s < chaves.Count; s++) mesh.SetTriangles(grupos[chaves[s]], s, false);
      mesh.SetTriangles(parede, chaves.Count, false); mesh.RecalculateBounds();
      var mats = chaves.Select(k => asf ? mAsf[k] : mCal[k]).ToList(); mats.Add(paredeMat);
      mr.sharedMaterials = mats.ToArray(); EditorUtility.SetDirty(mesh); EditorUtility.SetDirty(mr);
      log.Append($"{t.name}: " + string.Join("+", chaves.Select(k => (k == "" ? "resto" : k) + " " + grupos[k].Count / 3)) + "; ");
    }
    AssetDatabase.SaveAssets();
    var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena);
    return log + " | salva=" + EditorSceneManager.SaveScene(cena);
  }
}
