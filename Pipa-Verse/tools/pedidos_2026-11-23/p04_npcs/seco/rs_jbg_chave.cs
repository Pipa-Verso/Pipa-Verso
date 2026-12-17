// 26/11/2026 (ANDAR_NPCS): liga/desliga SÓ NESTE PLAY as chaves estáticas da trava do pé de apoio dos NPCs (PesNoChaoNpc.TravarAndando /
// PesNoChaoNpc.TravarCorrendo — patch do agente da sola) e, com "ler=<tag>", grava ANTES de mudar as chaves o que a trava fez até agora por NPC
// (TravaQuadros, TravaCorrecaoMaxMm; estático TravaSoltasPelaLei) em medidas/jbg_trava_<tag>.txt (valores acumulados desde o começo do Play).
// x = "TravarAndando=0 TravarCorrendo=1 [ler=G1a]". Não grava nada no jogo.
// Se a chave não existir no jogo devolve "SEM A CHAVE <nome>" — o roteiro não conclui nada (teria medido o mesmo estado duas vezes).
using UnityEngine; using System.Linq; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var t = typeof(PipaVerse.Personagem).Assembly.GetTypes().FirstOrDefault(x => x.Name == "PesNoChaoNpc"); if (t == null) return "SEM A CHAVE: não achei o tipo PesNoChaoNpc";
    string r = "";
    foreach (var par in ARG.Split(' ')) { var kv = par.Split('='); if (kv.Length != 2) continue;
      if (kv[0] == "ler") { r += (r == "" ? "" : ", ") + Ler(t, kv[1]); continue; }
      var f = t.GetField(kv[0], BindingFlags.Public | BindingFlags.Static); if (f == null || f.FieldType != typeof(bool)) return "SEM A CHAVE " + kv[0];
      f.SetValue(null, kv[1] == "1"); r += (r == "" ? "" : ", ") + kv[0] + "=" + f.GetValue(null); }
    return r == "" ? "uso: Chave=0|1 ... [ler=<tag>]" : "chaves: " + r;
  }
  static string Ler(System.Type t, string tag) {
    var pq = t.GetProperty("TravaQuadros"); var pm = t.GetProperty("TravaCorrecaoMaxMm"); var fs = t.GetField("TravaSoltasPelaLei", BindingFlags.Public | BindingFlags.Static);
    if (pq == null || pm == null) return "trava: sem TravaQuadros/TravaCorrecaoMaxMm";
    var sb = new StringBuilder("npc;trava_quadros_acumulados;trava_correcao_max_mm\n"); int n = 0, total = 0; float pior = 0f;
    foreach (var o in Object.FindObjectsByType(t, FindObjectsSortMode.None)) { int q = (int)pq.GetValue(o); if (q <= 0) continue; float m = (float)pm.GetValue(o);
      var c = (Component)o; var raiz = c.GetComponentInParent<PipaVerse.Personagem>(); n++; total += q; if (m > pior) pior = m;
      sb.Append(raiz != null ? raiz.name : c.name).Append(';').Append(q).Append(';').Append(m.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)).Append('\n'); }
    string res = $"trava até {tag}: {n} NPCs travaram, {total} quadros, correção máxima {pior:F0} mm, soltas pela lei {(fs != null ? fs.GetValue(null) : "?")}";
    System.IO.File.WriteAllText(PASTA + "jbg_trava_" + tag + ".txt", res + "\n" + sb);
    return res;
  }
}
