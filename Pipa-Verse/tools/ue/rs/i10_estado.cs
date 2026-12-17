using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual;
  var p = j != null ? typeof(PipaVerse.Jogo).GetProperty("SemPuloNoQuarto", BindingFlags.Instance | BindingFlags.NonPublic) : null;
  return $"play={Application.isPlaying} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} prologo={(j!=null&&j.EmPrologo)} semPuloQuarto={(p!=null?p.GetValue(j):"-")} jog={(jog!=null?jog.Posicao.ToString("F2")+" semPulo "+jog.semPulo+" grounded "+jog.grounded:"-")} menu={PipaVerse.Demo.TelaAbertura.MenuAberto}"; } }
