// T15 passo 2 (sobras de balaustrada no meio da calçada) 20/10/2026 (Eduardo: "mureta sem sentido no meio da rua", Laje Nova). ARG = simular | aplicar  (só fora do Play; um passo atômico que salva a cena)
// 1) Rampa_Guarda_corpos: remove o muro onde ele está sobre asfalto/calçada SEM desnível (piso no mesmo nível dos dois
//    lados, queda < 0,5 m em 8 direções a 1,8 m) e fecha cada ponta cortada com um pilar de concreto.
// 2) Guarda_corpos (balaustrada): remove as peças inteiras que estão no meio da rua/calçada sem desnível.
// 3) Guarda_corpos_T15_bordas: balaustrada nova (mesmo desenho do gerador: mureta 0,3, balaústres 0,22, corrimão 1,1 m,
//    pilar a cada 3 m) na BORDA real das calçadas onde há queda >= 1 m sem proteção, nas duas regiões das muretas tiradas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "simular";
  static List<Collider> chao = new List<Collider>(), pisos = new List<Collider>();
  static Dictionary<Vector3Int, float> cache = new Dictionary<Vector3Int, float>();
  static float G(Vector3 q, float yref) {
    var k = new Vector3Int(Mathf.RoundToInt(q.x * 4), Mathf.RoundToInt(yref * 2), Mathf.RoundToInt(q.z * 4));
    if (cache.TryGetValue(k, out var v)) return v;
    float best = Gx(q.x, q.z, yref); cache[k] = best; return best;
  }
  static float Gx(float x, float z, float yref) { float best = -999; foreach (var c in chao) if (c.Raycast(new Ray(new Vector3(x, yref + 2.5f, z), Vector3.down), out var h, 40) && h.point.y > best) best = h.point.y; return best; }
  static bool SobrePiso(Vector3 w, out float y) {
    y = 0;
    foreach (var p in pisos) if (p.Raycast(new Ray(new Vector3(w.x, w.y + 0.3f, w.z), Vector3.down), out var h, 1.9f)) { y = h.point.y; return true; }
    return false;
  }
  static bool Cruza(Vector3 w) {
    if (!SobrePiso(w, out var y0)) return false;
    var c = new Vector3(w.x, y0, w.z); int mesmo = 0; float queda = 0;
    for (int a = 0; a < 8; a++) {
      var d = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward; float g1 = G(c + d * 1.8f, y0), g2 = G(c - d * 1.8f, y0);
      if (Mathf.Abs(g1 - y0) < 0.45f && Mathf.Abs(g2 - y0) < 0.45f) mesmo++;
      queda = Mathf.Max(queda, Mathf.Max(y0 - g1, y0 - g2));
    }
    return mesmo >= 3 && queda < 0.5f;
  }
  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));

  // ---------- caixa orientada (centro xz, direção, comprimento, largura, y0..y1) com normais e UV planar
  class Malha { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int>[] t = { new List<int>(), new List<int>() }; }
  static void Caixa(Malha m, Matrix4x4 w2l, Vector3 c, Vector2 dir, float comp, float larg, float y0, float y1, int sub) {
    var d = new Vector3(dir.x, 0, dir.y).normalized; var nn = new Vector3(-d.z, 0, d.x);
    Vector3 P(float a, float b, float y) => new Vector3(c.x, 0, c.z) + d * a + nn * b + Vector3.up * y;
    float A = comp / 2, B = larg / 2;
    var faces = new (Vector3[] q, Vector3 nr)[] {
      (new[]{P(-A,-B,y1),P(-A,B,y1),P(A,B,y1),P(A,-B,y1)}, Vector3.up), (new[]{P(-A,-B,y0),P(A,-B,y0),P(A,B,y0),P(-A,B,y0)}, Vector3.down),
      (new[]{P(-A,-B,y0),P(-A,-B,y1),P(A,-B,y1),P(A,-B,y0)}, -nn), (new[]{P(A,B,y0),P(A,B,y1),P(-A,B,y1),P(-A,B,y0)}, nn),
      (new[]{P(A,-B,y0),P(A,-B,y1),P(A,B,y1),P(A,B,y0)}, d), (new[]{P(-A,B,y0),P(-A,B,y1),P(-A,-B,y1),P(-A,-B,y0)}, -d) };
    foreach (var f in faces) {
      int b0 = m.v.Count; var ln = w2l.MultiplyVector(f.nr).normalized;
      foreach (var p in f.q) { m.v.Add(w2l.MultiplyPoint3x4(p)); m.n.Add(ln); m.uv.Add(Mathf.Abs(f.nr.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(Vector3.Dot(p, new Vector3(-f.nr.z, 0, f.nr.x)), p.y)); }
      // ordem: garante normal geométrica = nr
      var gn = Vector3.Cross(f.q[1] - f.q[0], f.q[2] - f.q[0]);
      if (Vector3.Dot(gn, f.nr) >= 0) m.t[sub].AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 });
      else m.t[sub].AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 3, b0 + 2 });
    }
  }
  // ---------- bordas sem proteção
  static readonly (string nome, Rect r, float y)[] REG = { ("RuaAltaNorte", Rect.MinMaxRect(-126, 352, -97, 367), 12.4f), ("RuaMedia", Rect.MinMaxRect(-93, 309, -54, 331), 6.2f) };
  static List<Vector4> Bordas(Rect r, float yref, HashSet<Collider> ignorar) {
    var res = new List<Vector4>(); var dirs = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
    for (float x = r.xMin; x <= r.xMax; x += 0.5f) for (float z = r.yMin; z <= r.yMax; z += 0.5f) {
      float g = Gx(x, z, yref); if (Mathf.Abs(g - yref) > 1.0f) continue;
      foreach (var d in dirs) {
        float g2 = Gx(x + d.x * 0.5f, z + d.y * 0.5f, g); if (g2 > g - 1.0f) continue;
        float a = 0, b = 0.5f; for (int k = 0; k < 8; k++) { float m = (a + b) / 2; if (Gx(x + d.x * m, z + d.y * m, g) > g - 0.3f) a = m; else b = m; }
        var e = new Vector3(x + d.x * a, g, z + d.y * a);
        if (res.Any(q => (new Vector3(q.x, q.y, q.z) - e).sqrMagnitude < 0.09f)) continue;
        bool prot = Physics.OverlapCapsule(e + Vector3.up * 0.3f, e + Vector3.up * 1.1f, 0.9f, ~0, QueryTriggerInteraction.Ignore).Any(o => !chao.Contains(o) && !ignorar.Contains(o));
        if (!prot) res.Add(new Vector4(e.x, e.y, e.z, g - Gx(e.x + d.x * 1.0f, e.z + d.y * 1.0f, g)));
      }
    }
    return res;
  }
  static List<List<Vector3>> Cadeias(List<Vector4> pts) {
    var livres = pts.Select(p => new Vector3(p.x, p.y, p.z)).ToList(); var out_ = new List<List<Vector3>>();
    while (livres.Count > 0) {
      var l = new List<Vector3> { livres[0] }; livres.RemoveAt(0);
      for (int lado = 0; lado < 2; lado++) while (true) {
        var ponta = lado == 0 ? l[l.Count - 1] : l[0]; int bi = -1; float bd = 0.9f;
        for (int i = 0; i < livres.Count; i++) { float d = Vector3.Distance(livres[i], ponta); if (d < bd) { bd = d; bi = i; } }
        if (bi < 0) break; if (lado == 0) l.Add(livres[bi]); else l.Insert(0, livres[bi]); livres.RemoveAt(bi);
      }
      float comp = 0; for (int i = 1; i < l.Count; i++) comp += Vector3.Distance(l[i], l[i - 1]);
      if (comp >= 2.0f) out_.Add(l);
    }
    return out_;
  }
  static List<Vector3> Suavizar(List<Vector3> l) {
    var s = new List<Vector3>();
    for (int i = 0; i < l.Count; i++) { int a = Mathf.Max(0, i - 2), b = Mathf.Min(l.Count - 1, i + 2); var m = Vector3.zero; for (int k = a; k <= b; k++) m += l[k]; s.Add(m / (b - a + 1)); }
    s[0] = l[0]; s[s.Count - 1] = l[l.Count - 1];
    // reamostra a 0,5 m
    var r = new List<Vector3> { s[0] }; float acc = 0;
    for (int i = 1; i < s.Count; i++) { var a = s[i - 1]; var b = s[i]; float L = Vector3.Distance(a, b); float t = 0.5f - acc;
      while (t <= L) { r.Add(Vector3.Lerp(a, b, t / L)); t += 0.5f; } acc = L - (t - 0.5f); }
    if (Vector3.Distance(r[r.Count - 1], s[s.Count - 1]) > 0.1f) r.Add(s[s.Count - 1]);
    return r;
  }

  public static string Run() {
    if (Application.isPlaying || EditorApplication.isCompiling) return "em Play/compilando — abortado";
    var sb = new StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform;
    var zona = new Bounds(new Vector3(-10, 8, 330), new Vector3(300, 40, 200));
    foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
      if (!col.enabled || !col.gameObject.activeInHierarchy || !col.bounds.Intersects(zona)) continue;
      var n = col.name; bool p = n.Contains("Asfalto") || n.Contains("Calcada"); if (p) pisos.Add(col);
      if (p || n.StartsWith("Chao") || n.StartsWith("Patamar") || n.StartsWith("Laje_Principal") || n.StartsWith("Praca_Piso") || n.StartsWith("Patio")) chao.Add(col);
    }
    var t = raiz.Find("Guarda_corpos"); var m = t.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
    var subs = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) subs.Add(m.GetTriangles(s));
    var usados = subs.SelectMany(x => x).Distinct().ToArray();
    var par = Enumerable.Range(0, V.Length).ToArray();
    int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
    void Un(int a, int b) { a = F(a); b = F(b); if (a != b) par[a] = b; }
    var pk = new Dictionary<Vector3Int, int>(); foreach (var i in usados) { var k = K(V[i]); if (pk.TryGetValue(k, out var j)) Un(i, j); else pk[k] = i; }
    foreach (var tr in subs) for (int i = 0; i < tr.Length; i += 3) { Un(tr[i], tr[i + 1]); Un(tr[i], tr[i + 2]); }
    var grupos = usados.GroupBy(i => F(i)).ToDictionary(g => g.Key, g => g.ToList());
    var fora = new HashSet<int>();
    foreach (var kv in grupos) {
      var l = kv.Value; float lo = l.Min(i => W[i].y); var baixo = l.Where(i => W[i].y < lo + 0.1f).Select(i => W[i]).ToList();
      if (baixo.Any(p => Cruza(new Vector3(p.x, lo + 0.45f, p.z)))) { fora.Add(kv.Key); sb.Append($"   peça em ({baixo.Average(p => p.x):F1},{lo:F2},{baixo.Average(p => p.z):F1}) {l.Count} v\n"); }
    }
    var novos = subs.Select(tr => { var l = new List<int>(); for (int i = 0; i < tr.Length; i += 3) if (!fora.Contains(F(tr[i]))) { l.Add(tr[i]); l.Add(tr[i + 1]); l.Add(tr[i + 2]); } return l; }).ToList();
    sb.Append($"Guarda_corpos passo 2: removidas {fora.Count} peças\n");
    if (ARG == "aplicar" && fora.Count > 0) {
      for (int s = 0; s < novos.Count; s++) m.SetTriangles(novos[s], s); m.RecalculateBounds(); EditorUtility.SetDirty(m);
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      EditorUtility.SetDirty(t.gameObject); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
      sb.Append("cena salva=" + EditorSceneManager.SaveScene(raiz.gameObject.scene) + "\n");
    }
    return sb.ToString();
  }
}
