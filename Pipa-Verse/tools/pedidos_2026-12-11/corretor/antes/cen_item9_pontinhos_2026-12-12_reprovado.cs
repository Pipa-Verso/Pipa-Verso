// Pedido 11/12 item 9 (CORRETOR, 2ª volta, 12/12): os "pontinhos escuros" na guia da Calcada_quadra_21 (x 281,1 z 472,1 e x 277,3 z 471,4) são
// faces da guia da malha velha MalhaViaria/Calcadas que ficam DENTRO do piso de uma calçada por quadra do Centro (furam o piso). Regra (Centro
// inteiro): sai da MalhaViaria/Calcadas só a face da guia (submalha 4) que fica no plano de uma face da guia da própria quadra (normais paralelas, a menos de 15 cm do plano; a guia velha da rua fica a 0,3 m
// e a menos de 0,6 m de distância: as duas guias no mesmo lugar brigam no desenho e fazem os pontinhos). A guia velha ao longo da rua fica (ela é a borda do piso velho; tirá-la serrilhou a guia: cen_item9_sobra,
// desfeito). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float C = 1f;
  static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() {
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!mv || !cen) return "sem objetos";
    var grade = new Dictionary<long, List<Vector3[]>>();
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; if (Vector3.Cross(b - a, c - a).normalized.y < 0.5f) continue;
        var T = new[]{ a, b, c }; for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / C); x <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / C); x++) for (int z = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / C); z <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / C); z++) { var k = K(x, z); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<Vector3[]>(); l.Add(T); } } } }
    var guias = new Dictionary<long, List<Vector3[]>>();   // [centro, normal]
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
        var q = (a + b + c) / 3f; var k = K(Mathf.FloorToInt(q.x / C), Mathf.FloorToInt(q.z / C)); if (!guias.TryGetValue(k, out var l)) guias[k] = l = new List<Vector3[]>(); l.Add(new[]{ q, n }); } } }
    var mm = mv.GetComponent<MeshFilter>().sharedMesh; var MW = mv.transform.localToWorldMatrix; var mvv = mm.vertices.Select(p => MW.MultiplyPoint3x4(p)).ToArray();
    var tr4 = mm.GetTriangles(4); var fica = new List<int>(); int tira = 0, nPlano = 0; string ex = "";
    for (int i = 0; i < tr4.Length; i += 3) { var c = (mvv[tr4[i]] + mvv[tr4[i+1]] + mvv[tr4[i+2]]) / 3f; bool dentro = false;
      // 12/12: o critério 'dentro do piso' (2204 faces) serrilhou a guia no Play — nesta esquina a guia que se vê é a da malha velha; fica só o do plano
      if (!dentro) { var n0 = Vector3.Cross(mvv[tr4[i+1]] - mvv[tr4[i]], mvv[tr4[i+2]] - mvv[tr4[i]]); if (n0.sqrMagnitude > 1e-12f) { n0.Normalize(); int gx = Mathf.FloorToInt(c.x / C), gz = Mathf.FloorToInt(c.z / C);
        for (int dx = -1; dx <= 1 && !dentro; dx++) for (int dz = -1; dz <= 1 && !dentro; dz++) if (guias.TryGetValue(K(gx + dx, gz + dz), out var lg)) foreach (var g in lg) { if (Mathf.Abs(Vector3.Dot(n0, g[1])) < 0.95f) continue; var d = c - g[0]; if (Mathf.Abs(Vector3.Dot(d, g[1])) < 0.15f && new Vector2(d.x, d.z).magnitude < 0.6f) { dentro = true; nPlano++; break; } } } }
      if (dentro) { tira++; if ((Mathf.Abs(c.x - 281f) < 0.6f && Mathf.Abs(c.z - 472f) < 0.6f) || (Mathf.Abs(c.x - 277.3f) < 0.6f && Mathf.Abs(c.z - 471.4f) < 0.6f)) ex += $"({c.x:F2};{c.z:F2}) "; continue; } fica.Add(tr4[i]); fica.Add(tr4[i+1]); fica.Add(tr4[i+2]); }
    string r = $"guia velha (submalha 4): {tira} de {tr4.Length / 3} faces saem (no plano da guia da quadra: {nPlano}); nos 2 pontinhos: {ex}";
    if ("@ARG@" != "APLICAR") return r;
    mm.SetTriangles(fica, 4); EditorUtility.SetDirty(mm); AssetDatabase.SaveAssets(); return r + "; aplicado"; }
  static bool DentroComFolga(Vector3[] T, float x, float z, float folga) {
    var p = new Vector2(x, z); var A = new Vector2(T[0].x, T[0].z); var B = new Vector2(T[1].x, T[1].z); var Cc = new Vector2(T[2].x, T[2].z);
    float d1 = (p.x - B.x) * (A.y - B.y) - (A.x - B.x) * (p.y - B.y), d2 = (p.x - Cc.x) * (B.y - Cc.y) - (B.x - Cc.x) * (p.y - Cc.y), d3 = (p.x - A.x) * (Cc.y - A.y) - (Cc.x - A.x) * (p.y - A.y);
    if ((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)) return false;
    return Mathf.Min(Seg(p, A, B), Seg(p, B, Cc), Seg(p, Cc, A)) > folga; }
  static float Seg(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude)); return Vector2.Distance(p, a + ab * t); } }
