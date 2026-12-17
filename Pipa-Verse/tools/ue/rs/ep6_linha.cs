// 04/12/2026 (ep. 6, gravação): SÓ NO PLAY. Largura mínima da linha na tela 2,5 px (AjustesPipaJogador.linhaPx; o vídeo final é
// 1080x1920 a partir de 720x1280 e 1 px some no céu). Não grava nada; some ao sair do Play.
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var a = Object.FindFirstObjectByType<PipaVerse.AjustesPipaJogador>(); if (a == null) return "sem AjustesPipaJogador";
  float antes = a.linhaPx; a.linhaPx = 2.5f; a.alfaMinLinha = 1f; return $"linhaPx {antes} → 2,5; alfa mín 1"; } }
