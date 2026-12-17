// o12j: no Play pela ReeloCity o menu inicial fica por cima — aperta "Continuar explorando" (save de teste, sem gravar)
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); if (m == null) return "sem menu";
  if (!m.Aberto) return "menu já fechado"; m.aoContinuar?.Invoke(); return "continuar pedido; aberto=" + m.Aberto; } }
