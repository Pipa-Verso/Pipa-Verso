// [20/10/2026] T1 — borda em escada do tapa-frestas (Preenchimento_frestas_T1): onde a tampa NÃO fica por baixo de uma calçada/asfalto
// (borda exposta, ex.: calçada x grama na Praça), a grade de 0,25 m aparecia como dentes de serra, e células "borda" a −5 cm viravam
// buracos escuros. Aqui: (1) vértice exposto (sem piso por cima) sobe para a altura do piso vizinho −4 mm; (2) a borda exposta é
// suavizada (média com os vizinhos da borda, 12 passes; vértices debaixo de piso ficam presos) → curva lisa; UV refeito pelo mesmo
// mapeamento de cada triângulo. Laje Nova e mecânica ficam intactas. Grava malha nova Preenchimento_frestas_T1s.asset. ARG medir|aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  const string ARG = "@ARG@"; const float G = 0.25f;
  static long K(int gx, int gz) => (long)(gx + 100000) * 1000000L + (gz + 100000);
  static bool Fora(Vector3 p) => (p.x > -200 && p.x < 180 && p.z > 190 && p.z < 460) || (p.x > -35 && p.x < 20 && p.z > 25 && p.z < 75);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var mv = GameObject.Find("ReeloCityBairros").transform.Find("MalhaViaria"); var fr = mv.Find("Preenchimento_frestas").gameObject;
    var mf = fr.GetComponent<MeshFilter>(); var m = mf.sharedMesh; if (!m.isReadable) return "ERRO: malha não legível " + m.name;
    var M = fr.transform.localToWorldMatrix; var V = m.vertices; var U = m.uv; var W = V.Select(v => M.MultiplyPoint3x4(v)).ToArray();
    // vértices soldados por xz
    long Q(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 400) + 4000000) * 10000000L + ((long)Mathf.RoundToInt(p.z * 400) + 4000000);
    var grupo = new Dictionary<long, List<int>>(); for (int i = 0; i < W.Length; i++) { var k = Q(W[i]); if (!grupo.TryGetValue(k, out var l)) grupo[k] = l = new List<int>(); l.Add(i); }
    // arestas de borda (triângulos de cima)
    var tris = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) tris.Add(new[] { t[i], t[i + 1], t[i + 2] }); }
    var ar = new Dictionary<(long, long), int>();
    foreach (var t in tris) { var n = Vector3.Cross(W[t[1]] - W[t[0]], W[t[2]] - W[t[0]]); if (n.sqrMagnitude < 1e-12f || n.normalized.y < 0.85f) continue;
      for (int k = 0; k < 3; k++) { var a = Q(W[t[k]]); var b = Q(W[t[(k + 1) % 3]]); var e = a < b ? (a, b) : (b, a); ar[e] = ar.TryGetValue(e, out var c) ? c + 1 : 1; } }
    var viz = new Dictionary<long, List<long>>(); foreach (var e in ar) if (e.Value == 1) { foreach (var (x, y) in new[] { (e.Key.Item1, e.Key.Item2), (e.Key.Item2, e.Key.Item1) }) { if (!viz.TryGetValue(x, out var l)) viz[x] = l = new List<long>(); l.Add(y); } }
    // pisos por cima (raster 0,25 m só nos pontos dos vértices)
    var precisa = new HashSet<long>(); foreach (var k in grupo.Keys) { var p = W[grupo[k][0]]; precisa.Add(K(Mathf.RoundToInt(p.x / G), Mathf.RoundToInt(p.z / G))); }
    var cobre = new Dictionary<long, List<float>>(); var borda = new Regex("meio_fio|mureta|muro|esquadria|metal|degrau|grama|terra|campao", RegexOptions.IgnoreCase);
    var rx = new Regex("calc|cal[cç]ada|piso|lajot|ladrilh|pedra|concret|chao|passeio|mosaico|asfalt|asphalt|Rua_|intertravado|laje|LN_", RegexOptions.IgnoreCase);
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy || r.gameObject == fr || r.bounds.min.y > 40) continue; var sm = r.sharedMaterials; if (!sm.Any(x => x && rx.IsMatch(x.name))) continue;
      var f2 = r.GetComponent<MeshFilter>(); if (!f2 || !f2.sharedMesh || !f2.sharedMesh.isReadable) continue; var mm = f2.sharedMesh; var VV = mm.vertices; var MM = r.transform.localToWorldMatrix;
      for (int s = 0; s < mm.subMeshCount && s < sm.Length; s++) { if (!sm[s] || borda.IsMatch(sm[s].name) || !rx.IsMatch(sm[s].name)) continue; var tr = mm.GetTriangles(s);
        for (int i = 0; i < tr.Length; i += 3) { var a = MM.MultiplyPoint3x4(VV[tr[i]]); var b = MM.MultiplyPoint3x4(VV[tr[i + 1]]); var c = MM.MultiplyPoint3x4(VV[tr[i + 2]]);
          var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-10f || nn.normalized.y < 0.85f) continue; float den = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z); if (Mathf.Abs(den) < 1e-9f) continue;
          int x0 = Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x) / G - 0.01f), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / G + 0.01f), z0 = Mathf.CeilToInt(Mathf.Min(a.z, b.z, c.z) / G - 0.01f), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / G + 0.01f);
          for (int gx = x0; gx <= x1; gx++) for (int gz = z0; gz <= z1; gz++) { long k = K(gx, gz); if (!precisa.Contains(k)) continue; float px = gx * G, pz = gz * G;
            float u = ((px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z)) / den, w = ((b.x - a.x) * (pz - a.z) - (px - a.x) * (b.z - a.z)) / den; if (u < -0.02f || w < -0.02f || u + w > 1.02f) continue;
            if (!cobre.TryGetValue(k, out var l)) cobre[k] = l = new List<float>(1); l.Add(a.y + u * (b.y - a.y) + w * (c.y - a.y)); } } } }
    // classifica
    var novoP = new Dictionary<long, Vector3>(); int expostos = 0, subidos = 0; var exposto = new HashSet<long>();
    foreach (var k in grupo.Keys) { var p = W[grupo[k][0]]; if (Fora(p)) continue; float ymax = grupo[k].Max(i => W[i].y);
      cobre.TryGetValue(K(Mathf.RoundToInt(p.x / G), Mathf.RoundToInt(p.z / G)), out var l);
      bool coberto = l != null && Mathf.Abs(p.x / G - Mathf.Round(p.x / G)) < 0.05f && Mathf.Abs(p.z / G - Mathf.Round(p.z / G)) < 0.05f && l.Any(y => y >= ymax - 0.003f && y <= ymax + 0.12f);
      if (coberto) continue; exposto.Add(k); expostos++;
      // altura: maior piso a até 0,75 m (mesma faixa ±12 cm) −4 mm
      float alvo = float.MinValue; int cx = Mathf.RoundToInt(p.x / G), cz = Mathf.RoundToInt(p.z / G);
      for (int dx = -3; dx <= 3; dx++) for (int dz = -3; dz <= 3; dz++) if (cobre.TryGetValue(K(cx + dx, cz + dz), out var l2)) foreach (var y in l2) if (Mathf.Abs(y - ymax) < 0.12f && y > alvo) alvo = y;
      var np = p; if (alvo > float.MinValue && alvo - 0.004f > ymax + 0.003f) { np.y = alvo - 0.004f; subidos++; } else np.y = ymax; novoP[k] = np; }
    // suavização da borda exposta (só xz)
    int movidos = 0; float maxMov = 0, angAntes = 0, angDepois = 0; int nAng = 0;
    float Ang(Dictionary<long, Vector3> P, long k) { var l = viz[k]; var a = P.TryGetValue(l[0], out var pa) ? pa : W[grupo[l[0]][0]]; var b = P.TryGetValue(l[1], out var pb) ? pb : W[grupo[l[1]][0]]; var c = P.TryGetValue(k, out var pc) ? pc : W[grupo[k][0]];
      var u = a - c; var v = b - c; u.y = v.y = 0; return 180f - Vector3.Angle(u, v); }
    var cad = exposto.Where(k => viz.TryGetValue(k, out var l) && l.Count == 2).ToList();
    foreach (var k in cad) { angAntes += Ang(novoP, k); nAng++; }
    var orig = cad.ToDictionary(k => k, k => novoP[k]);
    for (int it = 0; it < 12; it++) { var tmp = new Dictionary<long, Vector3>();
      foreach (var k in cad) { var l = viz[k]; var a = novoP.TryGetValue(l[0], out var pa) ? pa : W[grupo[l[0]][0]]; var b = novoP.TryGetValue(l[1], out var pb) ? pb : W[grupo[l[1]][0]]; var c = novoP[k];
        var nq = 0.5f * c + 0.25f * (a + b); nq.y = c.y; tmp[k] = nq; }
      foreach (var kv in tmp) { var o = orig[kv.Key]; var d = kv.Value - o; d.y = 0; novoP[kv.Key] = d.magnitude > 0.18f ? o + d.normalized * 0.18f : kv.Value; } }
    foreach (var k in cad) { float d = Vector2.Distance(new Vector2(orig[k].x, orig[k].z), new Vector2(novoP[k].x, novoP[k].z)); if (d > 0.002f) movidos++; maxMov = Mathf.Max(maxMov, d); angDepois += Ang(novoP, k); }
    var rel = $"vértices {grupo.Count}, borda (arestas) {ar.Count(e => e.Value == 1)}, expostos {expostos} (subidos ao piso {subidos}), borda exposta suavizada {cad.Count} (movidos {movidos}, máx {maxMov:F2} m), dobra média na borda exposta {(nAng > 0 ? angAntes / nAng : 0):F1}° -> {(nAng > 0 ? angDepois / nAng : 0):F1}°";
    if (ARG != "aplicar") return "MEDIR: " + rel;
    // nova malha: posições + UV refeito pelo afim de cada triângulo
    var Mi = fr.transform.worldToLocalMatrix; var V2 = (Vector3[])V.Clone(); var U2 = (Vector2[])U.Clone();
    foreach (var t in tris) { var w0 = t.Select(i => W[i]).ToArray(); var u0 = t.Select(i => U[i]).ToArray(); float den = (w0[1].x - w0[0].x) * (w0[2].z - w0[0].z) - (w0[2].x - w0[0].x) * (w0[1].z - w0[0].z);
      for (int k = 0; k < 3; k++) { var q = Q(W[t[k]]); if (!novoP.TryGetValue(q, out var np)) continue; V2[t[k]] = Mi.MultiplyPoint3x4(np);
        if (Mathf.Abs(den) > 1e-9f) { float a = ((np.x - w0[0].x) * (w0[2].z - w0[0].z) - (w0[2].x - w0[0].x) * (np.z - w0[0].z)) / den, b = ((w0[1].x - w0[0].x) * (np.z - w0[0].z) - (np.x - w0[0].x) * (w0[1].z - w0[0].z)) / den; U2[t[k]] = u0[0] + a * (u0[1] - u0[0]) + b * (u0[2] - u0[0]); } } }
    var nm = Object.Instantiate(m); nm.name = "Preenchimento_frestas_T1s"; nm.vertices = V2; nm.uv = U2; nm.RecalculateBounds(); nm.RecalculateTangents();
    string p0 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1s.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p0)) AssetDatabase.DeleteAsset(p0); AssetDatabase.CreateAsset(nm, p0);
    mf.sharedMesh = nm; var mc = fr.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nm; EditorUtility.SetDirty(fr); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(fr.scene);
    return "APLICADO: " + rel + " salva=" + EditorSceneManager.SaveScene(fr.scene);
  }
}
