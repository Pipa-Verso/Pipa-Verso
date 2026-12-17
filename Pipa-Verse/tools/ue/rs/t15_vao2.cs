using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  for (float x = -117.5f; x <= -115f; x += 0.5f) for (float z = 356.5f; z <= 358.6f; z += 0.3f) {
    var hs = Physics.RaycastAll(new Vector3(x, 25, z), Vector3.down, 20).OrderBy(h => h.distance).Take(3);
    sb.Append($"({x},{z:F1}): " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2"))) + "\n"); }
  var casa = GameObject.Find("CasaNova_LajeNova_0614_Vila_Casa2_c5"); sb.Append("casa " + (casa ? casa.transform.position.ToString("F2") + " " + casa.transform.parent.name : "?"));
  return sb.ToString(); } }
