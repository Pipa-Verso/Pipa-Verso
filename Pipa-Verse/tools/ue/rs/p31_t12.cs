using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var missao = typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j); var d = (PipaVerse.Demo.PersonagemMovel)missao.GetType().GetField("digo", F).GetValue(missao);
  if (d == null) return "sem digo";
  var arg = "@ARG@";
  if (arg == "pos") { jog.Teleportar(new Vector3(770f, 0.3f, 100.0f)); jog.Virar(PipaVerse.Tri.YawDe(Vector3.forward)); var p = new Vector3(771.5f, 0.3f, 99.3f);
    if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(p); else d.transform.position = p; return "digo ativo=" + d.gameObject.activeInHierarchy + " agente=" + (d.agente != null); }
  return "jog " + jog.Posicao.ToString("F2") + " digo " + d.transform.position.ToString("F2") + " emTransicao=" + typeof(PipaVerse.Jogo).GetField("emTransicao", F).GetValue(j);
} }
