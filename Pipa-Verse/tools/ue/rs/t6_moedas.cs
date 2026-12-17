// T6: teste no Play (SemGravar): +7000 Reelo Coins na carteira de teste para comprar as 15 (o save do Eduardo é devolvido depois)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.Demo.EstadoDemo.SemGravar = true;
 var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var e = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(j);
 e.reeloCoins += 7000; return "coins=" + e.reeloCoins; } }
