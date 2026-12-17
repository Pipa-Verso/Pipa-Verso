// 13/12/2026 (T1): entrar na cidade pelo caminho novo — o jogo começa na cena Abertura (T3/T7), sem o objeto Jogo.
// Sem gravar sempre. ARG "estado" = só diz onde está; senão: na Abertura com o menu aberto → TelaAbertura.PercursoContinuar();
// já com o Jogo na tela de jogo → nada; com o Jogo no menu (caminho antigo) → ContinuarExplorando.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  bool noJogo = j != null && (bool)typeof(PipaVerse.Jogo).GetProperty("PercursoNoJogo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(j);
  string st = $"cena={cena} menuAbertura={PipaVerse.Demo.TelaAbertura.MenuAberto} jogo={(j != null)} noJogo={noJogo}";
  if ("estado" == "estado") return st;
  if (PipaVerse.Demo.TelaAbertura.MenuAberto) { PipaVerse.Demo.TelaAbertura.PercursoContinuar(); return st + " → Continuar pela Abertura (sem gravar)"; }
  if (j != null && !noJogo) { typeof(PipaVerse.Jogo).GetMethod("ContinuarExplorando", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(j, true); return st + " → Continuar pelo menu do Jogo (sem gravar)"; }
  return st + " → nada a fazer";
} }
