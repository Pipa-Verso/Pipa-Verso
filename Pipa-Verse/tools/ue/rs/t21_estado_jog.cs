// 19/11/2026 (T21): estado do jogador (por que não bate). Só lê.
using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
  var g = j.GetComponent<PipaVerse.Golpes>();
  return $"congelado={j.congelado} escalando={j.Escalando} poseFixa={j.poseFixa} grounded={j.grounded} golpesAtivo={g.Ativo} apanhando={g.Apanhando} pos={j.transform.position:F2} timeScale={Time.timeScale} segurando={PipaVerse.Mundo.StreamingSetores.Segurando}";
} }
