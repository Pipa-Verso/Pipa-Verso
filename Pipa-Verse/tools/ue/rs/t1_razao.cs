// T1: passos fixos do jogo por segundo real — conta quantas vezes a pipa do jogador recebeu Update via um contador do combate
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); var cb=mi.GetType().GetField("combate",F).GetValue(mi);
  int ps=(int)typeof(PipaVerse.CombateLinha).GetField("passo",F).GetValue(cb); return $"passo={ps} real={Time.realtimeSinceStartup:F2} frames={Time.frameCount}"; } }
