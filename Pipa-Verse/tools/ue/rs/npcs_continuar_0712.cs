// 07/12/2026 (sessão 0f182f76): teste em Play, sem gravar — aperta "Continuar" do Modo História no menu inicial que ficou por cima da cidade.
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  if (m.aoContinuar == null) return "sem aoContinuar";
  m.aoContinuar(); return "continuar chamado";
} }
