// 18/10/2026: põe a pipa como "Caida" só para ver o rótulo "Sua pipa" no HUD (foto). Em Play.
using System.Reflection; using UnityEngine;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var p = (PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j);
    p.state = PipaVerse.EstadoPipa.Caida; return "pipa caida em " + p.position; } }
