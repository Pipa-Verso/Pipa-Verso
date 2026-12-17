using UnityEngine; using System.Reflection; using System.Text; using System.Collections.Generic;
// P07 (23/11/2026), TESTE em Play: provoca o enrosco de N crianças empinando perto do jogador (as N mais perto), para ver o ciclo
// inteiro (lamento → puxar → a pipa desce pela linha → empina de novo) e o limite duro (4 de NPC). Para cada uma: o trecho de CABO
// de verdade (ObstaculosPipa) mais perto da linha dela; a pipa vai para 2 m abaixo desse ponto e Enroscar(gancho, eixo, pela linha)
// é chamado como o jogo chama quando a linha varre o cabo. Arg "@ARG@" = N.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { var t = o.GetType(); var f = t.GetField(n, F); if (f != null) return f.GetValue(o); return t.GetProperty(n, F)?.GetValue(o); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA existe";
    var arg = "@ARG@".Split('|'); int N = int.Parse(arg[0]); string so = arg.Length > 1 ? arg[1] : null; bool baixo = arg.Length > 2 && arg[2] == "baixo";   // 25/11: cabo BAIXO e perto da criança (2,5–7 m acima da mão, ≤ 12 m dela), para a foto
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(J, "jogador"); var mis = G(J, "missao");
    var praca = (System.Collections.IList)G(mis, "praca_");
    PipaVerse.ObstaculosPipa.Toca(Vector3.zero, Vector3.zero, 0f, out _, out _);   // garante lido
    var tObs = typeof(PipaVerse.ObstaculosPipa); var trechos = (System.Array)tObs.GetField("trechos", F).GetValue(null);
    var tTr = trechos.GetType().GetElementType(); var fa = tTr.GetField("a", F); var fb = tTr.GetField("b", F); var fp = tTr.GetField("poste", F);
    var lista = new List<object>(); foreach (var e in praca) { var k = (PipaVerse.Pipa)G(e, "kite"); if (k.state == PipaVerse.EstadoPipa.Voando && !k.Descarregada) lista.Add(e); }
    lista.Sort((x, y) => (((GameObject)G(x, "go")).transform.position - jog.Posicao).sqrMagnitude.CompareTo((((GameObject)G(y, "go")).transform.position - jog.Posicao).sqrMagnitude));
    var sb = new StringBuilder(); int feitos = 0;
    var mEnr = typeof(PipaVerse.Pipa).GetMethod("Enroscar", F);
    foreach (var e in lista) {
      if (feitos >= N) break;
      if (so != null && (string)G(e, "nome") != so) continue;
      var k = (PipaVerse.Pipa)G(e, "kite"); var b = (PipaVerse.Rival)G(e, "bot"); var mao = b.hand;
      // o cabo mais perto do meio da linha (até 35 m), de preferência entre 5 e 12 m de altura (fiação da rua)
      Vector3 melhor = Vector3.zero, eixo = Vector3.right; float md = baixo ? 12f : 35f; var meio = baixo ? mao : Vector3.Lerp(mao, k.position, 0.25f);
      for (int i = 0; i < trechos.Length; i++) {
        var tr = trechos.GetValue(i); if ((bool)fp.GetValue(tr)) continue; var a = (Vector3)fa.GetValue(tr); var c = (Vector3)fb.GetValue(tr);
        if (Mathf.Abs(a.x - meio.x) > 40f || Mathf.Abs(a.z - meio.z) > 40f) continue;
        var ab = c - a; float tt = Mathf.Clamp01(Vector3.Dot(meio - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); var p = a + ab * tt;
        float d = baixo ? Vector2.Distance(new Vector2(p.x, p.z), new Vector2(mao.x, mao.z)) : Vector3.Distance(p, meio); if (p.y < 4f) continue;
        if (baixo && (p.y - mao.y < 2.5f || p.y - mao.y > 7f)) continue;
        if (d < md) { md = d; melhor = p; eixo = ab.normalized; }
      }
      if (md >= (baixo ? 12f : 35f)) { sb.AppendLine($"{G(e, "nome")}: sem cabo {(baixo ? "baixo a 12 m" : "a 35 m")}"); continue; }
      k.position = melhor + Vector3.down * 2f;
      mEnr.Invoke(k, new object[] { melhor, eixo, true });
      sb.AppendLine($"{G(e, "nome")}: enroscou de propósito no cabo em {melhor:F1} (a {md:F1} m do meio da linha); presa={k.UltimaEnroscada != null} (id {k.UltimaEnroscada?.GetHashCode()}) pipa_dele id {k.GetHashCode()}");
      feitos++;
    }
    sb.AppendLine($"provocados {feitos}; PipasEnroscadas.Quantas={PipaVerse.PipasEnroscadas.Quantas} TiradasPeloLimite={PipaVerse.PipasEnroscadas.TiradasPeloLimite}");
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/provocar.txt", $"--- {System.DateTime.Now:HH:mm:ss} N={N}\n" + sb);
    return sb.ToString();
  }
}
