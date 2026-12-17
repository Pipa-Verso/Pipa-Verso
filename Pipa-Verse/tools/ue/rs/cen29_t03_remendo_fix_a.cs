// 29/10/2026 (cenário T03): o remendo da calçada do antigo calcada_obj5 (x 57,8..66,0  z 73,0..74,1) virou mancha escura:
// os triângulos dele estão na submalha 0 (material "calcada") da Preenchimento_frestas_t18, e não na Rua_Calcada das vizinhas,
// e é uma grade de 1 cm (20 mil triângulos). Aqui: tira esses triângulos e põe no lugar retângulos planos mesclados (mesma área
// coberta, rasterizada a 1 cm), na submalha Rua_Calcada, UV de mundo u=x/2 v=z/2, normal (0,1,0), tangente (1,0,0,-1) = vizinhas.
// Igual no colisor. ARG: simular | aplicar   (aplicar grava os 2 .asset no mesmo lugar, mesmo GUID)
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const float X0 = 57.80f, X1 = 66.00f, Z0 = 73.00f, Z1 = 74.10f, CEL = 0.01f;
  static bool Dentro(Vector3 w) => w.x > X0 && w.x < X1 && w.z > Z0 && w.z < Z1;
  public static string Run() {
    string modo = "aplicar"; var sb = new StringBuilder();
    var go = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var tr = go.transform;
    if (tr.localToWorldMatrix != Matrix4x4.identity && (tr.position.sqrMagnitude > 1e-6f || tr.lossyScale != Vector3.one || tr.rotation != Quaternion.identity)) return "transform não é identidade: " + tr.position + " " + tr.lossyScale;
    var mr = go.GetComponent<MeshRenderer>(); var rm = go.GetComponent<MeshFilter>().sharedMesh; var cm = go.GetComponent<MeshCollider>().sharedMesh;
    int subRC = System.Array.FindIndex(mr.sharedMaterials, m => m && m.name == "Rua_Calcada"); if (subRC < 0) return "sem Rua_Calcada";
    // ---- 1) triângulos do remendo no render: submalha 0, os 3 vértices no trecho, normal para cima, vértices novos da t03e (>= 173000)
    var rv = new List<Vector3>(); rm.GetVertices(rv);
    var subs = new List<int[]>(); for (int s = 0; s < rm.subMeshCount; s++) subs.Add(rm.GetTriangles(s));
    var tirar = new List<int>(); var manter0 = new List<int>(); var t0 = subs[0];
    for (int i = 0; i < t0.Length; i += 3) { int a = t0[i], b = t0[i + 1], c = t0[i + 2];
      bool rem = a >= 173000 && b >= 173000 && c >= 173000 && Dentro(rv[a]) && Dentro(rv[b]) && Dentro(rv[c]);
      if (rem) { tirar.Add(a); tirar.Add(b); tirar.Add(c); } else { manter0.Add(a); manter0.Add(b); manter0.Add(c); } }
    sb.AppendLine($"render: submalha 0 tinha {t0.Length / 3} triângulos; do remendo no trecho: {tirar.Count / 3}");
    if (tirar.Count == 0) return sb + "nada a fazer (remendo não achado)";
    // área coberta pelo TOPO do remendo (triângulos com normal para cima), rasterizada a 1 cm
    int NX = Mathf.CeilToInt((X1 - X0) / CEL), NZ = Mathf.CeilToInt((Z1 - Z0) / CEL); var grade = new bool[NX, NZ]; var alt = new float[NX, NZ];
    int topos = 0;
    for (int i = 0; i < tirar.Count; i += 3) { var A = rv[tirar[i]]; var B = rv[tirar[i + 1]]; var C = rv[tirar[i + 2]];
      var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) < 0.95f) continue; topos++;
      float mnx = Mathf.Min(A.x, Mathf.Min(B.x, C.x)), mxx = Mathf.Max(A.x, Mathf.Max(B.x, C.x)), mnz = Mathf.Min(A.z, Mathf.Min(B.z, C.z)), mxz = Mathf.Max(A.z, Mathf.Max(B.z, C.z));
      for (int ix = Mathf.Max(0, (int)((mnx - X0) / CEL)); ix <= Mathf.Min(NX - 1, (int)((mxx - X0) / CEL)); ix++)
        for (int iz = Mathf.Max(0, (int)((mnz - Z0) / CEL)); iz <= Mathf.Min(NZ - 1, (int)((mxz - Z0) / CEL)); iz++) {
          float px = X0 + (ix + 0.5f) * CEL, pz = Z0 + (iz + 0.5f) * CEL;
          if (!Bary(new Vector2(px, pz), new Vector2(A.x, A.z), new Vector2(B.x, B.z), new Vector2(C.x, C.z), out var u, out var v, out var w)) continue;
          float y = u * A.y + v * B.y + w * C.y; if (!grade[ix, iz] || y > alt[ix, iz]) alt[ix, iz] = y; grade[ix, iz] = true; } }
    int cel = 0; foreach (var g in grade) if (g) cel++;
    sb.AppendLine($"topo do remendo: {topos} triângulos, área {cel * CEL * CEL:F3} m² ({cel} células de 1 cm)");
    // ---- 2) mescla gulosa em retângulos (linhas inteiras, depois empilha linhas iguais); altura = média das células (variação medida)
    var usado = new bool[NX, NZ]; var rets = new List<(int x0, int z0, int x1, int z1)>();
    for (int iz = 0; iz < NZ; iz++) for (int ix = 0; ix < NX; ix++) { if (!grade[ix, iz] || usado[ix, iz]) continue;
      int ex = ix; while (ex + 1 < NX && grade[ex + 1, iz] && !usado[ex + 1, iz]) ex++;
      int ez = iz; bool ok = true; while (ok && ez + 1 < NZ) { for (int k = ix; k <= ex; k++) if (!grade[k, ez + 1] || usado[k, ez + 1]) { ok = false; break; } if (ok) ez++; }
      for (int a = ix; a <= ex; a++) for (int b = iz; b <= ez; b++) usado[a, b] = true; rets.Add((ix, iz, ex + 1, ez + 1)); }
    float ymin = 9, ymax = -9; for (int a = 0; a < NX; a++) for (int b = 0; b < NZ; b++) if (grade[a, b]) { ymin = Mathf.Min(ymin, alt[a, b]); ymax = Mathf.Max(ymax, alt[a, b]); }
    sb.AppendLine($"retângulos: {rets.Count} ({rets.Count * 2} triângulos); altura do topo {ymin:F4}..{ymax:F4}");
    // ---- 3) monta a malha nova do remendo (só topo, como a calçada vizinha é vista de cima; as bordas ficam sob as vizinhas como antes)
    var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<Vector4>(); var nu = new List<Vector2>(); var ni = new List<int>();
    foreach (var r in rets) { float xa = X0 + r.x0 * CEL, xb = X0 + r.x1 * CEL, za = Z0 + r.z0 * CEL, zb = Z0 + r.z1 * CEL;
      float soma = 0; int k = 0; for (int a = r.x0; a < r.x1; a++) for (int b = r.z0; b < r.z1; b++) { soma += alt[a, b]; k++; } float y = soma / k;
      int b0 = nv.Count; nv.Add(new Vector3(xa, y, za)); nv.Add(new Vector3(xa, y, zb)); nv.Add(new Vector3(xb, y, zb)); nv.Add(new Vector3(xb, y, za));
      for (int q = 0; q < 4; q++) { nn.Add(Vector3.up); nt.Add(new Vector4(1, 0, 0, -1)); nu.Add(new Vector2(nv[b0 + q].x * 0.5f, nv[b0 + q].z * 0.5f)); }
      ni.AddRange(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }); }
    if (modo != "aplicar") return "SIMULADO\n" + sb;
    // ---- 4) render: tira o remendo da submalha 0, compacta os vértices sem uso, põe os retângulos na Rua_Calcada
    subs[0] = manter0.ToArray();
    sb.AppendLine(Reconstruir(rm, subs, subRC, nv, nn, nt, nu, ni, true));
    // ---- 5) colisor: os mesmos triângulos (vértices >= 172800 dentro do trecho, qualquer submalha) saem, retângulos entram na submalha 0
    var cv = new List<Vector3>(); cm.GetVertices(cv); var csubs = new List<int[]>(); for (int s = 0; s < cm.subMeshCount; s++) csubs.Add(cm.GetTriangles(s));
    int tiradosC = 0;
    for (int s = 0; s < csubs.Count; s++) { var l = new List<int>(); var t = csubs[s];
      for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2];
        if (a >= 172800 && b >= 172800 && c >= 172800 && Dentro(cv[a]) && Dentro(cv[b]) && Dentro(cv[c])) { tiradosC++; continue; } l.Add(a); l.Add(b); l.Add(c); }
      csubs[s] = l.ToArray(); }
    sb.AppendLine($"colisor: tirados {tiradosC} triângulos do remendo");
    sb.AppendLine(Reconstruir(cm, csubs, 0, nv, nn, nt, nu, ni, false));
    EditorUtility.SetDirty(rm); EditorUtility.SetDirty(cm); AssetDatabase.SaveAssets();
    var mc = go.GetComponent<MeshCollider>(); mc.sharedMesh = null; mc.sharedMesh = cm;
    return "APLICADO\n" + sb;
  }
  static string Reconstruir(Mesh m, List<int[]> subs, int subNovo, List<Vector3> nv, List<Vector3> nn, List<Vector4> nt, List<Vector2> nu, List<int> ni, bool render) {
    var v = new List<Vector3>(); m.GetVertices(v); var n = new List<Vector3>(); m.GetNormals(n); var t = new List<Vector4>(); m.GetTangents(t); var u = new List<Vector2>(); m.GetUVs(0, u);
    var u2 = new List<Vector2>(); m.GetUVs(1, u2); var col = new List<Color>(); m.GetColors(col);
    int antesV = v.Count, antesT = subs.Sum(s => s.Length) / 3;
    var usado = new bool[v.Count]; foreach (var s in subs) foreach (var i in s) usado[i] = true;
    var mapa = new int[v.Count]; var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var U2 = new List<Vector2>(); var C = new List<Color>();
    for (int i = 0; i < v.Count; i++) { if (!usado[i]) { mapa[i] = -1; continue; } mapa[i] = V.Count; V.Add(v[i]);
      if (n.Count == v.Count) N.Add(n[i]); if (t.Count == v.Count) T.Add(t[i]); if (u.Count == v.Count) U.Add(u[i]); if (u2.Count == v.Count) U2.Add(u2[i]); if (col.Count == v.Count) C.Add(col[i]); }
    int baseN = V.Count; V.AddRange(nv);
    if (N.Count == baseN) N.AddRange(nn); if (T.Count == baseN) T.AddRange(nt); if (U.Count == baseN) U.AddRange(nu); if (U2.Count == baseN) U2.AddRange(nu); if (C.Count == baseN) C.AddRange(nv.Select(_ => Color.white));
    var novos = subs.Select(s => s.Select(i => mapa[i]).ToArray()).ToList();
    novos[subNovo] = novos[subNovo].Concat(ni.Select(i => i + baseN)).ToArray();
    int sc = m.subMeshCount; m.Clear(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(V);
    if (N.Count == V.Count) m.SetNormals(N); if (T.Count == V.Count) m.SetTangents(T); if (U.Count == V.Count) m.SetUVs(0, U); if (U2.Count == V.Count) m.SetUVs(1, U2); if (C.Count == V.Count) m.SetColors(C);
    m.subMeshCount = sc; for (int s = 0; s < sc; s++) m.SetTriangles(novos[s], s, false); m.RecalculateBounds();
    int depoisT = novos.Sum(s => s.Length) / 3;
    return $"{(render ? "render" : "colisor")} {m.name}: vértices {antesV} -> {V.Count}, triângulos {antesT + 0} -> {depoisT} (remendo: {ni.Count / 3} triângulos novos)";
  }
  static bool Bary(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out float u, out float v, out float w) {
    var v0 = b - a; var v1 = c - a; var v2 = p - a; float d00 = Vector2.Dot(v0, v0), d01 = Vector2.Dot(v0, v1), d11 = Vector2.Dot(v1, v1), d20 = Vector2.Dot(v2, v0), d21 = Vector2.Dot(v2, v1);
    float den = d00 * d11 - d01 * d01; if (Mathf.Abs(den) < 1e-14f) { u = v = w = 0; return false; }
    v = (d11 * d20 - d01 * d21) / den; w = (d00 * d21 - d01 * d20) / den; u = 1 - v - w; return u >= -1e-4f && v >= -1e-4f && w >= -1e-4f;
  }
}
