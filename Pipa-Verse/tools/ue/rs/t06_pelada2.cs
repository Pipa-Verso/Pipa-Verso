using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { var p = Object.FindFirstObjectByType<PipaVerse.FutebolPES.PeladaPES>(); return $"jogador {PipaVerse.Jogador.Atual.Posicao} painel={p.GetType().GetField("painelAberto", F)?.GetValue(p)} visto={p.GetType().GetField("painelVisto", F)?.GetValue(p)}"; } }
