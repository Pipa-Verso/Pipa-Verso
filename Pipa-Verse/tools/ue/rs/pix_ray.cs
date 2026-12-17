using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  float Chao(float x, float z) { return Physics.Raycast(new Vector3(x, 120, z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0; }
  var eye = new Vector3(100, 0, 311); eye.y = Chao(100, 311) + 1.7f; var al = new Vector3(40, 0, 306); al.y = Chao(40, 306) + 1.5f;
  var go = new GameObject("_tmpc"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.aspect = 16f/9f; cam.pixelRect = new Rect(0,0,1600,900);
  go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(al - eye)); var s = "";
  string P(Transform t) { var q = t.name; while (t.parent) { t = t.parent; q = t.name + "/" + q; } return q; }
  foreach (var px in new[]{ new Vector2(650,505), new Vector2(712,470), new Vector2(815,110), new Vector2(820,250) }) {
    var ray = cam.ViewportPointToRay(new Vector3(px.x/1600f, 1 - px.y/900f, 0));
    var l = new List<(float d, string n)>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled) continue; if (r.bounds.IntersectRay(ray, out var d) && d < 200) l.Add((d, P(r.transform) + " s=" + r.bounds.size.ToString("F0"))); }
    s += px + ": " + string.Join(" | ", l.OrderBy(x => x.d).Take(8).Select(x => x.d.ToString("F0") + "m " + x.n)) + " ## "; }
  Object.DestroyImmediate(go); return s; } }
