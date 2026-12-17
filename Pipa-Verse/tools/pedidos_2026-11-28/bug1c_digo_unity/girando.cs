// BUG2 prova: o carretel já está girando (câmera nos olhos)? 1ª pessoa? quadro
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j) as PipaVerse.CameraRig;
  return "girando=" + j.CorpoNoCarretel + " fp=" + rig.primeiraPessoa + " f=" + Time.frameCount; } }
