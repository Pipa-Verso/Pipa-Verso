using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static string Cam(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var d = ((PipaVerse.Demo.Missao)j.GetType().GetField("missao", F).GetValue(j)).digo;
    var s = "";
    foreach (var t in d.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Hips")) s += Cam(t) + " ativo=" + t.gameObject.activeInHierarchy + " pos=" + t.position.ToString("F2") + " | ";
    foreach (var a in d.GetComponentsInChildren<Animator>(true)) s += "Animator " + Cam(a.transform) + " root=" + a.applyRootMotion + " | ";
    foreach (var c in d.GetComponents<MonoBehaviour>()) s += c.GetType().Name + " ";
    return s; } }
