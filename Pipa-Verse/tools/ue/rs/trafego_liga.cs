using UnityEngine;
public static class Script { public static string Run() {
  var t = GameObject.Find("TrafegoCidade"); var raiz = t != null ? t : null;
  foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g.name == "TrafegoCidade" && g.scene.IsValid()) raiz = g;
  if (raiz == null) return "sem trafego"; raiz.SetActive(!raiz.activeSelf); return "trafego ativo=" + raiz.activeSelf; } }
