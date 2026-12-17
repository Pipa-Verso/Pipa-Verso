using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/Arvore_278"); var p = g.transform.position;
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  for (float y = 0.2f; y <= 2.01f; y += 0.3f) { sb.Append($"y={y:F1}:"); for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
      var hs = Physics.RaycastAll(p + Vector3.up * y, dir, 1.0f).Where(h => !h.collider.transform.IsChildOf(g.transform)).OrderBy(h => h.distance).ToArray(); if (hs.Length > 0) sb.Append($" {k * 45}°:{hs[0].collider.name}@{hs[0].distance:F2}"); }
    var up = Physics.RaycastAll(p + Vector3.up * y, Vector3.up, 0.3f).Where(h => !h.collider.transform.IsChildOf(g.transform)).ToArray(); if (up.Length > 0) sb.Append(" ACIMA:" + up[0].collider.name + "@" + (y + up[0].distance).ToString("F2"));
    sb.AppendLine(); }
  Physics.queriesHitBackfaces = hb; return sb.ToString(); } }
