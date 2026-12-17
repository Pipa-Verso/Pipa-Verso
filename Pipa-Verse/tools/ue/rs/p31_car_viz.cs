using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var car = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name.StartsWith("Carretel_v3")); if (car == null) return "sem carretel";
  var c = car.position; var s = "carretel " + c.ToString("F3") + " yaw " + car.eulerAngles.y.ToString("F0") + " pai " + car.parent?.name + "\n";
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.bounds.SqrDistance(c) < 1.2f * 1.2f && !r.transform.IsChildOf(car)).OrderBy(r => r.bounds.SqrDistance(c)).Take(12))
    s += r.name + " ativo=" + r.gameObject.activeInHierarchy + " min " + r.bounds.min.ToString("F2") + " max " + r.bounds.max.ToString("F2") + "\n";
  return s; } }
