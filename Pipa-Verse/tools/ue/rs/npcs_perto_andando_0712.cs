// 07/12/2026 (sessão 0f182f76): teste em Play, sem gravar — põe o jogador a 5 m do NPC andando mais perto, de lado para ele, para a foto dos passos.
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var jog = PipaVerse.Jogador.Atual; var o = jog.transform.position;
  var alvo = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)
    .Where(p => p.transform != jog.transform && p.Animacao != null && p.Animacao.StartsWith("andar") && (p.transform.position - o).magnitude < 120f)
    .OrderBy(p => (p.transform.position - o).sqrMagnitude).FirstOrDefault();
  if (alvo == null) return "ninguém andando a ≤120 m";
  var lado = Vector3.Cross(Vector3.up, alvo.transform.forward).normalized; var pos = alvo.transform.position + lado * 5f + alvo.transform.forward * 2f;
  if (Physics.Raycast(pos + Vector3.up * 30f, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore)) pos = h.point + Vector3.up * 0.05f;
  var cc = jog.GetComponent<CharacterController>(); if (cc) cc.enabled = false; jog.transform.position = pos; if (cc) cc.enabled = true;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var rig = j.GetType().GetField("rig", BF)?.GetValue(j); var yaw = rig?.GetType().GetField("yaw", BF);
  var d = alvo.transform.position - pos; if (yaw != null) yaw.SetValue(rig, Mathf.Atan2(d.x, d.z));
  return $"perto de {alvo.name} ({alvo.Animacao}) em {alvo.transform.position}";
} }
