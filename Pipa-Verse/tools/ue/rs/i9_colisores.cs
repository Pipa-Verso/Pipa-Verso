// 11/11/2026 (item 9): quais colisores ocupam pontos do chão do quarto da criança (coordenadas da sala)
using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var sala = GameObject.Find("Interiores").transform.Find("Interior_prologo_crianca");
  var sb = new StringBuilder();
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  foreach (var p in new[]{ new Vector2(-1.6f,-2.3f), new Vector2(-1.6f,-2.0f), new Vector2(-1.3f,-2.4f), new Vector2(-1.6f,-1.5f), new Vector2(-2.0f,-2.0f), new Vector2(-0.8f,-2.4f)}) {
    var pe = sala.position + new Vector3(p.x, 0.02f, p.y);
    var hs = Physics.OverlapCapsule(pe + Vector3.up*0.34f, pe + Vector3.up*1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore);
    sb.Append($"({p.x},{p.y}): ");
    foreach (var h in hs) { if (jog!=null && h.transform.IsChildOf(jog.transform)) continue; sb.Append($"{h.name}[{h.GetType().Name} {h.bounds.center.x-sala.position.x:F2},{h.bounds.center.y-sala.position.y:F2},{h.bounds.center.z-sala.position.z:F2} tam {h.bounds.size:F2}] "); }
    sb.AppendLine();
  }
  return sb.ToString(); } }
