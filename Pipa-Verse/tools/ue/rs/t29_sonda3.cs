using UnityEngine; using System.Linq;
public static class Script { public static string Run() { string s = "";
  foreach (var x in new[]{ 758f, 762f, 766f, 770f, 774f, 778f, 782f }) { var ok = Physics.Raycast(new Vector3(x,1,112), Vector3.back, out var k, 20f, ~0, QueryTriggerInteraction.Ignore); s += $"x={x} de dentro p/ -z: {(ok ? k.collider.name + " z=" + k.point.z.ToString("F2") : "-")}\n"; }
  foreach (var z in new[]{ 102.5f, 103.5f }) foreach (var d in new[]{ Vector3.left, Vector3.right }) { var ok = Physics.Raycast(new Vector3(770,1,z), d, out var k, 20f, ~0, QueryTriggerInteraction.Ignore); s += $"vestíbulo z={z} p/ {d.x}: {(ok ? k.collider.name + " x=" + k.point.x.ToString("F2") : "-")}\n"; }
  return s; } }
