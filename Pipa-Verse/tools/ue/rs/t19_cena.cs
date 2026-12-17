// T19 só leitura: pontos "cena" das salas das lojas
using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) { if (t.name != "cena" || !t.gameObject.scene.IsValid()) continue; var p = t.parent; string c = t.name; while (p != null) { c = p.name + "/" + c; p = p.parent; } s += c + " pos=" + t.position.ToString("F2") + " fwd=" + t.forward.ToString("F2") + " ativo=" + t.gameObject.activeInHierarchy + "\n"; }
  return s; } }
