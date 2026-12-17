// ARG = "px;py" (px,py em pixels da foto 1920x1080, y de cima): o que o raio da câmera atinge (colisores) e renderers cujo bounds o raio cruza perto do ponto
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var a = "@ARG@".Split(';'); var c = Camera.main; float sx = Screen.width / 1920f, sy = Screen.height / 1080f;
  var r = c.ScreenPointToRay(new Vector3(float.Parse(a[0]) * sx, Screen.height - float.Parse(a[1]) * sy, 0));
  string s = ""; foreach (var h in Physics.RaycastAll(r, 300f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4)) s += $"COL {h.collider.name} <{h.collider.transform.parent?.name}> p={h.point:F2} n={h.normal:F2}; ";
  float best = 1e9f; Vector3 hp = Vector3.zero; var hit0 = Physics.Raycast(r, out var hh, 300f, ~0, QueryTriggerInteraction.Ignore); if (hit0) hp = hh.point;
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(x => x.enabled && x.gameObject.activeInHierarchy && x.bounds.IntersectRay(r, out var d) && d < (hit0 ? hh.distance + 0.5f : 300f) && (!hit0 || x.bounds.SqrDistance(hp) < 0.5f)).OrderBy(x => x.bounds.size.magnitude).Take(12);
  foreach (var x in rs) s += $"| R {x.name} <{x.transform.parent?.name}> {x.bounds.size:F2} mat={x.sharedMaterial?.name} ";
  return s; } }
