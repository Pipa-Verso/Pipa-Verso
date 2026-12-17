using UnityEngine;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("Interiores"); if (raiz == null) return "sem Interiores"; string s = "";
  foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("Espelho") || t.name.Contains("Foto_Equipe")) {
    var r = t.GetComponent<Renderer>(); s += $"{t.parent.name}/{t.name} r={(r ? r.sharedMaterial.name + " " + r.bounds.size.ToString("F3") : "-")} | "; }
  return s; } }
