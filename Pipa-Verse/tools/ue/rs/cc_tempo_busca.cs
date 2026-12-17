// 29/10/2026 (pipa-verse-cc): quanto custa cada busca na cena inteira (só lê)
using UnityEngine; using System.Diagnostics;
public static class Script { static string T<TT>() where TT : Object { var w = Stopwatch.StartNew(); var a = Object.FindObjectsByType<TT>(FindObjectsSortMode.None); return $"{typeof(TT).Name}={w.Elapsed.TotalMilliseconds:F1}ms({a.Length}) "; }
  public static string Run() { var w = Stopwatch.StartNew(); var g = GameObject.Find("PovoamentoCidade"); var tg = w.Elapsed.TotalMilliseconds; w.Restart(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var tj = w.Elapsed.TotalMilliseconds;
    return T<PipaVerse.VidaNpc>() + T<PipaVerse.Motorista>() + T<PipaVerse.Personagem>() + T<Animator>() + T<PipaVerse.Avatares.AvatarJogador>() + T<PipaVerse.Bicicleta>() + T<PipaVerse.CaoDeRua>() + $"Find(Povoamento)={tg:F1} FindFirst(Jogador)={tj:F1}"; } }
