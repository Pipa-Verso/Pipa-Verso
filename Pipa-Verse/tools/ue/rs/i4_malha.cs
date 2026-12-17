// 11/11/2026 item4: SÓ LEITURA. Malha da cadeira (fechada?) e perfil: chão real, topo do assento sob o corpo, vértices do corpo abaixo do topo do assento.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var c = m.props.FirstOrDefault(p => p != null && p.prop == "banquinho"); if (c == null || c.raizVisual == null) continue;
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
    // malha da cadeira: arestas soldadas por posição
    var tris = new List<Vector3>(); int bord = 0, nonman = 0, nt = 0;
    foreach (var mf in c.pivot.GetComponentsInChildren<MeshFilter>()) { var mm = mf.sharedMesh; var vs = mm.vertices; var M = mf.transform.localToWorldMatrix;
      var key = new Dictionary<Vector3Int, int>(); int Id(Vector3 v) { var k = Vector3Int.RoundToInt(v * 10000f); if (!key.TryGetValue(k, out var i)) { i = key.Count; key[k] = i; } return i; }
      var ed = new Dictionary<long, int>();
      for (int sm = 0; sm < mm.subMeshCount; sm++) { if (mm.GetTopology(sm) != MeshTopology.Triangles) continue; var tr = mm.GetTriangles(sm);
        for (int i = 0; i + 2 < tr.Length; i += 3) { nt++; int a = Id(vs[tr[i]]), b = Id(vs[tr[i+1]]), d = Id(vs[tr[i+2]]);
          foreach (var (x, y) in new[] { (a, b), (b, d), (d, a) }) { long k = (long)Mathf.Min(x, y) * 1000000 + Mathf.Max(x, y); ed[k] = ed.TryGetValue(k, out var n) ? n + 1 : 1; }
          tris.Add(M.MultiplyPoint3x4(vs[tr[i]])); tris.Add(M.MultiplyPoint3x4(vs[tr[i+1]])); tris.Add(M.MultiplyPoint3x4(vs[tr[i+2]])); } }
      foreach (var n in ed.Values) { if (n == 1) bord++; else if (n > 2) nonman++; } }
    var b0 = new Bounds(tris[0], Vector3.zero); foreach (var t in tris) b0.Encapsulate(t);
    float chao = Physics.Raycast(c.pivot.position + Vector3.up * 1.5f + c.pivot.right * 0.35f, Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    sb.AppendLine($"{m.name}: cadeira {nt} tri, arestas de borda {bord}, não-manifold {nonman} | caixa {b0.min:F3}..{b0.max:F3} | chão real ao lado {chao:F3} | pivô {c.pivot.position:F3} escala {c.pivot.localScale.x:F2}");
    // topo das superfícies da cadeira por baixo de cada vértice do corpo (raio vertical): vértice do corpo ENTRE uma face de baixo e uma de cima = dentro de um sólido de parede
    float TopoAbaixo(Vector3 v, out float baixoAcima) { float ab = float.NegativeInfinity; baixoAcima = float.PositiveInfinity;
      for (int t = 0; t < tris.Count; t += 3) { Vector3 a = tris[t], b = tris[t+1], d = tris[t+2];
        float den = (b.z - d.z) * (a.x - d.x) + (d.x - b.x) * (a.z - d.z); if (Mathf.Abs(den) < 1e-12f) continue;
        float l1 = ((b.z - d.z) * (v.x - d.x) + (d.x - b.x) * (v.z - d.z)) / den, l2 = ((d.z - a.z) * (v.x - d.x) + (a.x - d.x) * (v.z - d.z)) / den, l3 = 1 - l1 - l2;
        if (l1 < 0 || l2 < 0 || l3 < 0) continue; float y = l1 * a.y + l2 * b.y + l3 * d.y; if (y <= v.y) { if (y > ab) ab = y; } else if (y < baixoAcima) baixoAcima = y; }
      return ab; }
    var malha = new Mesh(); int nCorpo = 0, abaixoAssento = 0; float minFolga = float.PositiveInfinity; Vector3 pv = Vector3.zero;
    var an = av.AnimatorVisivel; var hips = an.GetBoneTransform(HumanBodyBones.Hips); var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var pd = an.GetBoneTransform(HumanBodyBones.RightFoot);
    float yAssentoMax = b0.min.y + (b0.max.y - b0.min.y) * 0.62f;
    var amostras = new StringBuilder();
    foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!smr.enabled || !smr.gameObject.activeInHierarchy) continue; smr.BakeMesh(malha, true); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      float solaMin = float.PositiveInfinity;
      foreach (var v0 in malha.vertices) { var v = M.MultiplyPoint3x4(v0); if (v.y < solaMin) solaMin = v.y;
        if (v.x < b0.min.x || v.x > b0.max.x || v.z < b0.min.z || v.z > b0.max.z || v.y > yAssentoMax || v.y < b0.min.y + 0.25f) continue; nCorpo++;
        float topo = TopoAbaixo(v, out float acima); if (float.IsNegativeInfinity(topo)) continue; float f = v.y - topo; if (f < minFolga) { minFolga = f; pv = v; } }
      amostras.Append($"{smr.name}:{solaMin - chao:F3} "); }
    Object.Destroy(malha);
    sb.AppendLine($"   corpo na faixa do assento: {nCorpo} vértices | menor folga sobre a superfície da cadeira logo abaixo: {minFolga * 1000f:F1} mm em {pv:F3} | quadril {hips.position.y - chao:F3} m sobre o chão, pés {pe.position.y - chao:F3}/{pd.position.y - chao:F3}");
    sb.AppendLine($"   ponto mais baixo de cada malha acima do chão: {amostras}");
  } return sb.ToString(); } }
