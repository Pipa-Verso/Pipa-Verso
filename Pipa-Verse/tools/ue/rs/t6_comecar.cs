// 18/11/2026 (T6): no menu do Play, aperta "Começar" (Novo jogo → quarto do Prólogo) sem gravar e pulando as cutscenes
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true; Application.runInBackground = true;
  PipaVerse.Jogo.PularCutscenesTeste = true;
  if (!PipaVerse.Demo.TelaAbertura.MenuAberto) return "menu ainda não abriu";
  PipaVerse.Demo.TelaAbertura.PercursoComecar(); return "Começar (sem gravar, cutscenes puladas)"; } }
