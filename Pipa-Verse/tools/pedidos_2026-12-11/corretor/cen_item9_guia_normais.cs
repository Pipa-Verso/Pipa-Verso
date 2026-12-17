// Pedido 11/12 item 9 (CORRETOR, 2ª volta, 12/12): com a guia dobrada da malha velha fora (cen_item9_sobra), a guia própria das calçadas do
// Centro (Calcada_quadra_*, submalha Meio_fio) ficou serrilhada: parte das faces verticais está com a frente virada para dentro da calçada e
// some (só a frente é desenhada). Regra (Centro inteiro): face vertical da guia cuja frente aponta para cima do piso da própria quadra (ponto a
// 0,3 m na direção da normal cai sobre o piso a 0,15) é virada (ordem dos vértices trocada). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float C = 0.25f;
  static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() {
    var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!cen) return "sem Bairro_Centro";
    string r = ""; int totV = 0, totI = 0; var feitos = new HashSet<Mesh>();
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mf.sharedMesh || !mr) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      var piso = new HashSet<long>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a).normalized; if (Mathf.Abs(n.y) < 0.5f) continue;
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / C);
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (Dentro(a, b, c, (x + 0.5f) * C, (z + 0.5f) * C)) piso.Add(K(x, z)); } }
      int vert = 0, inv = 0; var subs = new List<int[]>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); bool guia = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] && mr.sharedMaterials[s].name.StartsWith("Meio_fio");
        if (guia) for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue; vert++;
          var q = (a + b + c) / 3f; var nh = new Vector3(n.x, 0, n.z).normalized; var f = q + nh * 0.3f; var tras = q - nh * 0.3f;
          bool frenteNoPiso = piso.Contains(K(Mathf.FloorToInt(f.x / C), Mathf.FloorToInt(f.z / C))), trasNoPiso = piso.Contains(K(Mathf.FloorToInt(tras.x / C), Mathf.FloorToInt(tras.z / C)));
          if (frenteNoPiso && !trasNoPiso) { inv++; int x = tr[i+1]; tr[i+1] = tr[i+2]; tr[i+2] = x; } }
        subs.Add(tr); }
      totV += vert; totI += inv; if (inv > 0) r += $"{t.name}: {inv}/{vert}; ";
      if ("@ARG@" == "APLICAR" && inv > 0 && feitos.Add(m) && AssetDatabase.Contains(m)) { for (int s = 0; s < m.subMeshCount; s++) m.SetTriangles(subs[s], s); EditorUtility.SetDirty(m); } }
    if ("@ARG@" == "APLICAR") AssetDatabase.SaveAssets();
    return $"faces verticais da guia {totV}, viradas para dentro {totI} | {r}"; }
  static bool Dentro(Vector3 a, Vector3 b, Vector3 c, float x, float z) { float d1 = (x - b.x) * (a.z - b.z) - (a.x - b.x) * (z - b.z), d2 = (x - c.x) * (b.z - c.z) - (b.x - c.x) * (z - c.z), d3 = (x - a.x) * (c.z - a.z) - (c.x - a.x) * (z - a.z); return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)); } }
