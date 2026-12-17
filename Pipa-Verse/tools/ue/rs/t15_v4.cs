// T15 passo 4 (20/10/2026, ordem do coordenador). ARG = simular | aplicar — fora do Play, um passo atômico que salva a cena.
//  A) Rampa_Guarda_corpos: mureta inclinada REFEITA do zero — tubo retangular fechado (0,30 m) + capa (0,38 x 0,06),
//     estações a cada 0,4 m ao longo do eixo medido da mureta antiga (tools/agentes_20-10/T15_mureta/linhas_rampa.txt),
//     altura = piso real (raio) + 1,10 m, base 0,40 m abaixo do piso, pontas tampadas. 0 arestas abertas.
//  B) Escada_Laje: recuada 1,24 m para o norte (pé no meio-fio da calçada, não no asfalto); o que passaria da face da laje
//     é encostado na face (degraus inteiros: mesma altura/piso de antes, 16 x 0,1875 m).
//  C) Escadaria_Leste: não cabe recuar (já encosta no muro de 6 m) -> calçada nova Calcada_T15_Escadaria_Leste: patamar na
//     frente da escada (no nível do 1º degrau) + faixa de 0,8 m ao longo da mureta leste, meio-fio para o asfalto.
//  D) Guarda-corpo no vão de 5,4 m da Rua_Alta_Norte (x -118,15…-112,75), na borda, sem tocar o telhado da casa 0614.
//  E) Pilares colados nas junções (até 1,2 m entre centros): fica um; ponta de trecho que perdeu o pilar ganha emenda.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string ARG = "@ARG@";
  const string REC = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
  static List<Collider> chao = new List<Collider>();
  static float Gx(float x, float z, float yref) { float best = -999; foreach (var c in chao) if (c.Raycast(new Ray(new Vector3(x, yref + 2.5f, z), Vector3.down), out var h, 40) && h.point.y > best) best = h.point.y; return best; }
  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));

  class Malha { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int>[] t = { new List<int>(), new List<int>() }; }
  static void Quad(Malha m, Matrix4x4 w2l, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, int sub) {
    int b0 = m.v.Count; foreach (var p in new[] { a, b, c, d }) m.v.Add(w2l.MultiplyPoint3x4(p));
    foreach (var q in new[] { na, nb, nc, nd }) m.n.Add(w2l.MultiplyVector(q).normalized); m.uv.AddRange(new[] { ua, ub, uc, ud });
    var gn = Vector3.Cross(b - a, c - a); var nm = na + nb + nc + nd;
    if (Vector3.Dot(gn, nm) >= 0) m.t[sub].AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); else m.t[sub].AddRange(new[] { b0, b0 + 2, b0 + 1, b0, b0 + 3, b0 + 2 });
  }
  static void Caixa(Malha m, Matrix4x4 w2l, Vector3 c, Vector2 dir, float comp, float larg, float y0, float y1, int sub, float esc) {
    var d = new Vector3(dir.x, 0, dir.y).normalized; var nn = new Vector3(-d.z, 0, d.x);
    Vector3 P(float a, float b, float y) => new Vector3(c.x, 0, c.z) + d * a + nn * b + Vector3.up * y;
    float A = comp / 2, B = larg / 2;
    var faces = new (Vector3[] q, Vector3 nr)[] {
      (new[]{P(-A,-B,y1),P(-A,B,y1),P(A,B,y1),P(A,-B,y1)}, Vector3.up), (new[]{P(-A,-B,y0),P(A,-B,y0),P(A,B,y0),P(-A,B,y0)}, Vector3.down),
      (new[]{P(-A,-B,y0),P(-A,-B,y1),P(A,-B,y1),P(A,-B,y0)}, -nn), (new[]{P(A,B,y0),P(A,B,y1),P(-A,B,y1),P(-A,B,y0)}, nn),
      (new[]{P(A,-B,y0),P(A,-B,y1),P(A,B,y1),P(A,B,y0)}, d), (new[]{P(-A,B,y0),P(-A,B,y1),P(-A,-B,y1),P(-A,-B,y0)}, -d) };
    foreach (var f in faces) { var q = f.q; Vector2 U(Vector3 p) => (Mathf.Abs(f.nr.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(Vector3.Dot(p, new Vector3(-f.nr.z, 0, f.nr.x)), p.y)) * esc;
      Quad(m, w2l, q[0], q[1], q[2], q[3], f.nr, f.nr, f.nr, f.nr, U(q[0]), U(q[1]), U(q[2]), U(q[3]), sub); }
  }
  // trecho de balaustrada (igual ao gerador): mureta 0,3 x (piso-0,05…+0,25), corrimão 0,12 a 1,03–1,10, balaústres 0,05 a cada 0,22
  static void Balaustrada(Malha m, Matrix4x4 w2l, List<Vector3> pts, float resto0) {
    float resto = resto0;
    for (int i = 0; i < pts.Count - 1; i++) {
      var a = pts[i]; var b = pts[i + 1]; var dd = b - a; float L = new Vector2(dd.x, dd.z).magnitude; if (L < 0.03f) continue;
      var dir = new Vector2(dd.x, dd.z) / L; var c = (a + b) / 2;
      Caixa(m, w2l, c, dir, L + 0.02f, 0.3f, Mathf.Min(a.y, b.y) - 0.05f, Mathf.Max(a.y, b.y) + 0.25f, 0, 0.5f);
      Caixa(m, w2l, c, dir, L + 0.02f, 0.12f, (a.y + b.y) / 2 + 1.03f, (a.y + b.y) / 2 + 1.1f, 0, 0.5f);
      float k = resto; while (k < L) { var p = Vector3.Lerp(a, b, k / L); Caixa(m, w2l, p, dir, 0.05f, 0.05f, p.y + 0.25f, p.y + 1.03f, 1, 0.5f); k += 0.22f; }
      resto = k - L;
    }
  }
  static Mesh Montar(string nome, Malha m, int subs) {
    var me = new Mesh { name = nome, indexFormat = m.v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
    me.SetVertices(m.v); me.SetNormals(m.n); me.SetUVs(0, m.uv); me.subMeshCount = subs; for (int s = 0; s < subs; s++) me.SetTriangles(m.t[s], s);
    me.RecalculateBounds(); me.RecalculateTangents(); return me;
  }
  static Malha DeMesh(Mesh me) { var m = new Malha(); me.GetVertices(m.v); me.GetNormals(m.n); me.GetUVs(0, m.uv); for (int s = 0; s < Mathf.Min(2, me.subMeshCount); s++) m.t[s].AddRange(me.GetTriangles(s)); return m; }
  static int ArestasAbertas(Mesh me) { var V = me.vertices; var d = new Dictionary<(Vector3Int, Vector3Int), int>();
    for (int s = 0; s < me.subMeshCount; s++) { var T = me.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) for (int e = 0; e < 3; e++) { var a = K(V[T[i + e]]); var b = K(V[T[i + (e + 1) % 3]]);
      var k = (a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z)))) ? (a, b) : (b, a); d[k] = d.TryGetValue(k, out var q) ? q + 1 : 1; } }
    return d.Count(kv => kv.Value != 2); }
  // peças (componentes conexos) de uma malha, em mundo
  class Peca { public Bounds b; public List<int> tris = new List<int>(); public int sub; }
  static List<Peca> Pecas(Mesh me, Transform t) { var V = me.vertices; var W = V.Select(v => t.TransformPoint(v)).ToArray(); var par = Enumerable.Range(0, V.Length).ToArray();
    int F(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
    var us = new List<(int s, int i)>(); for (int s = 0; s < me.subMeshCount; s++) { var T = me.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) us.Add((s, i)); }
    var pk = new Dictionary<Vector3Int, int>(); for (int i = 0; i < V.Length; i++) { var k = K(V[i]); if (pk.TryGetValue(k, out var j)) par[F(i)] = F(j); else pk[k] = i; }
    var TT = Enumerable.Range(0, me.subMeshCount).Select(s => me.GetTriangles(s)).ToArray();
    foreach (var (s, i) in us) { par[F(TT[s][i + 1])] = F(TT[s][i]); par[F(TT[s][i + 2])] = F(TT[s][i]); }
    var g = new Dictionary<int, Peca>();
    foreach (var (s, i) in us) { int r = F(TT[s][i]); if (!g.TryGetValue(r, out var p)) { g[r] = p = new Peca { b = new Bounds(W[TT[s][i]], Vector3.zero), sub = s }; }
      p.tris.Add(s * 100000000 + i); for (int e = 0; e < 3; e++) p.b.Encapsulate(W[TT[s][i + e]]); }
    return g.Values.ToList(); }
  static Mesh SemPecas(Mesh me, IEnumerable<Peca> tirar, string nome) { var fora = new HashSet<int>(tirar.SelectMany(p => p.tris)); var nm = Object.Instantiate(me); nm.name = nome;
    for (int s = 0; s < me.subMeshCount; s++) { var T = me.GetTriangles(s); var l = new List<int>(); for (int i = 0; i < T.Length; i += 3) if (!fora.Contains(s * 100000000 + i)) { l.Add(T[i]); l.Add(T[i + 1]); l.Add(T[i + 2]); } nm.SetTriangles(l, s); }
    nm.RecalculateBounds(); return nm; }
  static bool EhPilar(Bounds b) => b.size.y > 1.15f && b.size.y < 1.4f && b.size.x > 0.35f && b.size.x < 0.62f && b.size.z > 0.35f && b.size.z < 0.62f;
  static bool EhBase(Bounds b) => b.size.y > 0.25f && b.size.y < 0.6f && Mathf.Max(b.size.x, b.size.z) > 0.25f;

  public static string Run() {
    if (Application.isPlaying || EditorApplication.isCompiling) return "em Play/compilando — abortado";
    var sb = new StringBuilder(); var raiz = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform; var w2lR = raiz.worldToLocalMatrix;
    var zona = new Bounds(new Vector3(-10, 8, 330), new Vector3(300, 40, 200));
    foreach (var col in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)) {
      if (!col.enabled || !col.gameObject.activeInHierarchy || !col.bounds.Intersects(zona)) continue; var n = col.name;
      if (n.Contains("Asfalto") || n.Contains("Calcada") || n.StartsWith("Chao") || n.StartsWith("Patamar") || n.StartsWith("Laje_Principal") || n.StartsWith("Praca_Piso") || n.StartsWith("Patio")) chao.Add(col); }
    bool ok = true;

    // ================= A) mureta da rampa
    Mesh mRampa;
    {
      var linhas = new List<List<Vector2>>(); List<Vector2> cur = null;
      foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T15_mureta/linhas_rampa.txt")) {
        if (l.Trim() == "L") { cur = new List<Vector2>(); linhas.Add(cur); continue; }
        var p = l.Split(' '); cur.Add(new Vector2(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture))); }
      var tR = raiz.Find("Rampa_Guarda_corpos"); var w2l = tR.worldToLocalMatrix; var m = new Malha(); float segMax = 0, desnMax = 0;
      foreach (var L in linhas) {
        int N = L.Count; var tg = new Vector2[N]; var nr = new Vector2[N]; var s = new float[N]; var y = new float[N];
        for (int i = 0; i < N; i++) { var d = L[Mathf.Min(i + 1, N - 1)] - L[Mathf.Max(i - 1, 0)]; tg[i] = d.normalized; nr[i] = new Vector2(-tg[i].y, tg[i].x); if (i > 0) { s[i] = s[i - 1] + (L[i] - L[i - 1]).magnitude; segMax = Mathf.Max(segMax, (L[i] - L[i - 1]).magnitude); } }
        // piso real sob a mureta: maior chão entre o centro e ±0,12 m (nunca a queda do lado de fora)
        for (int i = 0; i < N; i++) { float best = -999; foreach (var o in new[] { 0f, 0.12f, -0.12f }) { var q = L[i] + nr[i] * o; best = Mathf.Max(best, Gx(q.x, q.y, 14f)); } y[i] = best; }
        var ys = (float[])y.Clone(); for (int i = 0; i < N; i++) { float a = 0; int c = 0; for (int k = Mathf.Max(0, i - 2); k <= Mathf.Min(N - 1, i + 2); k++) { a += ys[k]; c++; } y[i] = a / c; }
        for (int i = 0; i < N; i++) desnMax = Mathf.Max(desnMax, Mathf.Abs(y[i] - ys[i]));
        // tubo: corpo 0,30 (base y-0,40 … y+1,04) + capa 0,38 (y+1,04 … y+1,10)
        void Tubo(float meia, float yb, float yt, float esc) {
          Vector3 C(int i, float lado, float h) { var q = L[i] + nr[i] * lado * meia; return new Vector3(q.x, y[i] + h, q.y); }
          for (int i = 0; i < N - 1; i++) {
            Vector3 n0 = new Vector3(nr[i].x, 0, nr[i].y), n1 = new Vector3(nr[i + 1].x, 0, nr[i + 1].y);
            Vector2 Us(int k, float v) => new Vector2(s[k] * esc, v * esc);
            Quad(m, w2l, C(i, 1, yb), C(i + 1, 1, yb), C(i + 1, 1, yt), C(i, 1, yt), n0, n1, n1, n0, Us(i, y[i] + yb), Us(i + 1, y[i + 1] + yb), Us(i + 1, y[i + 1] + yt), Us(i, y[i] + yt), 0);
            Quad(m, w2l, C(i, -1, yt), C(i + 1, -1, yt), C(i + 1, -1, yb), C(i, -1, yb), -n0, -n1, -n1, -n0, Us(i, y[i] + yt), Us(i + 1, y[i + 1] + yt), Us(i + 1, y[i + 1] + yb), Us(i, y[i] + yb), 0);
            var up = Vector3.up;
            Quad(m, w2l, C(i, -1, yt), C(i, 1, yt), C(i + 1, 1, yt), C(i + 1, -1, yt), up, up, up, up, Us(i, -meia), Us(i, meia), Us(i + 1, meia), Us(i + 1, -meia), 0);
            Quad(m, w2l, C(i, 1, yb), C(i, -1, yb), C(i + 1, -1, yb), C(i + 1, 1, yb), -up, -up, -up, -up, Us(i, meia), Us(i, -meia), Us(i + 1, -meia), Us(i + 1, meia), 0);
          }
          foreach (var (k, sg) in new[] { (0, -1f), (N - 1, 1f) }) { var t3 = new Vector3(tg[k].x, 0, tg[k].y) * sg;
            Quad(m, w2l, C(k, -1, yb), C(k, 1, yb), C(k, 1, yt), C(k, -1, yt), t3, t3, t3, t3, new Vector2(-meia, yb) * esc, new Vector2(meia, yb) * esc, new Vector2(meia, yt) * esc, new Vector2(-meia, yt) * esc, 0); }
        }
        Tubo(0.15f, -0.40f, 1.04f, 0.331f); Tubo(0.19f, 1.04f, 1.10f, 0.331f);
        sb.Append($"A) mureta {N} estações, {s[N - 1]:F1} m, de ({L[0].x:F1},{L[0].y:F1}) a ({L[N - 1].x:F1},{L[N - 1].y:F1}), topo {y[0] + 1.1f:F2}…{y[N - 1] + 1.1f:F2}\n");
      }
      mRampa = Montar("Rampa_Guarda_corpos_t15b", m, 1);
      int ab = ArestasAbertas(mRampa); sb.Append($"   arestas abertas {ab} (corpo e capa são tubos fechados separados), maior segmento {segMax:F2} m, ajuste máx. da suavização {desnMax:F3} m, {mRampa.vertexCount} vértices\n");
      if (ab != 0 || segMax > 0.5f) ok = false;
    }

    // ================= B) Escada_Laje recuada
    Mesh mLaje; var tL = raiz.Find("Escada_Laje");
    {
      var src = tL.GetComponent<MeshFilter>().sharedMesh; var V = src.vertices; var W = V.Select(v => tL.TransformPoint(v)).ToArray();
      float zmin = W.Min(p => p.z); float meioFio = 367.30f; float dz = meioFio + 0.02f - zmin;
      // face da laje medida por raio: z = 371,584 em x -56,8 e 372,878 em x -53,8
      float Face(float x) => 371.584f + (x + 56.8f) * (372.878f - 371.584f) / 3.0f;
      int presos = 0; for (int i = 0; i < W.Length; i++) { var p = W[i]; p.z += dz; float f = Face(p.x); if (p.z > f) { p.z = f; presos++; } W[i] = p; }
      mLaje = Object.Instantiate(src); mLaje.name = "Escada_Laje_t15"; mLaje.vertices = W.Select(p => tL.InverseTransformPoint(p)).ToArray(); mLaje.RecalculateBounds(); mLaje.RecalculateNormals(); mLaje.RecalculateTangents();
      // conferência: degraus (sub 0) — topo do último degrau antes da face; nada do pé no asfalto
      var T0 = mLaje.GetTriangles(0); var Wn = mLaje.vertices.Select(v => tL.TransformPoint(v)).ToArray();
      float zPe = Wn.Min(p => p.z); string piso = ""; foreach (var x in new[] { -57.0f, -55.3f, -53.6f }) { var hs = Physics.RaycastAll(new Vector3(x, 20, zPe + 0.05f), Vector3.down, 15).Where(h => h.collider.name.Contains("Calcada") || h.collider.name.Contains("Asfalto")).OrderBy(h => h.distance).ToArray(); piso += hs.Length > 0 ? hs[0].collider.name + " " : "nada "; }
      var degr = Wn.Where((p, i) => true).ToArray();
      sb.Append($"B) Escada_Laje recuada {dz:F2} m: pé em z {zPe:F2} sobre [{piso}], vértices encostados na face da laje {presos}\n");
      if (piso.Contains("Asfalto")) ok = false;
      // nada no caminho (postes, árvores, casas)
      var bb = mLaje.bounds; var bw = new Bounds(tL.TransformPoint(bb.center), bb.size); bw.Expand(-0.05f);
      var hit = Physics.OverlapBox(bw.center, bw.extents).Where(c => c.transform != tL && !chao.Contains(c) && !c.name.Contains("Guarda_corpos") && !c.name.StartsWith("Escada")).Select(c => c.name).Distinct().ToList();
      sb.Append($"   objetos no volume novo: {(hit.Count == 0 ? "nenhum" : string.Join(", ", hit))}\n");
    }

    // ================= C) calçada na frente/lado da Escadaria_Leste
    Mesh mCal;
    {
      // meio-fio oeste da viela (calçada existente) medido por raio
      float cw = 32.5f; for (float x = 32.5f; x < 35f; x += 0.02f) { var hs = Physics.RaycastAll(new Vector3(x, 5, 296.5f), Vector3.down, 10).Where(h => chao.Contains(h.collider)).OrderBy(h => h.distance).ToArray(); if (hs.Length > 0 && hs[0].collider.name.StartsWith("Asfalto")) { cw = x; break; } }
      const float zF = 295.6f, zPad = 297.11f, zR1 = 297.38f, zN = 306.0f, hL = 0.4375f, hS = 0.40f, hW = 0.385f, yB = 0.20f;
      float H(float x, float z) {
        float h = hL;
        if (x < 32.5f) h = Mathf.Lerp(hW, h, Mathf.Clamp01((x - 32.0f) / 0.5f));
        if (x > 37.8f) h = Mathf.Lerp(h, hS, Mathf.Clamp01((x - 37.8f) / 0.8f));
        if (z > zPad && x >= 37.8f) { float he = Mathf.Lerp(hL, hS, Mathf.Clamp01((x - 37.8f) / 0.8f)); h = Mathf.Lerp(he, hS, Mathf.Clamp01((z - zPad) / 1.0f)); }
        return h; }
      var m = new Malha(); var tC = raiz.Find("Calcadas");
      void Bloco(float x0, float x1, float z0, float z1, bool lN, bool lS, bool lO, bool lL) { // tampo em grade 0,25 + laterais (meio-fio) só onde pedido
        int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.25f)), nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 0.25f));
        Vector3 P(int i, int j) { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz); return new Vector3(x, H(x, z), z); }
        Vector2 Ut(Vector3 p) => new Vector2(p.x, p.z) * 0.417f;
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var a = P(i, j); var b = P(i, j + 1); var c = P(i + 1, j + 1); var d = P(i + 1, j); var nrm = Vector3.Cross(b - a, d - a).normalized; if (nrm.y < 0) nrm = -nrm;
          Quad(m, w2lR, a, b, c, d, nrm, nrm, nrm, nrm, Ut(a), Ut(b), Ut(c), Ut(d), 0); }
        void Lado(System.Func<int, Vector3> topo, int n, Vector3 nr) { for (int k = 0; k < n; k++) { var a = topo(k); var b = topo(k + 1); var a0 = new Vector3(a.x, yB, a.z); var b0 = new Vector3(b.x, yB, b.z);
            float ua = Vector3.Dot(a, new Vector3(-nr.z, 0, nr.x)), ub = Vector3.Dot(b, new Vector3(-nr.z, 0, nr.x));
            Quad(m, w2lR, a0, b0, b, a, nr, nr, nr, nr, new Vector2(ua, yB) * 2, new Vector2(ub, yB) * 2, new Vector2(ub, b.y) * 2, new Vector2(ua, a.y) * 2, 1); } }
        if (lS) Lado(i => P(i, 0), nx, Vector3.back); if (lN) Lado(i => P(i, nz), nx, Vector3.forward);
        if (lO) Lado(j => P(0, j), nz, Vector3.left); if (lL) Lado(j => P(nx, j), nz, Vector3.right);
        // fundo
        var f0 = new Vector3(x0, yB, z0); var f1 = new Vector3(x0, yB, z1); var f2 = new Vector3(x1, yB, z1); var f3 = new Vector3(x1, yB, z0);
        Quad(m, w2lR, f0, f3, f2, f1, Vector3.down, Vector3.down, Vector3.down, Vector3.down, Ut(f0), Ut(f3), Ut(f2), Ut(f1), 1);
      }
      Bloco(32.0f, 38.6f, zF, zPad, false, true, true, true);         // patamar na frente (meio-fio sul e leste, encosto oeste na calçada)
      Bloco(32.5f, 37.5f, zPad, zR1, false, false, false, false);      // entre as muretas, até o 1º espelho
      Bloco(37.8f, 38.6f, zPad, zN, false, false, false, true);    // faixa ao longo da mureta leste (meio-fio para a curva)
      mCal = Montar("Calcada_T15_Escadaria_Leste", m, 2);
      sb.Append($"C) calçada nova: meio-fio oeste da viela em x {cw:F2}; patamar {cw:F2}…38,6 x {zF}…{zR1} no nível do 1º degrau ({hL}), faixa leste 37,8…38,6 x {zPad}…{zN} ({hS}); {mCal.vertexCount} vértices\n");
      var bw = mCal.bounds; var bwW = new Bounds(raiz.TransformPoint(bw.center), bw.size);
      var hit = Physics.OverlapBox(bwW.center + Vector3.up * 0.15f, new Vector3(bwW.extents.x - 0.05f, 0.05f, bwW.extents.z - 0.05f)).Where(c => !chao.Contains(c) && !c.name.StartsWith("Escadaria_Leste") && !c.name.StartsWith("Preenchimento")).Select(c => c.name).Distinct().ToList();
      sb.Append($"   objetos que a calçada nova tocaria: {(hit.Count == 0 ? "nenhum" : string.Join(", ", hit))}\n");
    }

    // ================= D + E) guarda-corpos
    var tG = raiz.Find("Guarda_corpos"); var tB = raiz.Find("Guarda_corpos_T15_bordas");
    var mG = tG.GetComponent<MeshFilter>().sharedMesh; var mB = tB.GetComponent<MeshFilter>().sharedMesh;
    var pG = Pecas(mG, tG); var pB = Pecas(mB, tB); var tirarG = new List<Peca>(); var tirarB = new List<Peca>();
    var novoB = DeMesh(mB); var w2lB = tB.worldToLocalMatrix;
    // D) vão da Rua_Alta_Norte
    {
      var pts = new List<Vector3>(); const float OFS = 0.30f;
      for (float x = -118.15f; x <= -112.74f; x += 0.45f) { float xx = Mathf.Min(x, -112.75f);
        float zb = 0; for (float z = 362f; z >= 352f; z -= 0.02f) { var hs = Physics.RaycastAll(new Vector3(xx, 20, z), Vector3.down, 30).Where(h => chao.Contains(h.collider)).OrderBy(h => h.distance).ToArray(); if (hs.Length == 0 || hs[0].point.y < 11.5f) { zb = z + 0.02f; break; } }
        float zc = zb + OFS; pts.Add(new Vector3(xx, Gx(xx, zc, 12.4f), zc)); }
      if (pts[pts.Count - 1].x < -112.76f) { float xx = -112.75f; var q = pts[pts.Count - 1]; pts.Add(new Vector3(xx, q.y, q.z)); }
      // suaviza z (borda medida a 2 cm)
      for (int it = 0; it < 2; it++) for (int i = 1; i < pts.Count - 1; i++) pts[i] = new Vector3(pts[i].x, pts[i].y, (pts[i - 1].z + 2 * pts[i].z + pts[i + 1].z) / 4);
      var mm = new Malha(); Balaustrada(mm, w2lB, pts, 0.11f);
      // pilar no meio (≈ a cada 3 m, como o gerador)
      var meio = pts[pts.Count / 2]; var dm = pts[pts.Count / 2 + 1] - pts[pts.Count / 2 - 1]; Caixa(mm, w2lB, meio, new Vector2(dm.x, dm.z).normalized, 0.4f, 0.4f, meio.y - 0.05f, meio.y + 1.2f, 0, 0.5f);
      // não pode tocar a casa 0614
      var toca = new List<string>(); for (int i = 0; i < pts.Count - 1; i++) { var c = (pts[i] + pts[i + 1]) / 2; var dd = pts[i + 1] - pts[i]; var rot = Quaternion.LookRotation(new Vector3(dd.x, 0, dd.z));
        foreach (var col in Physics.OverlapBox(c + Vector3.up * 0.62f, new Vector3(0.16f, 0.6f, new Vector2(dd.x, dd.z).magnitude / 2), rot).Concat(i == pts.Count / 2 ? Physics.OverlapBox(pts[i] + Vector3.up * 0.62f, new Vector3(0.21f, 0.6f, 0.21f)) : new Collider[0])) if (!chao.Contains(col) && col.transform != tB && col.transform != tG) toca.Add(col.name); }
      int b0 = novoB.v.Count; novoB.v.AddRange(mm.v); novoB.n.AddRange(mm.n); novoB.uv.AddRange(mm.uv); for (int s = 0; s < 2; s++) novoB.t[s].AddRange(mm.t[s].Select(i => i + b0));
      sb.Append($"D) vão Rua_Alta_Norte: {pts.Count} pontos, de ({pts[0].x:F2},{pts[0].z:F2}) a ({pts[pts.Count - 1].x:F2},{pts[pts.Count - 1].z:F2}), toca: {(toca.Count == 0 ? "nada" : string.Join(",", toca.Distinct()))}\n");
      if (toca.Count > 0) ok = false;
    }
    // E) pilares colados
    {
      var pil = pG.Where(p => EhPilar(p.b)).Select(p => (p, velho: true)).Concat(pB.Where(p => EhPilar(p.b)).Select(p => (p, velho: false))).ToList();
      var usados = new HashSet<Peca>(); int grupos = 0;
      foreach (var a in pil) { if (usados.Contains(a.p)) continue;
        var g = pil.Where(o => !usados.Contains(o.p) && Vector2.Distance(new Vector2(o.p.b.center.x, o.p.b.center.z), new Vector2(a.p.b.center.x, a.p.b.center.z)) < 1.2f).ToList();
        // fecha o grupo (vizinho de vizinho)
        for (bool mud = true; mud;) { mud = false; foreach (var o in pil) if (!usados.Contains(o.p) && !g.Contains(o) && g.Any(q => Vector2.Distance(new Vector2(o.p.b.center.x, o.p.b.center.z), new Vector2(q.p.b.center.x, q.p.b.center.z)) < 1.2f)) { g.Add(o); mud = true; } }
        foreach (var o in g) usados.Add(o.p); if (g.Count < 2 || g.All(o => o.velho)) continue; grupos++;   // só junções com trecho novo (T15)
        var cen = new Vector2(g.Average(o => o.p.b.center.x), g.Average(o => o.p.b.center.z));
        var fica = g.OrderBy(o => Vector2.Distance(new Vector2(o.p.b.center.x, o.p.b.center.z), cen) - (o.velho ? 0.05f : 0)).First();
        sb.Append($"E) grupo de {g.Count} pilares em ({cen.x:F1},{cen.y:F1}): fica {(fica.velho ? "Guarda_corpos" : "T15_bordas")} ({fica.p.b.center.x:F2},{fica.p.b.center.z:F2})");
        foreach (var o in g) { if (o.p == fica.p) continue; (o.velho ? tirarG : tirarB).Add(o.p);
          // ponta de trecho? (base só de um lado do pilar)
          var bases = (o.velho ? pG : pB).Where(q => EhBase(q.b) && !EhPilar(q.b)).Where(q => { var e = o.p.b; e.Expand(0.08f); return e.Intersects(q.b); }).ToList();
          var oc = new Vector2(o.p.b.center.x, o.p.b.center.z);
          var dirs = bases.Select(q => (new Vector2(q.b.center.x, q.b.center.z) - oc).normalized).ToList();
          bool ponta = dirs.Count > 0 && dirs.All(d => Vector2.Dot(d, dirs[0]) > 0);
          sb.Append($"; tira ({oc.x:F2},{oc.y:F2}) {(ponta ? "ponta->emenda" : "meio")}");
          if (ponta) { var fc = new Vector2(fica.p.b.center.x, fica.p.b.center.z); var d = (oc - fc); float L = d.magnitude; d /= L; var ini = fc + d * 0.2f;
            if (L - 0.2f > 0.05f) { var pa = new Vector3(ini.x, Gx(ini.x, ini.y, o.p.b.min.y + 0.05f), ini.y); var pb = new Vector3(oc.x, Gx(oc.x, oc.y, o.p.b.min.y + 0.05f), oc.y);
              var mm = new Malha(); Balaustrada(mm, w2lB, new List<Vector3> { pa, pb }, 0.11f); int b0 = novoB.v.Count; novoB.v.AddRange(mm.v); novoB.n.AddRange(mm.n); novoB.uv.AddRange(mm.uv); for (int s = 0; s < 2; s++) novoB.t[s].AddRange(mm.t[s].Select(i => i + b0)); } } }
        sb.Append("\n"); }
      sb.Append($"E) {grupos} grupos de pilares colados resolvidos\n");
    }
    // monta guarda-corpos
    var mBsem = SemPecas(mB, tirarB, "tmp"); var mbM = DeMesh(mBsem); // tirar peças da malha antiga das bordas e somar o novo (D/E)
    { int nOld = mB.vertexCount; var add = new Malha(); add.v = novoB.v.Skip(nOld).ToList(); add.n = novoB.n.Skip(nOld).ToList(); add.uv = novoB.uv.Skip(nOld).ToList();
      for (int s = 0; s < 2; s++) add.t[s] = novoB.t[s].Where(i => i >= nOld).Select(i => i - nOld).ToList();
      int b0 = mbM.v.Count; mbM.v.AddRange(add.v); mbM.n.AddRange(add.n); mbM.uv.AddRange(add.uv); for (int s = 0; s < 2; s++) mbM.t[s].AddRange(add.t[s].Select(i => i + b0)); }
    var mBfinal = Montar("Guarda_corpos_T15_bordas_v4", mbM, 2); var mGfinal = SemPecas(mG, tirarG, "Guarda_corpos_t15_v4");
    sb.Append($"guarda-corpos: tirados {tirarG.Count} pilares velhos e {tirarB.Count} novos; bordas {mB.vertexCount} -> {mBfinal.vertexCount} vértices\n");
    Object.DestroyImmediate(mBsem);

    if (ARG == "aplicar") {
      if (!ok) return sb.Append("ABORTADO: conferência falhou\n").ToString();
      AssetDatabase.CreateAsset(mRampa, REC + "Rampa_Guarda_corpos_t15b.asset"); { var t = raiz.Find("Rampa_Guarda_corpos"); t.GetComponent<MeshFilter>().sharedMesh = mRampa; var mc = t.GetComponent<MeshCollider>(); mc.sharedMesh = null; mc.sharedMesh = mRampa; EditorUtility.SetDirty(t.gameObject); }
      AssetDatabase.CreateAsset(mLaje, REC + "Escada_Laje_t15.asset"); { tL.GetComponent<MeshFilter>().sharedMesh = mLaje; var mc = tL.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = mLaje; } EditorUtility.SetDirty(tL.gameObject); }
      if (false) { var velho = raiz.Find("Calcada_T15_Escadaria_Leste"); if (velho) Object.DestroyImmediate(velho.gameObject); var tC = raiz.Find("Calcadas");
        var go = new GameObject("Calcada_T15_Escadaria_Leste"); go.transform.SetParent(raiz, false); go.layer = tC.gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = mCal; go.AddComponent<MeshRenderer>().sharedMaterials = tC.GetComponent<MeshRenderer>().sharedMaterials; go.AddComponent<MeshCollider>().sharedMesh = mCal;
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(tC.gameObject)); }
      AssetDatabase.CreateAsset(mBfinal, REC + "Guarda_corpos_T15_bordas_v4.asset"); { tB.GetComponent<MeshFilter>().sharedMesh = mBfinal; var mc = tB.GetComponent<MeshCollider>(); mc.sharedMesh = null; mc.sharedMesh = mBfinal; EditorUtility.SetDirty(tB.gameObject); }
      AssetDatabase.CreateAsset(mGfinal, REC + "Guarda_corpos_t15_v4.asset"); { tG.GetComponent<MeshFilter>().sharedMesh = mGfinal; var mc = tG.GetComponent<MeshCollider>(); mc.sharedMesh = null; mc.sharedMesh = mGfinal; EditorUtility.SetDirty(tG.gameObject); }
      AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene);
      sb.Append("cena salva=" + EditorSceneManager.SaveScene(raiz.gameObject.scene) + "\n");
    } else { Object.DestroyImmediate(mRampa); Object.DestroyImmediate(mLaje); Object.DestroyImmediate(mCal); Object.DestroyImmediate(mBfinal); Object.DestroyImmediate(mGfinal); }
    if (ARG == "aplicar") Object.DestroyImmediate(mCal);  // C) suspensa: coordenador proibiu mexer em calçada/asfalto (bairro será regenerado)
    return sb.ToString();
  }
}
