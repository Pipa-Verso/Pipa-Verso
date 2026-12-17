using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = (Component)typeof(Jogo).GetField("caoCida", F).GetValue(j); var jog = Object.FindFirstObjectByType<Jogador>();
  var ag = c.GetComponent<NavMeshAgent>(); NavMesh.SamplePosition(new Vector3(-44.6f, 0.16f, 57.4f), out var h, 3f, NavMesh.AllAreas);
  if (ag != null && ag.isOnNavMesh) ag.Warp(h.position); else c.transform.position = h.position; return $"cachorro em {c.transform.position:F1}"; } }
