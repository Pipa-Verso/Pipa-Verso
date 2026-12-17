// T1 só leitura: o que está no pixel (px,py de cima) da foto de câmera p->alvo, fov
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var go = new GameObject("T1_cam_px") { hideFlags = HideFlags.HideAndDontSave }; var c = go.AddComponent<Camera>(); var s = "";
  c.fieldOfView = @F@; c.pixelRect = new Rect(0, 0, 1280, 720); var p = new Vector3(@P@); go.transform.position = p; go.transform.rotation = Quaternion.LookRotation(new Vector3(@T@) - p); c.aspect = 1280f / 720f;
  foreach (var px in new[] { @PX@ }) { var ray = c.ViewportPointToRay(new Vector3(px.x / 1280f, 1 - px.y / 720f, 0));
    foreach (var h in Physics.RaycastAll(ray, 200f).OrderBy(h => h.distance).Take(3)) { string cam = h.collider.name; for (var t = h.collider.transform.parent; t; t = t.parent) cam = t.name + "/" + cam; s += $"px {px}: {cam} em {h.point} d={h.distance:F1}\n"; }
    var rr = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.bounds.IntersectRay(ray, out var dd) && dd < 30 && r.bounds.size.magnitude < 40).Select(r => { r.bounds.IntersectRay(ray, out var dd); return (r, dd); }).OrderBy(x => x.dd).Take(4);
    foreach (var (r, dd) in rr) { string cam = r.name; for (var t = r.transform.parent; t; t = t.parent) cam = t.name + "/" + cam; s += $"   bounds: {cam} d={dd:F1} c={r.bounds.center} sz={r.bounds.size}\n"; } }
  Object.DestroyImmediate(go); return s; } }
