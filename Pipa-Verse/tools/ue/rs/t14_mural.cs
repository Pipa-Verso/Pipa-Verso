using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  var u = GameObject.Find("ReeloCityBairros/Bairro_Arena/Plataforma_Fundo").transform;
  foreach (var mc in u.GetComponentsInChildren<MeshCollider>()) if (mc.name.Contains("Mural") || mc.name.Contains("Corpo")) sb.Append($"{mc.name} b={mc.bounds.center:F2}/{mc.bounds.size:F2} v={mc.sharedMesh.vertexCount} | ");
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  foreach (var p in new[] { new Vector3(374.70f, 4.2f, 85.46f), new Vector3(367.30f, 4.2f, 85.46f) })
    for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; sb.Append($"[{p.x:F0} r{k*45}: ");
      foreach (var h in Physics.RaycastAll(p, d, 3f, mask).OrderBy(h => h.distance).Take(3)) sb.Append($"{h.collider.name} {h.distance:F2} {(Vector3.Dot(h.normal, d) < 0 ? "F" : "C")}; "); sb.Append("] "); }
  Physics.queriesHitBackfaces = hb;
  return sb.ToString().Replace("\"","'");
}}
