using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var gs = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name.Contains("@ARG@") && t.gameObject.scene.IsValid()).Take(8);
  return string.Join(" | ", gs.Select(t => { string p = t.name; var x = t.parent; while (x != null) { p = x.name + "/" + p; x = x.parent; } return p + " filhos=" + t.childCount + " ativo=" + t.gameObject.activeInHierarchy + " cena=" + t.gameObject.scene.name; })); } }
