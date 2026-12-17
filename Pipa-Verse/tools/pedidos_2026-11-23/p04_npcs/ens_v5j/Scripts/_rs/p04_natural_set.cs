// 25/11/2026 (P04_V5d, deslizar): troca NO PLAY (sem gravar Assets) a velocidade natural dos clipes de andar/correr dos NPCs Genies
// (Personagem.NaturalGenies, patch 3) para achar o valor em que o pé de apoio para de escorregar. @ARG@ = "andar <m/s> correr <m/s>" | "ler".
// Medir com p04_passeio (pisadas ≤ 2 cm) depois de cada troca. Dado da V4/V5c: pé de apoio a 0,10–0,14 m/s com o corpo a 0,78 m/s.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    var d = PipaVerse.Personagem.NaturalGenies;
    if (ARG == "ler") return "NaturalGenies: " + string.Join(", ", d.Select(kv => kv.Key + "=" + kv.Value.ToString("0.000")));
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture;
    for (int i = 0; i + 1 < a.Length; i += 2) d[a[i]] = float.Parse(a[i + 1], ci);
    return "NaturalGenies agora: " + string.Join(", ", d.Select(kv => kv.Key + "=" + kv.Value.ToString("0.000")));
  }
}
