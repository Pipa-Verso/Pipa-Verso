// Pedido 11/12 itens 13/12/16: calçadas do Parque (Calcadas_Parque_anel_rua e Calcadas_Parque_beirarua) sem guia em parte da borda.
// Causa: o recorte destas calçadas (Recortes/Bairro_Parque_Calcada_*.asset) deixou bordas do piso (0,16 m) SEM a face vertical de meio-fio:
// a calçada fica "flutuando", sem o topo/guia, e a borda aberta aparece como fresta preta.
// Correção (padrão igual ao resto destas calçadas: piso Rua_Calcada + face vertical Meio_fio.001): para toda aresta de borda do piso que
// não tem face de meio-fio embaixo, cria a face vertical da guia do piso até −0,10 m (abaixo do asfalto 0,03 e da grama −0,08).
// Visual = colisor (mesma malha). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float BASE = -0.10f;
  static string K(Vector3 p) => $"{p.x:F3},{p.z:F3}";
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder();
    foreach (var nome in new[] { "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_anel_rua", "ReeloCityBairros/Bairro_Parque/Calcadas_Parque_beirarua" }) {
      var g = GameObject.Find(nome); var mf = g.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var W = g.transform.localToWorldMatrix; var I = g.transform.worldToLocalMatrix;
      var v = m.vertices; var top = m.GetTriangles(0); var mur = m.subMeshCount > 1 ? m.GetTriangles(1) : new int[0];
      // arestas de borda do piso (por posição xz)
      var cont = new Dictionary<string, int>(); var ares = new Dictionary<string, (Vector3 a, Vector3 b, Vector3 c)>();
      for (int i = 0; i < top.Length; i += 3) for (int e = 0; e < 3; e++) { var A = W.MultiplyPoint3x4(v[top[i + e]]); var B = W.MultiplyPoint3x4(v[top[i + (e + 1) % 3]]); var C = W.MultiplyPoint3x4(v[top[i + (e + 2) % 3]]); string ka = K(A), kb = K(B); string k = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka; cont[k] = cont.TryGetValue(k, out int c) ? c + 1 : 1; ares[k] = (A, B, C); }
      // segmentos (xz) do alto das faces de meio-fio que já existem, num hash de células de 4 m
      var segs = new Dictionary<(int, int), List<(Vector2, Vector2)>>();
      for (int i = 0; i < mur.Length; i += 3) { var ps = new[] { W.MultiplyPoint3x4(v[mur[i]]), W.MultiplyPoint3x4(v[mur[i + 1]]), W.MultiplyPoint3x4(v[mur[i + 2]]) };
        for (int e = 0; e < 3; e++) { var P = ps[e]; var Q = ps[(e + 1) % 3]; var p2 = new Vector2(P.x, P.z); var q2 = new Vector2(Q.x, Q.z); if ((p2 - q2).sqrMagnitude < 1e-6f) continue;
          var mn = Vector2.Min(p2, q2); var mx = Vector2.Max(p2, q2); for (int cx = Mathf.FloorToInt(mn.x / 4); cx <= Mathf.FloorToInt(mx.x / 4); cx++) for (int cz = Mathf.FloorToInt(mn.y / 4); cz <= Mathf.FloorToInt(mx.y / 4); cz++) { if (!segs.TryGetValue((cx, cz), out var l)) segs[(cx, cz)] = l = new List<(Vector2, Vector2)>(); l.Add((p2, q2)); } } }
      bool Coberto(Vector2 q) { if (!segs.TryGetValue((Mathf.FloorToInt(q.x / 4), Mathf.FloorToInt(q.y / 4)), out var l)) return false; foreach (var (P, Q) in l) { var d = Q - P; float t = Mathf.Clamp01(Vector2.Dot(q - P, d) / d.sqrMagnitude); if ((P + d * t - q).sqrMagnitude < 0.0004f) return true; } return false; }
      var falta = new List<(Vector3 a, Vector3 b, Vector3 c)>(); float lenTot = 0, lenFalta = 0;
      foreach (var kv in cont) { if (kv.Value != 1) continue; var (A, B, C) = ares[kv.Key]; float L = Vector2.Distance(new Vector2(A.x, A.z), new Vector2(B.x, B.z)); if (L < 0.005f) continue; lenTot += L;
        var a2 = new Vector2(A.x, A.z); var b2 = new Vector2(B.x, B.z); if (Coberto(Vector2.Lerp(a2, b2, 0.25f)) && Coberto(Vector2.Lerp(a2, b2, 0.5f)) && Coberto(Vector2.Lerp(a2, b2, 0.75f))) continue; falta.Add((A, B, C)); lenFalta += L; }
      sb.Append($"{g.name}: borda {lenTot:F0} m, sem guia {lenFalta:F0} m em {falta.Count} arestas; ");
      // amostra de onde falta (caixas de 20 m)
      var grupos = falta.GroupBy(f => $"{Mathf.Floor((f.a.x) / 20) * 20:F0},{Mathf.Floor((f.a.z) / 20) * 20:F0}").OrderByDescending(x => x.Sum(f => Vector3.Distance(f.a, f.b))).Take(12);
      sb.Append("maiores: " + string.Join(" ", grupos.Select(x => $"({x.Key}):{x.Sum(f => Vector3.Distance(f.a, f.b)):F0}m")) + " || ");
      if (!ap || falta.Count == 0) continue;
      var nv = m.vertices.ToList(); var nn = (m.normals.Length == nv.Count ? m.normals : nv.Select(_ => Vector3.up).ToArray()).ToList(); var nuv = (m.uv.Length == nv.Count ? m.uv : nv.Select(_ => Vector2.zero).ToArray()).ToList();
      var novos = mur.ToList();
      foreach (var (A, B, C) in falta) { // face voltada para FORA do piso (lado oposto ao 3º vértice)
        var d = B - A; d.y = 0; var fora = Vector3.Cross(Vector3.up, d).normalized; var cen = (A + B) * 0.5f; var oc = C - cen; oc.y = 0; if (Vector3.Dot(fora, oc) > 0) fora = -fora;
        var a0 = new Vector3(A.x, BASE, A.z); var b0 = new Vector3(B.x, BASE, B.z); int i0 = nv.Count; float L = Vector3.Distance(A, B);
        foreach (var (p, u) in new[] { (A, new Vector2(0, A.y)), (B, new Vector2(L, B.y)), (b0, new Vector2(L, BASE)), (a0, new Vector2(0, BASE)) }) { nv.Add(I.MultiplyPoint3x4(p)); nn.Add(I.MultiplyVector(fora).normalized); nuv.Add(u); }
        // Unity: frente = Cross(v1-v0, v2-v0) aponta para fora
        var w = Vector3.Cross(B - A, b0 - A); if (Vector3.Dot(w, fora) > 0) novos.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 }); else novos.AddRange(new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 }); }
      var nm = Object.Instantiate(m); nm.name = m.name + "_guia"; nm.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : nm.indexFormat;
      nm.SetVertices(nv); nm.SetNormals(nn); nm.SetUVs(0, nuv); if (nm.subMeshCount < 2) nm.subMeshCount = 2; nm.SetTriangles(top, 0); nm.SetTriangles(novos, 1); nm.RecalculateBounds(); nm.RecalculateTangents();
      string arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name + "_guia_2026-12-11.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq);
      Undo.RecordObject(mf, "guia"); mf.sharedMesh = nm; var mc = g.GetComponent<MeshCollider>(); if (mc) { Undo.RecordObject(mc, "guia"); mc.sharedMesh = nm; }
      sb.Append($"APLICADO {arq} (+{falta.Count} faces) || "); }
    if (ap) { AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); }
    return sb.ToString(); } }
