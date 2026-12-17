using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var tipos = new[] { "Morador", "VidaNpc", "PersonagemMovel", "CorpoAtivo" };
  var cands = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m != null && tipos.Contains(m.GetType().Name) && m.gameObject.activeInHierarchy)
     .Select(m => m.transform).Distinct().Where(t => t != jog.transform.root).OrderBy(t => Vector3.Distance(t.position, jog.Posicao)).Take(5);
  var arg = "@ARG@";
  var alvo = cands.FirstOrDefault(t => t.name.Contains("Malandro")) ?? cands.FirstOrDefault(); if (alvo == null) return "sem npc";
  if (arg == "ir") { var p = alvo.position; var d = (jog.Posicao - p); d.y = 0; d = d.sqrMagnitude > .01f ? d.normalized : Vector3.back; jog.Teleportar(p + d * 3f); PipaVerse.Jogo.DirTeste = -d; return "indo contra " + alvo.name + " em " + p.ToString("F2"); }
  return string.Join(" | ", cands.Select(t => t.name + " " + t.position.ToString("F2") + " d=" + Vector3.Distance(t.position, jog.Posicao).ToString("0")));
} }
