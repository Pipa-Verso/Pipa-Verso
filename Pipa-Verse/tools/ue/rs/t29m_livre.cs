// T17 (29/10/2026): no Play de teste, liga o mundo livre (molecada empinando) como no fim do Prólogo. Não grava (sem_gravar ativo).
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (m == null) return "sem Missao";
  m.IniciarLivre(); return "mundo livre ligado t=" + Time.time.ToString("F1"); } }
