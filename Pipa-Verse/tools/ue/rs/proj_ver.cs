using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  float Chao(float x, float z) { return Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0; }
  var eye = new Vector3(100, 0, 311); eye.y = Chao(100, 311) + 1.7f; var al = new Vector3(40, 0, 306); al.y = Chao(40, 306) + 1.5f;
  var go = new GameObject("_tmpc"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.aspect = 16f/9f;
  go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(al - eye)); var l = new List<string>();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.sharedMaterials.Any(m => m && (m.name.ToLower().Contains("folha") || m.name.ToLower().Contains("copa") || m.name.ToLower().Contains("leaf") || m.name.ToLower().Contains("arbusto")))) continue;
    var sp = cam.WorldToViewportPoint(r.bounds.center); if (sp.z <= 0) continue; float px = sp.x * 1600, py = (1 - sp.y) * 900;
    if (px > 560 && px < 860 && py > 380 && py < 560) l.Add(P(r.transform) + " c=" + r.bounds.center.ToString("F1") + " s=" + r.bounds.size.ToString("F1") + " px=" + px.ToString("F0") + "," + py.ToString("F0")); }
  Object.DestroyImmediate(go); return string.Join(" ## ", l); } }
