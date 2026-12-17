// 26/11/2026 (ANDAR_NPCS): lê a velocidade natural do CORRER medida pelos censos deste Play (medidas/jbp_censo_<tag>.txt, coluna "natural medida"
// das linhas de clipe "correr") e grava a mediana na chave estática Personagem.NaturalCorrerMedida, SÓ NESTE PLAY (campo estático, sem recompilar).
// x = "<tag1> [<tag2> ...]"  ou  "desligar" (põe 0 = como o jogo está).  Grava medidas/jbp_natural.txt ("N;quantos;valores").
// Só aceita N entre 2,0 e 6,0 e com 2 medidas ou mais; fora disso não liga a chave e diz por quê.
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var f = typeof(PipaVerse.Personagem).GetField("NaturalCorrerMedida", BindingFlags.Public | BindingFlags.Static); if (f == null) return "SEM A CHAVE NaturalCorrerMedida";
    var ci = CultureInfo.InvariantCulture;
    if (ARG.Trim() == "desligar") { f.SetValue(null, 0f); return "NaturalCorrerMedida = 0 (desligada)"; }
    var vs = new List<float>(); string de = "";
    foreach (var tag in ARG.Split(' ')) { string arq = PASTA + "jbp_censo_" + tag + ".txt"; if (!System.IO.File.Exists(arq)) continue;
      foreach (var l in System.IO.File.ReadAllLines(arq).Skip(2)) { var c = l.Split(';'); if (c.Length < 11 || c[1] != "correr") continue; if (!int.TryParse(c[2], out var nc) || nc < 4) continue;
        if (float.TryParse(c[9], NumberStyles.Float, ci, out var n) && n > 0.5f && n < 12f) { vs.Add(n); de += c[0] + " " + n.ToString("F2", ci) + "; "; } } }
    if (vs.Count < 2) { System.IO.File.WriteAllText(PASTA + "jbp_natural.txt", "0;" + vs.Count + ";" + de + "\n"); return "NÃO LIGUEI: só " + vs.Count + " medida(s) da natural do correr (" + de + ")"; }
    vs.Sort(); float N = vs[vs.Count / 2];
    if (N < 2.0f || N > 6.0f) { System.IO.File.WriteAllText(PASTA + "jbp_natural.txt", "0;" + vs.Count + ";" + de + "\n"); return "NÃO LIGUEI: N = " + N.ToString("F2", ci) + " fora de 2,0…6,0 (" + de + ")"; }
    f.SetValue(null, N); System.IO.File.WriteAllText(PASTA + "jbp_natural.txt", N.ToString("F3", ci) + ";" + vs.Count + ";" + de + "\n");
    return "NaturalCorrerMedida = " + N.ToString("F3", ci) + " (mediana de " + vs.Count + ": " + de + ")";
  }
}
