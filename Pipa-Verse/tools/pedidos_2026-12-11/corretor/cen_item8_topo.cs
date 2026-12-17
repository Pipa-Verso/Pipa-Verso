// Pedido 11/12 item 8 (CORRETOR, 3ª passada): a "aba" escura torta na ponta da LN_R1_Q2_4 é o TOPO da saia de concreto (R1_Concreto_aparente)
// que, na volta da ponta (x > X0), ficou a 0,50–0,54 m, ACIMA da calçada (0,41–0,48), e cruza por cima da guia/sarjeta (dobra).
// Regra (LOD0/1/2): na ponta, todo triângulo de concreto voltado para cima (normal y > 0,5) cuja altura média passa a da calçada vizinha
// (vértice de calçada mais perto, em xz) é tirado; e todo vértice de concreto acima da calçada mais perto desce até ela.
// ARG = "ANALISAR|X0" ou "APLICAR|X0"
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { public static string Run() { var a = "@ARG@".Split('|'); bool ap = a[0] == "APLICAR"; float X0 = float.Parse(a[1], CultureInfo.InvariantCulture); string r = "";
  for (int L = 0; L < 3; L++) { var go = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(x => x.name == "LN_R1_Q2_4_LOD" + L);
    var W = go.transform.localToWorldMatrix; var I = W.inverse; var m = go.GetComponent<MeshFilter>().sharedMesh; var mats = go.sharedMaterials;
    int sC = System.Array.FindIndex(mats, x => x && x.name.StartsWith("R1_Concreto")), sK = System.Array.FindIndex(mats, x => x && x.name.StartsWith("Rua_Calcada"));
    var v = m.vertices; var w = v.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var cal = m.GetIndices(sK).Distinct().Where(i => w[i].x > X0 - 3).Select(i => w[i]).ToList();
    float Cal(Vector3 p) { float best = 1e9f, y = 0; foreach (var q in cal) { float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z); if (d < best) { best = d; y = q.y; } } return y; }
    var t = m.GetTriangles(sC).ToList(); var nova = new List<int>(); int tirados = 0; float ymax = 0;
    for (int i = 0; i < t.Count; i += 3) { var A = w[t[i]]; var B = w[t[i+1]]; var C = w[t[i+2]]; var c = (A + B + C) / 3f; var n = Vector3.Cross(B - A, C - A).normalized;
      if (c.x > X0 && Mathf.Abs(n.y) > 0.5f && c.y > Cal(c) + 0.015f) { tirados++; ymax = Mathf.Max(ymax, c.y); continue; } nova.AddRange(new[]{ t[i], t[i+1], t[i+2] }); }
    int desc = 0; foreach (var i in m.GetIndices(sC).Distinct()) { if (w[i].x <= X0) continue; float yc = Cal(w[i]); if (w[i].y > yc + 0.005f) { desc++; var q = w[i]; q.y = yc; v[i] = I.MultiplyPoint3x4(q); } }
    r += $"LOD{L}: topos tirados {tirados} (y até {ymax:F2}), vértices descidos {desc}; ";
    if (ap) { var subs = Enumerable.Range(0, m.subMeshCount).Select(k => k == sC ? nova.ToArray() : m.GetTriangles(k)).ToArray(); m.vertices = v; for (int k = 0; k < subs.Length; k++) m.SetTriangles(subs[k], k); m.RecalculateBounds(); EditorUtility.SetDirty(m); } }
  if (ap) AssetDatabase.SaveAssets(); return r; } }
