// T15 20/10/2026 (Eduardo: "mureta sem sentido no meio da rua", Laje Nova). ARG = simular | aplicar  (só fora do Play; um passo atômico que salva a cena)
// 1) Rampa_Guarda_corpos: remove o muro onde ele está sobre asfalto/calçada SEM desnível (piso no mesmo nível dos dois
//    lados, queda < 0,5 m em 8 direções a 1,8 m) e fecha cada ponta cortada com um pilar de concreto.
// 2) Guarda_corpos (balaustrada): remove as peças inteiras que estão no meio da rua/calçada sem desnível.
// 3) Guarda_corpos_T15_bordas: balaustrada nova (mesmo desenho do gerador: mureta 0,3, balaústres 0,22, corrimão 1,1 m,
//    pilar a cada 3 m) na BORDA real das calçadas onde há queda >= 1 m sem proteção, nas duas regiões das muretas tiradas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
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
  static readonly (string nome, Rect r, float y)[] REG = { ("RuaAltaNorte", Rect.MinMaxRect(-126, 352, -97, 367), 12.4f), ("RuaMedia", Rect.MinMaxRect(-93, 309, -54, 331), 6.2f), ("Leste", Rect.MinMaxRect(84, 352, 108, 386), 12.4f) };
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
    var tGuarda = raiz.Find("Guarda_corpos"); var tRampa = raiz.Find("Rampa_Guarda_corpos");
    // ---------- 3a) bordas medidas ANTES de mexer (ignorando as peças que serão removidas — elas não estão na borda)
    var tBordas = raiz.Find("Guarda_corpos_T15_bordas");
    var ignorar = new HashSet<Collider>(tGuarda.GetComponents<Collider>().Concat(tRampa.GetComponents<Collider>()).Concat(tBordas ? tBordas.GetComponents<Collider>() : new Collider[0]));
    const string ORIG = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
    var mRampaOrig = AssetDatabase.LoadAssetAtPath<Mesh>(ORIG + "Rampa_Guarda_corpos_af2.asset"); var mGuardaOrig = AssetDatabase.LoadAssetAtPath<Mesh>(ORIG + "T12/T12_Bairro_LajeNova_Guarda_corpos.asset");
    if (!mRampaOrig || !mGuardaOrig) return "malhas originais não achadas";
    // as balaustradas que ficam também protegem: as peças que ficam são testadas por raio de 0,9 m na malha nova depois; aqui
    // ignoramos as duas malhas e descontamos depois os pontos a < 0,9 m de peças que ficam.
    var linhas = new List<(string, List<Vector3>)>();
    foreach (var reg in REG) foreach (var l in Cadeias(Bordas(reg.r, reg.y, ignorar))) linhas.Add((reg.nome, l));

    // ---------- 1) Rampa_Guarda_corpos
    Mesh novaRampa = null;
    {
      var t = tRampa; var m = mRampaOrig;
      var V = m.vertices; var N = m.normals; var U = m.uv; var T = m.triangles; var W = V.Select(v => t.TransformPoint(v)).ToArray();
      var manter = new List<int>(); var tiradoV = new HashSet<Vector3Int>(); int tirados = 0;
      // decisão por "estação": cada triângulo segue o triângulo de TOPO mais próximo (xz) -> topo, laterais e fundo de um
      // mesmo trecho saem juntos (antes o corte por triângulo deixava o topo aberto/serrilhado na transição)
      var topo = new List<(Vector2 c, bool fora)>(); var hor = new List<Vector3>();
      for (int i = 0; i < T.Length; i += 3) {
        var nrm = Vector3.Cross(W[T[i + 1]] - W[T[i]], W[T[i + 2]] - W[T[i]]).normalized; if (Mathf.Abs(nrm.y) < 0.7f) continue;
        hor.Add((W[T[i]] + W[T[i + 1]] + W[T[i + 2]]) / 3f);
      }
      foreach (var c in hor) {
        bool ehTopo = hor.Any(o => c.y - o.y > 1.0f && c.y - o.y < 1.9f && new Vector2(o.x - c.x, o.z - c.z).sqrMagnitude < 0.6f * 0.6f);
        if (ehTopo) topo.Add((new Vector2(c.x, c.z), Cruza(new Vector3(c.x, c.y - 1.05f, c.z))));
      }
      for (int i = 0; i < T.Length; i += 3) {
        var c = (W[T[i]] + W[T[i + 1]] + W[T[i + 2]]) / 3f; var c2 = new Vector2(c.x, c.z);
        var dec = topo.OrderBy(q => (q.c - c2).sqrMagnitude).First().fora;
        if (dec) { tirados++; for (int e = 0; e < 3; e++) tiradoV.Add(K(V[T[i + e]])); }
        else { manter.Add(T[i]); manter.Add(T[i + 1]); manter.Add(T[i + 2]); }
      }
      // pontas: vértices mantidos que encostam em triângulo removido -> agrupa (1,5 m) -> pilar de concreto 0,5 x 0,5 que fecha o corte
      var pontaV = manter.Distinct().Where(i => tiradoV.Contains(K(V[i]))).Select(i => W[i]).ToList();
      var grupos = new List<List<Vector3>>();
      foreach (var p in pontaV) { var g = grupos.FirstOrDefault(gr => gr.Any(q => Vector2.Distance(new Vector2(q.x, q.z), new Vector2(p.x, p.z)) < 1.5f)); if (g == null) grupos.Add(g = new List<Vector3>()); g.Add(p); }
      var mal = new Malha(); var w2l = t.worldToLocalMatrix; var keptW = manter.Distinct().Select(i => W[i]).ToList();
      foreach (var g in grupos) {
        var c = new Vector3(g.Average(p => p.x), 0, g.Average(p => p.z)); float y0 = g.Min(p => p.y), y1 = g.Max(p => p.y);
        var viz = keptW.Where(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z)) < 2.5f).ToList();
        // direção do muro = maior autovetor (xz) dos vértices vizinhos mantidos
        float sxx = 0, szz = 0, sxz = 0; var mc = new Vector2(viz.Average(p => p.x), viz.Average(p => p.z));
        foreach (var p in viz) { float dx = p.x - mc.x, dz = p.z - mc.y; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
        float ang = 0.5f * Mathf.Atan2(2 * sxz, sxx - szz); var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        var perto = viz.Where(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z)) < 1.0f).ToList();
        if (perto.Count > 0) { y0 = Mathf.Min(y0, perto.Min(p => p.y)); y1 = Mathf.Max(y1, perto.Max(p => p.y)); }
        Caixa(mal, w2l, c, dir, 0.5f, 0.5f, y0 - 0.02f, y1 + 0.08f, 0);
        sb.Append($"   pilar de ponta em ({c.x:F1},{y0:F2}..{y1:F2},{c.z:F1})\n");
      }
      var vl = V.ToList(); var nl = N.ToList(); var ul = U.ToList(); int b0 = vl.Count;
      vl.AddRange(mal.v); nl.AddRange(mal.n); ul.AddRange(mal.uv); manter.AddRange(mal.t[0].Select(i => i + b0));
      sb.Append($"Rampa_Guarda_corpos: tris {T.Length / 3} -> {manter.Count / 3} (removidos {tirados}, + {grupos.Count} pilares de ponta)\n");
      novaRampa = new Mesh { name = "Rampa_Guarda_corpos_t15", indexFormat = vl.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
      novaRampa.SetVertices(vl); novaRampa.SetNormals(nl); novaRampa.SetUVs(0, ul); novaRampa.SetTriangles(manter, 0); novaRampa.RecalculateBounds(); novaRampa.RecalculateTangents();
    }
    var nova = new Malha(); var raizW2L = raiz.worldToLocalMatrix; int nLinhas = 0; float total = 0; var todas = new List<(string, List<Vector3>)>();
    int redundantes = 0;
    // ---------- 2) Guarda_corpos
    Mesh novaGuarda = null; var restantes = new List<Vector3>();
    {
      var t = tGuarda; var m = mGuardaOrig; var V = m.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray();
      var par = Enumerable.Range(0, V.Length).ToArray();
      int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
      void Un(int a, int b) { a = F(a); b = F(b); if (a != b) par[a] = b; }
      var pk = new Dictionary<Vector3Int, int>(); for (int i = 0; i < V.Length; i++) { var k = K(V[i]); if (pk.TryGetValue(k, out var j)) Un(i, j); else pk[k] = i; }
      var subs = new List<int[]>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); subs.Add(tr); for (int i = 0; i < tr.Length; i += 3) { Un(tr[i], tr[i + 1]); Un(tr[i], tr[i + 2]); } }
      var grupos = new Dictionary<int, List<int>>();
      for (int i = 0; i < V.Length; i++) { int r = F(i); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(i); }
      var fora = new HashSet<int>(); var cels = new SortedDictionary<string, int>();
      var info = new Dictionary<int, (float lo, Bounds b, List<Vector3> baixo)>();
      foreach (var kv in grupos) { var l = kv.Value; float lo = l.Min(i => W[i].y); var b = new Bounds(W[l[0]], Vector3.zero); foreach (var i in l) b.Encapsulate(W[i]);
        info[kv.Key] = (lo, b, l.Where(i => W[i].y < lo + 0.1f).Select(i => W[i]).ToList()); }
      foreach (var kv in info) { var l = grupos[kv.Key]; var cc = new Vector3(l.Average(i => W[i].x), kv.Value.lo + 0.45f, l.Average(i => W[i].z));
        if (Cruza(cc) || kv.Value.baixo.Any(p => Cruza(new Vector3(p.x, kv.Value.lo + 0.45f, p.z)))) fora.Add(kv.Key); }
      var foraCruza = fora.Select(k => info[k].b).ToList();
      // peças que ficariam soltas no ar (corrimão/balaústre cuja base saiu): sem chão a <= 0,15 m e sem peça restante logo abaixo
      for (int it = 0; it < 6; it++) { int add = 0;
        foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var (lo, b, baixo) = kv.Value; var c = b.center;
          var bx = b; bx.Expand(3f); if (!foraCruza.Any(fb => fb.Intersects(bx))) continue;   // só peças vizinhas das removidas
          bool noChao = baixo.Any(p => Gx(p.x, p.z, lo) > lo - 0.15f);
          bool apoiada = noChao || info.Any(o => o.Key != kv.Key && !fora.Contains(o.Key) && o.Value.b.max.y <= lo + 0.03f && o.Value.b.max.y >= lo - 0.08f && o.Value.b.min.x <= b.max.x && o.Value.b.max.x >= b.min.x && o.Value.b.min.z <= b.max.z && o.Value.b.max.z >= b.min.z);
          if (!apoiada) { fora.Add(kv.Key); add++; } }
        if (add == 0) break; }
      // corrimão que ficaria em balanço (passa da última peça que o apoia) sai junto
      foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var (lo, b, baixo) = kv.Value; if (b.size.y > 0.12f) continue;
        var bx = b; bx.Expand(3f); if (!foraCruza.Any(fb => fb.Intersects(bx))) continue;
        var eixo = b.size.x > b.size.z ? Vector3.right : Vector3.forward; float meio = Vector3.Dot(b.extents, eixo) - 0.1f;
        foreach (var sgn in new[] { -1f, 1f }) { var amostra = b.center + eixo * sgn * meio;
          bool ap = info.Any(o => o.Key != kv.Key && !fora.Contains(o.Key) && o.Value.b.min.y < lo - 0.3f
            && amostra.x >= o.Value.b.min.x - 0.08f && amostra.x <= o.Value.b.max.x + 0.08f && amostra.z >= o.Value.b.min.z - 0.08f && amostra.z <= o.Value.b.max.z + 0.08f);
          if (!ap) { fora.Add(kv.Key); break; } } }
      // pilar de arremate (0,4 x 0,4 até 1,2 m, igual ao gerador) onde a mureta-base restante encosta numa peça removida
      var pilares = new List<Vector3>();
      foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var (lo, b, baixo) = kv.Value; if (b.size.y > 0.4f || Gx(b.center.x, b.center.z, lo) < lo - 0.2f) continue;
        var bx = b; bx.Expand(0.1f); var viz = foraCruza.Where(fb => fb.Intersects(bx) && fb.size.y <= 0.4f).ToList(); if (viz.Count == 0) continue;
        var vs = grupos[kv.Key].Select(i => W[i]).ToList(); var mc = new Vector2(vs.Average(q => q.x), vs.Average(q => q.z)); float sxx = 0, szz = 0, sxz = 0;
        foreach (var q in vs) { float dx = q.x - mc.x, dz = q.z - mc.y; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
        float ang = 0.5f * Mathf.Atan2(2 * sxz, sxx - szz); var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        float tmin = vs.Min(q => Vector2.Dot(new Vector2(q.x, q.z) - mc, dir)), tmax = vs.Max(q => Vector2.Dot(new Vector2(q.x, q.z) - mc, dir));
        foreach (var fb in viz) { var rc = new Vector2(fb.center.x, fb.center.z); float tr = Vector2.Dot(rc - mc, dir); var ponta = mc + dir * (tr > 0 ? tmax : tmin);
          if (!pilares.Any(q => Vector2.Distance(new Vector2(q.x, q.z), ponta) < 0.6f)) pilares.Add(new Vector3(ponta.x, lo + 0.05f, ponta.y)); } }
      foreach (var kv in info) { var c = kv.Value.b.center;
        if (fora.Contains(kv.Key)) { var kc = $"({Mathf.Round(c.x / 3) * 3},{Mathf.Round(c.z / 3) * 3})"; cels[kc] = cels.TryGetValue(kc, out var q) ? q + 1 : 1; }
        else restantes.Add(new Vector3(c.x, kv.Value.lo, c.z)); }
    foreach (var (nome, l0) in linhas) {
      var trecho = l0.Where(p => !restantes.Any(q => Mathf.Abs(q.y - p.y) < 1.5f && Vector2.Distance(new Vector2(q.x, q.z), new Vector2(p.x, p.z)) < 0.9f)).ToList();
      if (trecho.Count < 4) continue;
      foreach (var lc in Cadeias(trecho.Select(p => new Vector4(p.x, p.y, p.z, 0)).ToList())) {
        var l = Suavizar(lc);
        // recuo 0,2 m para dentro (lado do piso): normal apontando para onde o chão está no nível
        var pts = new List<Vector3>();
        for (int i = 0; i < l.Count; i++) {
          var d = (l[Mathf.Min(i + 1, l.Count - 1)] - l[Mathf.Max(i - 1, 0)]); d.y = 0; d.Normalize(); var n = new Vector3(-d.z, 0, d.x);
          var a = l[i] + n * 0.6f; var b = l[i] - n * 0.6f;
          var dentro = Gx(a.x, a.z, l[i].y) > Gx(b.x, b.z, l[i].y) ? n : -n; var p = l[i] + dentro * 0.2f; p.y = Gx(p.x, p.z, l[i].y); pts.Add(p);
        }
        todas.Add((nome, pts));
      }
    }
    // junta trechos cujas pontas ficam a < 1,2 m (senão dois pilares de ponta se atravessam)
    for (bool mudou = true; mudou; ) { mudou = false;
      for (int i = 0; i < todas.Count && !mudou; i++) for (int j = 0; j < todas.Count && !mudou; j++) { if (i == j) continue;
        var A = todas[i].Item2; var B = todas[j].Item2;
        if (Vector3.Distance(A[A.Count - 1], B[0]) < 1.2f) { A.AddRange(B); todas.RemoveAt(j); mudou = true; }
        else if (Vector3.Distance(A[A.Count - 1], B[B.Count - 1]) < 1.2f) { var r = new List<Vector3>(B); r.Reverse(); A.AddRange(r); todas.RemoveAt(j); mudou = true; } } }
      // balaustrada antiga paralela a menos de 1,4 m da nova (fica no meio da calçada, a nova está na borda) = redundante
      foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var c = kv.Value.b.center;
        foreach (var (_, lp) in todas) { bool perto = false;
          for (int q = 0; q < lp.Count - 1 && !perto; q++) { var a0 = new Vector2(lp[q].x, lp[q].z); var a1 = new Vector2(lp[q + 1].x, lp[q + 1].z); var ab = a1 - a0; var cc = new Vector2(c.x, c.z);
            float tt = Mathf.Clamp01(Vector2.Dot(cc - a0, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); float dd = Vector2.Distance(cc, a0 + ab * tt);
            if (tt > 0.02f && tt < 0.98f && dd > 0.45f && dd < 1.4f && Mathf.Abs(kv.Value.lo - lp[q].y) < 0.6f) perto = true; }
          if (perto) { fora.Add(kv.Key); redundantes++; break; } } }
      sb.Append($"   peças antigas redundantes (paralelas à nova): {redundantes}\n");
      foraCruza = fora.Select(k => info[k].b).ToList();
      // peças que ficariam soltas no ar (corrimão/balaústre cuja base saiu): sem chão a <= 0,15 m e sem peça restante logo abaixo
      // balaústre que ficou sem corrimão em cima (pau solto) também sai
      foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var bb = kv.Value.b; if (bb.size.x > 0.08f || bb.size.z > 0.08f || bb.size.y < 0.5f) continue;
        var bx = bb; bx.Expand(3f); if (!foraCruza.Any(fb => fb.Intersects(bx))) continue;
        bool topo = info.Any(o => o.Key != kv.Key && !fora.Contains(o.Key) && Mathf.Abs(o.Value.b.min.y - bb.max.y) < 0.03f && o.Value.b.min.x <= bb.max.x && o.Value.b.max.x >= bb.min.x && o.Value.b.min.z <= bb.max.z && o.Value.b.max.z >= bb.min.z);
        if (!topo) fora.Add(kv.Key); }
      for (int it2 = 0; it2 < 6; it2++) { int add = 0;
        foreach (var kv in info) { if (fora.Contains(kv.Key)) continue; var (lo, b, baixo) = kv.Value; var c = b.center;
          var bx = b; bx.Expand(3f); if (!foraCruza.Any(fb => fb.Intersects(bx))) continue;   // só peças vizinhas das removidas
          bool noChao = baixo.Any(p => Gx(p.x, p.z, lo) > lo - 0.15f);
          bool apoiada = noChao || info.Any(o => o.Key != kv.Key && !fora.Contains(o.Key) && o.Value.b.max.y <= lo + 0.03f && o.Value.b.max.y >= lo - 0.08f && o.Value.b.min.x <= b.max.x && o.Value.b.max.x >= b.min.x && o.Value.b.min.z <= b.max.z && o.Value.b.max.z >= b.min.z);
          if (!apoiada) { fora.Add(kv.Key); add++; } }
        if (add == 0) break; }
      int antes = 0; var novos = new List<List<int>>();
      foreach (var tr in subs) { var l = new List<int>(); for (int i = 0; i < tr.Length; i += 3) { antes++; if (fora.Contains(F(tr[i]))) continue; l.Add(tr[i]); l.Add(tr[i + 1]); l.Add(tr[i + 2]); } novos.Add(l); }
      sb.Append($"Guarda_corpos: peças {grupos.Count}, removidas {fora.Count}, tris {antes} -> {novos.Sum(x => x.Count) / 3}; células(3 m): ").Append(string.Join(" ", cels.Select(kv => kv.Key + "x" + kv.Value))).Append("\n");
      novaGuarda = Object.Instantiate(m); novaGuarda.name = "Guarda_corpos_t15";
      { var mal = new Malha(); var w2l = t.worldToLocalMatrix; foreach (var q in pilares) { Caixa(mal, w2l, q, Vector2.right, 0.4f, 0.4f, q.y - 0.05f, q.y + 1.2f, 0); sb.Append($"   pilar de arremate em {q:F1}\n"); }
        var vl = new List<Vector3>(); novaGuarda.GetVertices(vl); var nl = new List<Vector3>(); novaGuarda.GetNormals(nl); var ul = new List<Vector2>(); novaGuarda.GetUVs(0, ul); var tl = new List<Vector4>(); novaGuarda.GetTangents(tl);
        int b0 = vl.Count; vl.AddRange(mal.v); nl.AddRange(mal.n); ul.AddRange(mal.uv); novos[0].AddRange(mal.t[0].Select(i => i + b0));
        novaGuarda.SetVertices(vl); novaGuarda.SetNormals(nl); novaGuarda.SetUVs(0, ul); }
      for (int s = 0; s < novos.Count; s++) novaGuarda.SetTriangles(novos[s], s); novaGuarda.RecalculateBounds(); novaGuarda.RecalculateTangents();
    }
    // ---------- 3b) balaustrada nova na borda (descontando trechos já protegidos por peças que ficam)
    foreach (var (nome, pts) in todas) {
      {
        // pontas avançam 0,4 m para encostar na balaustrada que já existe (sem fresta por onde cair)
        foreach (var ponta in new[] { 0, 1 }) { var q0 = ponta == 0 ? pts[0] : pts[pts.Count - 1]; var q1 = ponta == 0 ? pts[1] : pts[pts.Count - 2];
          var dv = q0 - q1; dv.y = 0; dv.Normalize(); var e = q0;
          // avança de 5 em 5 cm até encostar (sem entrar) na peça vizinha; máx. 0,6 m
          for (float k = 0.05f; k <= 0.6f; k += 0.05f) { var tst = q0 + dv * k; tst.y = q0.y;
            if (Physics.OverlapSphere(tst + Vector3.up * 0.6f, 0.22f, ~0, QueryTriggerInteraction.Ignore).Any(o => !chao.Contains(o) && (!tBordas || o.transform != tBordas))) break; e = tst; }
          if (Vector3.Distance(e, q0) < 0.01f) continue; { float ge = Gx(e.x, e.z, q0.y); e.y = Mathf.Abs(ge - q0.y) <= 0.3f ? ge : q0.y; }
          if (ponta == 0) pts.Insert(0, e); else pts.Add(e); }
        float comp = 0; for (int i = 1; i < pts.Count; i++) comp += Vector3.Distance(pts[i], pts[i - 1]);
        total += comp; nLinhas++; sb.Append($"   borda nova {nome}: {comp:F1} m de {pts[0]:F1} a {pts[pts.Count - 1]:F1}\n");
        float acum = 3f, resto = 0.11f;
        for (int i = 0; i < pts.Count - 1; i++) {
          var a = pts[i]; var b = pts[i + 1]; var dd = b - a; float L = new Vector2(dd.x, dd.z).magnitude; if (L < 0.05f) continue;
          var dir = new Vector2(dd.x, dd.z) / L; var c = (a + b) / 2; float z = Mathf.Min(a.y, b.y); float zt = Mathf.Max(a.y, b.y);
          Caixa(nova, raizW2L, c, dir, L + 0.02f, 0.3f, z - 0.05f, zt + 0.25f, 0);
          Caixa(nova, raizW2L, c, dir, L + 0.02f, 0.12f, (a.y + b.y) / 2 + 1.1f - 0.07f, (a.y + b.y) / 2 + 1.1f, 0);
          float k = resto;
          while (k < L) { var p = Vector3.Lerp(a, b, k / L); Caixa(nova, raizW2L, p, dir, 0.05f, 0.05f, p.y + 0.25f, p.y + 1.1f - 0.07f, 1); k += 0.22f; }
          resto = k - L;
          if (acum >= 3f) { Caixa(nova, raizW2L, a, dir, 0.4f, 0.4f, a.y - 0.05f, a.y + 1.2f, 0); acum = 0; }
          acum += L;
        }
        var u = pts[pts.Count - 1]; Caixa(nova, raizW2L, u, Vector2.right, 0.4f, 0.4f, u.y - 0.05f, u.y + 1.2f, 0);
      }
    }
    sb.Append($"Guarda_corpos_T15_bordas: {nLinhas} trechos, {total:F1} m, {nova.v.Count} vértices\n");

    if (ARG == "aplicar") {
      const string D = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
      AssetDatabase.CreateAsset(novaRampa, D + "Rampa_Guarda_corpos_t15.asset");
      tRampa.GetComponent<MeshFilter>().sharedMesh = novaRampa; var mc1 = tRampa.GetComponent<MeshCollider>(); if (mc1) { mc1.sharedMesh = null; mc1.sharedMesh = novaRampa; }
      AssetDatabase.CreateAsset(novaGuarda, D + "Guarda_corpos_t15.asset");
      tGuarda.GetComponent<MeshFilter>().sharedMesh = novaGuarda; var mc2 = tGuarda.GetComponent<MeshCollider>(); if (mc2) { mc2.sharedMesh = null; mc2.sharedMesh = novaGuarda; }
      if (nova.v.Count > 0) {
        var mb = new Mesh { name = "Guarda_corpos_T15_bordas", indexFormat = nova.v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mb.SetVertices(nova.v); mb.SetNormals(nova.n); mb.SetUVs(0, nova.uv); mb.subMeshCount = 2; mb.SetTriangles(nova.t[0], 0); mb.SetTriangles(nova.t[1], 1); mb.RecalculateBounds(); mb.RecalculateTangents();
        AssetDatabase.CreateAsset(mb, D + "Guarda_corpos_T15_bordas.asset");
        var velho = raiz.Find("Guarda_corpos_T15_bordas"); if (velho) Object.DestroyImmediate(velho.gameObject);
        var go = new GameObject("Guarda_corpos_T15_bordas"); go.transform.SetParent(raiz, false); go.layer = tGuarda.gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = mb; go.AddComponent<MeshRenderer>().sharedMaterials = tGuarda.GetComponent<MeshRenderer>().sharedMaterials;
        go.AddComponent<MeshCollider>().sharedMesh = mb;
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(tGuarda.gameObject));
      }
      EditorUtility.SetDirty(tRampa.gameObject); EditorUtility.SetDirty(tGuarda.gameObject);
      AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
      sb.Append("cena salva=" + EditorSceneManager.SaveScene(raiz.gameObject.scene) + "\n");
    }
    return sb.ToString();
  }
}
