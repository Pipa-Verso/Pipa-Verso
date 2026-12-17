using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  float Chao(float x, float z) { return Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0; }
  var eye = new Vector3(37, 0, 307.5f); eye.y = Chao(eye.x, eye.z) + 60; var al = new Vector3(37.5f, 0, 308); al.y = Chao(al.x, al.z);
  var go = new GameObject("_tmpc"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 120 * 9f / 32f; cam.aspect = 16f/9f;
  go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(al - eye, Vector3.up)); var l = new List<string>();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled) continue; var b = r.bounds; if (b.size.y < 0.8f || b.size.y > 14 || b.size.x > 10 || b.size.z > 10) continue;
    if (r.transform.root.name.Contains("Casas") || r.name.StartsWith("LN_R1_")) continue;
    var sp = cam.WorldToViewportPoint(new Vector3(b.center.x, b.min.y, b.center.z)); if (sp.x < 0 || sp.x > 1 || sp.y < 0 || sp.y > 1) continue;
    l.Add((sp.x*1600).ToString("F0") + ";" + ((1-sp.y)*900).ToString("F0") + ";" + P(r.transform) + ";" + b.center.ToString("F1")); }
  Object.DestroyImmediate(go); return string.Join(" ## ", l); } }
