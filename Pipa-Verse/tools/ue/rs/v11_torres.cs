// Item 11 do lote 01/12/2026 (vidros dos prédios tremendo, 02/12): as 12 torres do Centro (Torre_Tn.fbx) têm o vidro da vitrine
// (Vidro_vitrine, 10 mm) e da janela (Vidro_janela, 20 mm) colados na frente da parede Corpo_elev, que continua inteira atrás: z-fighting.
// Mesmo conserto do T18 (t18_cortar.cs): tira da parede só o pedaço escondido atrás de cada triângulo de vidro (recorte exato), o vidro
// e o resto da fachada ficam iguais. O FBX não é tocado (não se reexporta): a parede cortada vira .asset em
// Environment/Centro/Elevadores/MalhasCortadas/ e a cena aponta para ela (v11_apontar.cs). O colisor continua com a malha inteira.
// @MODO@ = "medir" (só conta, também mostra os materiais do vidro), "aplicar" (grava os .asset), "aplicar2" (2ª passada sobre a
// malha já cortada, para vidro em camadas como o da T8; mesmo arquivo/GUID) ou "conferir" (a conta sobre a cortada: tem de dar 0).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.IO;
public static class Script {
  const string MODO = "@MODO@";
  const string PASTA_FBX = "Assets/PipaVerse/Environment/Centro/Elevadores/Models";
  public const string PASTA_CORTE = "Assets/PipaVerse/Environment/Centro/Elevadores/MalhasCortadas";
  const float DMIN = 0.0005f, DMAX = 0.025f;
  struct V { public Vector3 p, n; public Vector4 t; public Vector2 uv, uv2; public Color c; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em play";
    var sb = new StringBuilder(MODO + "\n"); double total = 0; int gravados = 0;
    if (MODO.StartsWith("aplicar") && !AssetDatabase.IsValidFolder(PASTA_CORTE)) AssetDatabase.CreateFolder("Assets/PipaVerse/Environment/Centro/Elevadores", "MalhasCortadas");
    for (int n = 1; n <= 12; n++) {
      string fbx = $"{PASTA_FBX}/Torre_T{n}.fbx"; var raiz = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
      if (!raiz) { sb.Append($"T{n}: fbx não achado\n"); continue; }
      var W = raiz.transform.worldToLocalMatrix;
      var vidros = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float d)>(); var matsVidro = new HashSet<string>();
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
        var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; var M = W * mr.transform.localToWorldMatrix; var Vv = m.vertices;
        for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) {
          var mat = mr.sharedMaterials[s]; if (!mat || !(mat.name.StartsWith("Vidro_vitrine") || mat.name.StartsWith("Vidro_janela"))) continue;
          matsVidro.Add($"{mr.name}:{mat.name}(surface={(mat.HasProperty("_Surface") ? mat.GetFloat("_Surface") : -1)})");
          var T = m.GetTriangles(s);
          for (int i = 0; i + 2 < T.Length; i += 3) { var a = M.MultiplyPoint3x4(Vv[T[i]]); var b = M.MultiplyPoint3x4(Vv[T[i + 1]]); var c = M.MultiplyPoint3x4(Vv[T[i + 2]]);
            var cr = Vector3.Cross(b - a, c - a); if (cr.magnitude < 1e-5f) continue; var nn = cr.normalized; if (Mathf.Abs(nn.y) > 0.3f) continue; vidros.Add((a, b, c, nn, Vector3.Dot(nn, a))); } } }
      sb.Append($"T{n}: {vidros.Count} triângulos de vidro [{string.Join(", ", matsVidro)}]\n");
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
        if (!mr.name.StartsWith("Corpo")) continue; var mf = mr.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; if (!m) continue;
        string nomeBase = m.name;   // nome da malha no fbx (o .asset cortado se chama Torre_Tn_<nomeBase>.asset)
        // "conferir": a mesma conta sobre a malha cortada gravada (tem de dar 0 m² escondidos) + área total = original − escondida
        if (MODO == "conferir" || MODO == "aplicar2") { var c = AssetDatabase.LoadAssetAtPath<Mesh>($"{PASTA_CORTE}/Torre_T{n}_{nomeBase}.asset");
          if (c) { double a0 = AreaTotal(m), a1 = AreaTotal(c); sb.Append($"   cortada {c.name}: área {a0:F1} -> {a1:F1} m² (tirados {a0 - a1:F1}); caixa igual={(m.bounds.size - c.bounds.size).magnitude < 0.01f}; submalhas {m.subMeshCount}={c.subMeshCount}\n"); m = c; }
          else sb.Append("   (sem malha cortada)\n"); }
        var M = W * mr.transform.localToWorldMatrix;
        var P = m.vertices; var N = m.normals; var Tg = m.tangents; var U = m.uv; var U2 = m.uv2; var C = m.colors;
        bool tn = N.Length == P.Length, tt = Tg.Length == P.Length, tu = U.Length == P.Length, tu2 = U2.Length == P.Length, tc = C.Length == P.Length;
        var novos = new List<V>(); for (int i = 0; i < P.Length; i++) novos.Add(new V { p = P[i], n = tn ? N[i] : Vector3.zero, t = tt ? Tg[i] : Vector4.zero, uv = tu ? U[i] : Vector2.zero, uv2 = tu2 ? U2[i] : Vector2.zero, c = tc ? C[i] : Color.white });
        var subs = new List<List<int>>(); int cortados = 0; double area = 0; var porDist = new SortedDictionary<int, double>();
        for (int s = 0; s < m.subMeshCount; s++) {
          var T = m.GetTriangles(s); var saida = new List<int>();
          for (int i = 0; i + 2 < T.Length; i += 3) {
            int i0 = T[i], i1 = T[i + 1], i2 = T[i + 2];
            Vector3 a = M.MultiplyPoint3x4(P[i0]), b = M.MultiplyPoint3x4(P[i1]), c = M.MultiplyPoint3x4(P[i2]);
            var cr = Vector3.Cross(b - a, c - a); if (cr.magnitude < 1e-6f) { saida.Add(i0); saida.Add(i1); saida.Add(i2); continue; }
            var nrm = cr.normalized; float dw = Vector3.Dot(nrm, a);
            var cobre = vidros.Where(v => Vector3.Dot(v.n, nrm) > 0.999f && v.d - dw > DMIN && v.d - dw < DMAX).ToList();
            if (cobre.Count == 0) { saida.Add(i0); saida.Add(i1); saida.Add(i2); continue; }
            var eu = Vector3.Cross(nrm, Mathf.Abs(nrm.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var ev = Vector3.Cross(nrm, eu);
            System.Func<Vector3, Vector2> Pj = q => new Vector2(Vector3.Dot(q, eu), Vector3.Dot(q, ev));
            Vector2 A = Pj(a), B = Pj(b), Cc = Pj(c); float areaT = Lado(A, B, Cc);
            var pecas = new List<List<Vector2>> { Ccw(new List<Vector2> { A, B, Cc }) };
            bool mexeu = false;
            foreach (var v in cobre) {
              var G = Ccw(new List<Vector2> { Pj(v.a), Pj(v.b), Pj(v.c) });
              var prox = new List<List<Vector2>>();
              foreach (var pc in pecas) {
                if (!Toca(pc, G)) { prox.Add(pc); continue; }
                var resto = pc; mexeu = true;
                for (int e = 0; e < 3 && resto.Count >= 3; e++) {
                  var fora = Clip(resto, G[e], G[(e + 1) % 3], false); if (fora.Count >= 3 && System.Math.Abs(Area(fora)) > 1e-6) prox.Add(fora);
                  resto = Clip(resto, G[e], G[(e + 1) % 3], true);
                }
              }
              pecas = prox;
            }
            if (!mexeu) { saida.Add(i0); saida.Add(i1); saida.Add(i2); continue; }
            cortados++; double antes = System.Math.Abs(areaT) / 2, depois = pecas.Sum(p => System.Math.Abs(Area(p))); area += antes - depois;
            int mm = Mathf.RoundToInt((cobre[0].d - dw) * 1000); porDist[mm] = (porDist.TryGetValue(mm, out var x) ? x : 0) + antes - depois;
            V v0 = novos[i0], v1 = novos[i1], v2 = novos[i2];
            foreach (var pc in pecas) {
              var idx = new List<int>();
              foreach (var q in pc) {
                float w1 = Lado(A, q, Cc) / Lado(A, B, Cc), w2 = Lado(A, B, q) / Lado(A, B, Cc), w0 = 1 - w1 - w2;
                var nv = new V { p = v0.p * w0 + v1.p * w1 + v2.p * w2, n = (v0.n * w0 + v1.n * w1 + v2.n * w2).normalized, t = v0.t * w0 + v1.t * w1 + v2.t * w2, uv = v0.uv * w0 + v1.uv * w1 + v2.uv * w2, uv2 = v0.uv2 * w0 + v1.uv2 * w1 + v2.uv2 * w2, c = v0.c * w0 + v1.c * w1 + v2.c * w2 };
                nv.t.w = v0.t.w; idx.Add(novos.Count); novos.Add(nv); }
              bool inverter = areaT < 0;
              for (int k = 1; k + 1 < idx.Count; k++) { if (inverter) { saida.Add(idx[0]); saida.Add(idx[k + 1]); saida.Add(idx[k]); } else { saida.Add(idx[0]); saida.Add(idx[k]); saida.Add(idx[k + 1]); } }
            }
          }
          subs.Add(saida);
        }
        total += area;
        sb.Append($"   {mr.name} (malha {m.name}, {m.triangles.Length / 3} tri): {cortados} triângulos recortados, {area:F2} m² de parede escondida, vértices {P.Length}->{novos.Count}; por distância(mm): {string.Join(" ", porDist.Select(k => k.Key + "=" + k.Value.ToString("F1")))}\n");
        if ((MODO == "aplicar" || MODO == "aplicar2") && cortados > 0 && area > 0.01) {
          var nova = new Mesh { name = "Torre_T" + n + "_" + nomeBase };
          nova.indexFormat = novos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
          nova.SetVertices(novos.Select(q => q.p).ToList());
          if (tn) nova.SetNormals(novos.Select(q => q.n).ToList()); if (tt) nova.SetTangents(novos.Select(q => q.t).ToList());
          if (tu) nova.SetUVs(0, novos.Select(q => q.uv).ToList()); if (tu2) nova.SetUVs(1, novos.Select(q => q.uv2).ToList()); if (tc) nova.SetColors(novos.Select(q => q.c).ToList());
          nova.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nova.SetTriangles(subs[s], s, false);
          nova.RecalculateBounds(); nova.UploadMeshData(false);
          string dst = $"{PASTA_CORTE}/Torre_T{n}_{nomeBase}.asset";
          var ja = AssetDatabase.LoadAssetAtPath<Mesh>(dst);   // já existe: mesmo arquivo e GUID (a cena continua apontando)
          if (ja) { nova.name = ja.name; EditorUtility.CopySerialized(nova, ja); EditorUtility.SetDirty(ja); nova = ja; } else AssetDatabase.CreateAsset(nova, dst); gravados++;
          sb.Append($"   gravado {dst} ({nova.triangles.Length / 3} tri)\n");
        }
      }
    }
    if (MODO.StartsWith("aplicar")) AssetDatabase.SaveAssets();
    sb.Append($"TOTAL parede escondida atrás de vidro (<25 mm): {total:F1} m²; gravados {gravados}\n");
    return sb.ToString();
  }
  static double AreaTotal(Mesh m) { var P = m.vertices; double s = 0; for (int k = 0; k < m.subMeshCount; k++) { var T = m.GetTriangles(k); for (int i = 0; i + 2 < T.Length; i += 3) s += Vector3.Cross(P[T[i + 1]] - P[T[i]], P[T[i + 2]] - P[T[i]]).magnitude / 2; } return s; }
  static float Lado(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
  static double Area(List<Vector2> p) { double s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += (double)a.x * b.y - (double)b.x * a.y; } return s / 2; }
  static List<Vector2> Ccw(List<Vector2> p) { if (Area(p) < 0) p.Reverse(); return p; }
  static bool Toca(List<Vector2> a, List<Vector2> g) { var r = a; for (int e = 0; e < 3 && r.Count >= 3; e++) r = Clip(r, g[e], g[(e + 1) % 3], true); return r.Count >= 3 && System.Math.Abs(Area(r)) > 1e-6; }
  static List<Vector2> Clip(List<Vector2> pol, Vector2 a, Vector2 b, bool dentro) {
    var o = new List<Vector2>();
    for (int k = 0; k < pol.Count; k++) { var s = pol[k]; var e = pol[(k + 1) % pol.Count];
      float ds = Lado(a, b, s), de = Lado(a, b, e); if (!dentro) { ds = -ds; de = -de; }
      bool ein = de >= 0, sin = ds >= 0;
      if (ein) { if (!sin) o.Add(s + (e - s) * (ds / (ds - de))); o.Add(e); } else if (sin) o.Add(s + (e - s) * (ds / (ds - de))); }
    var r = new List<Vector2>(); foreach (var q in o) if (r.Count == 0 || (r[r.Count - 1] - q).sqrMagnitude > 1e-10f) r.Add(q);
    if (r.Count > 1 && (r[0] - r[r.Count - 1]).sqrMagnitude < 1e-10f) r.RemoveAt(r.Count - 1);
    return r;
  }
}
