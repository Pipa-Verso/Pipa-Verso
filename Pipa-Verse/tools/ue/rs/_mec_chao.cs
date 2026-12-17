// 19/10/2026: só leitura — altura do chão na frente da G129 (calçada e meio-fio)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var s = $"play={EditorApplication.isPlaying} | ";
  foreach (var x in new[] { -12f, -8.5f, -3.5f })
    for (float z = 55.05f; z < 62f; z += 0.35f)
      if (Physics.Raycast(new Vector3(x, 10, z), Vector3.down, out var h, 20f)) s += $"x{x} z{z:F2} y{h.point.y:F3} {h.collider.name} | ";
  return s; } }
