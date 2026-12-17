// 16/10/2026: fotografia da caixa do Prólogo (Bíblia P1: "crianças numa laje… o Digo criança segura a bandeira de uma equipe
// cujo nome não pode mais ser lido"). Põe o jogador e o Digo na laje da casa do Digo (G125), a bandeira na mão dele, tira a foto
// com uma câmera própria (só no Play do teste, não no do Eduardo) e grava o PNG cru; o envelhecimento é feito depois em Python.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  var mis = (PipaVerse.Demo.Missao)T.GetField("missao", F).GetValue(j);
  var d = mis.digo; if (d == null) return "sem Digo";
  // laje: topo da casa G125 (raio de cima para baixo no meio dela)
  Bounds? b = null;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("Casa_G125_")) { if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } }
  if (b == null) return "sem G125";
  var c = b.Value.center; var topo = b.Value.max.y;
  if (!Physics.Raycast(new Vector3(c.x, topo + 5f, c.z), Vector3.down, out var h, 20f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return "sem laje";
  var chao = h.point; var frente = Vector3.forward; var lado = Vector3.right;
  d.gameObject.SetActive(true); d.Configurar();
  if (d.agente != null) d.agente.enabled = false;
  d.transform.position = chao + lado * 0.35f; d.transform.rotation = Quaternion.LookRotation(frente);
  jog.Teleportar(chao - lado * 0.35f); jog.Virar(PipaVerse.Tri.YawDe(frente));
  return $"ok laje={chao} topoCasa={topo:F2}";
} }
