using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var o = j.transform.position + Vector3.up * 1.4f; var s = "";
  foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
    s += PipaVerse.GTA4.ColisaoCamera.SphereCast(o, 0.22f, d, out var h, 6f, PipaVerse.Tri.MascaraCamera, QueryTriggerInteraction.Ignore) ? $"{d}: {h.distance:0.00} {h.collider.name} L{h.collider.gameObject.layer} | " : $"{d}: nada | ";
  }
  var sala = GameObject.Find("Interiores").transform.Find("Interior_casa"); s += " colisores ativos=" + sala.GetComponentsInChildren<Collider>(false).Length;
  return s; } }
