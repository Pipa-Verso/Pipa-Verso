using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sb = new System.Text.StringBuilder();
    var f = PipaVerse.Tri.Frente(j.facing);
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
      var d = m.transform.position - j.transform.position; float dy = d.y; d.y = 0;
      if (d.magnitude < 4) sb.AppendLine($"{m.name} dist {d.magnitude:0.00} ang {Vector3.Angle(f, d):0} dy {dy:0.00}");
    }
    sb.AppendLine($"jog pos {j.transform.position} facing {j.facing:0.00} forward {j.transform.forward}");
    return sb.ToString();
  }
}
