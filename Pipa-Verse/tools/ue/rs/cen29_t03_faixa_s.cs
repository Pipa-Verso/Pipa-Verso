// 29/10/2026 (cenário T03): a faixa da calçada onde ficava o calcada_obj5 (buraco da peça Calcadas, x 57,88..70,18  z 73,10..74,00,
// cercado pela guia da própria Calcadas) era coberta por retalhos da Preenchimento_frestas a 0,156 m (4 mm abaixo da Calcadas, 0,160):
// degrau de 4 mm = risco escuro nas duas bordas, frestas de 1 cm até a grama e um calombo de 8 mm. Aqui a faixa vira UMA superfície plana
// a 0,160 m (mesma altura, material Rua_Calcada, UV de mundo u=x/2 v=z/2, normal e tangente iguais às da Calcadas): calçada contínua,
// 2 triângulos no lugar de todos os retalhos. Igual no colisor. ARG: simular | aplicar
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const float X0 = 57.88f, X1 = 70.18f, Z0 = 73.10f, Z1 = 74.00f, Y = 0.160f, F = 0.012f;
  static bool Dentro(Vector3 c) => c.x > X0 - F && c.x < X1 + F && c.z > Z0 - F && c.z < Z1 + F && c.y < 0.25f && c.y > 0.05f;
  public static string Run() {
    string modo = "simular"; var sb = new StringBuilder();
    var go = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var mr = go.GetComponent<MeshRenderer>();
    var rm = go.GetComponent<MeshFilter>().sharedMesh; var mc = go.GetComponent<MeshCollider>(); var cm = mc.sharedMesh;
    int subRC = System.Array.FindIndex(mr.sharedMaterials, m => m && m.name == "Rua_Calcada");
    // confere a Calcadas vizinha: altura do topo nas bordas da faixa
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas").GetComponent<MeshCollider>();
    foreach (var p in new[] { new Vector3(61, 1, Z0 - 0.05f), new Vector3(61, 1, Z1 + 0.05f), new Vector3(X0 - 0.05f, 1, 73.5f), new Vector3(X1 + 0.05f, 1, 73.5f) })
      sb.AppendLine($"Calcadas em ({p.x:F2};{p.z:F2}): " + (cal.Raycast(new Ray(p, Vector3.down), out var h, 2f) ? h.point.y.ToString("F4") : "não é Calcadas"));
    var r1 = Tirar(rm, out var tR); var r2 = Tirar(cm, out var tC);
    sb.AppendLine($"render: triângulos da faixa a tirar {tR} (" + r1 + $"); colisor: {tC}");
    var nv = new List<Vector3> { new Vector3(X0, Y, Z0), new Vector3(X0, Y, Z1), new Vector3(X1, Y, Z1), new Vector3(X1, Y, Z0) };
    if (modo != "aplicar") return "SIMULADO\n" + sb;
    sb.AppendLine(Recriar(rm, subRC, nv)); sb.AppendLine(Recriar(cm, 0, nv));
    EditorUtility.SetDirty(rm); EditorUtility.SetDirty(cm); AssetDatabase.SaveAssets(); mc.sharedMesh = null; mc.sharedMesh = cm;
    return "APLICADO\n" + sb;
  }
  static Dictionary<Mesh, List<int[]>> SUBS = new Dictionary<Mesh, List<int[]>>();
  static string Tirar(Mesh m, out int n) {
    var v = m.vertices; var subs = new List<int[]>(); n = 0; var por = new StringBuilder();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var l = new List<int>(); int k = 0;
      for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
        if (Dentro(c) && Dentro(v[t[i]]) && Dentro(v[t[i + 1]]) && Dentro(v[t[i + 2]])) { k++; continue; } l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
      if (k > 0) por.Append($"sub{s}:{k} "); n += k; subs.Add(l.ToArray()); }
    SUBS[m] = subs; return por.ToString();
  }
  static string Recriar(Mesh m, int subNovo, List<Vector3> q) {
    var subs = SUBS[m]; var v = new List<Vector3>(); m.GetVertices(v); var nn = new List<Vector3>(); m.GetNormals(nn); var tt = new List<Vector4>(); m.GetTangents(tt);
    var uu = new List<Vector2>(); m.GetUVs(0, uu); var u2 = new List<Vector2>(); m.GetUVs(1, u2); var cc = new List<Color>(); m.GetColors(cc);
    int antesV = v.Count; var usado = new bool[v.Count]; foreach (var s in subs) foreach (var i in s) usado[i] = true;
    var mapa = new int[v.Count]; var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var U2 = new List<Vector2>(); var C = new List<Color>();
    for (int i = 0; i < v.Count; i++) { if (!usado[i]) { mapa[i] = -1; continue; } mapa[i] = V.Count; V.Add(v[i]);
      if (nn.Count == v.Count) N.Add(nn[i]); if (tt.Count == v.Count) T.Add(tt[i]); if (uu.Count == v.Count) U.Add(uu[i]); if (u2.Count == v.Count) U2.Add(u2[i]); if (cc.Count == v.Count) C.Add(cc[i]); }
    int b = V.Count; V.AddRange(q);
    foreach (var p in q) { if (N.Count > 0) N.Add(Vector3.up); if (T.Count > 0) T.Add(new Vector4(1, 0, 0, -1)); if (U.Count > 0) U.Add(new Vector2(p.x * 0.5f, p.z * 0.5f)); if (U2.Count > 0) U2.Add(new Vector2(p.x * 0.5f, p.z * 0.5f)); if (C.Count > 0) C.Add(Color.white); }
    var novos = subs.Select(s => s.Select(i => mapa[i]).ToArray()).ToList();
    novos[subNovo] = novos[subNovo].Concat(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }).ToArray();
    int sc = m.subMeshCount; int antesT = m.triangles.Length / 3;
    m.Clear(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(V);
    if (N.Count == V.Count) m.SetNormals(N); if (T.Count == V.Count) m.SetTangents(T); if (U.Count == V.Count) m.SetUVs(0, U); if (U2.Count == V.Count) m.SetUVs(1, U2); if (C.Count == V.Count) m.SetColors(C);
    m.subMeshCount = sc; for (int s = 0; s < sc; s++) m.SetTriangles(novos[s], s, false); m.RecalculateBounds();
    return $"{m.name}: vértices {antesV} -> {V.Count}, triângulos {antesT} -> {m.triangles.Length / 3}";
  }
}
