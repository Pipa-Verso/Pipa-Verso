using UnityEngine;
public static class Script { public static string Run() { var s = "";
  for (float x = -41.4f; x <= -38.0f; x += 0.3f) {
    var o = new Vector3(x, 0.4f, 58.5f);
    s += Physics.Raycast(o, Vector3.back, out var h, 6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? $"{x:0.0}:{h.collider.name}@{h.point.z:0.00} | " : $"{x:0.0}:- | ";
  } return s; } }
