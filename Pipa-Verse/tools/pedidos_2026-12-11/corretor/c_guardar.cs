// Pedido 11/12: para de empinar e guarda a pipa (só no Play de teste), para as fotos do cenário
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
 public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t = typeof(PipaVerse.Jogo); var pipa = (PipaVerse.Pipa)t.GetField("pipa", F).GetValue(j);
  t.GetField("empinando", F).SetValue(j, false); pipa.Guardar(); return $"empinando=False estado={pipa.state}"; } }
