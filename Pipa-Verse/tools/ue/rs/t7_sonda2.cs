using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb = new System.Text.StringBuilder();
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/eixo_novo.json"));
  var C = ((JArray)J["C"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToArray(); var Z = ((JArray)J["z"]).Select(q => (float)q).ToArray();
  foreach (int i in new[] { 60, 80, 100, 120, 140 }) { var t = (C[i + 1] - C[i - 1]).normalized; var n = new Vector2(t.y, -t.x);  // direita
    var o = new Vector3(C[i].x, Z[i] + 0.7f, C[i].y); var d = new Vector3(n.x, 0, n.y);
    sb.Append($"s{i * 0.5f} z{Z[i]:F1}: ");
    foreach (var h in Physics.RaycastAll(o, d, 12f).OrderBy(h => h.distance).Take(4)) { string cam = h.collider.name; for (var q = h.collider.transform.parent; q && q.name != "ReeloCityBairros"; q = q.parent) cam = q.name + "/" + cam;
      var mr = h.collider.GetComponent<MeshRenderer>(); sb.Append($"{cam} d{h.distance:F2} [{(mr ? string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "")) : "")}]; "); }
    sb.Append(" || "); }
  return sb.ToString(); } }
