using UnityEngine;
public static class Script { public static string Run() { var s = "";
  for (float z = 57; z <= 78; z += 1.5f) { if (Physics.Raycast(new Vector3(25, 30, z), Vector3.down, out var h, 60f)) s += $"z{z}:{h.collider.name.Substring(0, Mathf.Min(18, h.collider.name.Length))}@{h.point.y:0.00} "; else s += $"z{z}:- "; }
  return s; } }
