// T7 12/12: no Play, põe o jogador a 5 m do Digo, entre a câmera e ele (o Digo fica no meio da tela), e diz se a saudação começou.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var fl = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic; var t = typeof(PipaVerse.Jogo);
  var jog = (PipaVerse.Jogador)t.GetField("jogador", fl).GetValue(j); var dig = (Component)t.GetField("npcDigo", fl).GetValue(j);
  var cam = Camera.main; var f = cam.transform.forward; f.y = 0; f.Normalize();
  var dir = Vector3.Cross(Vector3.up, f).normalized; var alvo = dig.transform.position - f * 5f + dir * 4f;   // Digo à esquerda da tela (fora do cartão do mouse)
  if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 10f)) alvo.y = h.point.y + 0.05f;
  jog.Teleportar(alvo);
  return $"jogador {alvo:F1} digo {dig.transform.position:F1} falando={t.GetField("digoFalando", fl).GetValue(j)}"; } }
