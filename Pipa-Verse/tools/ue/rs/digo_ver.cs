using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var d = ((PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j)).digo;
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var P = T.GetMethod("PontoHistoria", F); var praca = ((Vector3?)P.Invoke(j, new object[] { new Newtonsoft.Json.Linq.JValue("pracinha") })).Value;
  d.agente.Warp(praca); var alvo = praca + new Vector3(10f, 0, 0);
  jog.Teleportar(praca + new Vector3(5f, 0.1f, -3.2f));
  var rig = T.GetField("rig", F).GetValue(j); var dir = (praca + new Vector3(5f, 0, 0) - jog.transform.position); rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(dir.x, -dir.z)); rig.GetType().GetField("pitch").SetValue(rig, 0.05f);
  d.travaAnim = false; d.Ir(alvo, 1.6f); return "ok " + praca; } }
