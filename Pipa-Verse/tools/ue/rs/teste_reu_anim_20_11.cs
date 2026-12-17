// 11/11/2026 (agente 2A-reu-codigo): teste em MODO DE EDIÇÃO da física do réu (ReuTeste.ReuFisica) contra os cabos REAIS de
// Resources/obstaculos_pipa.bytes (os mesmos em que a pipa enrosca) e o cenário da cena aberta (Physics). Não grava nada na cena.
// Para cada vão de cabo: nó da pipa no meio do vão, jogador no chão a 8/14/20/25 m (perpendicular ao cabo, com linha de visão),
// mão baixa (pose atual, 1,0 m do chão), réu completo (pegar → girar → arremessar → voo → enroscar → puxar / recolher).
// Mede: acertos por distância, motivo dos erros, tempos, folga mínima pedra×corpo, pedra×chão no giro, pedra×fio, pedra/linha
// dentro do chão. ARG = quantos vãos (padrão 30). Saída: tools/reu/teste_edicao_anim.txt
using UnityEngine; using UnityEditor; using PipaVerse; using System.IO; using System.Text; using System.Collections.Generic; using System.Linq;
using System;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/reu/teste_edicao_anim.txt";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var argv = "20:11".Split(':'); int nVaos = int.TryParse(argv[0], out var a0) ? a0 : 30;
    var cfg = CarregarNovo();
    if (argv.Length > 1 && float.TryParse(argv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var vmax)) cfg.velocidadeMax = vmax;
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var sb = new StringBuilder();
    sb.AppendLine($"teste do réu em modo de edição — {System.DateTime.Now} — cena {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
    // ---- cabos reais
    var cabos = new List<Vector3[]>(); var postes = new List<Vector3>();
    bool campo = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ReeloCity"; GameObject chao = null;
    sb.AppendLine(campo ? "CAMPO ABERTO: a ReeloCity não está aberta — chão temporário na base dos postes, sem prédios" : "cena ReeloCity");
    using (var r = new BinaryReader(File.OpenRead("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes"))) {
      if (System.Text.Encoding.ASCII.GetString(r.ReadBytes(5)) != "PVOB1") return "obstaculos_pipa.bytes: formato desconhecido";
      int np = r.ReadInt32(); for (int i = 0; i < np; i++) { float px = r.ReadSingle(), pz = r.ReadSingle(), y0 = r.ReadSingle(); r.ReadSingle(); r.ReadSingle(); postes.Add(new Vector3(px, y0, pz)); }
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
      if (campo) {
        if (chao != null) UnityEngine.Object.DestroyImmediate(chao);
        float gy = float.MaxValue, gd = float.MaxValue; foreach (var q in postes) { float dd = (new Vector2(q.x - P.x, q.z - P.z)).sqrMagnitude; if (dd < gd) { gd = dd; gy = q.y; } }
        chao = new GameObject("_reu_chao_tmp"); chao.hideFlags = HideFlags.HideAndDontSave; var bc = chao.AddComponent<BoxCollider>(); bc.size = new Vector3(160f, 0.2f, 160f);
        chao.transform.position = new Vector3(P.x, gy - 0.1f, P.z); Physics.SyncTransforms();
      }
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
        { var cp = JsonUtility.FromJson<ReuTeste.ConfigReu>(JsonUtility.ToJson(cfg)); cp.dispersaoBase = cp.dispersaoPorMetro = 0f; var pv = new ReuTeste.ReuFisica(cp, 0);
          if (pv.Planejar(mao, pes, P, P, P - Vector3.up * 3.5f, out _) && pv.FioNoCaminho(mao)) { fioCaminho[di]++; continue; } }   // o jogo mostra "Tem fio no caminho" e não joga
        for (int s = 0; s < 2; s++) {
          var f = new ReuTeste.ReuFisica(cfg, 1000 * ci + 10 * di + s);
          total[di]++;
          if (!f.Planejar(mao, pes, P, P, P - Vector3.up * 3.5f, out var mot)) { foraAlcance[di]++; Conta(motivos, "não jogou: " + mot); continue; }
          maxVel = Mathf.Max(maxVel, f.Lancamento.magnitude);
          f.MaoEsquerda = maoEsq; f.Comecar(mao, pes);
          float t = 0f, tContato = -1f; bool registrou = ci == 0 || ex.Length == 0;
          var fases = new StringBuilder(); var fa = ReuTeste.FaseReu.Nenhuma;
          while (f.Ativo && t < 20f) {
            f.Passo(1f / 60f, mao, pes); t += 1f / 60f;
            if (f.Fase != fa) { fa = f.Fase; fases.Append($"{fa}@{t:F2} "); if (fa == ReuTeste.FaseReu.Enroscou && f.Contato.HasValue) { tContato = t; maxContatoNo = f.NoAlvo ? Mathf.Max(maxContatoNo, Vector3.Distance(f.Contato.Value, P)) : maxContatoNo; } }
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
    if (chao != null) UnityEngine.Object.DestroyImmediate(chao);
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
  static ReuTeste.ConfigReu CarregarNovo() { var c = new ReuTeste.ConfigReu(); JsonUtility.FromJsonOverwrite(File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/reu/unity/Resources/reu_config.json"), c); return c; }
  static void Conta(Dictionary<string, int> d, string k) { d.TryGetValue(k, out var v); d[k] = v + 1; }
}


namespace ReuTeste
{
    using PipaVerse;
    /// <summary>
    /// 11/11/2026 (Eduardo: "quando a pipa estiver enroscada ao olhar pra ela 'jogar réu' e surge uma linha do bolso do jogador com uma
    /// pedra na ponta e rodando no ar em direção à pipa e consegue resgatá-la de volta do fio"): as fases do réu. Os nomes são os
    /// combinados com a animação do corpo (tools/reu/RECADOS.md): cada fase pode tocar um clipe (<see cref="ConfigReu.Clipe"/>).
    /// </summary>
    public enum FaseReu { Nenhuma, Pegar, Girar, Arremessar, Voo, Enroscou, Puxar, Recolher }

    /// <summary>
    /// 11/11/2026: números do réu (nada solto no código). Valores padrão aqui; o jogo lê por cima <c>Resources/reu_config.json</c>
    /// (os mesmos nomes de campo), onde se ajusta alcance, mira, tempos e física sem mexer no código.
    /// </summary>
    [Serializable]
    public class ConfigReu
    {
        [Header("Mira (olhar para a pipa)")]
        /// <summary>Distância horizontal máxima (m) do jogador até o nó da pipa presa.</summary>
        public float alcance = 25f;
        /// <summary>Distância mínima (m): mais perto que isso vale o "E resgatar a pipa" do pé do poste.</summary>
        public float alcanceMin = 3f;
        /// <summary>Ângulo máximo (graus) entre o centro da câmera e a pipa (ou o nó dela no fio).</summary>
        public float anguloMira = 9f;
        /// <summary>Raio (m) em volta do raio da câmera em que se procura o fio para onde o jogador está mirando.</summary>
        public float raioMiraFio = 1.5f;

        [Header("Linha e pedra")]
        /// <summary>Linha que sai do bolso (m).</summary>
        public float comprimentoLinha = 32f;
        /// <summary>Distância (m) entre os nós da linha simulada (curva suave: segmentos curtos).</summary>
        public float segmento = 0.2f;
        /// <summary>Raio da linha (m): algodão de ~1,2 mm.</summary>
        public float raioLinha = 0.0005f;
        /// <summary>Massa da linha (kg por metro).</summary>
        public float massaLinhaMetro = 0.0004f;
        /// <summary>Arrasto do ar na linha (1/s).</summary>
        public float arrastoLinha = 1.2f;
        /// <summary>Raio médio da pedra (m).</summary>
        public float raioPedra = 0.015f;
        /// <summary>Massa da pedra (kg).</summary>
        public float massaPedra = 0.04f;
        /// <summary>Coeficiente de arrasto da pedra (esfera irregular).</summary>
        public float cdPedra = 0.5f;
        /// <summary>Quique da pedra no chão/parede/fio (0 = para, 1 = volta inteira).</summary>
        public float restituicao = 0.3f;
        /// <summary>Atrito da pedra ao bater (fração da velocidade tangente que fica).</summary>
        public float atrito = 0.6f;
        /// <summary>Iterações das restrições da linha por passo.</summary>
        public int iteracoes = 10;
        /// <summary>Passo da simulação (s).</summary>
        public float passo = 1f / 120f;

        [Header("Giro e arremesso")]
        /// <summary>Linha entre a mão e a pedra girando (m); encolhe se a mão estiver baixa (pedra ≥ folgaChao do chão).</summary>
        public float raioGiro = 0.40f;
        /// <summary>O plano do giro fica este tanto (m) para fora da mão (lado direito, longe do corpo).</summary>
        public float afastamentoGiro = 0.035f;
        /// <summary>Folga mínima (m) da pedra ao chão girando.</summary>
        public float folgaChao = 0.15f;
        /// <summary>Voltas por segundo do giro (animação aprovada reu_girar: 2 voltas em 0,8 s = 2,5 voltas/s).</summary>
        public float voltasGiro = 2.5f;
        /// <summary>Quantos laços do reu_girar antes de arremessar (cada um = tempoGiro, 2 voltas: a pedra volta ao mesmo ponto).</summary>
        public int lacosGiro = 2;
        /// <summary>Onde a pedra sai, em graus a partir do ponto mais baixo do círculo, subindo pela frente (reu_arremessar: 78°).</summary>
        public float anguloSoltarAnim = 78f;
        /// <summary>Velocidade máxima de lançamento (m/s); acima disso a pipa está longe demais.</summary>
        public float velocidadeMax = 22f;
        /// <summary>Graus acima do ângulo de menor velocidade (o réu sai em arco e desce por cima do fio).</summary>
        public float anguloExtra = 4f;
        /// <summary>A pedra mira este tanto (m) acima do fio...</summary>
        public float alturaPorCima = 1.2f;
        /// <summary>...e este tanto (m) depois dele (cai do outro lado e a linha deita no fio).</summary>
        public float alemDoFio = 1.0f;
        /// <summary>Erro da mira (desvio-padrão, m) = base + porMetro × distância.</summary>
        public float dispersaoBase = 0.3f, dispersaoPorMetro = 0.035f;

        [Header("Tempos das fases (s) — animação aprovada do 2B (11/11/2026, 30 q/s)")]
        /// <summary>reu_pegar: 60 q.</summary>
        public float tempoPegar = 2.0f;
        /// <summary>reu_pegar: a mão esquerda tira a meada do bolso esquerdo até aqui (q20); depois a direita segura a linha.</summary>
        public float pegarMaoDireita = 0.667f;
        /// <summary>reu_pegar: até pegarSoltaLinha (q44) a pedra pende 5 cm abaixo da pinça; até pegarArranque (q50) a direita solta a linha até o raio do giro.</summary>
        public float pegarSoltaLinha = 1.467f, pegarArranque = 1.667f;
        /// <summary>Linha entre a pinça e a pedra logo que a direita pega (m).</summary>
        public float linhaCurta = 0.05f;
        /// <summary>reu_girar: um laço = 24 q (2 voltas).</summary>
        public float tempoGiro = 0.8f;
        /// <summary>reu_arremessar: 54 q (o clipe inteiro; o voo continua pela física).</summary>
        public float tempoArremesso = 1.8f;
        /// <summary>reu_arremessar: a pedra sai da mão no q7.</summary>
        public float soltarNoTempo = 0.233f;
        /// <summary>reu_arremessar: a meada cai da mão esquerda no chão no q45.</summary>
        public float meadaCaiNoTempo = 1.5f;
        /// <summary>Raio da meada (m): Ø 6,8 cm.</summary>
        public float raioMeada = 0.034f;
        public float tempoEnroscou = 0.4f;
        /// <summary>Tempo máximo da pedra no ar sem enroscar (s).</summary>
        public float tempoMaxVoo = 4f;
        /// <summary>Depois de bater no chão/parede sem enroscar, espera isto (s) e recolhe.</summary>
        public float esperaDepoisDeCair = 0.6f;

        [Header("Enroscar e puxar")]
        /// <summary>O enrosco vale se a linha deitar no fio a até isto (m) do nó da pipa.</summary>
        public float toleranciaNo = 2.5f;
        /// <summary>Nos postes passam vários fios juntos: o enrosco num fio do mesmo feixe (até isto de altura do nó, m) também puxa a pipa.</summary>
        public float toleranciaAltura = 1.5f;
        /// <summary>Velocidade (m/s) com que o enrosco escorrega pelo fio até o nó da pipa.</summary>
        public float velocidadeDeslizar = 1.6f;
        /// <summary>Velocidade (m/s) com que o jogador puxa a pipa.</summary>
        public float velocidadePuxar = 3.2f;
        /// <summary>Velocidade (m/s) de recolher a linha quando erra.</summary>
        public float velocidadeRecolher = 7f;
        /// <summary>A pipa chegou (m da mão).</summary>
        public float distanciaPegar = 1.4f;
        /// <summary>Linha (m) da pipa pendurada abaixo do nó enquanto vem puxada.</summary>
        public float cordaPuxando = 0.6f;
        /// <summary>O nó travado atrás de alguma coisa por isto (s): a pipa solta e cai perto, o jogador pega.</summary>
        public float tempoTravado = 1.5f;
        /// <summary>O jogador saiu (m) de onde jogou: o réu é cancelado.</summary>
        public float distanciaCancelar = 2.5f;

        [Header("Corpo (sólido)")]
        public float raioCorpo = 0.22f, alturaCorpo = 1.75f;

        [Header("Inventário")]
        /// <summary>A pipa do jogador tirada do fio com o réu volta rasgada? (a do pé do poste volta rasgada)</summary>
        public bool resgatadaRasga = false;
        /// <summary>Nível da pipa de NPC achada no fio (quem pega fica).</summary>
        public int nivelPipaAchada = 1;

        [Header("Animação (clipes aprovados do 2B; vazio = fica na pose atual)")]
        public string ossoMao = "RightHand";
        /// <summary>
        /// Pontos da linha do 2B (animação aprovada), no EIXO DO UNITY, como vetor no REPOUSO do personagem, a partir do osso da mão:
        /// ponto = mao.position + (mao.rotation · repouso⁻¹) · v (repouso = rotação de ligação do osso no espaço da raiz do Genies,
        /// a mesma do PoseCalculadaGenies). Pinça (girar/arremessar), canal da mão fechada (puxar) e meada na mão esquerda.
        /// </summary>
        public Vector3 pincaDireita = new Vector3(0.06699f, -0.09786f, 0.05030f);
        public Vector3 canalDireita = new Vector3(0.06083f, -0.05774f, 0.01971f);
        public Vector3 canalEsquerda = new Vector3(-0.06081f, -0.05780f, 0.01972f);
        public Vector3 meadaEsquerda = new Vector3(-0.06390f, -0.05959f, 0.02014f);
        /// <summary>Eixo do canal da mão esquerda (repouso, eixo do Unity): a meada fica com o X nele.</summary>
        public Vector3 eixoCanalEsquerda = new Vector3(-0.0554f, -0.1369f, -0.9890f);
        /// <summary>Poses calculadas aprovadas (Resources/pose_reu_*.json, PoseCalculadaGenies). Voo/Enroscou = continua o reu_arremessar;
        /// Recolher = o laço do puxar. Vazio = fica na pose atual.</summary>
        public string clipePegar = "pose_reu_pegar", clipeGirar = "pose_reu_girar", clipeArremessar = "pose_reu_arremessar", clipeVoo = "", clipeEnroscou = "", clipePuxar = "pose_reu_puxar", clipeRecolher = "pose_reu_puxar";
        /// <summary>Quadros por segundo das poses (30).</summary>
        public float fpsPose = 30f;

        [Header("Visual")]
        public Color corLinha = new Color(0.82f, 0.78f, 0.68f, 0.95f);
        /// <summary>Largura mínima da linha na tela (px), como a linha da pipa (Pipa.LinhaPx).</summary>
        public float linhaPx = 1.2f;

        /// <summary>Clipe da fase (vazio = nenhum).</summary>
        public string Clipe(FaseReu f)
        {
            switch (f)
            {
                case FaseReu.Pegar: return clipePegar;
                case FaseReu.Girar: return clipeGirar;
                case FaseReu.Arremessar: return clipeArremessar;
                case FaseReu.Voo: return clipeVoo;
                case FaseReu.Enroscou: return clipeEnroscou;
                case FaseReu.Puxar: return clipePuxar;
                case FaseReu.Recolher: return clipeRecolher;
                default: return "";
            }
        }

        /// <summary>Os padrões acima com o que estiver em Resources/reu_config.json por cima.</summary>
        public static ConfigReu Carregar()
        {
            var c = new ConfigReu();
            var ta = Resources.Load<TextAsset>("reu_config");
            if (ta != null)
            {
                try { JsonUtility.FromJsonOverwrite(ta.text, c); }
                catch (Exception e) { Debug.LogWarning("[Réu] reu_config.json inválido, usando os padrões: " + e.Message); }
                Resources.UnloadAsset(ta);
            }
            return c;
        }
    }

    /// <summary>
    /// 11/11/2026: a física do réu, sem MonoBehaviour (roda igual no jogo e no teste em modo de edição).
    /// Linha = corrente de nós (Verlet, segmentos de <see cref="ConfigReu.segmento"/>) presa na mão (nó 0), com a pedra no último nó
    /// (massa própria, arrasto do ar); a linha só resiste a esticar (corda) e cada nó fica no máximo a i·segmento da mão (sem
    /// esticar além do comprimento). Nada atravessa nada: pedra e nós batem no cenário (Physics, MascaraCenario), no corpo do
    /// jogador (cápsula) e nos postes/fios de verdade (<see cref="ObstaculosPipa"/>, os mesmos em que a pipa enroscou).
    /// Enrosca quando a linha deita POR CIMA de um fio (ou cruza a linha da pipa pendurada): perto do nó da pipa = acertou.
    /// </summary>
    public class ReuFisica
    {
        const float G = 9.81f, DENSIDADE_AR = 1.2f;
        public readonly ConfigReu cfg;
        /// <summary>Quantidade de nós (0 = mão, N−1 = pedra).</summary>
        public readonly int N;
        /// <summary>Posições dos nós agora.</summary>
        public readonly Vector3[] nos;
        readonly Vector3[] velho, antes;
        readonly float[] invMassa;
        readonly System.Random rnd;

        public FaseReu Fase { get; private set; }
        public float TempoNaFase { get; private set; }
        /// <summary>Linha fora da mão (m).</summary>
        public float Comprimento { get; private set; }
        public Vector3 Pedra => nos[N - 1];
        public Vector3 VelPedra => (nos[N - 1] - velho[N - 1]) / cfg.passo;
        /// <summary>Onde a linha do réu está deitada por cima do fio (ou cruzando a linha da pipa); nulo = solta.</summary>
        public Vector3? Contato { get; private set; }
        /// <summary>O enrosco é no fio da pipa (perto do nó) ou na linha dela.</summary>
        public bool NoAlvo { get; private set; }
        /// <summary>Nó da pipa (no fio). No <see cref="FaseReu.Puxar"/>, depois que o enrosco chega nele, vem junto com a linha.</summary>
        public Vector3 NoPipa { get; private set; }
        /// <summary>Ponta de baixo da linha da pipa pendurada (a pipa): quem chama atualiza todo quadro.</summary>
        public Vector3 PontaPipa { get; set; }
        /// <summary>O nó da pipa já saiu do fio e vem puxado.</summary>
        public bool PuxandoPipa { get; private set; }
        /// <summary>Terminou com a pipa na mão.</summary>
        public bool Acertou { get; private set; }
        /// <summary>Acertou, mas o nó travou no caminho e a pipa caiu perto (o jogador pega).</summary>
        public bool Caiu { get; private set; }
        /// <summary>Por que errou (vazio = não errou).</summary>
        public string MotivoErro { get; private set; } = "";
        /// <summary>Lançamento planejado (m/s) e ponto mirado.</summary>
        public Vector3 Lancamento { get; private set; }
        public Vector3 Alvo { get; private set; }
        public Vector3 Frente => frente;
        public Vector3 Direita => direita;
        public event Action<FaseReu> AoMudarFase;

        // medições (o teste lê)
        public float MinPedraCorpo = float.PositiveInfinity, MinPedraChaoGiro = float.PositiveInfinity, MinPedraFio = float.PositiveInfinity;
        public int BatidasPedraFio, BatidasPedraCenario, NosBloqueadosCenario;

        Vector3 frente = Vector3.forward, direita = Vector3.right, maoAgora, pesAgora, pesInicio;
        float raioGiro, angulo, omega, anguloSoltar, anguloInicioLaco, acumulado, tempoBatida = -1f, tempoTravadoAcum, restoAposContato, restoMao;
        int noContato = -1;
        Vector3 soltaEm;
        bool linhaCorrendo;
        float tempoDesdeArremesso;
        bool soltou;

        public ReuFisica(ConfigReu cfg, int semente)
        {
            this.cfg = cfg;
            N = Mathf.Max(8, Mathf.CeilToInt(cfg.comprimentoLinha / Mathf.Max(0.05f, cfg.segmento)) + 1);
            nos = new Vector3[N]; velho = new Vector3[N]; antes = new Vector3[N]; invMassa = new float[N];
            float mNo = Mathf.Max(1e-6f, cfg.massaLinhaMetro * cfg.segmento);
            for (int i = 1; i < N - 1; i++) invMassa[i] = 1f / mNo;
            invMassa[0] = 0f; invMassa[N - 1] = 1f / Mathf.Max(0.01f, cfg.massaPedra);
            rnd = new System.Random(semente);
        }

        float Gauss()
        {
            double u1 = 1.0 - rnd.NextDouble(), u2 = rnd.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        void MudarFase(FaseReu f)
        {
            Fase = f; TempoNaFase = 0f;
            AoMudarFase?.Invoke(f);
        }

        /// <summary>
        /// Calcula o arremesso: mira em <paramref name="mira"/> (o ponto do fio para onde o jogador olha, perto do nó
        /// <paramref name="noPipa"/>), com o erro de mira sorteado. Falso = longe demais (velocidade acima do máximo) ou sem jeito.
        /// </summary>
        public bool Planejar(Vector3 mao, Vector3 pes, Vector3 noPipa, Vector3 mira, Vector3 pontaPipa, out string motivo)
        {
            motivo = "";
            NoPipa = noPipa; PontaPipa = pontaPipa;
            var dh = mira - mao; dh.y = 0f;
            if (dh.sqrMagnitude < 0.25f) { motivo = "A pipa está bem em cima de você."; return false; }
            frente = dh.normalized; direita = Vector3.Cross(Vector3.up, frente).normalized;
            float dist = dh.magnitude;
            float sigma = cfg.dispersaoBase + cfg.dispersaoPorMetro * dist;
            var alvo = mira + Vector3.up * cfg.alturaPorCima + frente * cfg.alemDoFio;
            alvo += new Vector3(Gauss(), Gauss() * 0.7f, Gauss()) * sigma;
            Alvo = alvo;
            raioGiro = RaioGiro(mao, pes);
            // a pedra sai onde a animação solta: anguloSoltarAnim a partir do ponto mais baixo (à frente, um pouco abaixo da pinça)
            anguloSoltar = (cfg.anguloSoltarAnim - 90f) * Mathf.Deg2Rad;
            omega = 2f * Mathf.PI * cfg.voltasGiro;
            anguloInicioLaco = anguloSoltar - omega * cfg.soltarNoTempo;   // onde a pedra está no começo de cada laço do reu_girar
            var centro = mao + direita * cfg.afastamentoGiro;
            var de = centro + raioGiro * (Mathf.Cos(anguloSoltar) * frente + Mathf.Sin(anguloSoltar) * Vector3.up);
            if (!Balistica(de, alvo, out var v)) { motivo = "Longe demais para o réu."; return false; }
            Lancamento = v; soltaEm = de;
            return true;
        }

        /// <summary>
        /// Depois do <see cref="Planejar"/>: tem outro fio embaixo do arco da pedra, entre a mão e o fio da pipa? A linha do réu
        /// deitaria nele antes (como na rua de verdade). Leque de retas da mão até cada ponto do arco (até o fio da pipa); fio
        /// fora do feixe da pipa = no caminho.
        /// </summary>
        public bool FioNoCaminho(Vector3 mao)
        {
            var v = Lancamento; var p = soltaEm; float k = KArrasto, h = 1f / 120f;
            var dh = Alvo - mao; dh.y = 0f; float dAlvo = dh.magnitude;
            for (int i = 0; i < 1200; i++)
            {
                p += v * h; v += (Vector3.down * G - k * v.magnitude * v) * h;
                var r = p - mao; r.y = 0f;
                if (r.magnitude > dAlvo || p.y < mao.y - 2f) break;
                if (i % 4 != 0) continue;
                if (ObstaculosPipa.Toca(mao, p, 0.05f, out var c, out var e) && Mathf.Abs(e.y) < 0.7f && !NoFeixeDaPipa(c)) return true;
            }
            return false;
        }

        float RaioGiro(Vector3 mao, Vector3 pes) =>
            Mathf.Clamp(Mathf.Min(cfg.raioGiro, mao.y - pes.y - cfg.raioPedra - cfg.folgaChao), 0.3f, cfg.raioGiro);

        /// <summary>Velocidade de lançamento de <paramref name="de"/> para passar por <paramref name="para"/> (arco + arrasto da pedra).</summary>
        bool Balistica(Vector3 de, Vector3 para, out Vector3 v)
        {
            v = Vector3.zero;
            var d = para - de; float y = d.y; d.y = 0f; float x = d.magnitude;
            if (x < 0.3f) return false;
            var f = d / x;
            float aMin = Mathf.Atan((y + Mathf.Sqrt(x * x + y * y)) / x);
            float alfa = Mathf.Min(aMin + cfg.anguloExtra * Mathf.Deg2Rad, 75f * Mathf.Deg2Rad);
            float den = 2f * Mathf.Cos(alfa) * Mathf.Cos(alfa) * (x * Mathf.Tan(alfa) - y);
            if (den <= 1e-4f) return false;
            float vel = Mathf.Sqrt(G * x * x / den);
            var dir = Mathf.Cos(alfa) * f + Mathf.Sin(alfa) * Vector3.up;
            // arrasto: corrige a velocidade (secante) para a altura em x bater
            float v0 = vel, e0 = AlturaEm(dir * v0, x) - y;
            float v1 = vel * 1.05f, e1 = AlturaEm(dir * v1, x) - y;
            for (int k = 0; k < 8 && Mathf.Abs(e1) > 0.01f; k++)
            {
                if (Mathf.Abs(e1 - e0) < 1e-5f) break;
                float v2 = v1 - e1 * (v1 - v0) / (e1 - e0);
                v0 = v1; e0 = e1; v1 = Mathf.Clamp(v2, 1f, cfg.velocidadeMax * 2f); e1 = AlturaEm(dir * v1, x) - y;
            }
            if (v1 > cfg.velocidadeMax || float.IsNaN(v1)) return false;
            v = dir * v1;
            return true;
        }

        float KArrasto => 0.5f * DENSIDADE_AR * cfg.cdPedra * Mathf.PI * cfg.raioPedra * cfg.raioPedra / Mathf.Max(0.01f, cfg.massaPedra);

        /// <summary>Altura (relativa ao lançamento) quando a pedra chega à distância horizontal x.</summary>
        float AlturaEm(Vector3 v, float x)
        {
            float k = KArrasto, h = 1f / 240f; Vector3 p = Vector3.zero;
            for (int i = 0; i < 2400; i++)
            {
                var pn = p + v * h;
                v += (Vector3.down * G - k * v.magnitude * v) * h;
                float r0 = new Vector2(p.x, p.z).magnitude, r1 = new Vector2(pn.x, pn.z).magnitude;
                if (r1 >= x) { float t = (x - r0) / Mathf.Max(1e-6f, r1 - r0); return Mathf.Lerp(p.y, pn.y, t); }
                p = pn;
                if (p.y < -60f) break;
            }
            return -999f;
        }

        /// <summary>Começa: a mão vai ao bolso e tira a linha com a pedra (fase Pegar).</summary>
        public void Comecar(Vector3 mao, Vector3 pes)
        {
            maoAgora = mao; pesAgora = pes; pesInicio = pes;
            Acertou = Caiu = PuxandoPipa = NoAlvo = soltou = false; MotivoErro = ""; Contato = null; noContato = -1;
            tempoBatida = -1f; tempoTravadoAcum = 0f; acumulado = 0f;
            var bolso = Bolso();
            for (int i = 0; i < N; i++) nos[i] = velho[i] = antes[i] = Vector3.Lerp(mao, bolso, i / (float)(N - 1));
            Comprimento = Vector3.Distance(mao, bolso);
            angulo = -Mathf.PI * 0.5f; omega = 2f * Mathf.PI * cfg.voltasGiro;
            MudarFase(FaseReu.Pegar);
        }

        /// <summary>Mão esquerda (onde fica a meada): quem chama atualiza todo quadro (zero = ainda no bolso).</summary>
        public Vector3 MaoEsquerda { get; set; }
        /// <summary>Bolso esquerdo da bermuda, por fora da cápsula do corpo (de onde a mão esquerda tira a meada).</summary>
        public Vector3 Bolso() => pesAgora + Vector3.up * 0.95f - direita * (cfg.raioCorpo + cfg.raioPedra + 0.01f) + frente * 0.03f;
        /// <summary>Tempo (s) dentro do reu_arremessar: o clipe continua tocando no voo e no enrosco depois da pedra sair no q7.</summary>
        public float TempoNoArremesso => Fase == FaseReu.Arremessar ? TempoNaFase : cfg.soltarNoTempo + tempoDesdeArremesso;
        /// <summary>A linha já aparece (antes do q20 do reu_pegar ela está toda enrolada na meada).</summary>
        public bool LinhaVisivel => !(Fase == FaseReu.Pegar && TempoNaFase < cfg.pegarMaoDireita);
        /// <summary>A meada ainda está na mão esquerda (cai no q45 do reu_arremessar, que continua tocando no voo).</summary>
        public bool MeadaNaMao => Fase == FaseReu.Pegar || Fase == FaseReu.Girar || (Fase == FaseReu.Arremessar && TempoNaFase < cfg.meadaCaiNoTempo)
                                  || (Fase == FaseReu.Voo && cfg.soltarNoTempo + tempoDesdeArremesso < cfg.meadaCaiNoTempo);

        /// <summary>Errou/desistiu: recolhe a linha.</summary>
        public void Cancelar(string motivo)
        {
            if (Fase == FaseReu.Nenhuma || Fase == FaseReu.Recolher) return;
            if (string.IsNullOrEmpty(MotivoErro)) MotivoErro = motivo;
            if (Fase == FaseReu.Pegar || Fase == FaseReu.Girar || Fase == FaseReu.Arremessar) { MudarFase(FaseReu.Nenhuma); return; }
            Comprimento = SomaLinha();
            Contato = null; noContato = -1; PuxandoPipa = false;
            MudarFase(FaseReu.Recolher);
        }

        /// <summary>Some na hora (teleporte, a pipa sumiu).</summary>
        public void Abortar() { if (Fase != FaseReu.Nenhuma) { if (string.IsNullOrEmpty(MotivoErro)) MotivoErro = "cancelado"; MudarFase(FaseReu.Nenhuma); } }

        /// <summary>Avança <paramref name="dt"/> s com a mão e os pés do jogador onde estão agora.</summary>
        public void Passo(float dt, Vector3 mao, Vector3 pes)
        {
            if (Fase == FaseReu.Nenhuma) return;
            acumulado += Mathf.Min(dt, 0.1f);
            var mao0 = maoAgora; var pes0 = pesAgora;
            int n = 0, total = Mathf.FloorToInt(acumulado / cfg.passo);
            while (acumulado >= cfg.passo && n < 16 && Fase != FaseReu.Nenhuma)
            {
                acumulado -= cfg.passo; n++;
                float t = n / (float)Mathf.Max(1, total);
                maoAgora = Vector3.Lerp(mao0, mao, t); pesAgora = Vector3.Lerp(pes0, pes, t);
                Sub(cfg.passo);
            }
            if (n >= 16) acumulado = 0f;
            maoAgora = mao; pesAgora = pes;
        }

        void Sub(float h)
        {
            TempoNaFase += h;
            if (soltou) tempoDesdeArremesso += h;
            switch (Fase)
            {
                case FaseReu.Pegar: SubPegar(); break;
                case FaseReu.Girar:
                case FaseReu.Arremessar: SubGirar(h); break;
                default: SubLivre(h); break;
            }
        }

        // ------------------------------------------------------------ mão no bolso, giro e soltar (cinemático)
        void SubPegar()
        {
            float t = TempoNaFase;
            raioGiro = RaioGiro(maoAgora, pesAgora);
            var centro = maoAgora + direita * cfg.afastamentoGiro;
            Vector3 pedra;
            if (t < cfg.pegarMaoDireita)
            {
                // q0–20: a mão esquerda tira a meada (com a pedra) do bolso esquerdo; a linha está enrolada nela
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (cfg.pegarMaoDireita * 0.85f)));
                var meada = MaoEsquerda == Vector3.zero ? Bolso() : MaoEsquerda;
                pedra = Vector3.Lerp(Bolso(), meada - Vector3.up * (cfg.raioMeada + cfg.raioPedra), u);
            }
            else if (t < cfg.pegarSoltaLinha) pedra = maoAgora - Vector3.up * (cfg.linhaCurta + cfg.raioPedra);   // q20–44: pende 5 cm abaixo da pinça
            else if (t < cfg.pegarArranque)
            {
                // q44–50: a direita solta a linha até o raio do giro (a pedra desce para baixo do centro do círculo)
                float u = Mathf.SmoothStep(0f, 1f, (t - cfg.pegarSoltaLinha) / Mathf.Max(0.01f, cfg.pegarArranque - cfg.pegarSoltaLinha));
                pedra = Vector3.Lerp(maoAgora - Vector3.up * (cfg.linhaCurta + cfg.raioPedra), centro - Vector3.up * raioGiro, u);
            }
            else
            {
                // q50–60: arranque — sobe pela frente até o ponto do começo do laço, chegando com a velocidade do giro
                // (posição cúbica no ângulo: começa parada, termina em omega)
                float dur = Mathf.Max(0.05f, cfg.tempoPegar - cfg.pegarArranque);
                float u = Mathf.Clamp01((t - cfg.pegarArranque) / dur);
                float a0 = -Mathf.PI * 0.5f, L = AnguloInicioLacoAcima(a0) - a0, w1 = omega * dur;
                angulo = a0 + (3f * L - w1) * u * u + (w1 - 2f * L) * u * u * u;
                pedra = centro + raioGiro * (Mathf.Cos(angulo) * frente + Mathf.Sin(angulo) * Vector3.up);
            }
            Reta(maoAgora, pedra, Vector3.zero, 0f);
            Comprimento = Vector3.Distance(maoAgora, pedra);
            if (t >= cfg.pegarMaoDireita) MedirCorpo(pedra, false);   // antes disso a pedra está na meada, dentro da mão esquerda
            if (t >= cfg.tempoPegar) { angulo = AnguloInicioLacoAcima(-Mathf.PI * 0.5f); MudarFase(FaseReu.Girar); }
        }

        /// <summary>O ângulo do começo do laço logo acima de <paramref name="a"/> (mesma posição, volta seguinte).</summary>
        float AnguloInicioLacoAcima(float a)
        {
            float tau = 2f * Mathf.PI, x = anguloInicioLaco;
            while (x <= a) x += tau;
            while (x - tau > a) x -= tau;
            return x;
        }

        void SubGirar(float h)
        {
            raioGiro = RaioGiro(maoAgora, pesAgora);
            angulo += omega * h;   // ritmo fixo da animação (2,5 voltas/s)
            var centro = maoAgora + direita * cfg.afastamentoGiro;
            var pedra = centro + raioGiro * (Mathf.Cos(angulo) * frente + Mathf.Sin(angulo) * Vector3.up);
            var vel = omega * raioGiro * (-Mathf.Sin(angulo) * frente + Mathf.Cos(angulo) * Vector3.up);
            Reta(maoAgora, pedra, vel, h);
            Comprimento = Vector3.Distance(maoAgora, pedra);
            MedirCorpo(pedra, true);
            if (Fase == FaseReu.Girar && TempoNaFase >= cfg.tempoGiro * Mathf.Max(1, cfg.lacosGiro) - 1e-4f) { MudarFase(FaseReu.Arremessar); return; }
            if (Fase == FaseReu.Arremessar && TempoNaFase >= cfg.soltarNoTempo - 1e-4f)
            {
                // q7 do reu_arremessar: a pedra sai no ponto da animação com a velocidade do arremesso; a linha vem junto
                var c = centro + raioGiro * (Mathf.Cos(anguloSoltar) * frente + Mathf.Sin(anguloSoltar) * Vector3.up);
                // a mão da animação não está onde estava parada no planejamento: refaz a conta do ponto real de soltar (mesmo alvo sorteado)
                if (Balistica(c, Alvo, out var v2)) { Lancamento = v2; soltaEm = c; }
                Reta(maoAgora, c, Lancamento, h);
                Comprimento = Vector3.Distance(maoAgora, c);
                soltou = true; tempoDesdeArremesso = 0f;
                MudarFase(FaseReu.Voo);
            }
        }

        /// <summary>Linha reta da mão até a pedra, girando junto (velocidade proporcional à distância da mão).</summary>
        void Reta(Vector3 mao, Vector3 pedra, Vector3 velPedra, float h)
        {
            for (int i = 0; i < N; i++)
            {
                float s = i / (float)(N - 1);
                nos[i] = Vector3.Lerp(mao, pedra, s);
                velho[i] = nos[i] - velPedra * (s * h);
                antes[i] = nos[i];
            }
        }

        // ------------------------------------------------------------ pedra e linha soltas (voo, enrosco, puxar, recolher)
        void SubLivre(float h)
        {
            var g = Vector3.down * G * h * h;
            float amort = Mathf.Exp(-cfg.arrastoLinha * h);
            float k = KArrasto;
            Array.Copy(nos, antes, N);
            // 1) Verlet
            for (int i = 1; i < N; i++)
            {
                if (i == noContato) continue;
                var x = nos[i]; var v = x - velho[i];
                if (i == N - 1)
                {
                    var vel = v / h;
                    nos[i] = x + v + g - k * vel.magnitude * vel * (h * h);
                }
                else nos[i] = x + v * amort + g;
                velho[i] = x;
            }
            nos[0] = maoAgora;
            // 2) comprimento e pontos presos
            if (Fase == FaseReu.Voo && Contato == null)
                Comprimento = Mathf.Min(cfg.comprimentoLinha, Mathf.Max(Comprimento, Vector3.Distance(maoAgora, nos[N - 1]) * 1.03f));
            else if (Fase == FaseReu.Recolher)
                Comprimento = Mathf.Max(0.05f, Comprimento - cfg.velocidadeRecolher * h);
            if (Fase == FaseReu.Puxar) Puxar(h);
            float resto = Comprimento / (N - 1);
            linhaCorrendo = Fase == FaseReu.Voo && Contato == null && Comprimento < cfg.comprimentoLinha - 0.01f;
            if (noContato > 0 && Contato.HasValue) { nos[noContato] = Contato.Value; velho[noContato] = Contato.Value; }
            // 3) restrições: corda (só não estica) + nenhum nó além do comprimento da mão / do enrosco
            for (int it = 0; it < cfg.iteracoes; it++)
            {
                bool ida = (it & 1) == 0;
                for (int q = 0; q < N - 1; q++)
                {
                    int i = ida ? q : N - 2 - q;
                    float r = noContato > 0 ? (i >= noContato ? restoAposContato : restoMao) : resto;
                    Corda(i, i + 1, r);
                }
                Ancorar(resto);
            }
            // 4) sólidos: cenário, corpo, postes e fios
            Colidir(h);
            // 5) enrosco no fio / na linha da pipa (só antes de enroscar)
            if (Fase == FaseReu.Voo && Contato == null) ProcurarEnrosco();
            // 6) fim das fases
            switch (Fase)
            {
                case FaseReu.Voo:
                    if (Contato.HasValue) MudarFase(FaseReu.Enroscou);
                    else if (TempoNaFase > cfg.tempoMaxVoo) Cancelar("a pedra não pegou no fio");
                    else if (tempoBatida >= 0f && TempoNaFase - tempoBatida > cfg.esperaDepoisDeCair) Cancelar("a pedra caiu sem enroscar");
                    break;
                case FaseReu.Enroscou:
                    if (TempoNaFase >= cfg.tempoEnroscou)
                    {
                        if (NoAlvo) MudarFase(FaseReu.Puxar);
                        else Cancelar("enroscou no fio errado");
                    }
                    break;
                case FaseReu.Recolher:
                    if (Comprimento <= 0.3f || (Pedra - maoAgora).sqrMagnitude < 0.35f * 0.35f) MudarFase(FaseReu.Nenhuma);
                    break;
            }
        }

        void Corda(int a, int b, float resto)
        {
            float wa = invMassa[a], wb = invMassa[b];
            if (a == noContato) wa = 0f; if (b == noContato) wb = 0f;
            // no voo a linha sai solta da mão (corre sem segurar a pedra) até acabar o comprimento: a pedra puxa a linha, a linha não freia a pedra
            if (b == N - 1 && linhaCorrendo) wb = 0f;
            float w = wa + wb; if (w <= 0f) return;
            var d = nos[b] - nos[a]; float L = d.magnitude;
            if (L <= resto || L < 1e-7f) return;
            var c = d * ((L - resto) / (L * w));
            nos[a] += c * wa; nos[b] -= c * wb;
        }

        /// <summary>Nenhum nó mais longe da mão (ou do enrosco) do que a linha entre eles: a linha não estica.</summary>
        void Ancorar(float resto)
        {
            int ate = noContato > 0 ? noContato : N;
            float rm = noContato > 0 ? restoMao : resto;
            for (int i = 1; i < ate; i++) Limitar(i, maoAgora, i * rm);
            if (noContato > 0 && Contato.HasValue)
                for (int i = noContato + 1; i < N; i++) Limitar(i, Contato.Value, (i - noContato) * restoAposContato);
        }

        void Limitar(int i, Vector3 de, float max)
        {
            var d = nos[i] - de; float L = d.magnitude;
            if (L > max && L > 1e-7f) nos[i] = de + d * (max / L);
        }

        void Colidir(float h)
        {
            int mascara = Tri.MascaraCenario;
            // pedra: cenário (esfera varrida), fios e postes (cápsulas de ObstaculosPipa), corpo
            int p = N - 1;
            var de = antes[p]; var para = nos[p]; var mov = para - de; float L = mov.magnitude;
            if (L > 1e-6f && Physics.SphereCast(de, cfg.raioPedra, mov / L, out var hit, L, mascara, QueryTriggerInteraction.Ignore))
            {
                var pos = de + mov / L * Mathf.Max(0f, hit.distance - 0.002f);
                Quicar(p, pos, hit.normal, h);
                BatidasPedraCenario++;
                if (tempoBatida < 0f) tempoBatida = TempoNaFase;
            }
            if (ObstaculosPipa.Toca(antes[p], nos[p], cfg.raioPedra, out var pf, out var eixo))
            {
                var r = antes[p] - pf; r -= eixo * Vector3.Dot(r, eixo);
                var nrm = r.sqrMagnitude > 1e-8f ? r.normalized : Vector3.up;
                // onde a pedra está agora em relação ao fio (o ponto mais perto do eixo do fio)
                if (ObstaculosPipa.Toca(nos[p], nos[p] + Vector3.up * 1e-4f, cfg.raioPedra, out var pf2, out var eixo2))
                {
                    var r2 = nos[p] - pf2; r2 -= eixo2 * Vector3.Dot(r2, eixo2);
                    if (r2.sqrMagnitude > 1e-8f) { nrm = r2.normalized; pf = pf2; eixo = eixo2; }
                }
                if (Fase == FaseReu.Recolher && Mathf.Abs(eixo.y) < 0.7f)
                {
                    // recolhendo do outro lado do fio: a pedra sobe por cima dele (não atravessa)
                    var cima = (Vector3.up - eixo * eixo.y).normalized;
                    nos[p] = pf + cima * (ObstaculosPipa.RAIO_FIO + cfg.raioPedra + 0.005f);
                    velho[p] = nos[p];
                }
                else
                {
                    float raioPoste = Mathf.Abs(eixo.y) > 0.7f ? Mathf.Max(ObstaculosPipa.RAIO_FIO, (antes[p] - pf - eixo * Vector3.Dot(antes[p] - pf, eixo)).magnitude - cfg.raioPedra) : ObstaculosPipa.RAIO_FIO;
                    Quicar(p, pf + eixo * Vector3.Dot(nos[p] - pf, eixo) + nrm * (raioPoste + cfg.raioPedra + 0.002f), nrm, h);
                }
                BatidasPedraFio++;
            }
            // garantia: se ainda assim a pedra ficou dentro de algo (raio começou encostado), sobe para a superfície
            if (Physics.CheckSphere(nos[p], cfg.raioPedra * 0.8f, mascara, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(nos[p] + Vector3.up * 0.5f, Vector3.down, out var hs, 0.5f + cfg.raioPedra, mascara, QueryTriggerInteraction.Ignore))
            {
                nos[p] = hs.point + Vector3.up * (cfg.raioPedra + 0.001f);
                velho[p] = nos[p];
            }
            MedirFio(nos[p]);
            Corpo(p, cfg.raioPedra);
            // linha: cenário (raio do passo) e corpo
            for (int i = 1; i < N - 1; i++)
            {
                if (i == noContato) continue;
                var a = antes[i]; var b = nos[i]; var m = b - a;
                if (m.sqrMagnitude > 1e-6f && Physics.Linecast(a, b, out var hl, mascara, QueryTriggerInteraction.Ignore))
                {
                    nos[i] = hl.point + hl.normal * (cfg.raioLinha + 0.002f);
                    velho[i] = nos[i];   // atrito: deita onde bateu
                    NosBloqueadosCenario++;
                }
                // garantia: nó que ficou abaixo da superfície (começou encostado) sobe para cima dela
                if (Physics.Raycast(nos[i] + Vector3.up * 0.06f, Vector3.down, out var hb, 0.06f, mascara, QueryTriggerInteraction.Ignore))
                {
                    nos[i] = hb.point + hb.normal * (cfg.raioLinha + 0.002f);
                    velho[i] = nos[i];
                }
                if (i > 2) Corpo(i, cfg.raioLinha);
            }
        }

        void Quicar(int i, Vector3 pos, Vector3 normal, float h)
        {
            var v = (nos[i] - velho[i]) / h;
            float vn = Vector3.Dot(v, normal);
            var vt = v - normal * vn;
            var nova = vt * cfg.atrito - normal * (vn < 0f ? vn * cfg.restituicao : -vn);
            nos[i] = pos;
            velho[i] = pos - nova * h;
        }

        /// <summary>Cápsula do corpo do jogador: empurra o ponto para fora.</summary>
        void Corpo(int i, float raio)
        {
            var a = pesAgora + Vector3.up * cfg.raioCorpo; var b = pesAgora + Vector3.up * (cfg.alturaCorpo - cfg.raioCorpo);
            var x = nos[i];
            float t = Mathf.Clamp01(Vector3.Dot(x - a, b - a) / (b - a).sqrMagnitude);
            var c = Vector3.Lerp(a, b, t); var d = x - c; float L = d.magnitude, min = cfg.raioCorpo + raio;
            if (L < min)
            {
                var dir = L > 1e-5f ? d / L : direita;
                nos[i] = c + dir * min;
                velho[i] = nos[i];
                L = min;
            }
            if (i == N - 1) MinPedraCorpo = Mathf.Min(MinPedraCorpo, L - min);
        }

        void MedirCorpo(Vector3 pedra, bool girando)
        {
            var a = pesAgora + Vector3.up * cfg.raioCorpo; var b = pesAgora + Vector3.up * (cfg.alturaCorpo - cfg.raioCorpo);
            float t = Mathf.Clamp01(Vector3.Dot(pedra - a, b - a) / (b - a).sqrMagnitude);
            MinPedraCorpo = Mathf.Min(MinPedraCorpo, Vector3.Distance(pedra, Vector3.Lerp(a, b, t)) - cfg.raioCorpo - cfg.raioPedra);
            if (girando) MinPedraChaoGiro = Mathf.Min(MinPedraChaoGiro, pedra.y - cfg.raioPedra - pesAgora.y);
        }

        /// <summary>Menor folga da pedra a um fio/poste (para provar que não entrou).</summary>
        void MedirFio(Vector3 pedra)
        {
            if (ObstaculosPipa.Toca(pedra, pedra + Vector3.up * 1e-3f, cfg.raioPedra + 0.05f, out var pf, out var eixo))
            {
                var r = pedra - pf; r -= eixo * Vector3.Dot(r, eixo);
                if (Mathf.Abs(eixo.y) < 0.7f) MinPedraFio = Mathf.Min(MinPedraFio, r.magnitude - ObstaculosPipa.RAIO_FIO - cfg.raioPedra);
            }
        }

        void ProcurarEnrosco()
        {
            // a linha da pipa pendurada (do nó até a pipa)
            if ((PontaPipa - NoPipa).sqrMagnitude > 0.04f && CruzaLinhaPipa(out int ip, out var pk))
            {
                Enroscar(ip, pk, true);
                return;
            }
            if (!ObstaculosPipa.VarreLinha(antes, nos, N, cfg.raioLinha, out var ponto, out var eixo, out int t)) return;
            bool poste = Mathf.Abs(eixo.y) > 0.7f;
            float yAntes = Mathf.Max(antes[t].y, antes[t + 1].y);
            if (poste || yAntes < ponto.y)
            {
                // poste, ou o fio por baixo da linha: a linha bate e não passa (volta para onde estava)
                nos[t] = velho[t] = antes[t]; nos[t + 1] = velho[t + 1] = antes[t + 1];
                return;
            }
            Enroscar((ponto - nos[t]).sqrMagnitude < (ponto - nos[t + 1]).sqrMagnitude ? t : t + 1,
                     ponto + Vector3.up * (ObstaculosPipa.RAIO_FIO + cfg.raioLinha), NoFeixeDaPipa(ponto));
        }

        /// <summary>O ponto do fio está perto do nó da pipa (ao longo do vão) e no mesmo feixe de fios do poste?</summary>
        bool NoFeixeDaPipa(Vector3 ponto)
        {
            var d = ponto - NoPipa; float dy = Mathf.Abs(d.y); d.y = 0f;
            return d.magnitude <= cfg.toleranciaNo && dy <= cfg.toleranciaAltura;
        }

        void Enroscar(int no, Vector3 onde, bool noAlvo)
        {
            no = Mathf.Clamp(no, 1, N - 2);
            noContato = no; Contato = onde; NoAlvo = noAlvo;
            nos[no] = velho[no] = onde;
            // do enrosco até a pedra fica a linha que já estava solta desse lado
            float lado = 0f; for (int i = no; i < N - 1; i++) lado += Vector3.Distance(nos[i], nos[i + 1]);
            restoAposContato = Mathf.Max(lado, Vector3.Distance(onde, nos[N - 1])) / (N - 1 - no);
            // do lado da mão: a linha que já estava solta até o fio (barriga), nunca menos que a reta
            float mao = 0f; for (int i = 0; i < no; i++) mao += Vector3.Distance(nos[i], nos[i + 1]);
            restoMao = Mathf.Max(mao, Vector3.Distance(maoAgora, onde)) / no;
            Comprimento = restoMao * no + restoAposContato * (N - 1 - no);
        }

        /// <summary>A linha do réu cruzou a linha da pipa pendurada (nó → pipa) neste passo?</summary>
        bool CruzaLinhaPipa(out int no, out Vector3 ponto)
        {
            no = -1; ponto = default;
            Vector3 A = NoPipa, B = PontaPipa;
            float r = cfg.raioLinha + 0.003f;
            for (int i = 1; i + 1 < N; i++)
            {
                Vector3 p0 = antes[i], p1 = antes[i + 1], q0 = nos[i], q1 = nos[i + 1];
                ObstaculosPipa.PontosMaisPerto(q0, q1, A, B, out var pa, out var pb, out _);
                bool toca = (pa - pb).sqrMagnitude <= r * r;
                float u = 0f;
                if (!toca && ((p0 - q0).sqrMagnitude + (p1 - q1).sqrMagnitude > 1e-8f))
                    toca = SegTri(A, B, p0, p1, q1, out u) || SegTri(A, B, p0, q1, q0, out u);
                else u = Vector3.Distance(A, pb) / Mathf.Max(1e-5f, Vector3.Distance(A, B));
                if (!toca) continue;
                no = i; ponto = Vector3.Lerp(A, B, u);
                return true;
            }
            return false;
        }

        static bool SegTri(Vector3 a, Vector3 b, Vector3 v0, Vector3 v1, Vector3 v2, out float u)
        {
            u = 0f;
            var d = b - a; var e1 = v1 - v0; var e2 = v2 - v0;
            var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-9f) return false;
            float inv = 1f / det; var s = a - v0;
            float bu = Vector3.Dot(s, p) * inv; if (bu < 0f || bu > 1f) return false;
            var q = Vector3.Cross(s, e1);
            float bv = Vector3.Dot(d, q) * inv; if (bv < 0f || bu + bv > 1f) return false;
            u = Vector3.Dot(e2, q) * inv;
            return u >= 0f && u <= 1f;
        }

        /// <summary>
        /// Puxando: o enrosco escorrega pelo fio até o nó da pipa; aí o nó sai do fio e vem com a linha até a mão (sem atravessar
        /// o cenário; travado por <see cref="ConfigReu.tempoTravado"/> s = a pipa solta e cai perto).
        /// </summary>
        void Puxar(float h)
        {
            if (!Contato.HasValue) return;
            var c = Contato.Value;
            if (!PuxandoPipa)
            {
                c = Vector3.MoveTowards(c, NoPipa, cfg.velocidadeDeslizar * h);
                if ((c - NoPipa).sqrMagnitude < 0.05f * 0.05f) { c = NoPipa; PuxandoPipa = true; }
            }
            else
            {
                var alvo = maoAgora + frente * 0.35f;
                var nc = Vector3.MoveTowards(c, alvo, cfg.velocidadePuxar * h);
                var m = nc - c;
                if (m.sqrMagnitude > 1e-10f && Physics.SphereCast(c, 0.05f, m.normalized, out _, m.magnitude, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                {
                    tempoTravadoAcum += h;
                    if (tempoTravadoAcum >= cfg.tempoTravado) { Acertou = true; Caiu = true; MudarFase(FaseReu.Nenhuma); return; }
                }
                else { c = nc; tempoTravadoAcum = 0f; }
                NoPipa = c;
                if ((c - maoAgora).sqrMagnitude <= cfg.distanciaPegar * cfg.distanciaPegar) { Acertou = true; Contato = c; MudarFase(FaseReu.Nenhuma); return; }
            }
            Contato = c;
            // do lado da mão a linha vem esticada (o jogador puxa)
            float dm = Vector3.Distance(maoAgora, c);
            for (int i = 0; i <= noContato; i++)
            {
                nos[i] = Vector3.Lerp(maoAgora, c, i / (float)noContato);
                velho[i] = nos[i];
            }
            restoMao = dm / noContato;
            Comprimento = dm + restoAposContato * (N - 1 - noContato);
        }

        /// <summary>Linha de verdade entre os nós agora (m).</summary>
        float SomaLinha()
        {
            float s = 0f;
            for (int i = 0; i + 1 < N; i++) s += Vector3.Distance(nos[i], nos[i + 1]);
            return Mathf.Min(s, cfg.comprimentoLinha);
        }

        /// <summary>A pedra está girando/indo (o jogador está ocupado com o réu).</summary>
        public bool Ativo => Fase != FaseReu.Nenhuma;
        /// <summary>A linha já saiu da mão (soltou o arremesso).</summary>
        public bool Soltou => soltou;
        /// <summary>Pés de onde jogou (o jogo cancela se o jogador sair dali).</summary>
        public Vector3 PesInicio => pesInicio;
    }
}
