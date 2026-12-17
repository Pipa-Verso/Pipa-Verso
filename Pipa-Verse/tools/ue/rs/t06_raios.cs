using UnityEngine; using System.Text;
public static class Script { public static string Run() { var pe = PipaVerse.Jogador.Atual.transform.position; var sb = new StringBuilder($"pé {pe:F1} | ");
  foreach (float el in new[] { 5f, 20f, 45f }) for (int k = 0; k < 8; k += 2) { float a = k * 45f * Mathf.Deg2Rad, e = el * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
    var hits = Physics.RaycastAll(pe + Vector3.up * 1.5f, d, 300f, ~0, QueryTriggerInteraction.Collide); System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
    sb.Append($"[{k * 45}°/{el}°] "); for (int i = 0; i < Mathf.Min(2, hits.Length); i++) { var r = hits[i].collider.GetComponent<Renderer>(); sb.Append($"{hits[i].collider.name}({hits[i].distance:F0}m,{(r != null && r.enabled ? r.sharedMaterial?.name : "sem render")},trig {hits[i].collider.isTrigger}) "); } sb.Append("; "); }
  return sb.ToString(); } }
