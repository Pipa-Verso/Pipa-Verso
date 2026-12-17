using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string Cam(Transform t) { var l = new List<string>(); for (; t; t = t.parent) l.Insert(0, t.name); return string.Join("/", l); }
  var p = new Vector3(37.0f, 0f, 52.0f); string s = "";
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var b = r.bounds;
    if (b.min.x <= p.x && b.max.x >= p.x && b.min.z <= p.z && b.max.z >= p.z && b.min.y < 0.1f && b.max.y > -0.1f && b.size.y < 0.3f) s += Cam(r.transform) + " y=" + b.min.y.ToString("F3") + ".." + b.max.y.ToString("F3") + " size=" + b.size.ToString("F2") + "\n"; }
  foreach (var h in Physics.RaycastAll(new Vector3(37.0f, 1f, 52.0f), Vector3.down, 2f)) s += "raio: " + Cam(h.collider.transform) + " y=" + h.point.y.ToString("F3") + "\n";
  return s; } }
