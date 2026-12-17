// o12b: vira a câmera do jogo (a de sempre) para a criança montada mais perto (8–35 m) e pede a foto da Game view
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pj = PipaVerse.Jogador.Atual.Posicao;
  PipaVerse.Personagem alvo = null; float md = 35f;
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (!p.name.StartsWith("Empinador_")) continue; var av = p.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
    float d = Vector3.Distance(p.transform.position, pj); if (d > 8f && d < md) { md = d; alvo = p; } }
  if (alvo == null) return "nenhuma criança montada a 8–35 m";
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  mi.Invoke(j, new object[] { alvo.transform.position + Vector3.up * 2.5f, false, 0f });
  var nome = "o12b_" + System.DateTime.Now.ToString("HHmmss") + ".png"; var cam = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/" + nome;
  var menus = GameObject.Find("Menus"); var cv = menus != null ? menus.GetComponent<Canvas>() : null; if (cv != null) cv.enabled = false;   // só para a foto (o12b_menus_on.cs religa)
  ScreenCapture.CaptureScreenshot(cam);
  var ecj = alvo.GetComponent<PipaVerse.EmpinarComoJogador>();
  return $"olhando {alvo.name} a {md:F0} m pose={(ecj != null && ecj.PoseAtiva)} clipe={alvo.Animacao} foto {cam}"; } }
