// 07/12/2026 (sessão 0f182f76): teste em Play, sem gravar — jogador a 14 m do grupo de empinadores da Praça do Vento, olhando para eles; esconde o "Clique para jogar".
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var centro = new Vector3(775f, 0.4f, 36f);
  var emp = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_") && (p.transform.position - centro).magnitude < 60f).ToList();
  var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
  Vector3 c = emp.Count > 0 ? emp.Select(p => p.transform.position).Aggregate(Vector3.zero, (a, b) => a + b) / emp.Count : centro;
  var dir = new Vector3(1f, 0f, 0.3f).normalized; var pos = c - dir * 14f;
  if (Physics.Raycast(pos + Vector3.up * 30f, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore)) pos = h.point + Vector3.up * 0.05f;
  var cc = jog.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
  jog.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir)); if (cc) cc.enabled = true;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var hud = j.GetType().GetField("hud", BF)?.GetValue(j); var esc = hud?.GetType().GetField("EsconderInicio", BF); if (esc != null) esc.SetValue(hud, true);
  var rig = j.GetType().GetField("rig", BF)?.GetValue(j); if (rig != null) { var yaw = rig.GetType().GetField("yaw", BF); if (yaw != null) yaw.SetValue(rig, Mathf.Atan2(dir.x, dir.z)); }
  return $"jogador em {pos}, {emp.Count} empinadores na praça (centro {c})";
} }
