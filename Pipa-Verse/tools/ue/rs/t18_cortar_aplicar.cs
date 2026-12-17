// T18 (19/11/2026, vidros dos prédios tremendo): nos prédios antigos do Centro (Predio_Q*), o vidro da vitrine do térreo
// (Terreo_lojas, material Vidro_vitrine) fica 1 cm na frente da parede (Corpo) que continua inteira atrás dele: as duas faces
// paralelas a 1 cm brigam na profundidade (z-fighting) e a vitrine pisca. Conserto na MALHA da parede: tira da parede só o
// pedaço que está escondido atrás do vidro (recorte exato pelo contorno de cada triângulo do vidro), o vidro e o resto ficam iguais.
// aplicar = "medir" (só conta) ou "aplicar" (grava os .asset das paredes). Cópias de antes: tools/pedidos_2026-11-19/t18_vidros_predios/antes/.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string MODO = "aplicar";
  static readonly (string cena, string predio)[] ALVOS = {
    ("Perto_7_7", "Predio_Q15_044"), ("Perto_7_8", "Predio_Q21_045"), ("Perto_7_5", "Predio_Q9_013"), ("Perto_7_5", "Predio_Q4_015"), ("Perto_6_5", "Predio_Q7_024") };
  const float DMIN = 0.0005f, DMAX = 0.025f;
  struct V { public Vector3 p, n; public Vector4 t; public Vector2 uv, uv2; public Color c; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em play";
    var sb = new StringBuilder(); var abertas = new Dictionary<string, Scene>();
    foreach (var c in ALVOS.Select(x => x.cena).Distinct()) abertas[c] = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/" + c + ".unity", OpenSceneMode.Additive);
    var feitas = new HashSet<Mesh>();
    foreach (var (cena, predio) in ALVOS) {
      var raiz = abertas[cena].GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == predio);
      if (!raiz) { sb.Append(predio + ": não achei; "); continue; }
      // triângulos de vidro no mundo
      var vidros = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float d)>();
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
        var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; var M = mr.transform.localToWorldMatrix; var Vv = m.vertices;
        for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) {
          var mat = mr.sharedMaterials[s]; if (!mat || !mat.name.StartsWith("Vidro_vitrine")) continue;
          var T = m.GetTriangles(s);
          for (int i = 0; i + 2 < T.Length; i += 3) { var a = M.MultiplyPoint3x4(Vv[T[i]]); var b = M.MultiplyPoint3x4(Vv[T[i + 1]]); var c = M.MultiplyPoint3x4(Vv[T[i + 2]]);
            var cr = Vector3.Cross(b - a, c - a); if (cr.magnitude < 1e-5f) continue; var n = cr.normalized; if (Mathf.Abs(n.y) > 0.3f) continue; vidros.Add((a, b, c, n, Vector3.Dot(n, a))); } } }
      // paredes (Corpo*) do mesmo prédio
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
        if (!mr.name.StartsWith("Corpo")) continue; var mf = mr.GetComponent<MeshFilter>(); var m = mf.sharedMesh; if (!m || feitas.Contains(m)) continue;
        var M = mr.transform.localToWorldMatrix; var Mi = mr.transform.worldToLocalMatrix;
        var P = m.vertices; var N = m.normals; var Tg = m.tangents; var U = m.uv; var U2 = m.uv2; var C = m.colors;
        bool tn = N.Length == P.Length, tt = Tg.Length == P.Length, tu = U.Length == P.Length, tu2 = U2.Length == P.Length, tc = C.Length == P.Length;
        var novos = new List<V>(); for (int i = 0; i < P.Length; i++) novos.Add(new V { p = P[i], n = tn ? N[i] : Vector3.zero, t = tt ? Tg[i] : Vector4.zero, uv = tu ? U[i] : Vector2.zero, uv2 = tu2 ? U2[i] : Vector2.zero, c = tc ? C[i] : Color.white });
        var subs = new List<List<int>>(); int cortados = 0; double area = 0;
        for (int s = 0; s < m.subMeshCount; s++) {
          var T = m.GetTriangles(s); var saida = new List<int>();
          for (int i = 0; i + 2 < T.Length; i += 3) {
            int i0 = T[i], i1 = T[i + 1], i2 = T[i + 2];
            Vector3 a = M.MultiplyPoint3x4(P[i0]), b = M.MultiplyPoint3x4(P[i1]), c = M.MultiplyPoint3x4(P[i2]);
            var cr = Vector3.Cross(b - a, c - a); if (cr.magnitude < 1e-6f) { saida.Add(i0); saida.Add(i1); saida.Add(i2); continue; }
            var n = cr.normalized; float dw = Vector3.Dot(n, a);
            // vidros paralelos, mesma face virada, NA FRENTE da parede entre DMIN e DMAX
            var cobre = vidros.Where(v => Vector3.Dot(v.n, n) > 0.999f && v.d - dw > DMIN && v.d - dw < DMAX).ToList();
            if (cobre.Count == 0) { saida.Add(i0); saida.Add(i1); saida.Add(i2); continue; }
            // plano 2D da parede
            var eu = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var ev = Vector3.Cross(n, eu);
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
            V v0 = novos[i0], v1 = novos[i1], v2 = novos[i2];
            foreach (var pc in pecas) {
              var idx = new List<int>();
              foreach (var q in pc) { // baricêntricas no triângulo original (2D)
                float w1 = Lado(A, q, Cc) / Lado(A, B, Cc), w2 = Lado(A, B, q) / Lado(A, B, Cc), w0 = 1 - w1 - w2;
                var nv = new V { p = v0.p * w0 + v1.p * w1 + v2.p * w2, n = (v0.n * w0 + v1.n * w1 + v2.n * w2).normalized, t = v0.t * w0 + v1.t * w1 + v2.t * w2, uv = v0.uv * w0 + v1.uv * w1 + v2.uv * w2, uv2 = v0.uv2 * w0 + v1.uv2 * w1 + v2.uv2 * w2, c = v0.c * w0 + v1.c * w1 + v2.c * w2 };
                nv.t.w = v0.t.w; idx.Add(novos.Count); novos.Add(nv); }
              // pc está em ordem anti-horária no 2D; o triângulo original pode ser horário: manter a mesma orientação
              bool inverter = areaT < 0;
              for (int k = 1; k + 1 < idx.Count; k++) { if (inverter) { saida.Add(idx[0]); saida.Add(idx[k + 1]); saida.Add(idx[k]); } else { saida.Add(idx[0]); saida.Add(idx[k]); saida.Add(idx[k + 1]); } }
            }
          }
          subs.Add(saida);
        }
        sb.Append($"{predio}/{mr.name} ({AssetDatabase.GetAssetPath(m)}::{m.name}): {cortados} triângulos da parede recortados, {area:F2} m² de parede escondida tirada, vértices {P.Length}->{novos.Count}; ");
        if (MODO == "aplicar" && cortados > 0) {
          Undo.RegisterCompleteObjectUndo(m, "T18 recorte");
          m.indexFormat = novos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat;
          m.SetVertices(novos.Select(x => x.p).ToList());
          if (tn) m.SetNormals(novos.Select(x => x.n).ToList()); if (tt) m.SetTangents(novos.Select(x => x.t).ToList());
          if (tu) m.SetUVs(0, novos.Select(x => x.uv).ToList()); if (tu2) m.SetUVs(1, novos.Select(x => x.uv2).ToList()); if (tc) m.SetColors(novos.Select(x => x.c).ToList());
          m.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s, false);
          m.RecalculateBounds(); EditorUtility.SetDirty(m); feitas.Add(m);
        }
      }
    }
    if (MODO == "aplicar") AssetDatabase.SaveAssets();
    foreach (var s in abertas.Values) EditorSceneManager.CloseScene(s, true);
    return MODO + ": " + sb.ToString();
  }
  static float Lado(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
  static double Area(List<Vector2> p) { double s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += (double)a.x * b.y - (double)b.x * a.y; } return s / 2; }
  static List<Vector2> Ccw(List<Vector2> p) { if (Area(p) < 0) p.Reverse(); return p; }
  static bool Toca(List<Vector2> a, List<Vector2> g) { var r = a; for (int e = 0; e < 3 && r.Count >= 3; e++) r = Clip(r, g[e], g[(e + 1) % 3], true); return r.Count >= 3 && System.Math.Abs(Area(r)) > 1e-6; }
  // mantém o lado de dentro (esquerda da aresta a->b, polígono anti-horário) ou o de fora
  static List<Vector2> Clip(List<Vector2> pol, Vector2 a, Vector2 b, bool dentro) {
    var o = new List<Vector2>();
    for (int k = 0; k < pol.Count; k++) { var s = pol[k]; var e = pol[(k + 1) % pol.Count];
      float ds = Lado(a, b, s), de = Lado(a, b, e); if (!dentro) { ds = -ds; de = -de; }
      bool ein = de >= 0, sin = ds >= 0;
      if (ein) { if (!sin) o.Add(s + (e - s) * (ds / (ds - de))); o.Add(e); } else if (sin) o.Add(s + (e - s) * (ds / (ds - de))); }
    // tira pontos repetidos
    var r = new List<Vector2>(); foreach (var q in o) if (r.Count == 0 || (r[r.Count - 1] - q).sqrMagnitude > 1e-10f) r.Add(q);
    if (r.Count > 1 && (r[0] - r[r.Count - 1]).sqrMagnitude < 1e-10f) r.RemoveAt(r.Count - 1);
    return r;
  }
}
