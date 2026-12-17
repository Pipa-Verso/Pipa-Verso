// Pedido 11/12 item 6 (img04): escada mal feita na laje (Laje Nova, Escada_Laje em x −57,1..−53,5, z 369,85..375,54).
// Causa medida: (a) a laje Laje_Principal_Base (bloco de 11,75 a 15,25) tem a borda sul em diagonal e COBRE a metade de cima da escada
// (raio em (−55,3; 373,5) bate na laje a 15,25 por cima do degrau de 14,69): os degraus de cima ficam enterrados na laje;
// (b) guarda-corpo incoerente: o muro oeste acaba em z 374,1 e o leste segue até 375,5; o topo sobe de 13,35 a 16,35 em 4,25 m (mais
// íngreme que a escada) e tem triângulos degenerados.
// Correção (degraus INTACTOS — medidas fixas, piso/espelho iguais): (1) abre na laje o vão exato da escada (recorte do retângulo, visual =
// colisor); (2) muros novos iguais dos dois lados, 0,30 m de espessura: topo paralelo à escada (13,35 → 16,35, 1,1 m acima do piso) e, onde
// a laje encosta no muro, o muro sobe a 16,35 (guarda de 1,10 m da praça); (3) espelho final do último degrau (15,06 → 15,25) fechado.
// ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float X0 = -57.10f, X1 = -53.50f, Z0 = 369.85f;
  static float Z1, ZT; const float YB = 12.25f, YT = 16.35f, YL = 15.25f, E = 0.30f;
  struct V { public Vector3 p, n; public Vector2 uv; }
  static V L(V a, V b, float t) => new V { p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t).normalized, uv = Vector2.Lerp(a.uv, b.uv, t) };
  // recorta polígono pelo semiplano f(p)>=0 (f em coordenadas do mundo)
  static List<V> Clip(List<V> poly, System.Func<Vector3, float> f, Matrix4x4 W) { var o = new List<V>(); for (int i = 0; i < poly.Count; i++) { var a = poly[i]; var b = poly[(i + 1) % poly.Count]; float fa = f(W.MultiplyPoint3x4(a.p)), fb = f(W.MultiplyPoint3x4(b.p)); if (fa >= 0) o.Add(a); if ((fa >= 0) != (fb >= 0)) o.Add(L(a, b, fa / (fa - fb))); } return o; }
  static float Slope(float z) => 13.35f + (YT - 13.35f) * (z - Z0) / (ZT - Z0);
  public static string Run() {
    bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder(); Physics.SyncTransforms();
    var esc = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Escada_Laje"); var laje = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Laje_Principal_Base");
    if (!esc || !laje) return "faltou objeto";
    // sempre parte das malhas ORIGINAIS (reaplicável)
    var emO = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Escada_Laje_t15.asset");
    var lmO = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/R1_Bairro_LajeNova_Laje_Principal_Base.asset");
    if (!emO || !lmO) return "faltou malha original";
    foreach (var (go, m) in new[] { (laje, lmO), (esc, emO) }) { go.GetComponent<MeshFilter>().sharedMesh = m; var mc = go.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m; }
    Physics.SyncTransforms();
    { var W0 = esc.transform.localToWorldMatrix; var v0 = emO.vertices; var t0 = emO.GetTriangles(0); float ytop = -1, zt = -1;
      for (int i = 0; i < t0.Length; i += 3) { var A = W0.MultiplyPoint3x4(v0[t0[i]]); var B = W0.MultiplyPoint3x4(v0[t0[i + 1]]); var C = W0.MultiplyPoint3x4(v0[t0[i + 2]]); if (Vector3.Cross(B - A, C - A).normalized.y < 0.95f || A.y > YL - 0.05f) continue; if (A.y > ytop + 0.01f) { ytop = A.y; zt = -1; } if (Mathf.Abs(A.y - ytop) < 0.01f) zt = Mathf.Max(zt, Mathf.Max(A.z, Mathf.Max(B.z, C.z))); }
      ZT = zt; Z1 = zt; sb.Append($"último degrau y={ytop:F3} termina em z={ZT:F3}; "); }
    // onde a laje encosta em cada muro (raio logo fora do muro)
    float zLaje(float x) { float zi = 99999; for (float z = Z1; z >= Z0; z -= 0.05f) { var h = Physics.RaycastAll(new Vector3(x, 40, z), Vector3.down, 60).Where(q => q.collider.gameObject == laje).ToArray(); if (h.Length > 0 && h[0].point.y > YL - 0.05f) zi = z; else break; } return zi; }
    float zW = zLaje(X0 - 0.15f), zE = zLaje(X1 + 0.15f);
    sb.Append($"laje encosta: oeste desde z={zW:F2}, leste desde z={zE:F2}; ");
    // ---- laje: recorte do retângulo
    var lm = laje.GetComponent<MeshFilter>().sharedMesh; var W = laje.transform.localToWorldMatrix; var lv = lm.vertices; var ln = lm.normals; var luv = lm.uv; bool tuv = luv.Length == lv.Length;
    var nv = new List<V>(); var subs = new List<List<int>>(); int tirados = 0;
    for (int s = 0; s < lm.subMeshCount; s++) { var t = lm.GetTriangles(s); var lst = new List<int>();
      for (int i = 0; i < t.Length; i += 3) { var tri = new List<V>(); for (int q = 0; q < 3; q++) tri.Add(new V { p = lv[t[i + q]], n = ln[t[i + q]], uv = tuv ? luv[t[i + q]] : Vector2.zero });
        var resto = tri; var pecas = new List<List<V>>();
        var fs = new System.Func<Vector3, float>[] { p => X0 - p.x, p => p.x - X1, p => Z0 - p.z, p => p.z - ZT };
        foreach (var f in fs) { if (resto.Count < 3) break; var fora = Clip(resto, f, W); if (fora.Count >= 3) pecas.Add(fora); var ff = f; resto = Clip(resto, p => -ff(p), W); }
        bool dentro = resto.Count >= 3 && Area(resto, W) > 1e-6f; if (dentro) tirados++;
        foreach (var pc in pecas) { if (Area(pc, W) < 1e-7f) continue; int b0 = nv.Count; nv.AddRange(pc); for (int k = 1; k + 1 < pc.Count; k++) { lst.Add(b0); lst.Add(b0 + k); lst.Add(b0 + k + 1); } } }
      subs.Add(lst); }
    sb.Append($"laje: {lm.vertexCount} v → {nv.Count} v, triângulos cortados/tirados no vão = {tirados}; ");
    // ---- escada: degraus (sub0) intactos + espelho final; muros novos (sub1)
    var em = esc.GetComponent<MeshFilter>().sharedMesh; var EW = esc.transform.localToWorldMatrix; var EI = esc.transform.worldToLocalMatrix;
    var ev = em.vertices.ToList(); var en = em.normals.ToList(); var euv = em.uv.ToList(); bool euvOk = euv.Count == ev.Count; if (!euvOk) euv = ev.Select(_ => Vector2.zero).ToList();
    var deg = em.GetTriangles(0).ToList(); var muro = new List<int>();
    void Quad(List<int> dst, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 fora) { // mundo; 'fora' = lado visível
      var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a); n.Normalize(); bool inv = Vector3.Dot(n, fora) < 0; if (inv) n = -n;
      int i0 = ev.Count; foreach (var p in new[] { a, b, c, d }) { ev.Add(EI.MultiplyPoint3x4(p)); en.Add(EI.MultiplyVector(n).normalized); var u = Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) : Mathf.Abs(n.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y); euv.Add(u); }
      // Unity: face da frente = horário visto de fora -> Cross(v1-v0, v2-v0) aponta para fora
      int[] t1 = { i0, i0 + 1, i0 + 2 }, t2 = { i0, i0 + 2, i0 + 3 };
      var w = Vector3.Cross(b - a, c - a); if (w.sqrMagnitude < 1e-10f) w = Vector3.Cross(c - a, d - a);
      if (Vector3.Dot(w, n) < 0) { t1 = new[] { i0, i0 + 2, i0 + 1 }; t2 = new[] { i0, i0 + 3, i0 + 2 }; }
      dst.AddRange(t1); dst.AddRange(t2); }
    // caixa com topo por perfil (lista de z, topo)
    void Muro(float xa, float xb, float zEnc) { var zs = new List<float> { Z0 }; if (zEnc > Z0 && zEnc < Z1) zs.Add(zEnc); zs.Add(Z1);
      for (int k = 0; k + 1 < zs.Count; k++) { float za = zs[k], zb = zs[k + 1]; bool cheio = za >= zEnc - 1e-3f; float ta = cheio ? YT : Slope(za), tb = cheio ? YT : Mathf.Min(YT, Slope(zb));
        Vector3 A(float x, float z, float y) => new Vector3(x, y, z);
        Quad(muro, A(xa, za, YB), A(xa, za, ta), A(xa, zb, tb), A(xa, zb, YB), Vector3.left); // face oeste (normal −x)
        Quad(muro, A(xb, zb, YB), A(xb, zb, tb), A(xb, za, ta), A(xb, za, YB), Vector3.right); // face leste (+x)
        Quad(muro, A(xa, za, ta), A(xb, za, ta), A(xb, zb, tb), A(xa, zb, tb), Vector3.up); // topo
        Quad(muro, A(xb, za, YB), A(xb, za, ta), A(xa, za, ta), A(xa, za, YB), Vector3.back); // frente (−z): também a cabeça do degrau de altura
        if (k + 1 == zs.Count - 1) Quad(muro, A(xa, zb, YB), A(xa, zb, tb), A(xb, zb, tb), A(xb, zb, YB), Vector3.forward); } } // fundo (+z)
    Muro(X0, X0 + E, zW); Muro(X1 - E, X1, zE);
    // espelho final (15,06 → 15,25) e fechamento sob o último degrau, voltado para o sul (−z)
    Quad(deg, new Vector3(X1 - E, YB, ZT), new Vector3(X1 - E, YL, ZT), new Vector3(X0 + E, YL, ZT), new Vector3(X0 + E, YB, ZT), Vector3.back);
    if (!ap) return sb.Append($"escada: degraus {em.GetTriangles(0).Length / 3} tris mantidos; muro novo {muro.Count / 3} tris (antes {em.GetTriangles(1).Length / 3})").ToString();
    string pasta = "Assets/PipaVerse/Cenario/ReeloCity/Recortes";
    var nl = new Mesh { name = lm.name + "_escada_2026-12-11" }; nl.SetVertices(nv.Select(x => x.p).ToList()); nl.SetNormals(nv.Select(x => x.n).ToList()); nl.SetUVs(0, nv.Select(x => x.uv).ToList()); nl.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nl.SetTriangles(subs[s], s); nl.RecalculateBounds(); nl.RecalculateTangents();
    var ne = new Mesh { name = "Escada_Laje_2026-12-11" }; ne.SetVertices(ev); ne.SetNormals(en); ne.SetUVs(0, euv); ne.subMeshCount = 2; ne.SetTriangles(deg, 0); ne.SetTriangles(muro, 1); ne.RecalculateBounds(); ne.RecalculateTangents();
    foreach (var a in new[] { "/Laje_Principal_Base_2026-12-11.asset", "/Escada_Laje_2026-12-11.asset" }) AssetDatabase.DeleteAsset(pasta + a);
    AssetDatabase.CreateAsset(nl, pasta + "/Laje_Principal_Base_2026-12-11.asset"); AssetDatabase.CreateAsset(ne, pasta + "/Escada_Laje_2026-12-11.asset"); AssetDatabase.SaveAssets();
    foreach (var (go, m) in new[] { (laje, nl), (esc, ne) }) { var mf = go.GetComponent<MeshFilter>(); Undo.RecordObject(mf, "escada"); mf.sharedMesh = m; var mc = go.GetComponent<MeshCollider>(); if (mc) { Undo.RecordObject(mc, "escada"); mc.sharedMesh = m; } }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return sb.Append("APLICADO").ToString(); }
  static float Area(List<V> p, Matrix4x4 W) { float a = 0; for (int k = 1; k + 1 < p.Count; k++) a += Vector3.Cross(W.MultiplyPoint3x4(p[k].p) - W.MultiplyPoint3x4(p[0].p), W.MultiplyPoint3x4(p[k + 1].p) - W.MultiplyPoint3x4(p[0].p)).magnitude * 0.5f; return a; }
}
