// o12b: põe o jogador a ~12 m de uma criança montada que está empinando (para a foto)
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pj = PipaVerse.Jogador.Atual.Posicao;
  PipaVerse.Personagem alvo = null; float md = 80f;
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (!p.name.StartsWith("Empinador_") || p.GetComponent<PipaVerse.EmpinarComoJogador>() == null) continue;
    var av = p.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (av == null || av.Raiz == null) continue;
    float d = Vector3.Distance(p.transform.position, pj); if (d < md) { md = d; alvo = p; } }
  if (alvo == null) return "nenhuma";
  var dir = pj - alvo.transform.position; dir.y = 0; dir = dir.sqrMagnitude > 0.1f ? dir.normalized : Vector3.back;
  var pos = alvo.transform.position + dir * 12f;
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var r = mi.Invoke(j, new object[] { new Vector3(pos.x, float.NaN, pos.z) }); return $"perto de {alvo.name}: jogador em {r}"; } }
