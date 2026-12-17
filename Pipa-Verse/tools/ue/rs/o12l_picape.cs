// O12L (16/11): no Play — quem é a picape89 perto de (242, 484): hierarquia e componentes.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("picape89") && (t.position - new Vector3(242, 0, 484)).magnitude < 8)) {
    var s = t.name; var p = t.parent; while (p != null) { s = p.name + "/" + s; p = p.parent; }
    sb.Append($"{s} pos {t.position:F2} cena {t.gameObject.scene.name}; pai comps: {string.Join(",", t.parent ? t.parent.GetComponents<Component>().Select(c => c.GetType().Name) : new string[0])}\n");
    var ce = t.GetComponentInParent<PipaVerse.CarroEstacionado>(); if (ce != null) sb.Append($"  CarroEstacionado {ce.name} precisaVaga={ce.precisaVaga}\n"); }
  return sb.ToString(); } }
