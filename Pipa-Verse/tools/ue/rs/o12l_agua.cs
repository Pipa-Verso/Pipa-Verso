// O12L (15/11): só lê (fora do Play): renderers de água/mar/praia perto do beira-mar.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play"; var sb = new StringBuilder();
  var c = new Vector3(-210, 0, 233);
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var n = (r.name + "/" + r.sharedMaterial?.name).ToLowerInvariant();
    if (!(n.Contains("agua") || n.Contains("água") || n.Contains("mar") || n.Contains("ocean") || n.Contains("water") || n.Contains("praia") || n.Contains("areia") || n.Contains("lago"))) continue;
    var b = r.bounds; if (b.SqrDistance(c) > 120 * 120) continue;
    sb.Append($"{r.name} mat {r.sharedMaterial?.name} {b.min:F1}..{b.max:F1} pai {r.transform.parent?.name}\n"); }
  return sb.ToString(); } }
