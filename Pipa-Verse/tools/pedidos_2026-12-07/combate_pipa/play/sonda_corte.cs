// 07/12/2026 combate de pipa, no Play (ordem do Eduardo): pipas montadas com as linhas cruzando num ponto (técnica do t25 de 22/11),
// o CombateLinha do jogo rodando com os ajustes do jogo (passo 0,02 s). Cenários: níveis iguais com puxões; ninguém puxa; nível 1 x 4;
// criança x criança; abaixo de 30 m de linha. Grava sonda_corte.txt.
using UnityEngine; using System.Text; using PipaVerse;
public static class Script {
  const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
  static Vento vento;
  static readonly System.Collections.Generic.List<Pipa> criadas = new System.Collections.Generic.List<Pipa>();
  static Pipa K(string nome, Vector3 a, Vector3 b, bool corta, bool cortavel, bool leve, int nivel)
  {
    var p = new Pipa(vento, Color.white) { state = EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = corta, canBeCut = cortavel };
    p.requiresActivePull = false; p.nivelLinha = nivel;
    var pts = (Vector3[])typeof(Pipa).GetField("linePts", F).GetValue(p);
    for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
    typeof(Pipa).GetField("anchor", F).SetValue(p, a);
    p.lineLength = Vector3.Distance(a, b);
    criadas.Add(p); return p;
  }
  static void Limpar()
  {
    foreach (var p in criadas) { try { p.Destruir(); } catch { } var r = typeof(Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
    criadas.Clear();
  }
  // A do oeste, B do sul, as duas passando por C, mesma altura. escala < 1 = linhas mais curtas
  static Pipa[] Par(Vector3 C, string na, string nb, int nA, int nB, bool aJogador, float escala = 1f)
  {
    var ha = new Vector3(20f, 15f, 0f) * escala; var hb = new Vector3(0f, 15f, 20f) * escala;
    var a = K(na, C - ha, C + ha, true, true, !aJogador, nA);
    var b = K(nb, C - hb, C + hb, AjustesCorteLinha.Atual.criancasCortam, true, true, nB);
    return new[] { a, b };
  }
  static string Rodar(string nome, Pipa[] ks, float seg, float puxA, float puxB, bool ritmoB)
  {
    var aj = AjustesCorteLinha.Atual;
    var c = new CombateLinha { ajustes = aj };
    if (ritmoB) { ks[1].ritmoAutomatico = true; ks[1].frequenciaPuxoes = puxB; }
    const float dt = 0.02f; int n = Mathf.RoundToInt(seg / dt), contatos = 0, puxoesA = 0; float accA = 0f, accB = 0f; string quem = "";
    for (int i = 0; i < n; i++)
    {
      if (puxA > 0f) { accA += puxA * dt; while (accA >= 1f) { accA -= 1f; ks[0].puxoesCombate++; puxoesA++; } }
      if (!ritmoB && puxB > 0f) { accB += puxB * dt; while (accB >= 1f) { accB -= 1f; ks[1].puxoesCombate++; } }
      foreach (var ev in c.Update(dt, ks))
        if (ev.corte && ev.loser != null && quem == "") quem = $"CORTE em {(i + 1) * dt:F2}s: cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado} puxoesA_ate_ali={puxoesA}";
      if (c.EmContato(ks[0])) contatos++;
      if (quem != "") break;
    }
    return $"{nome}: nivelA={ks[0].nivelLinha} nivelB={ks[1].nivelLinha} linhaA={ks[0].lineLength:F0}m linhaB={ks[1].lineLength:F0}m | {(quem == "" ? "SEM CORTE em " + seg + " s" : quem)} | desgasteA={ks[0].lineWear:F2} desgasteB={ks[1].lineWear:F2} passos_em_contato={contatos}\n";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var aj = AjustesCorteLinha.Atual; var pc = aj.combate ?? new CorteLinhaCalculo.Parametros();
    var log = new StringBuilder();
    var J = Object.FindFirstObjectByType<Jogo>(); var pj = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(J); vento = (Vento)typeof(Pipa).GetField("windField", F).GetValue(pj);
    log.AppendLine($"ajustes do jogo: desgastePuxao={pc.desgastePuxao} atritoPassivo={pc.atritoPassivo} linhaMinCorte={aj.linhaMinCorte} tempoMaxSeguranca={aj.tempoMaxSeguranca} difAlturaCorte={aj.difAlturaCorte} exigirMesmaAltura={aj.exigirMesmaAlturaPipas} criancasCortam={aj.criancasCortam}");
    var C = new Vector3(0f, 80f, 0f);
    try {
      log.Append(Rodar("1) jogador x criança, nível 2 x 2, jogador puxa 2/s, criança parada", Par(C, "voce", "crianca", 2, 2, true), 30f, 2f, 0f, false)); Limpar();
      log.Append(Rodar("2) jogador x criança, nível 2 x 2, ninguém puxa (só atrito)", Par(C, "voce", "crianca", 2, 2, true), 60f, 0f, 0f, false)); Limpar();
      log.Append(Rodar("3) jogador nível 1 x criança nível 4, jogador puxa 4/s, criança ritmo 1,5/s", Par(C, "voce", "crianca", 1, 4, true), 30f, 4f, 1.5f, true)); Limpar();
      log.Append(Rodar("4) jogador nível 4 x criança nível 2, jogador puxa 2/s, criança ritmo 2/s", Par(C, "voce", "crianca", 4, 2, true), 30f, 2f, 2f, true)); Limpar();
      log.Append(Rodar("5) jogador x criança nível 2 x 2, os dois 2/s (empate de ritmo)", Par(C, "voce", "crianca", 2, 2, true), 30f, 2f, 2f, true)); Limpar();
      log.Append(Rodar("6) abaixo do mínimo: linhas de 20 m, jogador puxa 4/s", Par(C, "voce", "crianca", 2, 2, true, 0.4f), 20f, 4f, 0f, false)); Limpar();
      log.Append(Rodar("7) criança x criança nível 3 x 1, ritmos 2/s e 1/s", Par(C, "crA", "crB", 3, 1, false), 30f, 2f, 1f, true)); Limpar();
    } catch (System.Exception e) { log.AppendLine("ERRO " + e); Limpar(); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_corte.txt", log.ToString());
    return log.ToString().Replace("\"", "'").Replace("\n", " || ");
  }
}
