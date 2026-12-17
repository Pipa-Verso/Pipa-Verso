using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var cam = Camera.main; var s = cam.name + " pai=" + (cam.transform.parent ? cam.transform.parent.name : "-") + " pos=" + cam.transform.position + " comps=" + string.Join(",", cam.GetComponents<Behaviour>().Select(b => b.GetType().Name + (b.enabled ? "" : "(off)")));
  if (cam.transform.parent) s += " | paiComps=" + string.Join(",", cam.transform.parent.GetComponents<Behaviour>().Select(b => b.GetType().Name + (b.enabled ? "" : "(off)")));
  return s; } }
