// 11/11/2026 (item 9): no Play, põe o jogador no meio do quarto da criança olhando a mesa do caderno e tira foto (câmera do jogo)
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var sala = GameObject.Find("Interiores").transform.Find("Interior_prologo_crianca");
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var pe = sala.position + new Vector3(-0.7f, 0.02f, -1.9f);
  var mesa = sala.position + new Vector3(-1.6f, 0f, -3.3f);
  var dir = mesa - pe; dir.y = 0f; dir.Normalize();
  jog.Teleportar(pe); jog.transform.rotation = Quaternion.LookRotation(dir); jog.facing = PipaVerse.Tri.YawDe(dir);
  var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).GetValue(j);
  var t = rig.GetType();
  t.GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z));
  t.GetField("pitch").SetValue(rig, -0.45f);
  var arq = System.IO.Path.GetFullPath("../production/qa/evidence/quarto-caderno-2026-11-11/" + System.Environment.GetEnvironmentVariable("I9_FOTO"));
  return "pronto " + pe.ToString("F2"); } }
