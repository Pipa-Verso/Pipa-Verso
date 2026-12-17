using UnityEngine;
public static class Script { public static string Run() {
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.cc; var p = jog.Posicao;
  var s = $"cc r={cc.radius} h={cc.height} c={cc.center} step={cc.stepOffset} skin={cc.skinWidth} pos={p:F3}\n";
  var a = p + Vector3.up * (cc.radius + 0.05f); var b = p + Vector3.up * (cc.height - cc.radius);
  foreach (var h in Physics.CapsuleCastAll(a, b, cc.radius, Vector3.back, 2.0f, ~0, QueryTriggerInteraction.Ignore))
    if (h.collider.transform != jog.transform && !h.collider.transform.IsChildOf(jog.transform)) s += $"  {h.collider.name} ({h.collider.GetType().Name}) d={h.distance:F3} pt={h.point:F3} pai={(h.collider.transform.parent ? h.collider.transform.parent.name : "-")}\n";
  return s; } }
