using System.Reflection;
using UnityEngine;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (j == null) return "sem Jogo";
    if (j.gameObject.scene.name != "ReeloCity") return "abortado; cena=" + j.gameObject.scene.name;
    var tipo = typeof(PipaVerse.Jogo);
    var vindo = tipo.GetField("vindoDoQuarto", F);
    var continuar = tipo.GetMethod("ContinuarExplorando", F);
    if (vindo == null || continuar == null) return "membros ausentes; nenhum embarque feito";
    vindo.SetValue(j, true);
    continuar.Invoke(j, null);
    var jogador = (PipaVerse.Jogador)tipo.GetField("jogador", F).GetValue(j);
    return $"cena={j.gameObject.scene.name} pos={jogador.Posicao} mundoLivre={j.MundoLivrePerseguicao}";
  }
}

