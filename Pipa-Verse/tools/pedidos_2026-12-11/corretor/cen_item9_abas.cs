// Pedido 11/12 item 9 (CORRETOR, 12/12 03:00): depois de cen_item9_pontinhos (79 faces verticais escondidas tiradas), o Play das 02:40 ainda mostrou entalhes
// escuros na curva da img07. Medido (c_guia_entalhes.cs): o TOPO (horizontal, y 0,15) da guia das Calcada_quadra_* passa 0,3–6 cm À FRENTE da face da
// guia velha (MalhaViaria/Calcadas, submalha 4), p.ex. (281,2; 472,2) 4,2 cm: uma aba sem face embaixo. Regra (Centro inteiro): cada triângulo de topo
// (n.y > 0,9) da guia (Meio_fio) de uma quadra, a menos de 0,6 m de uma face vertical da guia velha e passando dela entre 3 mm e 8 cm, é RECORTADO no
// plano dessa face (fica só a parte de trás). ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float C = 1f; static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() { bool ap = "@ARG@" == "APLICAR";
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!mv || !cen) return "sem objetos";
    var mm = mv.GetComponent<MeshFilter>().sharedMesh; var MW = mv.transform.localToWorldMatrix; var mvv = mm.vertices.Select(p => MW.MultiplyPoint3x4(p)).ToArray();
    var velhas = new Dictionary<long, List<(Vector3 q, Vector3 n)>>(); var t4 = mm.GetTriangles(4);
    for (int i = 0; i < t4.Length; i += 3) { var a = mvv[t4[i]]; var b = mvv[t4[i+1]]; var c = mvv[t4[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
      var q = (a + b + c) / 3f; var k = K(Mathf.FloorToInt(q.x / C), Mathf.FloorToInt(q.z / C)); if (!velhas.TryGetValue(k, out var l)) velhas[k] = l = new List<(Vector3, Vector3)>(); l.Add((q, new Vector3(n.x, 0, n.z).normalized)); }
    string r = ""; int tot = 0; string ex = "";
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mf.sharedMesh || !mr) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var I = W.inverse;
      var v = m.vertices.ToList(); var w = v.Select(p => W.MultiplyPoint3x4(p)).ToList(); var uv = m.uv.ToList(); var nr = m.normals.ToList(); bool temNr = nr.Count == v.Count, temUv = uv.Count == v.Count; var uv2 = m.uv2.ToList(); bool temUv2 = uv2.Count == v.Count; var cor = m.colors.ToList(); bool temCor = cor.Count == v.Count;
      int recortados = 0; var novas = new List<int[]>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); bool guia = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] && mr.sharedMaterials[s].name.StartsWith("Meio_fio"); var fica = new List<int>();
        for (int i = 0; i < tr.Length; i += 3) { int[] q3 = { tr[i], tr[i+1], tr[i+2] }; bool feito = false;
          if (guia) { var a = w[q3[0]]; var b = w[q3[1]]; var c = w[q3[2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude > 1e-12f && n.normalized.y > 0.9f) { var q = (a + b + c) / 3f; int gx = Mathf.FloorToInt(q.x / C), gz = Mathf.FloorToInt(q.z / C);
            (Vector3 q, Vector3 n) o = default; float best = 0.6f;
            for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) if (velhas.TryGetValue(K(gx + dx, gz + dz), out var lv)) foreach (var e in lv) { float hd = new Vector2(e.q.x - q.x, e.q.z - q.z).magnitude; if (hd < best) { best = hd; o = e; } }
            if (o.n != Vector3.zero) { var dd = q3.Select(x => Vector3.Dot(w[x] - o.q, o.n)).ToArray(); float fr = dd.Max();
              if (fr > 0.003f && fr < 0.08f && dd.Min() < -1e-4f) { feito = true; recortados++;
                if ((Mathf.Abs(q.x - 281f) < 0.6f && Mathf.Abs(q.z - 472f) < 0.6f) || (Mathf.Abs(q.x - 277.4f) < 0.6f && Mathf.Abs(q.z - 471.4f) < 0.6f)) ex += $"({q.x:F2};{q.z:F2} {fr * 100:F1} cm) ";
                var poly = new List<int>();
                for (int e = 0; e < 3; e++) { int ia = q3[e], ib = q3[(e + 1) % 3]; float da = dd[e], db = dd[(e + 1) % 3]; if (da <= 0) poly.Add(ia);
                  if ((da <= 0) != (db <= 0)) { float tt = da / (da - db); var pw = Vector3.Lerp(w[ia], w[ib], tt); v.Add(I.MultiplyPoint3x4(pw)); w.Add(pw); if (temUv) uv.Add(Vector2.Lerp(uv[ia], uv[ib], tt)); if (temNr) nr.Add(Vector3.Lerp(nr[ia], nr[ib], tt).normalized); if (temUv2) uv2.Add(Vector2.Lerp(uv2[ia], uv2[ib], tt)); if (temCor) cor.Add(Color.Lerp(cor[ia], cor[ib], tt)); poly.Add(v.Count - 1); } }
                for (int k = 1; k + 1 < poly.Count; k++) { fica.Add(poly[0]); fica.Add(poly[k]); fica.Add(poly[k+1]); } } } } }
          if (!feito) fica.AddRange(q3); }
        novas.Add(fica.ToArray()); }
      if (recortados > 0) { r += $"{t.name}: {recortados}; "; tot += recortados;
        if (ap && AssetDatabase.Contains(m)) { m.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat; m.SetVertices(v); if (temUv) m.SetUVs(0, uv); if (temNr) m.SetNormals(nr); if (temUv2) m.SetUVs(1, uv2); if (temCor) m.SetColors(cor);
          for (int s = 0; s < m.subMeshCount; s++) m.SetTriangles(novas[s], s); m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m); } } }
    if (ap) AssetDatabase.SaveAssets();
    return $"abas do topo da guia recortadas: {tot} | {r}| nos 2 pontinhos: {ex}"; } }
