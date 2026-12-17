// 19/10/2026: só leitura — triângulos de calçada/meio-fio na frente da G129 (onde entram as rampas da mecânica)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = $"play={EditorApplication.isPlaying} | ";
  var hits = new System.Collections.Generic.HashSet<string>();
  foreach (var x in new[] { -10.5f, -8.5f, -6.5f, -5.5f, -3.5f, -1.5f }) foreach (var z in new[] { 57.6f, 57.85f, 58.1f, 58.35f })
    foreach (var h in Physics.RaycastAll(new Vector3(x, 5, z), Vector3.down, 10f)) hits.Add(h.collider.name);
  s += "colisores: " + string.Join(",", hits) + " | ";
  foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g => hits.Contains(g.name) && g.scene.IsValid() && g.name != "Chao_grama_cidade")) { var nome = go.name;
    var mf = go ? go.GetComponent<MeshFilter>() : null; if (!mf || !mf.sharedMesh) { s += nome + " sem malha | "; continue; }
    var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var M = go.transform.localToWorldMatrix; int n = 0; float maior = 0; float ymin = 9, ymax = -9;
    for (int i = 0; i < t.Length; i += 3) {
      Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]); var cc = (a + b + c) / 3;
      if (cc.x > -11f && cc.x < -1f && cc.z > 57.4f && cc.z < 58.7f) { n++; maior = Mathf.Max(maior, Mathf.Max((a-b).magnitude, Mathf.Max((b-c).magnitude, (c-a).magnitude))); ymin = Mathf.Min(ymin, cc.y); ymax = Mathf.Max(ymax, cc.y); }
    }
    s += $"{nome} pai={go.transform.parent?.name} tri={t.Length/3} na_area={n} maior_aresta={maior:F2} y {ymin:F2}..{ymax:F2} cortada={m.name} | ";
  }
  return s; } }
