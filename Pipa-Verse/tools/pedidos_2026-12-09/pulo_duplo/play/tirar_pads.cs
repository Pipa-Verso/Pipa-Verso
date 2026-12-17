using UnityEngine.InputSystem; using System.Linq;
public static class Script { public static string Run() { int n = 0; foreach (var g in Gamepad.all.ToArray()) if (g.name.StartsWith("ControleTeste")) { InputSystem.RemoveDevice(g); n++; } return $"removidos {n}; restam {Gamepad.all.Count}"; } }
