// 25/11/2026 T26 b27 — gerado por b27_escada_topo/montar_topo.py a partir de b26_escada/t26_escada_subida.cs: + regra da VARIANTE
// "TOPO INTEIRO" (só vale quando as caixas carregadas têm o componente IgnorarJogador; sem ele o critério é o do b26, igual).
// 25/11/2026 (T26 b26_escada) — cópia do b21/t26_escada_subida.cs com a MEDIDA DE DISTÂNCIA refeita (esta versão NUNCA rodou no Unity).
// O QUE MUDOU: (1) a distância é a do VOLUME real da cápsula: segmento do eixo (centro ± (altura/2 - raio), valores lidos do
// CharacterController) x cada BoxCollider "T26_ColisorEscada", menos o raio — mínimo ao longo do eixo por busca ternária sobre
// BoxCollider.ClosestPoint (a distância de um ponto a um convexo é convexa ao longo de uma reta); o b21 só olhava 5 pontos do eixo;
// (2) TODA amostra (uma por quadro do editor, em todas as fases, teleportes do teste incluídos e rotulados) vai para
// escada_subida_<modo>_amostras.csv: id;fase;nome da fase;tempo de jogo;pés x;y;z;de lado;distância do eixo à parede;altura dos pés
// em relação à laje;controlador ligado;folga (m);  (3) PASSOU só com folga >= 2 cm (FOLGA_MIN) em todo o trajeto — no b21 bastava
// > 0;  (4) a linha da escada diz ONDE foi o mínimo (fase, posição, controlador ligado ou não) e o mínimo só com o controlador
// LIGADO. As colunas da linha "DADO;" são as mesmas (comparar.py não muda). Saídas em b26_escada/; fotos b26_<modo>_<id>_<fase>.png.
// No uso abaixo, onde está b21/ leia b26_escada/.
// ---- cabeçalho original do b21:
// 24/11/2026 (T26 b21) — PROVA DE SUBIDA DAS ESCADAS DE AGARRAR, COM O PLAY LIGADO (NUNCA RODOU NO UNITY; só compilado a seco).
// Rodar em Play, na cidade, com o jogador no controle (depois de db_modo_livre):
//   sed "s#@ARG@#antes 4027,4086#" t26_escada_subida.cs > _r_escada_subida.cs ; bash tools/rs.sh "/d/Pipa Verse/.../b21/_r_escada_subida.cs" 60
//   ARG = "<modo> <ids separados por vírgula>"   modo = antes | depois (só rótulo: o script é o MESMO)   padrão: antes 4027,4086
//   ARG = "ler" devolve o estado. Volta na hora; o trabalho corre em EditorApplication.update (um passo por quadro do editor).
// COMO ACIONA A SUBIDA (sem inventar API; tudo é o caminho que o jogo já tem):
//   - Jogo.DirTeste (Scripts/Jogo.cs:56, usado em :564) é o gancho de teste do próprio jogo: quando tem valor, o PassoFixo põe
//     intent.dir = DirTeste, e na :573 entrega essa intenção ao EscadaMaoControle.intencao (Scripts/EscadasMao.cs:91).
//   - Teleporta (Jogador.Teleportar, Jogador.cs:1470) para o ponto de engate: Pe + Normal*0,55 m, no chão da escada (EscadasMao.cs:61).
//   - DirTeste = -Normal (andar para a parede): EscadaMaoControle.Update acha a escada com EscadasMao.NoPe (:106) e chama Comecar (:107).
//   - Mantendo -Normal: sobe (:122), no último ciclo entra na saída (:126) e Terminar põe o jogador em pé na laje, topo + 0,02 (:215).
//   - Descida: teleporta para o vão do topo (Pe - Normal*0,40, EscadasMao.cs:43) e DirTeste = +Normal: NoTopo (:108) -> ComecarTopo (:109),
//     entra pelo topo, desce (:123) e no chão Soltar (:125) põe o jogador a chao + 0,02 (:223).
// O QUE MEDE (por escada): engatou; altura inicial; altura máxima; laje esperada; tempo de subida; saiu no topo; desceu ao chão; tempo de
// descida; menor distância entre a cápsula do jogador (5 pontos do eixo, menos o raio) e as caixas "T26_ColisorEscada" a até 3 m do pé
// (BoxCollider.ClosestPoint; > 0 = não encostou). Tempos em tempo de jogo (Time.time). Fotos com ScreenCapture (câmera do jogo; nenhuma
// câmera temporária) no pé, no meio e no topo. NÃO grava cena, save, Assets nem PlayerPrefs; no fim devolve Jogo.DirTeste = null.
// FOTOS (24/11, 2ª versão — a 1ª saiu com o cartão "Clique para jogar" no meio e a câmera colada na cabeça): bloco FotoProva no fim do
// arquivo. Esconde o cartão pelo sinal do próprio jogo (Jogo.revisaoFotos -> HudUI.EsconderInicio, JogoDemo.cs:1363 / HudUI.cs:404), põe a
// câmera DO JOGO em 3ª pessoa parada de lado (CameraRig.primeiraPessoa = false + CameraRig.retrato, CameraRig.cs:26/:106/:110), espera 3
// quadros de jogo, fotografa, espera 2 e devolve tudo. O jogo NÃO pausa e nenhum relógio de medição muda: a subida continua durante a
// foto do meio; as fotos do pé e do topo ficam em fases que não entram em tempo_subida_s/tempo_descida_s (medidos entre o engate e o Ativo
// = false). ESTA PARTE DAS FOTOS NUNCA RODOU NO UNITY (só compilada a seco).
// Saídas (b21/): escada_subida_saida.txt (histórico, acrescenta), escada_subida_<modo>.txt (só a última rodada do modo; linhas "DADO;"
// lidas pelo comparar.py) e escada_subida_estado.txt (última linha começa com "FIM" quando acabou — é o que o rodada_b21.sh espera).
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.IO;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b27_escada_topo/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t26_escadas/";
  const string PARAR = "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA";
  const string NOME_CAIXA = "T26_ColisorEscada";
  /// <summary>Folgas do critério (m): topo ± 10 cm da laje (pedido); chão ± 15 cm (Soltar põe a chao + 0,02).</summary>
  const float FOLGA_TOPO = 0.10f, FOLGA_CHAO = 0.15f;
  /// <summary>Folga mínima (m) exigida entre o volume da cápsula e as caixas, em todo o trajeto.</summary>
  const float FOLGA_MIN = 0.02f;
  /// <summary>b27: pares jogador x caixa conferidos com o controlador ligado; quantos sem Physics.IgnoreCollision; maior sequência de amostras sem.</summary>
  static int paresVistos, paresSemIgnorar, semIgnorarSeguidos, semIgnorarMax;
  /// <summary>b27: variante "topo inteiro" = alguma caixa carregada tem o componente IgnorarJogador (pelo nome: o teste compila sem ele em Assets).</summary>
  static bool Variante() { foreach (var b in caixas) if (b != null && b.GetComponent("IgnorarJogador") != null) return true; return false; }
  static readonly System.Globalization.CultureInfo CI = System.Globalization.CultureInfo.InvariantCulture;
  static string modo = "antes"; static readonly List<int> ids = new List<int>(); static int idx, fase;
  static PipaVerse.Jogador j; static PipaVerse.EscadaMaoControle ctrl; static CharacterController cc; static PipaVerse.EscadaMaoDef e;
  static readonly List<BoxCollider> caixas = new List<BoxCollider>();
  static double tReal, tChaoOk; static float tJogo, tLimite;
  static bool engatou, saiu, engatouTopo, desceu, fotoMeio, chaoOk; static float y0, yMax, yTopo, yFim, tSub, tDesc, dist, distLigado, saidaDesvio; static string nota, distOnde;
  static readonly System.Text.StringBuilder amostras = new System.Text.StringBuilder(); static int nAmostras;
  static string N(float v) => v.ToString("0.000", CI);
  static void Estado(string s) { try { File.AppendAllText(DIR + "escada_subida_estado.txt", $"{System.DateTime.Now:HH:mm:ss} {s}\n"); } catch { } }
  static void Sai(string s) { try { File.AppendAllText(DIR + "escada_subida_saida.txt", s + "\n"); File.AppendAllText(DIR + "escada_subida_" + modo + ".txt", s + "\n"); } catch { } }

  /// <summary>Ponto de entrada do rs.sh.</summary>
  public static string Run() {
    if (ARG == "ler") return File.Exists(DIR + "escada_subida_estado.txt") ? File.ReadAllText(DIR + "escada_subida_estado.txt").Replace("\n", " | ") : "sem estado";
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (File.Exists(PARAR)) return "PARAR_MEMORIA existe: não rodo";
    j = PipaVerse.Jogador.Atual; if (j == null) return "ERRO: sem jogador (entrar na cidade antes)";
    ctrl = j.GetComponent<PipaVerse.EscadaMaoControle>(); cc = j.GetComponent<CharacterController>();
    if (ctrl == null || cc == null) return "ERRO: jogador sem EscadaMaoControle/CharacterController";
    if (ctrl.Ativo) return "ERRO: o jogador já está numa escada";
    var a = ARG.StartsWith("@") ? new string[0] : ARG.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
    modo = a.Length > 0 && (a[0] == "antes" || a[0] == "depois") ? a[0] : "antes";
    ids.Clear(); if (a.Length > 1) foreach (var s in a[1].Split(',')) if (int.TryParse(s, out int v)) ids.Add(v);
    if (ids.Count == 0) { ids.Add(4027); ids.Add(4086); }
    Directory.CreateDirectory(FOTOS);
    File.WriteAllText(DIR + "escada_subida_estado.txt", ""); File.WriteAllText(DIR + "escada_subida_" + modo + ".txt", "");
    File.WriteAllText(DIR + "escada_subida_" + modo + "_amostras.csv", "id;fase;nome_fase;tempo_jogo_s;pes_x;pes_y;pes_z;de_lado_m;eixo_a_parede_m;pes_menos_laje_m;controlador_ligado;folga_m\n");
    Sai($"== {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} SUBIDA modo {modo} escadas {string.Join(",", ids)} | escadas no jogo {PipaVerse.EscadasMao.Todas.Count}");
    Sai("DADO;modo;id;engatou;altura_inicial;altura_maxima;laje_esperada;tempo_subida_s;saiu_no_topo;desceu_ao_chao;tempo_descida_s;menor_distancia_caixas_m;caixas;PASSOU");
    idx = 0; fase = 0; Estado("INICIO " + modo);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"subida '{modo}' iniciada para {string.Join(",", ids)} -> {DIR}escada_subida_{modo}.txt";
  }

  static Vector3 PePonto => e.Pe + e.Normal * 0.55f + Vector3.up * (e.chao + 0.05f);
  static void Fase(int f, float limite) { fase = f; tReal = EditorApplication.timeSinceStartup; tJogo = Time.time; tLimite = limite; Estado($"escada {e?.id} fase {f}"); }
  static double Passou => EditorApplication.timeSinceStartup - tReal;

  /// <summary>Nome da fase do teste para a amostra; "borda" = o eixo já saiu da linha de subida (0,52 m da parede) rumo à laje.</summary>
  static string NomeFase(float parede) {
    switch (fase) {
      case 1: case 2: return "ao pé, parado (depois do teleporte do teste)";
      case 3: return "andando para a parede até engatar";
      case 4: return parede < 0.50f ? "saindo no topo (passando a borda)" : "subindo";
      case 5: case 6: return "em pé na laje";
      case 7: return "no vão do topo (depois do teleporte do teste), andando para a borda";
      case 8: return parede < 0.50f ? "entrando pelo topo (passando a borda)" : "descendo";
      default: return "fase " + fase;
    }
  }
  /// <summary>Folga (m) entre o VOLUME da cápsula do jogador e as caixas: menor distância do segmento do eixo a cada caixa, menos o
  /// raio. +infinito sem caixas. Negativo = a cápsula ocupa volume da caixa. Raio, altura e centro são os do CharacterController.</summary>
  static float Distancia() {
    float m = float.PositiveInfinity; if (caixas.Count == 0) return m;
    var c = j.transform.TransformPoint(cc.center); float meio = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
    Vector3 p0 = c - Vector3.up * meio, p1 = c + Vector3.up * meio;
    foreach (var b in caixas) {
      if (b == null || !b.enabled || !b.gameObject.activeInHierarchy) continue;
      float lo = 0f, hi = 1f;
      for (int i = 0; i < 40; i++) {
        float m1 = lo + (hi - lo) / 3f, m2 = hi - (hi - lo) / 3f; Vector3 q1 = Vector3.Lerp(p0, p1, m1), q2 = Vector3.Lerp(p0, p1, m2);
        if ((b.ClosestPoint(q1) - q1).sqrMagnitude <= (b.ClosestPoint(q2) - q2).sqrMagnitude) hi = m2; else lo = m1;
      }
      var q = Vector3.Lerp(p0, p1, (lo + hi) * 0.5f); float d = (b.ClosestPoint(q) - q).magnitude;
      d = Mathf.Min(d, Mathf.Min((b.ClosestPoint(p0) - p0).magnitude, (b.ClosestPoint(p1) - p1).magnitude)) - cc.radius;
      if (d < m) m = d;
    }
    return m;
  }
  /// <summary>Uma amostra por quadro do editor: altura máxima, folga e a linha do .csv (posição, fase, folga).</summary>
  static void Acompanhar() {
    var p = j.transform.position; if (p.y > yMax) yMax = p.y; float d = Distancia();
    var r = p - e.Pe; r.y = 0f; float parede = Vector3.Dot(r, e.Normal), lado = Vector3.Dot(r, new Vector3(e.nz, 0f, -e.nx)); string nf = NomeFase(parede);
    if (d < dist) { dist = d; distOnde = $"{nf}; pés ({N(p.x)}; {N(p.y)}; {N(p.z)}), eixo a {N(parede)} m da parede, {N(lado)} m de lado, pés a {N(p.y - e.topo)} m da laje; controlador {(cc.enabled ? "LIGADO" : "desligado")}"; }
    if (cc.enabled && d < distLigado) distLigado = d;
    if (cc.enabled && Variante()) {   // b27: o par jogador x caixa tem de estar ignorado sempre que o controlador está ligado
      bool falta = false; foreach (var b in caixas) { if (b == null || !b.enabled || !b.gameObject.activeInHierarchy) continue; paresVistos++; if (!Physics.GetIgnoreCollision(cc, b)) { paresSemIgnorar++; falta = true; } }
      semIgnorarSeguidos = falta ? semIgnorarSeguidos + 1 : 0; if (semIgnorarSeguidos > semIgnorarMax) semIgnorarMax = semIgnorarSeguidos;
    }
    nAmostras++;
    amostras.Append(e.id).Append(';').Append(fase).Append(';').Append(nf).Append(';').Append(N(Time.time)).Append(';').Append(N(p.x)).Append(';').Append(N(p.y)).Append(';').Append(N(p.z)).Append(';')
      .Append(N(lado)).Append(';').Append(N(parede)).Append(';').Append(N(p.y - e.topo)).Append(';').Append(cc.enabled ? "sim" : "nao").Append(';').Append(float.IsInfinity(d) ? "" : N(d)).Append('\n');
  }
  /// <summary>Foto de prova: corpo inteiro do jogador e a escada vistos de lado (quase paralelo à parede), pela câmera do jogo.
  /// Não bloqueia: só pede; FotoProva.Passo() (chamado a cada quadro do editor) tira e restaura. Tenta o outro lado, as diagonais e a
  /// vista de frente (perpendicular à parede) se um Linecast acusar algo entre a câmera e o jogador.</summary>
  static void Foto(string qual) {
    string f = $"b26_{modo}_{e.id}_{qual}.png";
    if (FotoProva.Ocupada) { Sai($"  foto {f} PULADA (a anterior ainda não terminou)"); return; }
    var n = e.Normal; n.y = 0f; n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.forward; var t = Vector3.Cross(Vector3.up, n).normalized;
    var alvo = j.transform.TransformPoint(cc.center); float raio = cc.height * 0.5f + 0.35f;
    string r = FotoProva.Pedir(FOTOS + f, alvo, raio, n * 0.35f + t * 0.94f, 3f, 4f, n * 0.35f - t * 0.94f, n * 0.71f + t * 0.71f, n * 0.71f - t * 0.71f, n);
    Sai($"  foto {f} (jogador y {N(j.transform.position.y)}) {r}");
  }

  static void Tick() {
    try { Passo(); } catch (System.Exception ex) { Fim("ERRO " + ex.GetType().Name + ": " + ex.Message); }
  }

  static void Passo() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    if (File.Exists(PARAR)) { Fim("PARAR_MEMORIA"); return; }
    if (j == null || ctrl == null) { Fim("jogador sumiu"); return; }
    FotoProva.Passo();   // tira/restaura a foto pedida (não pausa o jogo nem os relógios)
    switch (fase) {
      case 0: {   // escolhe a escada e leva o jogador ao pé
        if (FotoProva.Ocupada) return;   // não teleporta com a câmera ainda parada na foto anterior
        if (idx >= ids.Count) { Fim("todas medidas"); return; }
        int id = ids[idx]; e = PipaVerse.EscadasMao.Todas.FirstOrDefault(x => x.id == id);
        engatou = saiu = engatouTopo = desceu = fotoMeio = chaoOk = false; y0 = yMax = yTopo = yFim = float.NaN; tSub = tDesc = float.NaN; dist = distLigado = float.PositiveInfinity; paresVistos = paresSemIgnorar = semIgnorarSeguidos = semIgnorarMax = 0; distOnde = ""; amostras.Length = 0; nAmostras = 0; saidaDesvio = float.NaN; nota = ""; caixas.Clear();
        if (e == null) { Sai($"escada {id}: NÃO EXISTE em Resources/escadas_mao.json"); Sai($"DADO;{modo};{id};nao;;;;;nao;nao;;;0;NAO"); idx++; return; }
        PipaVerse.Jogo.CorrerTeste = false; PipaVerse.Jogo.DirTeste = Vector3.zero;   // parado, sem a tecla de quem estiver no PC
        j.Teleportar(PePonto); Fase(1, 15f); return;
      }
      case 1: {   // espera o setor carregar (chão debaixo do pé) e 1 s parado
        var p = PePonto; bool chao = Physics.Raycast(p + Vector3.up * 1f, Vector3.down, out var h, 2.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
        if (!chao) { j.Teleportar(p); chaoOk = false; if (Passou > tLimite) { nota += " chão não carregou em 15 s;"; Registrar(); } return; }
        if (!chaoOk) { chaoOk = true; tChaoOk = EditorApplication.timeSinceStartup; j.Teleportar(new Vector3(p.x, h.point.y + 0.03f, p.z)); nota += $" chão real {N(h.point.y)} (plano {N(e.chao)});"; return; }
        if (EditorApplication.timeSinceStartup - tChaoOk < 1.0) return;
        foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) {
          if (b.name != NOME_CAIXA) continue; var d = b.bounds.center - e.Pe; d.y = 0f; if (d.magnitude <= 3f) caixas.Add(b);
        }
        y0 = yMax = j.transform.position.y; Acompanhar(); Foto("pe"); Fase(2, 0.6f); return;
      }
      case 2:   // meio segundo para a foto do pé sair; depois "anda para a parede"
        Acompanhar(); if (Passou < tLimite || FotoProva.Ocupada) return;   // fora do tempo medido (a subida conta do engate, fase 4)
        PipaVerse.Jogo.DirTeste = -e.Normal; Fase(3, 4f); return;
      case 3:   // espera engatar (EscadaMaoControle.Ativo)
        Acompanhar();
        if (ctrl.Ativo) { engatou = true; float alt = Mathf.Max(0f, e.topo - e.chao); Fase(4, alt / 0.5f * 0.75f * 1.6f + 15f); return; }
        if (Passou > tLimite) { var r = j.transform.position - PePonto; r.y = 0f; nota += $" não engatou em 4 s (jogador a {N(r.magnitude)} m do ponto de engate, congelado {j.congelado});"; Registrar(); }
        return;
      case 4:   // subindo até Terminar (Ativo volta a false)
        Acompanhar();
        if (!fotoMeio && !FotoProva.Ocupada && j.transform.position.y >= (e.chao + e.topo) * 0.5f) { fotoMeio = true; Foto("meio"); }   // a subida segue durante a foto
        if (!ctrl.Ativo) {
          tSub = Time.time - tJogo; yTopo = j.transform.position.y; saiu = Mathf.Abs(yTopo - (e.topo + 0.02f)) <= FOLGA_TOPO;
          var alvo = e.Pe - e.Normal * 0.40f; var r = j.transform.position - alvo; r.y = 0f; saidaDesvio = r.magnitude;
          PipaVerse.Jogo.DirTeste = Vector3.zero; Fase(5, 0.6f); return;
        }
        if (Passou > tLimite) { nota += $" subida não terminou em {tLimite:0} s (y {N(j.transform.position.y)});"; PipaVerse.Jogo.DirTeste = e.Normal; Fase(9, 30f); }
        return;
      case 5:   // em pé na laje: foto do topo
        Acompanhar(); if (Passou < tLimite || FotoProva.Ocupada) return;   // tSub já foi fechado na fase 4
        Foto("topo"); Fase(6, 0.6f); return;
      case 6:   // vai ao vão do topo e "anda para a borda"
        Acompanhar(); if (Passou < tLimite || FotoProva.Ocupada) return;   // a descida conta do engate pelo topo (fase 8)
        if (!saiu) { nota += $" não ficou na laje (y {N(yTopo)}, esperado {N(e.topo + 0.02f)}): descida não testada;"; Registrar(); return; }
        j.Teleportar(e.Pe - e.Normal * 0.40f + Vector3.up * (e.topo + 0.02f)); PipaVerse.Jogo.DirTeste = e.Normal; Fase(7, 4f); return;
      case 7:   // espera engatar pelo topo
        Acompanhar();
        if (ctrl.Ativo) { engatouTopo = true; float alt = Mathf.Max(0f, e.topo - e.chao); Fase(8, alt / 0.5f * 0.75f * 1.6f + 20f); return; }
        if (Passou > tLimite) { nota += " não engatou pelo topo em 4 s (jogador ficou na laje);"; Registrar(); }
        return;
      case 8:   // descendo até Soltar
        Acompanhar();
        if (!ctrl.Ativo) { tDesc = Time.time - tJogo; yFim = j.transform.position.y; desceu = Mathf.Abs(yFim - e.chao) <= FOLGA_CHAO; Registrar(); return; }
        if (Passou > tLimite) { nota += $" descida não terminou em {tLimite:0} s (y {N(j.transform.position.y)});"; Fase(9, 30f); }
        return;
      case 9:   // resgate: manda descer até soltar, para não deixar o jogador preso na escada
        if (!ctrl.Ativo || Passou > tLimite) { if (ctrl.Ativo) nota += " JOGADOR FICOU PRESO NA ESCADA (sair do Play resolve);"; Registrar(); }
        return;
    }
  }

  static void Registrar() {
    PipaVerse.Jogo.DirTeste = Vector3.zero;
    bool vr = Variante();
    // b26: exige 2 cm de folga do volume da cápsula em todo o trajeto.  b27 (variante topo inteiro, caixas com IgnorarJogador): folga
    // negativa SÓ com o controlador desligado e SÓ com o par jogador x caixa em IgnoreCollision; com o controlador LIGADO, 2 cm.
    // 1 ou 2 amostras seguidas sem o par (o quadro em que o controlador liga, antes do LateUpdate do componente) não reprovam; 3 ou mais, sim.
    bool tocou = caixas.Count > 0 && (vr ? (distLigado < FOLGA_MIN || paresVistos == 0 || semIgnorarMax >= 3) : dist < FOLGA_MIN);
    if (vr) nota += $" VARIANTE TOPO INTEIRO (caixas com IgnorarJogador): folga negativa aceita só com o controlador desligado; pares jogador x caixa conferidos com o controlador ligado {paresVistos}, sem IgnoreCollision {paresSemIgnorar} (maior sequência {semIgnorarMax} amostras; reprova com 3 ou mais ou sem nenhum par conferido); com o controlador LIGADO exigido >= {N(FOLGA_MIN)};";
    try { File.AppendAllText(DIR + "escada_subida_" + modo + "_amostras.csv", amostras.ToString()); } catch { }
    if (caixas.Count > 0) nota += $" FOLGA mínima {N(dist)} m (exigido >= {N(FOLGA_MIN)}) em: {distOnde}; mínima com o controlador LIGADO {(float.IsInfinity(distLigado) ? "sem amostra" : N(distLigado) + " m")}; {nAmostras} amostras; cápsula raio {N(cc.radius)}, altura {N(cc.height)}, centro y {N(cc.center.y)};";
    else nota += $" {nAmostras} amostras; cápsula raio {N(cc.radius)}, altura {N(cc.height)}, centro y {N(cc.center.y)};";
    bool passou = engatou && saiu && desceu && !tocou && (modo == "antes" || caixas.Count > 0);
    if (modo == "depois" && caixas.Count == 0) nota += " NENHUMA caixa T26_ColisorEscada carregada perto do pé: sem prova de que não empurra;";
    if (modo == "antes" && caixas.Count > 0) nota += " ATENÇÃO: há caixas no modo antes (a referência não é sem colisor);";
    string sn(bool b) => b ? "sim" : "nao"; string d = caixas.Count == 0 ? "" : N(dist);
    Sai($"escada {e.id} ({e.predio}): engatou {sn(engatou)} | altura inicial {N(y0)} | máxima {N(yMax)} | laje esperada {N(e.topo)} | subida {N(tSub)} s | saiu no topo {sn(saiu)} (y {N(yTopo)}, a {N(saidaDesvio)} m do vão) | engatou pelo topo {sn(engatouTopo)} | desceu ao chão {sn(desceu)} (y {N(yFim)}, chão {N(e.chao)}) | descida {N(tDesc)} s | caixas {caixas.Count}, menor folga do volume da cápsula {(d == "" ? "sem caixas" : d + " m")} | {(passou ? "PASSOU" : "NÃO PASSOU")} |{nota}");
    Sai($"DADO;{modo};{e.id};{sn(engatou)};{N(y0)};{N(yMax)};{N(e.topo)};{N(tSub)};{sn(saiu)};{sn(desceu)};{N(tDesc)};{d};{caixas.Count};{(passou ? "SIM" : "NAO")}");
    idx++; fase = 0;
  }

  static void Fim(string porque) {
    EditorApplication.update -= Tick;
    try { FotoProva.Restaurar(); } catch { }
    try { PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; } catch { }
    Sai($"== fim {System.DateTime.Now:HH:mm:ss}: {porque} ({idx} de {ids.Count} escadas registradas)");
    Estado("FIM " + porque);
  }

  // ===================================================================================================================================
  // BLOCO COPIÁVEL — FotoProva: foto limpa em Play pela CÂMERA DO JOGO (nenhuma câmera temporária, nenhuma RenderTexture, nada em Assets).
  // Copie esta classe inteira para dentro do "public static class Script" de outro teste do rs.sh. Uso:
  //     FotoProva.Passo();                                   // em TODO quadro do EditorApplication.update do teste
  //     if (!FotoProva.Ocupada) log = FotoProva.Pedir(arquivoPng, pontoX, raioR, direcaoD [, distMin, distMax, alternativas...]);
  //     FotoProva.Restaurar();                               // no fim/erro do teste (devolve a câmera se sobrou foto pendente)
  // "Enquadrar o ponto X com raio R olhando da direção D": a câmera fica em X + D̂ × dist, mirando X; dist = a que faz a esfera de raio R
  // caber na tela (campo de visão vertical e horizontal), limitada a [distMin, distMax] quando > 0. D pode ter componente vertical.
  // Um Linecast (Tri.MascaraCamera) de X até a câmera confere a visão; tapada, tenta as alternativas na ordem; todas tapadas, usa a de
  // maior vão livre encurtada até antes do obstáculo e escreve "TAPADA" no texto devolvido.
  // O que mexe no jogo (e devolve em Restaurar):
  //   - Jogo.revisaoFotos = true  -> JogoDemo.cs:1363 põe HudUI.EsconderInicio -> HudUI.cs:404 desliga o cartão "Clique para jogar"
  //     (EsconderInicio direto não serve: o Jogo o reescreve todo quadro na :1363). O resto da HUD continua na tela.
  //   - CameraRig.primeiraPessoa = false -> Jogo.cs:481 volta a mostrar o corpo inteiro (em 1ª pessoa só há braços).
  //   - CameraRig.retrato = (X, D horizontal, dist) -> CameraRig.cs:110-117: câmera parada, sem ombro, sem assistência e SEM a colisão
  //     que cola a câmera na cabeça junto de parede (CameraRig.cs:165-175).
  //   - RenderPipelineManager.beginCameraRendering (mesmo recurso do tools/ue/rs/t26_teste.cs:29): acerta a pose exata (D com vertical,
  //     tremor de câmera) só na hora de desenhar a câmera do jogo.
  // Espera QUADROS_ANTES quadros de jogo, chama ScreenCapture.CaptureScreenshot, segura QUADROS_DEPOIS e restaura. Não pausa o jogo.
  // ===================================================================================================================================
  static class FotoProva {
    const int QUADROS_ANTES = 3, QUADROS_DEPOIS = 2; const double TEMPO_MAXIMO = 6.0;
    const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    static PipaVerse.Jogo jogo; static PipaVerse.CameraRig rig; static System.Reflection.FieldInfo fRevisao;
    static bool ativa, capturada, primeiraAntes, revisaoAntes; static (Vector3 alvo, Vector3 frente, float dist)? retratoAntes, retratoFoto;
    static int quadroPedido, quadroCaptura; static double tPedido; static string arquivo; static Vector3 camPos, camAlvo;
    /// <summary>true enquanto a câmera está presa numa foto (não peça outra nem teleporte o jogador).</summary>
    public static bool Ocupada => ativa;
    /// <summary>Preenchido quando a foto termina: "gravada" ou o motivo de não ter saído.</summary>
    public static string Resultado = "";
    static System.Reflection.FieldInfo Campo(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BF); if (f != null) return f; } return null; }
    static string M(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Pede a foto. Devolve um texto para o log (lado escolhido, distância, se ficou tapada, como a câmera estava antes).</summary>
    public static string Pedir(string arquivoPng, Vector3 ponto, float raio, Vector3 direcao, float distMin = 0f, float distMax = 0f, params Vector3[] alternativas) {
      if (ativa) return "[foto NÃO pedida: outra em andamento]";
      if (!EditorApplication.isPlaying) return "[foto NÃO pedida: fora do Play]";
      jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "[foto NÃO pedida: sem Jogo na cena]";
      rig = Campo(jogo, "rig")?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null || rig.camera == null) return "[foto NÃO pedida: Jogo sem CameraRig]";
      fRevisao = Campo(jogo, "revisaoFotos");
      float meioV = rig.camera.fieldOfView * 0.5f * Mathf.Deg2Rad, meioH = Mathf.Atan(Mathf.Tan(meioV) * rig.camera.aspect);
      float dist = Mathf.Max(raio, 0.05f) / Mathf.Sin(Mathf.Min(meioV, meioH)) * 1.08f;
      if (distMin > 0f) dist = Mathf.Max(dist, distMin);
      if (distMax > 0f) dist = Mathf.Min(dist, distMax);
      var lista = new List<Vector3> { direcao }; if (alternativas != null) lista.AddRange(alternativas);
      int escolhida = -1, melhor = -1; float livre = -1f;
      for (int i = 0; i < lista.Count; i++) {
        if (lista[i].sqrMagnitude < 1e-6f) continue;
        var d = lista[i].normalized;
        if (!Physics.Linecast(ponto + d * 0.05f, ponto + d * dist, out var h, PipaVerse.Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) { escolhida = i; break; }
        if (h.distance > livre) { livre = h.distance; melhor = i; }
      }
      if (escolhida < 0 && melhor < 0) return "[foto NÃO pedida: nenhuma direção válida]";
      bool tapada = escolhida < 0; int k = tapada ? melhor : escolhida; var dn = lista[k].normalized;
      float distFoto = tapada ? Mathf.Max(0.3f, livre + 0.05f - 0.20f) : dist;
      camAlvo = ponto; camPos = ponto + dn * distFoto;
      var plano = new Vector3(dn.x, 0f, dn.z); if (plano.sqrMagnitude < 1e-6f) plano = Vector3.forward;
      float antes = (rig.camera.transform.position - ponto).magnitude;
      primeiraAntes = rig.primeiraPessoa; retratoAntes = rig.retrato; revisaoAntes = fRevisao != null && (bool)fRevisao.GetValue(jogo);
      retratoFoto = (ponto, plano.normalized, distFoto);
      arquivo = arquivoPng; capturada = false; ativa = true; Resultado = ""; quadroPedido = Time.frameCount; tPedido = EditorApplication.timeSinceStartup;
      Manter();
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesRender;
      string visao = tapada ? " — TAPADA: todas as direções tinham obstáculo, câmera encurtada" : ", visão livre (Linecast)";
      string cartao = fRevisao == null ? "; SEM o campo Jogo.revisaoFotos: o cartão pode aparecer" : "";
      return $"[câmera do jogo em 3ª pessoa: direção {k + 1} de {lista.Count}, a {M(distFoto)} m do ponto{visao}; antes da foto: 1ª pessoa {(primeiraAntes ? "sim" : "não")}, câmera a {M(antes)} m do ponto{cartao}]";
    }

    static void Manter() {
      rig.primeiraPessoa = false; rig.retrato = retratoFoto;
      if (fRevisao != null) fRevisao.SetValue(jogo, true);
    }

    static void AntesRender(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) {
      if (!ativa || rig == null || cam != rig.camera) return;
      cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(camAlvo - camPos, Vector3.up));
    }

    /// <summary>Chamar em todo quadro do editor: mantém a câmera, fotografa depois de QUADROS_ANTES e restaura depois de QUADROS_DEPOIS.</summary>
    public static void Passo() {
      if (!ativa) return;
      if (!EditorApplication.isPlaying || jogo == null || rig == null) { Resultado = "NÃO gravada: saiu do Play/Jogo sumiu"; Restaurar(); return; }
      Manter();
      if (!capturada) {
        if (Time.frameCount - quadroPedido >= QUADROS_ANTES) { ScreenCapture.CaptureScreenshot(arquivo); capturada = true; quadroCaptura = Time.frameCount; }
        else if (EditorApplication.timeSinceStartup - tPedido > TEMPO_MAXIMO) { Resultado = "NÃO gravada: o jogo não avançou 3 quadros em 6 s (pausado?)"; Restaurar(); }
      }
      else if (Time.frameCount - quadroCaptura >= QUADROS_DEPOIS || EditorApplication.timeSinceStartup - tPedido > TEMPO_MAXIMO) { Resultado = "gravada"; Restaurar(); }
    }

    /// <summary>Devolve a câmera, o modo de câmera e o cartão ao que eram. Pode chamar a qualquer hora (sem foto pendente não faz nada).</summary>
    public static void Restaurar() {
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender;
      if (!ativa) return;
      ativa = false;
      if (rig != null) { rig.primeiraPessoa = primeiraAntes; rig.retrato = retratoAntes; }
      if (fRevisao != null && jogo != null) fRevisao.SetValue(jogo, revisaoAntes);
    }
  }
}
