// Pedido 11/12 item 11 (4ª passada, CORRETOR, 12/12, decisão do coordenador): sai toda árvore com o tronco em CALÇADA ou JUNTO DA RUA (< 2 m do asfalto);
// (também a de calçada feita em volta do tronco: calçada a < 1,5 m) ficam as de canteiro central e as de dentro de parque/praça/terreno. O chão é lido nas MALHAS VISUAIS (material da face sob o tronco), porque em vários
// trechos (borda do Parque Solto) a calçada não tem colisor e o raio de cen_arvores2/3 achava a grama de baixo. ARG = ANALISAR | APLICAR
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text; using System.Text.RegularExpressions;
public static class Script {
  const float C = 4f; static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  class Tri { public Vector2 a, b, c; public float y; public int tipo; }   // tipo 1 rua, 2 calçada, 3 canteiro
  static int TipoMat(string mat, string obj) { string m = (mat ?? "").ToLowerInvariant(), o = obj.ToLowerInvariant();
    if (m.Contains("grama_canteiro") || o.Contains("canteiro") || o.Contains("ilhas")) return 3;
    if (m.Contains("asfalto") || m.Contains("faixa") || o.StartsWith("asfalto")) return 1;
    if (m.Contains("calcada") || m.Contains("meio_fio") || m.Contains("passeio") || o.Contains("calcada")) return 2; return 0; }
  public static string Run() { bool ap = "@ARG@" == "APLICAR";
    var grade = new Dictionary<long, List<Tri>>(); int nTri = 0;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var mats = mr.sharedMaterials; var m = mf.sharedMesh; int[] tipos = Enumerable.Range(0, m.subMeshCount).Select(s => TipoMat(s < mats.Length && mats[s] ? mats[s].name : null, mr.name)).ToArray(); if (tipos.All(t => t == 0)) continue;
      if (mr.bounds.size.y > 6f) continue;   /* só chão (não prédio) */
      var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { if (tipos[s] == 0) continue; var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var Cc = v[t[i+2]]; var n = Vector3.Cross(B - A, Cc - A); if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) < 0.8f) continue;
          var tr = new Tri{ a = new Vector2(A.x, A.z), b = new Vector2(B.x, B.z), c = new Vector2(Cc.x, Cc.z), y = Mathf.Max(A.y, B.y, Cc.y), tipo = tipos[s] }; nTri++;
          int x0 = Mathf.FloorToInt(Mathf.Min(A.x, B.x, Cc.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(A.x, B.x, Cc.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(A.z, B.z, Cc.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(A.z, B.z, Cc.z) / C);
          if ((x1 - x0 + 1) * (z1 - z0 + 1) > 400) continue;
          for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { var k = K(x, z); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<Tri>(); l.Add(tr); } } } }
    IEnumerable<Tri> Perto(Vector2 p, float r) { int x0 = Mathf.FloorToInt((p.x - r) / C), x1 = Mathf.FloorToInt((p.x + r) / C), z0 = Mathf.FloorToInt((p.y - r) / C), z1 = Mathf.FloorToInt((p.y + r) / C);
      for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (grade.TryGetValue(K(x, z), out var l)) foreach (var t in l) yield return t; }
    var rx = new Regex("arvore|árvore|tree|palmeira|palm", RegexOptions.IgnoreCase);
    var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => rx.IsMatch(t.name) && !t.name.ToLowerInvariant().Contains("street") && t.GetComponentInChildren<Renderer>() != null).ToList(); var set = new HashSet<Transform>(ts);
    var arv = ts.Where(t => { var p = t.parent; while (p != null) { if (set.Contains(p)) return false; p = p.parent; } return !t.name.StartsWith("Arvores_") && !t.name.Contains("Mansao"); }).ToList();
    var cont = new Dictionary<string, int>(); var apagar = new List<GameObject>(); var lista = new StringBuilder();
    foreach (var t in arv) { var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var p = new Vector2(b.center.x, b.center.y > -999 ? b.center.z : 0);
      var sob = Perto(p, 0f).Where(x => Dentro(p, x)).OrderByDescending(x => x.y).FirstOrDefault(); int sobT = sob != null ? sob.tipo : 0;
      float dRua = Perto(p, 2f).Where(x => x.tipo == 1).Select(x => Dist(p, x)).DefaultIfEmpty(99f).Min();
      float dCal = Perto(p, 1.5f).Where(x => x.tipo == 2).Select(x => Dist(p, x)).DefaultIfEmpty(99f).Min();   /* calçada feita em volta do tronco (buraco da árvore) */
      string cls = sobT == 3 ? "canteiro" : sobT == 2 ? "calçada" : sobT == 1 ? "rua" : dRua < 2f ? "junto da rua" : dCal < 1.5f ? "calçada" : "parque/terreno";
      var bai = t; while (bai.parent != null && bai.parent.parent != null) bai = bai.parent; string key = cls + ":" + bai.name; cont[key] = cont.TryGetValue(key, out var c) ? c + 1 : 1;
      if (cls == "calçada" || cls == "rua" || cls == "junto da rua") { apagar.Add(t.gameObject); if (lista.Length < 3500) lista.Append($"{t.name}({p.x:F1};{p.y:F1}) {cls}; "); } }
    string res = $"triângulos de chão {nTri} | árvores {arv.Count} | {string.Join(" ", cont.OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value))} | SAEM {apagar.Count}: {lista}";
    if (ap) { foreach (var g in apagar) Object.DestroyImmediate(g); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); res = "APAGADAS " + apagar.Count + " (cena salva) | " + res; }
    return res; }
  static bool Dentro(Vector2 p, Tri t) { float d1 = (p.x - t.b.x) * (t.a.y - t.b.y) - (t.a.x - t.b.x) * (p.y - t.b.y), d2 = (p.x - t.c.x) * (t.b.y - t.c.y) - (t.b.x - t.c.x) * (p.y - t.c.y), d3 = (p.x - t.a.x) * (t.c.y - t.a.y) - (t.c.x - t.a.x) * (p.y - t.a.y);
    return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)); }
  static float Dist(Vector2 p, Tri t) { if (Dentro(p, t)) return 0; float S(Vector2 u, Vector2 w) { var d = w - u; float k = Mathf.Clamp01(Vector2.Dot(p - u, d) / Mathf.Max(1e-9f, d.sqrMagnitude)); return (u + d * k - p).magnitude; } return Mathf.Min(S(t.a, t.b), S(t.b, t.c), S(t.c, t.a)); } }
