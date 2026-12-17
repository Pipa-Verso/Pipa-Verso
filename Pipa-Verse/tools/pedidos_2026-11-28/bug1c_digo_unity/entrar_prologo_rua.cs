// 11/11/2026 (pipa-verse-db): em Play, sai do menu da Abertura e carrega a ReeloCity (Continuar, sem gravar). Depois devolve
// "jogo=True" quando o Jogo da cidade existir. Chamar de novo para consultar.
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true;
  if (Object.FindFirstObjectByType<PipaVerse.Jogo>() != null) return "jogo=True";
  var t = typeof(PipaVerse.Demo.TelaAbertura);
  var atual = t.GetField("atual", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
  if (atual == null) return "jogo=False tela=null";
  bool indo = (bool)(t.GetField("indo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(atual) ?? false);
  if (indo) return "jogo=False carregando";
  t.GetMethod("Ir", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(atual, new object[] { PipaVerse.Demo.TelaAbertura.Escolha.PrologoNaRua, PipaVerse.Demo.TelaAbertura.CIDADE });
  return "jogo=False pedido PrologoNaRua->ReeloCity";
} }
