// Pedido 11/12 item 3 (foto): no Play (sem gravar), a pipa equipada fica com a rabiola "longa" (tamanho máximo), para mostrar o cartão "Rabiola já no tamanho máximo".
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var est = (PipaVerse.Demo.EstadoDemo)typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j);
  var p = PipaVerse.Demo.Equip.PipaEquipada(est.equip); if (p == null) return "sem pipa"; string antes = p.rabiola; p.rabiola = "longa";
  return $"pipa {p.nome} rabiola '{antes}' -> '{p.rabiola}'"; } }
