using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  return string.Join("\n", Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("LN_R1_Q0_4")).Select(t => P(t) + " comps=" + string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name)) + " mats=" + (t.GetComponent<Renderer>() ? string.Join(",", t.GetComponent<Renderer>().sharedMaterials.Where(m=>m).Select(m=>m.name)) : ""))); } }
