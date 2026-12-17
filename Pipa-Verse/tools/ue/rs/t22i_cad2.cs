using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string Cam(Transform t) { var l = new List<string>(); for (; t; t = t.parent) l.Insert(0, t.name + (t.gameObject.activeSelf ? "" : "(off)")); return string.Join("/", l); }
  var c = Resources.FindObjectsOfTypeAll<Transform>().Where(t => (t.name == "Interior_barbearia" || t.name == "cadeira_barbeiro") && t.gameObject.scene.IsValid()).ToList();
  return string.Join("\n", c.Select(t => Cam(t) + " scene=" + t.gameObject.scene.name + " id=" + t.gameObject.GetInstanceID() + " filhos=" + t.childCount + " pos=" + t.position));
} }
