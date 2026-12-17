using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = new Vector3(-45.8f, 0.16f, 56f); typeof(Jogo).GetField("casaCida", F).SetValue(j, c);
  var m = (PersonagemMovel)typeof(Jogo).GetField("donaCida", F).GetValue(j);
  if (m.agente != null && m.agente.isOnNavMesh) m.agente.Warp(c); else m.transform.position = c;
  var i = (Interativo)typeof(Jogo).GetField("falarCida", F).GetValue(j); i.transform.position = c + Vector3.up;
  return $"Dona Cida em {m.transform.position:F2} navmesh={m.agente?.isOnNavMesh}"; } }
