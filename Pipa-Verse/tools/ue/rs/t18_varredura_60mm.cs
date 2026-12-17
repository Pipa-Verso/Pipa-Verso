// T18 (19/11/2026): varredura de faces COPLANARES SOBREPOSTAS (z-fighting) nas fachadas, nas cenas de setor PERTO (o que o jogo mostra).
// Abre as cenas Perto_x_y da faixa (faixa.txt: x0 x1 y0 y1), junta os triângulos verticais (|n.y|<0,35) no mundo, agrupa por plano
// (direção 0,5°, distância 2 cm, quadrícula de 4 m) e mede a área em comum (recorte de polígonos) entre triângulos paralelos, mesma face
// virada, a menos de 6 mm. Saída: tools/pedidos_2026-11-19/t18_vidros_predios/varredura_<x0>_<y0>.tsv. Só leitura: fecha as cenas sem gravar.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t18_vidros_predios/";
  struct Tri { public Vector3 a, b, c, n; public float d; public int r, sub; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em play";
    var cfg = System.IO.File.ReadAllText(PASTA + "faixa.txt").Trim().Split(' ').Select(int.Parse).ToArray();
    var abertas = new List<Scene>();
    for (int x = cfg[0]; x <= cfg[1]; x++) for (int y = cfg[2]; y <= cfg[3]; y++) {
      var p = "Assets/PipaVerse/Gerado/Cidade/Setores/Perto_" + x + "_" + y + ".unity";
      if (!System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + p)) continue;
      abertas.Add(EditorSceneManager.OpenScene(p, OpenSceneMode.Additive));
    }
    var nomes = new List<string>(); var mats = new List<Material[]>(); var lod = new List<string>();
    var tris = new List<Tri>();
    foreach (var sc in abertas) foreach (var g in sc.GetRootGameObjects()) foreach (var mr in g.GetComponentsInChildren<MeshRenderer>(true)) {
      if (!mr.gameObject.activeInHierarchy || !mr.enabled || mr.forceRenderingOff) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var nm = mr.name.ToLower(); if (nm.Contains("arvore") || nm.Contains("palmeira") || nm.Contains("folha") || nm.Contains("planta") || nm.Contains("grama")) continue;
      var m = mf.sharedMesh; Vector3[] V; try { V = m.vertices; } catch { continue; } if (V == null || V.Length == 0) continue;
      int ri = nomes.Count; mats.Add(mr.sharedMaterials);
      var t = mr.transform; nomes.Add(Caminho(t));
      var lg = mr.GetComponentInParent<LODGroup>(true); string li = "-";
      if (lg) { var L = lg.GetLODs(); for (int k = 0; k < L.Length; k++) if (L[k].renderers.Contains(mr)) { li = lg.GetInstanceID() + ":" + k; break; } }
      lod.Add(li);
      var M = t.localToWorldMatrix; var W = new Vector3[V.Length]; for (int i = 0; i < V.Length; i++) W[i] = M.MultiplyPoint3x4(V[i]);
      for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s);
        for (int i = 0; i + 2 < T.Length; i += 3) { var a = W[T[i]]; var b = W[T[i + 1]]; var c = W[T[i + 2]];
          var cr = Vector3.Cross(b - a, c - a); float ar = cr.magnitude; if (ar < 1e-4f) continue; var n = cr / ar;
          if (Mathf.Abs(n.y) > 0.35f) continue;
          tris.Add(new Tri { a = a, b = b, c = c, n = n, d = Vector3.Dot(n, a), r = ri, sub = s }); } }
    }
    var grade = new Dictionary<(int, int, int, int), List<int>>();
    for (int i = 0; i < tris.Count; i++) { var t = tris[i];
      float ang = Mathf.Atan2(t.n.z, t.n.x) * Mathf.Rad2Deg; int ka = Mathf.RoundToInt(ang * 2f); if (ka == 360) ka = -360;
      int kd = Mathf.FloorToInt(t.d / 0.1f);
      var u = new Vector3(-t.n.z, 0, t.n.x).normalized;
      float ua = Vector3.Dot(u, t.a), ub = Vector3.Dot(u, t.b), uc = Vector3.Dot(u, t.c);
      float u0 = Mathf.Min(ua, Mathf.Min(ub, uc)), u1 = Mathf.Max(ua, Mathf.Max(ub, uc));
      float y0 = Mathf.Min(t.a.y, Mathf.Min(t.b.y, t.c.y)), y1 = Mathf.Max(t.a.y, Mathf.Max(t.b.y, t.c.y));
      for (int iu = Mathf.FloorToInt(u0 / 4f); iu <= Mathf.FloorToInt(u1 / 4f); iu++) for (int iy = Mathf.FloorToInt(y0 / 4f); iy <= Mathf.FloorToInt(y1 / 4f); iy++) {
        var key = (ka, kd, iu, iy); if (!grade.TryGetValue(key, out var l)) grade[key] = l = new List<int>(); l.Add(i); } }
    var vistos = new HashSet<long>(); var pares = new Dictionary<string, (double area, Vector3 ex, float dz)>();
    foreach (var kv in grade) {
      var (ka, kd, iu, iy) = kv.Key; var A = kv.Value;
      for (int da = -1; da <= 1; da++) for (int dd = -1; dd <= 1; dd++) {
        int ka2 = ka + da; if (ka2 < -360) ka2 += 720; if (ka2 >= 360) ka2 -= 720;
        if (!grade.TryGetValue((ka2, kd + dd, iu, iy), out var B)) continue;
        foreach (var i in A) foreach (var j in B) { if (j <= i) continue;
          var ti = tris[i]; var tj = tris[j];
          if (Vector3.Dot(ti.n, tj.n) < 0.9995f) continue;
          float dz = Mathf.Abs(Vector3.Dot(ti.n, tj.a) - ti.d); if (dz > 0.06f) continue;
          if (lod[ti.r] != "-" && lod[tj.r] != "-" && lod[ti.r].Split(':')[0] == lod[tj.r].Split(':')[0] && lod[ti.r] != lod[tj.r]) continue;
          long kk = (long)i * 60000000L + j; if (!vistos.Add(kk)) continue;
          double ar = Sobreposicao(ti, tj); if (ar < 0.002) continue;
          string ma = mats[ti.r].Length > ti.sub && mats[ti.r][ti.sub] ? mats[ti.r][ti.sub].name : "?";
          string mb = mats[tj.r].Length > tj.sub && mats[tj.r][tj.sub] ? mats[tj.r][tj.sub].name : "?";
          var s1 = nomes[ti.r] + " [" + ma + "]"; var s2 = nomes[tj.r] + " [" + mb + "]";
          var key = string.CompareOrdinal(s1, s2) < 0 ? s1 + "\t" + s2 : s2 + "\t" + s1;
          pares[key] = pares.TryGetValue(key, out var v) ? (v.area + ar, v.ex, Mathf.Max(v.dz, dz)) : (ar, (ti.a + ti.b + ti.c) / 3f, dz);
        } } }
    foreach (var sc in abertas) EditorSceneManager.CloseScene(sc, true);
    var sb = new StringBuilder("area_m2\tdist_mm\tx\ty\tz\tA\tB\n");
    foreach (var kv in pares.OrderByDescending(k => k.Value.area)) sb.Append(kv.Value.area.ToString("F3") + "\t" + (kv.Value.dz * 1000).ToString("F1") + "\t" + kv.Value.ex.x.ToString("F1") + "\t" + kv.Value.ex.y.ToString("F1") + "\t" + kv.Value.ex.z.ToString("F1") + "\t" + kv.Key + "\n");
    System.IO.File.WriteAllText(PASTA + "perto60mm_" + cfg[0] + "_" + cfg[1] + "_" + cfg[2] + "_" + cfg[3] + ".tsv", sb.ToString());
    return "cenas=" + abertas.Count + " rends=" + nomes.Count + " tris_verticais=" + tris.Count + " pares=" + pares.Count + " area_total=" + pares.Values.Sum(v => v.area).ToString("F1");
  }
  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return t.gameObject.scene.name + ":" + s; }
  static double Sobreposicao(Tri a, Tri b) {
    var n = a.n; var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var v = Vector3.Cross(n, u);
    System.Func<Vector3, Vector2> P = q => new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, v));
    var pa = new List<Vector2> { P(a.a), P(a.b), P(a.c) }; var pb = new List<Vector2> { P(b.a), P(b.b), P(b.c) };
    if (Area(pa) < 0) pa.Reverse(); if (Area(pb) < 0) pb.Reverse();
    var r = pa;
    for (int i = 0; i < 3 && r.Count > 0; i++) { var c0 = pb[i]; var c1 = pb[(i + 1) % 3]; var o = new List<Vector2>();
      for (int k = 0; k < r.Count; k++) { var s = r[k]; var e = r[(k + 1) % r.Count];
        bool ein = Lado(c0, c1, e) >= 0, sin = Lado(c0, c1, s) >= 0;
        if (ein) { if (!sin) o.Add(Inter(s, e, c0, c1)); o.Add(e); } else if (sin) o.Add(Inter(s, e, c0, c1)); }
      r = o; }
    return r.Count < 3 ? 0 : System.Math.Abs(Area(r));
  }
  static float Lado(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
  static Vector2 Inter(Vector2 s, Vector2 e, Vector2 a, Vector2 b) { float d1 = Lado(a, b, s), d2 = Lado(a, b, e); float t = d1 / (d1 - d2); return s + (e - s) * t; }
  static double Area(List<Vector2> p) { double s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += (double)a.x * b.y - (double)b.x * a.y; } return s / 2; }
}
