// rabiola dentro da pipa equipada: uid/nível; e rabiolas soltas na bag
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var est = typeof(PipaVerse.Jogo).GetField("estado", F).GetValue(j); var eq = est.GetType().GetField("equip", F).GetValue(est) as PipaVerse.Demo.EstadoEquipamento;
  var p = PipaVerse.Demo.Equip.PipaEquipada(eq); string s = $"pipa {p?.uid} skin='{p?.skin}' tamanhoRab='{p?.rabiola}' rasgada={p?.rasgada} | ";
  foreach (var it in eq.itens.Where(i => i.tipo == "rabiola")) s += $"rabiola {it.uid} nv{it.nivel} dentro='{it.dentro}' local={it.local}; "; return s + " coins " + est.GetType().GetField("reeloCoins", F)?.GetValue(est); } }
