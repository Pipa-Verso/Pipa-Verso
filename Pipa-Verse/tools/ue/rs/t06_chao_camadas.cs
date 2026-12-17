// 06/12 teste item 10: o que está embaixo do jogador (todas as camadas) e se entra na máscara do chão (só lê)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = PipaVerse.Jogador.Atual; var p = j.transform.position;
  var hs = Physics.RaycastAll(p + Vector3.up, Vector3.down, 41f, ~0, QueryTriggerInteraction.Ignore);
  int m = PipaVerse.ChaoMundo.Mascara;
  return $"pos={p} mascara={m} | " + string.Join(" ; ", hs.OrderBy(h => h.distance).Select(h => $"{h.collider.name} camada={h.collider.gameObject.layer}:{LayerMask.LayerToName(h.collider.gameObject.layer)} y={h.point.y:0.00} naMascara={((m >> h.collider.gameObject.layer) & 1) == 1} filhoJog={h.collider.transform.IsChildOf(j.transform)}"));
} }
