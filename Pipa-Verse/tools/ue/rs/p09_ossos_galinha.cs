// P09: só lê (Play) — ossos escolhidos como patas e sola de uma galinha e de um cão
using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder(); const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
  foreach (var nome in new[] { "Galinha", "CaoDeRua", "BichoMata" }) {
    var ap = Object.FindObjectsByType<PipaVerse.ApoioNoChao>(FindObjectsSortMode.None).FirstOrDefault(a => a.GetComponent(nome) != null || (nome == "Galinha" && a.GetComponent<PipaVerse.Galinha>() != null)); if (ap == null) continue;
    var patas = (Transform[])typeof(PipaVerse.ApoioNoChao).GetField("patas", F).GetValue(ap); var sola = (float[])typeof(PipaVerse.ApoioNoChao).GetField("solaPata", F).GetValue(ap);
    sb.Append(nome + ": "); for (int i = 0; i < patas.Length; i++) sb.Append($"{patas[i].name}(filhos {patas[i].childCount}) sola {sola[i]:F3}; "); sb.AppendLine(); }
  return sb.ToString(); } }
