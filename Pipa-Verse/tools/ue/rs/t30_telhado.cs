using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 T30: SÓ LEITURA — de ponta-cabeça pela GEOMETRIA: por unidade, área das faces horizontais na faixa de cima (25% da altura)
// virada para CIMA (telhado/laje/platibanda) x virada para BAIXO; e na faixa de baixo idem (piso/base). Prédio virado = em cima só face para baixo
// e embaixo só face para cima. Também: escala negativa em qualquer renderer, up do mundo de cada renderer (Y do eixo do modelo), pivô no topo.
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("LOD2") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static void Ler(Mesh s, out Vector3[] v, out int[] t) {
    if (s.isReadable) { v = s.vertices; t = s.triangles; return; }
    using (var arr = Mesh.AcquireReadOnlyMeshData(s)) { var d = arr[0]; var nv = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(nv); v = nv.ToArray(); nv.Dispose();
      var l = new List<int>(); for (int k = 0; k < d.subMeshCount; k++) { var sm = d.GetSubMesh(k); if (sm.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, k); l.AddRange(ix); ix.Dispose(); } t = l.ToArray(); } }
  static readonly string[] Grupos = { "ReeloCityBairros/CasasNovas/Quadras", "ReeloCityBairros/CasasNovas/Quadras_T07", "ReeloCityBairros/CasasNovas/Praca", "ReeloCityBairros/CasasNovas/LajeNova_Favela", "ReeloCityBairros/CasasNovas/LajeNova",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos", "ReeloCityBairros/Bairro_Centro/PrediosReais", "ReeloCityBairros/Bairro_LajeNova", "ReeloCityBairros/Bairro_Parque", "Lojas_Rodas" };
  public static string Run() {
    var sb = new StringBuilder(); int n = 0, sus = 0; var t0 = System.DateTime.Now;
    var cacheMesh = new Dictionary<Mesh, (Vector3[] v, int[] t)>();
    var feitosModelo = new Dictionary<string, string>();
    foreach (var gp in Grupos) { var g = GameObject.Find(gp); if (!g) continue;
      foreach (Transform u in g.transform) { if (!u.gameObject.activeInHierarchy) continue;
        if (gp.EndsWith("Bairro_Parque") && !u.name.StartsWith("Predio")) continue; if (gp.EndsWith("Bairro_LajeNova") && !u.name.StartsWith("Predio")) continue;
        var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray(); if (rends.Length == 0) continue;
        var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds); if (b.size.y < 2f) continue; n++;
        float yTop = b.max.y - 0.25f * b.size.y, yBot = b.min.y + 0.25f * b.size.y;
        double topUp = 0, topDn = 0, botUp = 0, botDn = 0; int neg = 0; float minUp = 1;
        foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var tr = r.transform; var ls = tr.lossyScale;
          if (ls.x * ls.y * ls.z < 0) neg++; minUp = Mathf.Min(minUp, tr.up.y);
          if (!cacheMesh.TryGetValue(mf.sharedMesh, out var mt)) { Ler(mf.sharedMesh, out var vv, out var tt); mt = (vv, tt); cacheMesh[mf.sharedMesh] = mt; }
          var m = tr.localToWorldMatrix; var v = mt.v; var t = mt.t; int passo = t.Length > 60000 * 3 ? 3 * (t.Length / (60000 * 3)) : 3;
          for (int i = 0; i + 2 < t.Length; i += passo) { var a = m.MultiplyPoint3x4(v[t[i]]); var c1 = m.MultiplyPoint3x4(v[t[i + 1]]); var c2 = m.MultiplyPoint3x4(v[t[i + 2]]);
            var cr = Vector3.Cross(c1 - a, c2 - a); float ar = cr.magnitude * 0.5f; if (ar < 1e-4f) continue; float ny = cr.y / (2 * ar); if (Mathf.Abs(ny) < 0.85f) continue;
            float yc = (a.y + c1.y + c2.y) / 3f; double w = ar * (passo / 3.0);
            if (yc >= yTop) { if (ny > 0) topUp += w; else topDn += w; } else if (yc <= yBot) { if (ny > 0) botUp += w; else botDn += w; } } }
        float pivo = (u.position.y - b.min.y) / Mathf.Max(0.01f, b.size.y);
        bool virado = topDn > 2 * topUp + 1 && botUp > 2 * botDn + 1;
        if (virado || neg > 0 || pivo > 0.6f) sus++;
        sb.AppendLine($"{(virado ? "VIRADO?" : (neg > 0 ? "ESCNEG" : (pivo > 0.6f ? "PIVO_TOPO" : "ok")))}\t{Caminho(u)}\ttopo_cima={topUp:F0}\ttopo_baixo={topDn:F0}\tbase_cima={botUp:F0}\tbase_baixo={botDn:F0}\tesc_neg={neg}\tup_min={minUp:F2}\tpivo={pivo:F2}");
        if ((System.DateTime.Now - t0).TotalSeconds > 270) { sb.AppendLine("PAROU_TEMPO"); goto fim; }
      } }
    fim:
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/telhado.txt", $"unidades={n} suspeitas={sus}\n" + sb);
    return $"unidades={n} suspeitas={sus} t={(System.DateTime.Now - t0).TotalSeconds:F0}s";
  }
}
