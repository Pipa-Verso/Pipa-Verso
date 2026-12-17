// 11/11/2026 (agente 2A-reu-codigo): teste em MODO DE EDIÇÃO da física do réu (ReuFisica) contra os cabos REAIS de
// Resources/obstaculos_pipa.bytes (os mesmos em que a pipa enrosca) e o cenário da cena aberta (Physics). Não grava nada na cena.
// Para cada vão de cabo: nó da pipa no meio do vão, jogador no chão a 8/14/20/25 m (perpendicular ao cabo, com linha de visão),
// mão baixa (pose atual, 1,0 m do chão), réu completo (pegar → girar → arremessar → voo → enroscar → puxar / recolher).
// Mede: acertos por distância, motivo dos erros, tempos, folga mínima pedra×corpo, pedra×chão no giro, pedra×fio, pedra/linha
// dentro do chão. ARG = quantos vãos (padrão 30). Saída: tools/reu/teste_edicao.txt
using UnityEngine; using UnityEditor; using PipaVerse; using System.IO; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/reu/teste_edicao.txt";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var argv = "@ARG@".Split(':'); int nVaos = int.TryParse(argv[0], out var a0) ? a0 : 30;
    var cfg = ConfigReu.Carregar();
    if (argv.Length > 1 && float.TryParse(argv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var vmax)) cfg.velocidadeMax = vmax;
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var sb = new StringBuilder();
    sb.AppendLine($"teste do réu em modo de edição — {System.DateTime.Now} — cena {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
    // ---- cabos reais
    var cabos = new List<Vector3[]>();
    using (var r = new BinaryReader(File.OpenRead("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"))) {
      if (System.Text.Encoding.ASCII.GetString(r.ReadBytes(5)) != "PVOB1") return "obstaculos_pipa.bytes: formato desconhecido";
      int np = r.ReadInt32(); for (int i = 0; i < np; i++) r.ReadBytes(20);
      int nf = r.ReadInt32();
      for (int i = 0; i < nf; i++) { int n = r.ReadInt32(); var p = new Vector3[n]; for (int k = 0; k < n; k++) p[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); cabos.Add(p); }
    }
    ObstaculosPipa.Toca(Vector3.zero, Vector3.one, 0.1f, out _, out _);
    sb.AppendLine($"raio do giro {cfg.raioGiro} m, pedra {cfg.raioPedra * 200f:F0} cm, velocidade máx. de soltura {cfg.velocidadeMax} m/s, puxar {cfg.velocidadePuxar} m/s");
    sb.AppendLine($"cabos no arquivo: {cabos.Count}; ObstaculosPipa: {ObstaculosPipa.Postes} postes, {ObstaculosPipa.TrechosFio} trechos de cabo");
    int mask = Tri.MascaraCenario;
    var D = new[] { 8f, 14f, 20f, 25f };
    var acertos = new int[D.Length]; var total = new int[D.Length]; var foraAlcance = new int[D.Length]; var tempoAcerto = new float[D.Length]; var fioCaminho = new int[D.Length];
    var motivos = new Dictionary<string, int>();
    float minCorpo = float.PositiveInfinity, minChaoGiro = float.PositiveInfinity, minFio = float.PositiveInfinity, maxContatoNo = 0f, maxVel = 0f;
    int pedraNoChao = 0, linhaNoChao = 0, amostrasChao = 0, batFio = 0, batCen = 0, vaos = 0, semChao = 0, semLugar = 0, recolheuTodos = 0, errosTotal = 0;
    var ex = new StringBuilder();
    int passoCabo = Mathf.Max(1, cabos.Count / (nVaos * 3));
    for (int ci = 0; ci < cabos.Count && vaos < nVaos && sw.Elapsed.TotalSeconds < 220; ci += passoCabo) {
      var c = cabos[ci]; if (c.Length < 9) continue;
      int mid = c.Length / 2; var P = c[mid];
      var eixo = c[Mathf.Min(c.Length - 1, mid + 2)] - c[Mathf.Max(0, mid - 2)]; eixo.y = 0f; if (eixo.sqrMagnitude < 1e-4f) continue; eixo.Normalize();
      if (!Physics.Raycast(P - Vector3.up * 0.15f, Vector3.down, out var hc, 40f, mask, QueryTriggerInteraction.Ignore)) { semChao++; continue; }
      float alt = P.y - hc.point.y; if (alt < 3.5f || alt > 16f) { semChao++; continue; }
      var perp = Vector3.Cross(Vector3.up, eixo).normalized;
      bool usou = false;
      for (int di = 0; di < D.Length; di++) {
        Vector3 pes = default; bool achou = false;
        foreach (float lado in new[] { 1f, -1f }) {
          var xz = P + perp * (lado * D[di]);
          if (!Physics.Raycast(new Vector3(xz.x, P.y + 25f, xz.z), Vector3.down, out var hg, 60f, mask, QueryTriggerInteraction.Ignore)) continue;
          var p = hg.point; if (Mathf.Abs(p.y - hc.point.y) > 3f || hg.normal.y < 0.8f) continue;
          if (Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.6f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
          var olho = p + Vector3.up * 1.62f; var dv = P - olho;
          if (Physics.Raycast(olho, dv.normalized, dv.magnitude - 0.4f, mask, QueryTriggerInteraction.Ignore)) continue;
          pes = p; achou = true; break;
        }
        if (!achou) { semLugar++; continue; }
        usou = true;
        var fr = P - pes; fr.y = 0f; fr.Normalize(); var dir = Vector3.Cross(Vector3.up, fr);
        var mao = pes + Vector3.up * 1.45f + dir * 0.5f;   // pinça com o braço para fora, como no reu_girar aprovado
        var maoEsq = pes + Vector3.up * 1.0f - dir * 0.25f + fr * 0.15f;
        { var cp = JsonUtility.FromJson<ConfigReu>(JsonUtility.ToJson(cfg)); cp.dispersaoBase = cp.dispersaoPorMetro = 0f; var pv = new ReuFisica(cp, 0);
          if (pv.Planejar(mao, pes, P, P, P - Vector3.up * 3.5f, out _) && pv.FioNoCaminho(mao)) { fioCaminho[di]++; continue; } }   // o jogo mostra "Tem fio no caminho" e não joga
        for (int s = 0; s < 2; s++) {
          var f = new ReuFisica(cfg, 1000 * ci + 10 * di + s);
          total[di]++;
          if (!f.Planejar(mao, pes, P, P, P - Vector3.up * 3.5f, out var mot)) { foraAlcance[di]++; Conta(motivos, "não jogou: " + mot); continue; }
          maxVel = Mathf.Max(maxVel, f.Lancamento.magnitude);
          f.MaoEsquerda = maoEsq; f.Comecar(mao, pes);
          float t = 0f, tContato = -1f; bool registrou = ci == 0 || ex.Length == 0;
          var fases = new StringBuilder(); var fa = FaseReu.Nenhuma;
          while (f.Ativo && t < 20f) {
            f.Passo(1f / 60f, mao, pes); t += 1f / 60f;
            if (f.Fase != fa) { fa = f.Fase; fases.Append($"{fa}@{t:F2} "); if (fa == FaseReu.Enroscou && f.Contato.HasValue) { tContato = t; maxContatoNo = f.NoAlvo ? Mathf.Max(maxContatoNo, Vector3.Distance(f.Contato.Value, P)) : maxContatoNo; } }
            if (((int)(t * 60f)) % 3 == 0) {
              var pd = f.Pedra; amostrasChao++;
              // dentro = superfície logo acima do centro (raio curto: telhado/marquise lá em cima não conta)
              if (Physics.Raycast(pd + Vector3.up * (cfg.raioPedra + 0.03f), Vector3.down, out var hp, 0.03f + 2f * cfg.raioPedra, mask, QueryTriggerInteraction.Ignore) && hp.point.y > pd.y - cfg.raioPedra + 0.004f) pedraNoChao++;
              for (int k = 5; k < f.N - 1; k += 15) { var q = f.nos[k]; if (Physics.Raycast(q + Vector3.up * 0.05f, Vector3.down, out var hq, 0.05f, mask, QueryTriggerInteraction.Ignore) && hq.point.y > q.y + 0.004f) linhaNoChao++; }
            }
          }
          minCorpo = Mathf.Min(minCorpo, f.MinPedraCorpo); minChaoGiro = Mathf.Min(minChaoGiro, f.MinPedraChaoGiro); minFio = Mathf.Min(minFio, f.MinPedraFio);
          batFio += f.BatidasPedraFio; batCen += f.BatidasPedraCenario;
          if (f.Acertou) { acertos[di]++; tempoAcerto[di] += t; Conta(motivos, f.Caiu ? "acertou (caiu perto)" : "acertou"); }
          else { errosTotal++; if (!f.Ativo) recolheuTodos++; Conta(motivos, "errou: " + (f.MotivoErro == "" ? "?" : f.MotivoErro)); }
          if (ex.Length < 3000) ex.AppendLine($"  vão {ci} alt {alt:F1} m, D {D[di]} m, semente {s}: {(f.Acertou ? "ACERTOU" : "errou (" + f.MotivoErro + ")")} em {t:F2} s; lançamento {f.Lancamento.magnitude:F1} m/s {Mathf.Atan2(f.Lancamento.y, new Vector2(f.Lancamento.x, f.Lancamento.z).magnitude) * Mathf.Rad2Deg:F0}°; fases {fases}");
        }
      }
      if (usou) vaos++;
    }
    sb.AppendLine($"vãos testados: {vaos} (sem chão/colisor sob o cabo: {semChao}; distâncias sem lugar livre p/ o jogador: {semLugar}); {sw.Elapsed.TotalSeconds:F0} s de conta");
    for (int i = 0; i < D.Length; i++)
      sb.AppendLine($"  {D[i],4} m: {acertos[i]}/{total[i]} acertos ({(total[i] > 0 ? 100f * acertos[i] / total[i] : 0):F0} %), fora de alcance {foraAlcance[i]}, lugares com fio no caminho (sem aviso de jogar) {fioCaminho[i]}, tempo médio até a pipa na mão {(acertos[i] > 0 ? tempoAcerto[i] / acertos[i] : 0):F1} s");
    sb.AppendLine("resultados: " + string.Join("; ", motivos.OrderByDescending(k => k.Value).Select(k => $"{k.Key} = {k.Value}")));
    sb.AppendLine($"erros que recolheram a linha até o fim (podia jogar de novo): {recolheuTodos}/{errosTotal}");
    sb.AppendLine($"velocidade máx. de lançamento {maxVel:F1} m/s; enrosco válido mais longe do nó: {maxContatoNo:F2} m (tolerância {cfg.toleranciaNo} m)");
    sb.AppendLine($"SÓLIDOS: folga mín. pedra×corpo {minCorpo * 1000f:F0} mm; pedra×chão girando {minChaoGiro * 1000f:F0} mm; pedra×fio {minFio * 1000f:F1} mm (negativo = entrou); " +
                  $"pedra dentro do chão {pedraNoChao}/{amostrasChao} amostras; nós da linha dentro do chão {linhaNoChao}; batidas pedra×fio {batFio}, pedra×cenário {batCen}");
    sb.AppendLine("exemplos:"); sb.Append(ex);
    File.WriteAllText(SAIDA, sb.ToString());
    return sb.ToString();
  }
  static void Conta(Dictionary<string, int> d, string k) { d.TryGetValue(k, out var v); d[k] = v + 1; }
}
