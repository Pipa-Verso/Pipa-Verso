// #7: estado da multidão em Play (pronta, total, variantes, perto do jogador) + tempo de quadro.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var m = PipaVerse.MultidaoCidade.Instancia; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  string s = m == null ? "sem multidão" : $"pronta={m.Pronto} total={m.Total} variantes={m.Variantes} perto(60m)={(j ? m.ContarPerto(j.transform.position, 60) : -1)} perto(150m)={(j ? m.ContarPerto(j.transform.position, 150) : -1)} cpu {m.MsCpu:F2} ms";
  return s + $" | quadro {Time.smoothDeltaTime * 1000:F1} ms ({1f / Time.smoothDeltaTime:F0} fps) | Genies prontos {PipaVerse.Avatares.NpcsGenies.Prontos}/{PipaVerse.Avatares.NpcsGenies.Total}"; } }
