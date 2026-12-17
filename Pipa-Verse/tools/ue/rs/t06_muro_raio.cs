// 06/12 teste item 10 (só lê): raios na altura do peito, de dentro para fora nos 4 lados — tem que bater no muro (camada 11) na linha
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var casos = new (Vector3 o, Vector3 d)[] { (new Vector3(1070, 1.2f, 100), Vector3.right), (new Vector3(-520, 1.2f, 100), Vector3.left), (new Vector3(300, 1.2f, 720), Vector3.forward), (new Vector3(300, 1.2f, -450), Vector3.back), (new Vector3(300, 250f, 720), Vector3.forward) };
  return string.Join(" | ", casos.Select(c => Physics.Raycast(c.o, c.d, out var h, 60f, ~0, QueryTriggerInteraction.Ignore) ? $"{c.d}: {h.collider.name} camada={h.collider.gameObject.layer} em {h.point.x:0.0},{h.point.z:0.0}" : $"{c.d}: nada"));
} }
