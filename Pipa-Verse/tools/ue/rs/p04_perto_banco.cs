using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; var p = new Vector3(671f, 0.6f, 70.2f);
  foreach (var c in Physics.OverlapSphere(p, 3f, ~0, QueryTriggerInteraction.Collide)) s += $"{c.name} {c.GetType().Name} {c.bounds.center:F1} size {c.bounds.size:F1} on={c.enabled} trig={c.isTrigger}; ";
  var go = GameObject.Find("Banco_026"); s += " | Find Banco_026: " + (go != null ? go.transform.position.ToString("F1") + " ativo=" + go.activeInHierarchy + " comps=" + string.Join(",", go.GetComponents<Component>().Select(x => x.GetType().Name)) : "não");
  return s; } }
