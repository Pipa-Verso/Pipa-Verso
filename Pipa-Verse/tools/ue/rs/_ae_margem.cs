using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var c = new Vector3(-95f, 0f, -236f); float agua = PipaVerse.AguaMundo.Nivel(c).Value;
  foreach (var ang in new[] { 0f, 90f, 180f, 270f, 45f, 135f, 225f, 315f }) {
    var d = Quaternion.Euler(0, ang, 0) * Vector3.forward;
    for (float r = 2f; r < 120f; r += 1f) {
      var p = c + d * r;
      if (!Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      if (h.point.y > agua + 0.05f) {
        j.Teleportar(h.point + Vector3.up * 0.05f);
        j.facing = Mathf.Atan2(-d.x, d.z);   // provisório; o teste anda pela direção dada
        PipaVerse.Jogo.DirTeste = null;
        return $"margem em {h.point:F1} ang {ang} r {r} agua {agua:F2} dirLago=({-d.x:F2},{-d.z:F2})";
      }
    }
  }
  return "sem margem";
} }
