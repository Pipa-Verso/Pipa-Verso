// Pedido 11/12 item 9 (CORRETOR, 12/12): os "pontinhos escuros" na guia da esquina da img07 (281,1; 472,1) e (277,3; 471,4). Na curva há DUAS
// guias: a da malha velha MalhaViaria/Calcadas (contínua, é a que se vê) e a da Calcada_quadra_21, 4–13 cm atrás dela e paralela; onde a de trás
// fura a da frente aparecem os pontinhos. Tirar a guia velha deixava a curva serrilhada (testado no Play: cen_item9_sobra e a versão "plano",
// desfeitos). Regra (Centro inteiro): sai da guia (Meio_fio) de cada Calcada_quadra_* a face vertical que tem na frente, paralela (|cos| > 0,95),
// a menos de 15 cm do plano e a menos de 0,6 m, uma face da guia velha (submalha 4 da MalhaViaria/Calcadas): a duplicata escondida. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  const float C = 1f; static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() {
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro"); if (!mv || !cen) return "sem objetos";
    var mm = mv.GetComponent<MeshFilter>().sharedMesh; var MW = mv.transform.localToWorldMatrix; var mvv = mm.vertices.Select(p => MW.MultiplyPoint3x4(p)).ToArray();
    var velhas = new Dictionary<long, List<Vector3[]>>(); var t4 = mm.GetTriangles(4);
    for (int i = 0; i < t4.Length; i += 3) { var a = mvv[t4[i]]; var b = mvv[t4[i+1]]; var c = mvv[t4[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
      var q = (a + b + c) / 3f; var k = K(Mathf.FloorToInt(q.x / C), Mathf.FloorToInt(q.z / C)); if (!velhas.TryGetValue(k, out var l)) velhas[k] = l = new List<Vector3[]>(); l.Add(new[]{ q, n }); }
    string r = ""; int tot = 0; string ex = "";
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mf.sharedMesh || !mr) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); int tira = 0; var novas = new List<int[]>();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); bool guia = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] && mr.sharedMaterials[s].name.StartsWith("Meio_fio"); var fica = new List<int>();
        for (int i = 0; i < tr.Length; i += 3) { bool sai = false;
          if (guia) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude > 1e-12f) { n.Normalize(); if (Mathf.Abs(n.y) < 0.3f) { var q = (a + b + c) / 3f; int gx = Mathf.FloorToInt(q.x / C), gz = Mathf.FloorToInt(q.z / C);
            for (int dx = -1; dx <= 1 && !sai; dx++) for (int dz = -1; dz <= 1 && !sai; dz++) if (velhas.TryGetValue(K(gx + dx, gz + dz), out var lv)) foreach (var o in lv) { if (Mathf.Abs(Vector3.Dot(n, o[1])) < 0.95f) continue; var d = q - o[0]; if (Mathf.Abs(Vector3.Dot(d, o[1])) < 0.15f && new Vector2(d.x, d.z).magnitude < 0.6f) { sai = true; break; } }
            if (sai && ((Mathf.Abs(q.x - 281f) < 0.6f && Mathf.Abs(q.z - 472f) < 0.6f) || (Mathf.Abs(q.x - 277.4f) < 0.6f && Mathf.Abs(q.z - 471.4f) < 0.6f))) ex += $"({q.x:F2};{q.z:F2}) "; } } }
          if (sai) { tira++; continue; } fica.Add(tr[i]); fica.Add(tr[i+1]); fica.Add(tr[i+2]); }
        novas.Add(fica.ToArray()); }
      if (tira > 0) { r += $"{t.name}: {tira}; "; tot += tira; if ("@ARG@" == "APLICAR" && AssetDatabase.Contains(m)) { for (int s = 0; s < m.subMeshCount; s++) m.SetTriangles(novas[s], s); EditorUtility.SetDirty(m); } } }
    if ("@ARG@" == "APLICAR") AssetDatabase.SaveAssets();
    return $"guia das quadras escondida atrás da guia velha: {tot} faces | {r}| nos 2 pontinhos: {ex}"; } }
