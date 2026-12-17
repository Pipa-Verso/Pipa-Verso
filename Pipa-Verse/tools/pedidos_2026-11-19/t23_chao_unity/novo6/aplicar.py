# -*- coding: utf-8 -*-
r"""
24/11/2026 (T23 novo6): SÓ O TESTE tools/ue/rs/t23_chao_diag.cs — nenhum arquivo do jogo. Aplica POR CIMA do novo5 já aplicado
(CorpoLuta.cs 4e9849b4…, ReacaoNpc.cs d422fc56…, t23_chao_diag.cs 81842360…; fora disso NÃO grava). Serve para a rodada r19 fechar
a dúvida dos 8,1 mm do chute 1 da r18 (ver DIAGNOSTICO.txt e PROVA.txt nesta pasta).

O QUE O TESTE PASSA A FAZER
  1. Quadro gravado com DUAS casas (q10,07 em vez de q10,1) nas amostras e na linha ">>> ACERTOU".
  2. CÂMERA LENTA NO CONTATO: de q8,5 a q11 de cada chute/pisão o timeScale vai de 0,12 para 0,02 e volta a 0,12 (na parada do
     impacto do jogo — hit-stop — fica em 0,12 para não gastar relógio). O teste amostra todo quadro de jogo do trecho e conta
     amostras × quadros de jogo. Não muda o golpe: o passo (CorpoLuta.PassoNoChao) é calculado quando o golpe COMEÇA (Golpes.Comecar),
     antes de q8,5; a pose é função do tempo do golpe; timeScale só muda quantos quadros de jogo cabem em cada quadro da animação.
     O 0,12 do 1º clique (novo5) continua igual.
  3. SEQUÊNCIA (7 golpes): chute, chute, chute (repetição do chute 1: cada um clicado fora da fila, depois do fim do anterior, com o
     morador deitado) e depois chute → pisão → chute → pisão como hoje (1 fora da fila, 2 da fila, 1 fora da fila).
     Para o jogo dar chute de novo em vez de alternar com o pisão, o teste zera Golpes.idxChao (campo privado, por reflexão) antes
     dos cliques 2, 3 e 4. É a única coisa do jogo em que o teste mexe a mais; não muda passo, margem nem medida.
     Nos golpes 1–3 o teste NÃO força o "caminho 2" (que troca o mapa preparado pelo jogo por um montado pelo teste): os três
     chutes repetidos usam o mapa que o jogo preparou. Do golpe 4 em diante o caminho 2 forçado é medido como antes.
     Golpe novo passa a ser reconhecido também quando o MESMO clipe recomeça (quadro volta mais de 2): antes chute depois de chute
     não era contado.
  4. ORDEM: em todo clique direto do teste grava, no mesmo instante, se a reação do morador já tinha rodado naquele quadro, a
     distância entre a pose conferida (confPos/confRot) e o quadril real, e entre o referencial do mapa e o quadril real. Em toda
     amostra de q8 a q11,5: quanto andaram, desde a amostra anterior, o quadril e o peito do morador, o pé do chute e a raiz do
     jogador; e uma linha ">>> ACERTO do golpe N" (Golpes.acertou) com a folga no quadro do acerto e no anterior (o 1,0 mm da r18).
  5. Fim do log: por golpe, mínimo VERDADEIRO, quadro do mínimo, mínimo interpolado, folga no quadro do acerto, pé dentro (máximo),
     deitado, ms; e UMA linha "VEREDITO <tag>: PASSA | NÃO PASSA — motivo(s)".
  Limite de tempo do teste: 200 s -> 300 s.

Uso (igual ao novo5):
    python aplicar.py --conferir   # SÓ LEITURA: os md5 de partida conferem e cada trecho casa 1 vez? código 0 se sim; não grava nada
    python aplicar.py --aplicar    # grava SÓ tools/ue/rs/t23_chao_diag.cs (exige "T23" em tools/.trava_unity/dono.txt; nunca com o Play rodando)
    python aplicar.py --desfazer   # devolve o teste IDÊNTICO ao do novo5 (md5 conferido); recusa se alguém mexeu depois (--forcar para perder)
    --copia PASTA                  # o mesmo sobre uma CÓPIA (mesmos caminhos relativos); cópia de antes e estado em PASTA/_t23_novo6_antes; sem trava
    sem modo, com dois modos ou com argumento desconhecido: NÃO grava, mostra o uso, código 2
Ordem na rodada: novo5 --aplicar, novo6 --aplicar, teste, novo6 --desfazer, novo5 --desfazer (o --desfazer do novo5 recusa enquanto
o novo6 estiver aplicado, porque o teste não está com o md5 que ele gravou).
"""
import os, sys, json, hashlib

RAIZ_REAL = r"D:\Pipa Verse\Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
MODOS = ("--aplicar", "--conferir", "--desfazer")


def _arg(nome):
    return sys.argv[sys.argv.index(nome) + 1] if nome in sys.argv and sys.argv.index(nome) + 1 < len(sys.argv) else None


_pasta = _arg("--copia") or _arg("--raiz")
RAIZ = os.path.abspath(_pasta) if _pasta and os.path.isdir(_pasta) else RAIZ_REAL
COPIA = os.path.normcase(RAIZ) != os.path.normcase(RAIZ_REAL)
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
ANTES = os.path.join(RAIZ, "_t23_novo6_antes") if COPIA else os.path.join(AQUI, "antes")
ESTADO = os.path.join(ANTES, "aplicado.json")
DIAG = os.path.join(RAIZ, r"tools\ue\rs\t23_chao_diag.cs")
COPIA_ANTES = os.path.join(ANTES, "t23_chao_diag_antes_aplicar.cs")
# estado de partida = novo5 aplicado. Os dois arquivos do jogo são SÓ LIDOS (md5); o novo6 nunca grava neles.
PARTIDA = [
    ("CorpoLuta.cs (jogo, só leitura)", os.path.join(S, r"Mundo\CorpoLuta.cs"), "4e9849b4f6ad5db93ac764b23569786d"),
    ("ReacaoNpc.cs (jogo, só leitura)", os.path.join(S, r"ReacaoNpc.cs"), "d422fc56057b3c658447615ad2375ce0"),
    ("t23_chao_diag.cs (teste)", DIAG, "81842360c42081d1bcaaaffa6343b485"),
]
E = []  # (antes, depois) — todos em tools/ue/rs/t23_chao_diag.cs com o novo5 aplicado

# 1) cabeçalho
E.append((
r"""// Fotos (câmera do jogo) em production/qa/evidence/pedidos_2026-11-19/t23/. @ARG@ = "<tag>" | "ler" | "fim".
""",
r"""// Fotos (câmera do jogo) em production/qa/evidence/pedidos_2026-11-19/t23/. @ARG@ = "<tag>" | "ler" | "fim".
// 24/11/2026 (T23 novo6, r19 — só este teste muda): 7 golpes = chute ×3 (repetição do chute 1) + chute → pisão → chute → pisão; câmera
// lenta (timeScale 0,02) de q8,5 a q11 de cada golpe; quadro com 2 casas; ORDEM golpe × reação medida no clique; VEREDITO no fim.
// Ver tools/pedidos_2026-11-19/t23_chao_unity/novo6/PROVA.txt.
"""))

# 2) estado e funções novas
E.append((
r"""  static List<string> seq = new List<string>(); static string clipeAnt = ""; static int golpeN = 0;
""",
r"""  static List<string> seq = new List<string>(); static string clipeAnt = ""; static int golpeN = 0;
  // ------------------------------------------------------------------ 24/11/2026 (T23 novo6, r19)
  const float BASE_TS = 0.12f, LENTO_TS = 0.02f, Q_LENTO0 = 8.5f, Q_LENTO1 = 11f; const int N_REP = 3, N_GOLPES = 7;
  static readonly string[] ESPERADA = { "chute", "chute", "chute", "chute", "pisão", "chute", "pisão" };
  class G6 {
    public string como = "?", montou = "-"; public double ms = -1;
    public float prevista = float.NaN, min = float.PositiveInfinity, qMin = -1f, pen, gapAcerto = float.NaN, qAcerto = -1f;
    public bool depois, acertoVisto, deitado = true; public int amostras, nLento, quadro0 = -1, quadro1 = -1;
    public List<(float q, float gap)> curva = new List<(float, float)>();
  }
  static readonly Dictionary<int, G6> g6 = new Dictionary<int, G6>(); static bool lento, cliqueTardio; static float qAnt;
  static G6 G(int k) { if (!g6.TryGetValue(k, out var x)) g6[k] = x = new G6(); return x; }
  static Vector3 aQuadril, aPeito, aPe, aRaiz; static Quaternion aRot = Quaternion.identity; static float aGap, aQ; static bool aTem;
  const BindingFlags BF6 = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static readonly FieldInfo F_ACERTOU = typeof(PipaVerse.Golpes).GetField("acertou", BF6), F_PARADA = typeof(PipaVerse.Golpes).GetField("paradaImpacto", BF6), F_IDX = typeof(PipaVerse.Golpes).GetField("idxChao", BF6), F_FILA = typeof(PipaVerse.Golpes).GetField("filaClipe", BF6);
  static object Priv(string n) { var f = typeof(PipaVerse.CorpoLuta).GetField(n, BindingFlags.NonPublic | BindingFlags.Static); return f != null ? f.GetValue(null) : null; }
  static string Mm(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "-" : (v * 1000f).ToString("0.00");
  static double PassoMs() { var f = typeof(PipaVerse.CorpoLuta).GetField("UltimoPassoMs", BindingFlags.Public | BindingFlags.Static); return f != null && f.GetValue(null) is double d ? d : -1.0; }
  // começo de cada golpe (1º Tick em que o teste vê o clipe): com que mapa o passo do jogo saiu, ms e folga prevista
  static void Inicio6(PipaVerse.Golpes g) {
    var x = G(golpeN); x.montou = Campo2("UltimoPassoMontou"); x.ms = PassoMs(); x.depois = x.montou.Contains("DEPOIS"); x.prevista = g.FolgaMalha; aTem = false;
  }
  // logo depois de um clique DIRETO do teste (o Golpes.Comecar e o PassoNoChao acabaram de rodar, dentro deste Tick): a pose que o passo
  // usou (confPos/confRot, quando a reação do morador já tinha rodado neste quadro) × o quadril que o esqueleto tem agora
  static void Ordem6(int k, PipaVerse.Golpes g, Animator an, string como) {
    var x = G(k); x.como = como;
    // o clique caiu com o golpe anterior ainda ativo: o jogo GUARDOU o clique (fila) e o golpe começa dentro do Golpes.Update — não é clique direto
    if (F_FILA != null && F_FILA.GetValue(g) != null) { x.como = "fila (o clique do teste caiu com o golpe anterior ainda ativo; começa dentro do Golpes.Update, como no jogo)"; L($"   ORDEM clique {k}: o jogo guardou o clique na fila ({F_FILA.GetValue(g)}); nada a medir aqui"); return; }
    var hip = an.GetBoneTransform(HumanBodyBones.Hips); string montou = Campo2("UltimoPassoMontou");
    object cq = Priv("confQuadro"), cp = Priv("confPos"), cr = Priv("confRot"), ci = Priv("confIgual"), cd = Priv("confDe"), pq = Priv("prepQuadril"), pr = Priv("prepRot");
    bool conferido = cq is int qi && qi == Time.frameCount && (cd as Animator) == an;
    string dConf = cp is Vector3 v1 && cr is Quaternion r1 && hip != null ? $"{(v1 - hip.position).magnitude * 1000f:0.00} mm / {Quaternion.Angle(r1, hip.rotation):0.000}°" : "- (campo não achado)";
    string dMapa = pq is Vector3 v2 && pr is Quaternion r2 && hip != null ? $"{(v2 - hip.position).magnitude * 1000f:0.00} mm / {Quaternion.Angle(r2, hip.rotation):0.000}°" : "- (campo não achado)";
    L($"   ORDEM clique {k} (quadro de jogo {Time.frameCount}): passo deste golpe = {montou}, {PassoMs():0.0} ms | a reação do morador já tinha rodado neste quadro (conferência do quadro {cq ?? "-"}, pose igual à do mapa = {ci ?? "-"}): {(conferido ? "SIM" : "não")} | pose conferida (confPos/confRot) × quadril REAL agora: {dConf} | referencial do mapa (prepQuadril/prepRot) × quadril REAL agora: {dMapa} | este clique sai do EditorApplication.update do teste (fora do Update do jogo, depois do ReacaoNpc do quadro); no jogo o clique sai do Jogo.Update (ordem 0), antes do ReacaoNpc (ordem 10)");
  }
  // cada amostra do golpe: mínimo verdadeiro, curva do trecho lento, folga no quadro do acerto e o que andou desde a amostra anterior
  static void Amostra6(PipaVerse.Golpes g, PipaVerse.Jogador j, Animator ja, Animator an, float q, float gap, float pen, string re) {
    var x = G(golpeN); x.amostras++;
    bool deit = npc != null && Caido(npc) && re.StartsWith("reacao_cair");
    if (!deit && x.deitado) { x.deitado = false; L($"   !!! morador NÃO deitado nesta amostra (golpe {golpeN}, q{q:0.00}): {re}"); }
    if (q >= 7f && q <= 13f) { if (gap < x.min) { x.min = gap; x.qMin = q; } x.pen = Mathf.Max(x.pen, pen); }
    if (q >= Q_LENTO0 && q <= Q_LENTO1 + 0.5f && !float.IsInfinity(gap)) x.curva.Add((q, gap));
    if (lento) { x.nLento++; if (x.quadro0 < 0) x.quadro0 = Time.frameCount; x.quadro1 = Time.frameCount; }
    var hip = an.GetBoneTransform(HumanBodyBones.Hips); var peito = an.GetBoneTransform(HumanBodyBones.Chest); if (peito == null) peito = an.GetBoneTransform(HumanBodyBones.Spine);
    var pe = ja.GetBoneTransform(HumanBodyBones.RightFoot);
    Vector3 pq = hip != null ? hip.position : Vector3.zero, pp = peito != null ? peito.position : Vector3.zero, pf = pe != null ? pe.position : Vector3.zero, pr = j.transform.position;
    Quaternion rq = hip != null ? hip.rotation : Quaternion.identity;
    float parada = F_PARADA != null ? (float)F_PARADA.GetValue(g) : 0f;
    string delta = aTem ? $"quadril do morador {(pq - aQuadril).magnitude * 1000f:0.00} mm / {Quaternion.Angle(rq, aRot):0.000}°, peito do morador {(pp - aPeito).magnitude * 1000f:0.00} mm, pé do chute (osso) {(pf - aPe).magnitude * 1000f:0.00} mm, raiz do jogador {(pr - aRaiz).magnitude * 1000f:0.00} mm, folga {(float.IsInfinity(gap) || float.IsInfinity(aGap) ? "-" : ((gap - aGap) * 1000f).ToString("+0.00;-0.00"))} mm, quadro {(q - aQ).ToString("+0.000;-0.000")}" : "1ª amostra do golpe";
    if (q >= Q_LENTO0 - 0.5f && q <= Q_LENTO1 + 0.5f) L($"      quadro de jogo {Time.frameCount}, timeScale {Time.timeScale:0.00}{(parada > 0f ? $", parada do impacto {parada:0.000} s" : "")} | andou desde a amostra anterior: {delta}");
    bool ac = F_ACERTOU != null && (bool)F_ACERTOU.GetValue(g);
    if (ac && !x.acertoVisto) {
      x.acertoVisto = true; x.gapAcerto = gap; x.qAcerto = q;
      L($"   >>> ACERTO do golpe {golpeN} (Golpes.acertou) visto em q{q:0.00}: folga pé×corpo NESTE quadro {Mm(gap)} mm{(aTem ? $"; na amostra anterior (q{aQ:0.00}) {Mm(aGap)} mm | do quadro anterior para o do acerto: {delta}" : "")} | quadril do morador {pq.ToString("F4")}, pé do chute (osso) {pf.ToString("F4")}");
    }
    aTem = true; aQuadril = pq; aPeito = pp; aPe = pf; aRaiz = pr; aRot = rq; aGap = gap; aQ = q;
  }
  static void Resumo6() {
    L($"---- {tag}: MÍNIMO VERDADEIRO por golpe (câmera lenta: timeScale {LENTO_TS:0.00} de q{Q_LENTO0:0.0} a q{Q_LENTO1:0.0}; fora dela {BASE_TS:0.00}). Sequência esperada: {string.Join(" → ", ESPERADA)}");
    var motivos = new List<string>(); var lDepois = new List<int>(); var lDireto = new List<int>();
    for (int k = 1; k <= Mathf.Max(N_GOLPES, seq.Count); k++) {
      if (k - 1 >= seq.Count || !g6.TryGetValue(k, out var x)) { L($"golpe {k}: NÃO aconteceu"); motivos.Add($"golpe {k} não aconteceu"); continue; }
      string tipo = seq[k - 1]; if (x.depois) lDepois.Add(k); if (x.como.StartsWith("clique direto")) lDireto.Add(k);
      // curva sem quadros repetidos (parada do impacto) e parábola pelas 3 amostras em volta da menor
      var c = new List<(float q, float gap)>();
      foreach (var p in x.curva) { if (c.Count > 0 && Mathf.Abs(p.q - c[c.Count - 1].q) < 1e-4f) { if (p.gap < c[c.Count - 1].gap) c[c.Count - 1] = p; } else c.Add(p); }
      int im = -1; for (int i = 0; i < c.Count; i++) if (im < 0 || c[i].gap < c[im].gap) im = i;
      string interp = "- (a menor amostra está na ponta do trecho)", passoQ = "-";
      if (im > 0 && im < c.Count - 1) {
        double u0 = c[im - 1].q - c[im].q, u2 = c[im + 1].q - c[im].q, y0 = c[im - 1].gap, y1 = c[im].gap, y2 = c[im + 1].gap;
        passoQ = ((u2 - u0) * 0.5).ToString("0.000");
        double A = ((y0 - y1) / u0 - (y2 - y1) / u2) / (u0 - u2), B = (y0 - y1) / u0 - A * u0;
        if (A > 1e-9) { double uv = -B / (2.0 * A); if (uv >= u0 && uv <= u2) interp = $"{(y1 - B * B / (4.0 * A)) * 1000.0:0.00} mm em q{c[im].q + uv:0.00}"; }
      }
      int quadros = x.quadro0 >= 0 ? x.quadro1 - x.quadro0 + 1 : 0;
      L($"golpe {k} ({tipo}; {x.como}): MÍNIMO VERDADEIRO pé×corpo {Mm(x.min)} mm em q{x.qMin:0.00} (amostras de q7 a q13; {x.nLento} amostras em {quadros} quadros de jogo no trecho lento{(x.nLento < quadros ? " — FALTOU AMOSTRAR QUADRO" : "")}, {passoQ} quadro de animação entre amostras em volta do mínimo; interpolado: {interp}) | folga no quadro do ACERTO {Mm(x.gapAcerto)} mm (q{x.qAcerto:0.00}) | prevista pelo passo {Mm(x.prevista)} mm | pé dentro do corpo (máximo) {x.pen * 1000f:0.00} mm | morador deitado em todas as {x.amostras} amostras: {(x.deitado ? "sim" : "NÃO")} | passo do jogo: {x.ms:0.0} ms, {x.montou}");
      if (float.IsInfinity(x.min) || x.min < 0.001f || x.min > 0.008f) motivos.Add($"golpe {k} ({tipo}): mínimo verdadeiro {Mm(x.min)} mm fora de 1–8 mm");
      if (x.pen > 0.00005f) motivos.Add($"golpe {k} ({tipo}): pé dentro do corpo {x.pen * 1000f:0.00} mm");
      if (!x.deitado) motivos.Add($"golpe {k} ({tipo}): morador não ficou deitado");
    }
    if (!seq.SequenceEqual(ESPERADA)) motivos.Add($"sequência saiu {(seq.Count > 0 ? string.Join(" → ", seq) : "vazia")}");
    double ms1 = g6.TryGetValue(1, out var x1) ? x1.ms : -1;
    if (!(ms1 > 0 && ms1 <= 40.0)) motivos.Add($"1º golpe {ms1:0.0} ms (limite 40)");
    if (npc == null || !Caido(npc)) motivos.Add("morador não está deitado no fim");
    if (cliqueTardio) motivos.Add("1º clique tardio: a rodada não vale como medida (repetir)");
    L($"aviso \"[golpe DEPOIS da reação no mesmo quadro]\" nos golpes: {(lDepois.Count > 0 ? string.Join(", ", lDepois) : "nenhum")} | golpes clicados direto pelo teste (fora do Update do jogo): {(lDireto.Count > 0 ? string.Join(", ", lDireto) : "nenhum")} | {(lDepois.SequenceEqual(lDireto) ? "listas IGUAIS: o aviso só sai quando o clique vem do teste, fora do Update do jogo; os golpes da fila (dentro do Golpes.Update, como no jogo) saem sem ele" : "listas DIFERENTES: o aviso NÃO se explica só pelo lugar do clique do teste — olhar as linhas ORDEM")}");
    L($"VEREDITO {tag}: {(motivos.Count == 0 ? $"PASSA — {seq.Count} golpes com mínimo verdadeiro entre 1 e 8 mm, pé dentro 0,0 mm, morador deitado, 1º golpe {ms1:0.0} ms (limite 40)" : "NÃO PASSA — " + string.Join("; ", motivos))}");
  }
  // ------------------------------------------------------------------ fim do novo6
"""))

# 3) zera o estado novo a cada rodada
E.append((
r"""    log.Clear(); seq.Clear(); clipeAnt = ""; golpeN = 0; porGolpe.Clear(); feito.Clear(); excTxt.Clear();
""",
r"""    log.Clear(); seq.Clear(); clipeAnt = ""; golpeN = 0; porGolpe.Clear(); feito.Clear(); excTxt.Clear();
    g6.Clear(); lento = false; cliqueTardio = false; qAnt = 0f; aTem = false;   // novo6
"""))

# 4) quadro com 2 casas na linha do acerto (vida)
E.append((
r"""| jog {j.PoseClipe} q{j.PoseQuadro:0.0}");""",
r"""| jog {j.PoseClipe} q{j.PoseQuadro:0.00}");"""))

# 5) limite de tempo (7 golpes + câmera lenta)
E.append((
r"""    if (t > 200) { L("FIM do tempo (200 s)"); Resumo(); Fim(); return; }""",
r"""    if (t > 300) { L("FIM do tempo (300 s)"); Resumo(); Fim(); return; }"""))

# 6) golpe novo também quando o MESMO clipe recomeça (chute depois de chute)
E.append((
r"""      if (noChao && (cl != clipeAnt || q < 2f && !feito.Contains("ini" + golpeN + cl))) {
        if (cl != clipeAnt || seq.Count == 0) { seq.Add(cl == PipaVerse.Golpes.CHUTE_CHAO ? "chute" : "pisão"); golpeN = seq.Count; feito.Add("ini" + golpeN + cl);
""",
r"""      if (noChao && (cl != clipeAnt || q < qAnt - 2f)) {   // novo6: o mesmo clipe recomeçou (quadro voltou) = golpe novo
        { seq.Add(cl == PipaVerse.Golpes.CHUTE_CHAO ? "chute" : "pisão"); golpeN = seq.Count; feito.Add("ini" + golpeN + cl); Inicio6(g);
"""))

# 7) caminho 2 forçado só do golpe 4 em diante (nos chutes repetidos o mapa é o que o jogo preparou)
E.append((
r"""            typeof(PipaVerse.CorpoLuta).GetField("prepDe", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, null); sw.Restart(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); double novo = sw.Elapsed.TotalMilliseconds;
""",
r"""            double novo = -1;   // novo6: nos chutes repetidos (golpes 1 a N_REP) o caminho 2 NÃO é forçado — trocaria o mapa preparado pelo jogo
            if (golpeN > N_REP) { typeof(PipaVerse.CorpoLuta).GetField("prepDe", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, null); sw.Restart(); PipaVerse.CorpoLuta.PassoNoChao(an, j.transform.position, PipaVerse.Tri.Rot(j.facing), pes4, mg, out _, out _); novo = sw.Elapsed.TotalMilliseconds; }
"""))

E.append((
r"""caminho 2 forçado (mapa inteiro no golpe) {novo:0.0} ms;""",
r"""caminho 2 forçado (mapa inteiro no golpe) {(novo < 0 ? "NÃO medido nos chutes repetidos (trocaria o mapa preparado pelo jogo)" : novo.ToString("0.0") + " ms")};"""))

# 8) último quadro visto do golpe (para reconhecer o recomeço)
E.append((
r"""      clipeAnt = noChao ? cl : (cl == "pose_kb_guarda" ? clipeAnt : cl);
""",
r"""      clipeAnt = noChao ? cl : (cl == "pose_kb_guarda" ? clipeAnt : cl); if (noChao) qAnt = q;
"""))

# 9) clique 1: ORDEM medida no mesmo instante
E.append((
r"""bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 1 -> {ok}"); }
""",
r"""bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 1 -> {ok}"); cliqueTardio = tq0 > CLIQUE_S + 0.10; Ordem6(1, g, an, "clique direto do teste (fora da fila)"); }
"""))

# 10) cliques 2–7: chutes repetidos + a sequência de sempre
E.append((
r"""      else if (cliques == 1 && golpeN == 1 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 2 (fila, durante {cl} q{q:0}) -> {ok}"); }
      else if (cliques == 2 && golpeN == 2 && q > 4) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 3 (fila, durante {cl} q{q:0}) -> {ok}"); }
      else if (cliques == 3 && golpeN == 3 && !noChao) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique 4 (fora da fila, depois do fim) -> {ok}; clipe {(j.PoseCenaAtiva ? j.PoseClipe : "-")}; deitado={Caido(npc)} ({re})"); }
""",
r"""      // novo6: cliques 2 e 3 = REPETIÇÃO do chute 1; clique 4 = começo da sequência de sempre (chute → pisão → chute → pisão). Os três saem
      // fora da fila, depois do fim do golpe anterior, com o morador deitado; Golpes.idxChao = 0 para o jogo dar chute (ele alternaria com o pisão)
      else if (cliques >= 1 && cliques <= N_REP && golpeN == cliques && !noChao) {
        int nk = cliques + 1;
        if (!(Caido(npc) && re.StartsWith("reacao_cair"))) { L($"{t:0.00} clique {nk} NÃO dado: o morador não está deitado ({re}) — a rodada acaba aqui"); Resumo(); Fim(); return; }
        if (F_IDX != null) F_IDX.SetValue(g, 0);
        L($"{t:0.00} clique {nk} ({(nk <= N_REP ? "repetição do chute 1" : "começo da sequência chute → pisão → chute → pisão")}; fora da fila, depois do fim do golpe {golpeN}; alternância zerada pelo teste: Golpes.idxChao = 0{(F_IDX == null ? " — CAMPO NÃO ACHADO, o jogo vai alternar" : "")}): morador deitado ({re}), espera deitado que resta {esp0:0.00} s{(esp0 < 0.32f ? " — CURTA: o impacto vem 0,30 s de jogo depois do clique" : "")}, mapa do deitado {(PipaVerse.CorpoLuta.MapaValido(an) ? "PRONTO" : "NÃO pronto")}");
        bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique {nk} -> {ok}"); Ordem6(nk, g, an, "clique direto do teste (fora da fila)"); }
      else if ((cliques == N_REP + 1 || cliques == N_REP + 2) && golpeN == cliques && q > 4) { bool ok = g.Chutar(); cliques++; G(cliques).como = "fila (clique guardado durante o golpe anterior; começa dentro do Golpes.Update, como no jogo)"; L($"{t:0.00} clique {cliques} (fila, durante {cl} q{q:0}) -> {ok}"); }
      else if (cliques == N_REP + 3 && golpeN == cliques && !noChao) { bool ok = g.Chutar(); cliques++; L($"{t:0.00} clique {cliques} (fora da fila, depois do fim) -> {ok}; clipe {(j.PoseCenaAtiva ? j.PoseClipe : "-")}; deitado={Caido(npc)} ({re})"); Ordem6(cliques, g, an, "clique direto do teste (fora da fila)"); }
"""))

# 11) câmera lenta no contato
E.append((
r"""      if (noChao && q >= 5 && q <= 14) {
""",
r"""      // novo6: câmera lenta no contato (q8,5 a q11). Só o relógio muda: o passo do golpe já foi calculado no Golpes.Comecar e a pose é
      // função do tempo do golpe. Na parada do impacto (hit-stop do jogo, o quadro não anda) volta a 0,12 para não gastar relógio.
      { float parada6 = F_PARADA != null ? (float)F_PARADA.GetValue(g) : 0f; bool quer = cliques > 0 && noChao && q >= Q_LENTO0 && q <= Q_LENTO1 && parada6 <= 0f;
        if (quer != lento) { lento = quer; Time.timeScale = lento ? LENTO_TS : BASE_TS; L($"{t:0.00} câmera lenta {(lento ? $"LIGADA (timeScale {LENTO_TS:0.00})" : $"DESLIGADA (timeScale {BASE_TS:0.00}{(parada6 > 0f ? $"; parada do impacto {parada6:0.000} s" : "")})")} no golpe {golpeN}, q{q:0.00}, quadro de jogo {Time.frameCount}"); } }
      if (noChao && q >= 5 && q <= 14) {
"""))

# 12) quadro com 2 casas na amostra
E.append((
r"""        L($"   {cl.Replace("pose_kb_", "")} q{q:0.0} [folga prevista""",
r"""        L($"   {cl.Replace("pose_kb_", "")} q{q:0.00} [folga prevista"""))

# 13) amostra do novo6
E.append((
r"""        var k = golpeN; if (!porGolpe.TryGetValue(k, out var m0))""",
r"""        Amostra6(g, j, ja, an, q, gap, pen, re);   // novo6
        var k = golpeN; if (!porGolpe.TryGetValue(k, out var m0))"""))

# 14) fim da sequência com 7 golpes
E.append((
r"""      if (golpeN >= 4 && !noChao && !feito.Contains("fimseq"))""",
r"""      if (golpeN >= N_GOLPES && !noChao && !feito.Contains("fimseq"))"""))

# 15) resumo do novo6 e VEREDITO (última linha do log)
E.append((
r"""    L($"exceções {excecoes}, erros {erros}"); foreach (var e in excTxt) L("   " + e);
""",
r"""    L($"exceções {excecoes}, erros {erros}"); foreach (var e in excTxt) L("   " + e);
    Resumo6();   // novo6: mínimo verdadeiro por golpe e a linha VEREDITO
"""))


def md5(b):
    return hashlib.md5(b).hexdigest()


def ler(c):
    b = open(c, "rb").read()
    bom = b.startswith(bytes([0xEF, 0xBB, 0xBF]))
    t = b.decode("utf-8-sig")
    crlf = "\r\n" in t
    return t.replace("\r\n", "\n"), bom, crlf


def bytes_de(t, bom, crlf):
    s = t.replace("\n", "\r\n") if crlf else t
    return (b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8")


def partida(falar=True):
    """Os 3 arquivos estão como o novo5 deixa? (só leitura)"""
    ok = True
    for nome, c, m in PARTIDA:
        if not os.path.isfile(c):
            print(f"  [FALHA]  não existe: {c}"); ok = False; continue
        a = md5(open(c, "rb").read())
        if a != m: ok = False
        if falar or a != m:
            print(f"  [{'casa' if a == m else 'FALHA'}]   partida {nome}: md5 {a}" + ("" if a == m else f" ≠ {m} (não é o novo5 aplicado)"))
    return ok


def novo_texto(falar=False):
    """Texto novo do teste (sem gravar NADA): ((texto, bom, crlf), ok)."""
    texto, bom, crlf = ler(DIAG)
    novo = texto; erros = 0
    for i, (a, d) in enumerate(E):
        n = novo.count(a)
        if n == 1:
            if falar: print(f"  [casa]   edição {i + 1:2d}/{len(E)} t23_chao_diag.cs: trecho aparece 1 vez")
            novo = novo.replace(a, d); continue
        erros += 1
        ja = n == 0 and novo.count(d) >= 1
        print(f"  [FALHA]  edição {i + 1:2d}/{len(E)} t23_chao_diag.cs: trecho aparece {n} vezes" + (" (o trecho NOVO já está lá: já aplicado?)" if ja else "") + f":\n{a[:200]}")
    igual = bytes_de(texto, bom, crlf) == open(DIAG, "rb").read()
    if falar or not igual:
        print(f"  [{'casa' if igual else 'FALHA'}]   ida e volta de t23_chao_diag.cs (BOM {'sim' if bom else 'não'}, {'CRLF' if crlf else 'LF'}): {'idêntica' if igual else 'DIFERENTE (fins de linha misturados)'}")
    if not igual: erros += 1
    return (novo, bom, crlf), erros == 0


def trava_minha():
    """Gravar no projeto de verdade só com a trava do Unity em nosso nome (T23)."""
    if COPIA: return True
    dono = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
    quem = open(dono, encoding="utf-8", errors="replace").read().strip() if os.path.isfile(dono) else None
    if quem is not None and "T23" in quem.upper(): return True
    print("NADA gravado: a trava do Unity " + (f"é de outra tarefa ({quem!r})" if quem is not None else "não está pega") + ". Pegue-a com \"T23\" em tools/.trava_unity/dono.txt (Unity fora do Play).")
    return False


def desfazer():
    if not os.path.isfile(ESTADO):
        print(f"nada a desfazer: não há {ESTADO} (o novo6 não gravou nesta raiz)."); return 1
    if not trava_minha(): return 1
    e = json.load(open(ESTADO, encoding="utf-8"))["Diag"]
    antes = open(COPIA_ANTES, "rb").read(); agora = open(DIAG, "rb").read()
    if md5(antes) != e["md5_antes"]:
        print(f"NADA devolvido: a cópia {COPIA_ANTES} não é a que foi guardada (md5 {md5(antes)} ≠ {e['md5_antes']})."); return 1
    if md5(agora) == e["md5_antes"]:
        print(f"  já está como antes: {DIAG}")
    else:
        if md5(agora) != e["md5_depois"] and "--forcar" not in sys.argv:
            print(f"NADA devolvido: {DIAG} mudou depois de aplicar (md5 {md5(agora)} ≠ {e['md5_depois']}). Outra sessão mexeu nele; use --forcar só se for para perder isso."); return 1
        open(DIAG, "wb").write(antes)
        ok = md5(open(DIAG, "rb").read()) == e["md5_antes"]
        print(f"  {'voltou' if ok else 'FALHA ao voltar'} {DIAG}  md5 {e['md5_antes']}")
        if not ok: return 1
    os.remove(ESTADO)
    print("desfeito: o teste está idêntico ao de antes do novo6 (novo5). Os arquivos do jogo não foram tocados.")
    return 0


def main():
    try: sys.stdout.reconfigure(encoding="utf-8")
    except Exception: pass
    args = sys.argv[1:]; modos = [a for a in args if a in MODOS]
    i = 0; ruim = []
    while i < len(args):
        if args[i] in ("--copia", "--raiz"):
            if i + 1 >= len(args) or args[i + 1].startswith("--") or not os.path.isdir(args[i + 1]): ruim.append(args[i] + " sem PASTA existente")
            i += 2; continue
        if args[i] not in MODOS + ("--forcar",): ruim.append(args[i])
        i += 1
    if len(modos) != 1 or ruim or ("--forcar" in args and modos != ["--desfazer"]):
        print("NADA gravado. Uso: python aplicar.py --conferir | --aplicar | --desfazer [--forcar]   [--copia PASTA]"
              + (f" | argumento(s) não aceito(s): {ruim}" if ruim else "") + (" | escolha UM de --conferir/--aplicar/--desfazer" if len(modos) != 1 else ""))
        return 2
    print(f"raiz: {RAIZ}" + ("  (CÓPIA de teste)" if COPIA else ""))
    if modos == ["--desfazer"]: return desfazer()
    conferir = modos == ["--conferir"]
    if not partida():
        print("o ponto de partida NÃO é o novo5 aplicado: NADA gravado. (Aplique antes: python ../novo5/aplicar.py --aplicar)"); return 1
    o, ok = novo_texto(falar=True)
    if not ok:
        print("trecho(s) não bateram: NADA gravado."); return 1
    depois = bytes_de(*o)
    print(f"ok: {len(E)} edições casam em t23_chao_diag.cs (md5 {PARTIDA[2][2]} -> {md5(depois)})" + (" — só conferência, NADA gravado." if conferir else ""))
    if conferir: return 0
    if os.path.isfile(ESTADO):
        print(f"NADA gravado: {ESTADO} diz que já foi aplicado (use --desfazer antes)."); return 1
    if not trava_minha(): return 1
    os.makedirs(ANTES, exist_ok=True)
    antes = open(DIAG, "rb").read()
    open(COPIA_ANTES, "wb").write(antes)
    json.dump({"Diag": {"arquivo": DIAG, "md5_antes": md5(antes), "md5_depois": md5(depois)}}, open(ESTADO, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(DIAG, "wb").write(depois)
    print(f"  gravado {DIAG}  md5 {md5(antes)} -> {md5(depois)}")
    print("  (CorpoLuta.cs e ReacaoNpc.cs não foram tocados.)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
