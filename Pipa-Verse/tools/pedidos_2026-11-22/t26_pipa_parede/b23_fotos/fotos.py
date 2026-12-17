# -*- coding: utf-8 -*-
# T26 b23 (24/11/2026) — FOTOS DE PROVA DA RABIOLA + ESPERA DOS SETORES. Patch (7 trechos) de tools/ue/rs/t26_teste.cs, para ser
# aplicado POR CIMA do teste já com b19 (laco,fita) + lote (as âncoras são de trechos que o b19 e o lote não mudam; vale também sem eles).
#
# FOTOS — o teste fotografava prendendo a câmera com camPos (não escondia o cartão "Clique para jogar", não tratava a 1ª pessoa e
#   teleportava o jogador a cada foto). Com o patch, cada foto é FotoProva.Pedir(...) (bloco de b21/t26_escada_subida.cs, cópia
#   congelada em foto_prova_bloco.cs): câmera do jogo em 3ª pessoa/retrato, cartão escondido por Jogo.revisaoFotos, lados por
#   Linecast, tudo restaurado. O jogador NÃO é mais teleportado para fotografar. Por caso (todos, se forem até 8; senão os que o teste
#   já escolhia), no fim do caso como hoje:
#     b21_rabiola_<id>_geral.png  de lado, a 3–6 m: pipa + cauda/fita inteira + a superfície embaixo (raios para baixo) + a parede em
#                                 frente (se a menos de 2 m) + o POSTE (colisor fino e alto a menos de 60 cm da pipa/cauda)
#     b21_rabiola_<id>_perto.png  a 1–1,5 m do ponto de MAIOR PENETRAÇÃO que o teste mediu (zP do caso); sem penetração, do ponto da
#                                 cauda com a maior folga até a superfície embaixo (raio de 1 m, medida só da foto: não vai ao csv)
#   e o caso da pipa do jogador: b21_rabiola_jogador_geral.png / _perto.png (a foto "jogador_jogo" da câmera solta deixa de existir).
#   Pasta: production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/. (Rodada com nome diferente de "b21": b21_<nome>_rabiola_...)
#   NENHUMA medida e nenhum tempo de simulação dos casos muda (Medir, Pen*, os 25 s por caso e o csv ficam como estão).
#
# SETORES — com o Play carregando a cidade por setores (cenas Perto_*/Medio_*), o teste procurava as paredes no mesmo quadro em que
#   era chamado (8 s depois do teleporte "ir"). Com o patch, Run() só arma a espera e o teste começa sozinho quando: StreamingSetores
#   .ProntoEm(jogador, 60 m), jogador não segurado, chão debaixo do jogador, nenhuma cena pendente e a contagem de cenas parada há 2 s
#   (mínimo 3 s, MÁXIMO 30 s — passou disso, começa assim mesmo e avisa no log). Escreve no log quantas cenas/setores estavam
#   carregados, compara as paredes achadas com as da rodada b19 (os ids w0_/w1_/w2_ do lote dependem da ORDEM das paredes) e, se o
#   teste não começar (sem parede, lote sem caso, memória acima do teto), grava o log com "TESTE NÃO INICIADO: motivo" e não mede nada.
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python fotos.py --conferir                SÓ LEITURA: cada âncora bate 1 vez? as faixas têm o md5 esperado? mostra os md5
#    python fotos.py --aplicar                 GRAVA tools/ue/rs/t26_teste.cs (exige tools/.trava_unity/dono.txt com "T26" ou "RODADA")
#    python fotos.py --desfazer                devolve idêntico (md5) o arquivo de antes; recusa se o arquivo mudou depois do --aplicar
#    (qualquer um) --copia PASTA               trabalha em PASTA\t26_teste.cs, sem tocar no projeto; sem trava, a não ser que exista
#                                              PASTA\dono.txt (aí a trava é conferida nele). A cópia de antes fica em PASTA\antes_fotos.
# ORDEM: aplicar b19 -> b19_corpo -> lote -> FOTOS; desfazer FOTOS -> lote -> b19_corpo -> b19 (ninguém sobrescreve arquivo que mudou depois).
import os, sys, io, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
USO = """uso (um modo, sempre):
    python fotos.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido (--help, erro de digitação), NADA é gravado."""


def _modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:])
if _m is None: print(USO); sys.exit(2)
MODO, COPIA = _m
if COPIA:
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower().replace("/", "\\")
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or baixo.startswith(os.path.join(RAIZ, "tools", "ue").lower()):
        print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools\\ue."); sys.exit(3)
    ALVO = os.path.join(COPIA, "t26_teste.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_fotos")
else:
    ALVO = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
GUARDA = os.path.join(ANTES, "t26_teste_2026-11-24_antes_b23_fotos.cs"); REG = os.path.join(ANTES, "fotos_md5.json")
BLOCO_ARQ = os.path.join(AQUI, "foto_prova_bloco.cs"); BLOCO_MD5 = "201b475258fdf16763f5bc308986af6a"

# ------------------------------------------------------------------------------------------------ código novo
RUN = r'''    // 24/11 b23: com a cidade por setores, as paredes só existem depois de as cenas Perto_* em volta chegarem. Run() só arma a
    // espera; B23Esperar (a cada quadro, fase -1) chama Iniciar() quando o carregamento parou, ou em 30 s no máximo.
    b23T0 = EditorApplication.timeSinceStartup; b23Assin = -1; b23Estavel = 0.0; b23Fila = null; b23Pend = null; b23Reposto = false; camPos = null; fase = -1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "b23 setores: esperando o carregamento em volta do jogador (3 a 30 s); o teste começa sozinho e o resultado vai para medidas/" + nome + "_log.txt";
  }

  /// <summary>24/11 b23: o corpo do teste (acha as paredes, lança os casos). Chamado por B23Esperar com os setores carregados.
  /// Devolve o texto de início ou o motivo de não ter começado (fase continua diferente de 1).</summary>
  static string Iniciar() {
'''

TICK = r'''    FotoProva.Passo();   // 24/11 b23: tira/restaura a foto pedida (não pausa o jogo)
    if (fase == -1) { B23Esperar(); return; }   // 24/11 b23: esperando os setores; o relógio do teste (t0) só começa em Iniciar()
'''

FASE3 = r'''      // 24/11 b23: fotos por FotoProva (câmera do jogo em 3ª pessoa, cartão escondido, jogador parado): geral + de perto por caso
      if (b23Fila == null) {
        b23Fila = (casos.Count <= 8 ? casos : filaFotos.Concat(zooms).Distinct().Take(8)).Where(x => x != null && x.k != null).ToList(); fotoIdx = 0;
        L($"b23 fotos: {b23Fila.Count} casos, 2 fotos cada (geral de lado a 3–6 m; de perto a 1–1,5 m do pior ponto): {string.Join(" ", b23Fila.Select(x => x.id))}");
      }
      if (!FotoProva.Ocupada) {
        B23Resultado();
        if (t < tFase) { }
        else if (fotoIdx >= b23Fila.Count * 2) { camPos = null; fase = 4; tFase = t; IniciarMinha(); }
        else { B23Foto(b23Fila[fotoIdx / 2], (fotoIdx & 1) == 1); fotoIdx++; tFase = t + 0.3; }
      }
    }
'''

JOGADOR = r'''      { var dlg = Get(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); }
      fase = 6; tFase = t; fotoIdx = 0;   // 24/11 b23: as fotos do caso do jogador são as duas da fase 6 (FotoProva)
    } else if (fase == 6) {
      if (FotoProva.Ocupada) return;   // 24/11 b23: geral + de perto, como nos outros casos
      B23Resultado();
      if (t < tFase) return;
      if (fotoIdx >= 2) { camPos = null; if (minha.state == PipaVerse.EstadoPipa.Perdida) minha.Pegar(); Set(jogo, "empinando", false); fase = 9; return; }
      B23Foto(cm, fotoIdx == 1); fotoIdx++; tFase = t + 0.3;
    }
  }

'''

AJUDA = r'''  // ---------------------------------------------------------------- 24/11 b23: espera dos setores e fotos de prova (FotoProva)
  static double b23T0, b23Estavel; static int b23Assin; static bool b23Reposto; static List<Caso> b23Fila; static string b23Pend;
  // paredes da rodada b19 (24/11, jogador em "ir 4.84 52.04"): os ids w0_/w1_/w2_ do lote só valem para as MESMAS paredes na MESMA ordem
  static readonly Vector3[] B23_REF_P = { new Vector3(17.79f, 12.00f, 39.09f), new Vector3(-14.15f, 12.00f, 26.39f), new Vector3(8.85f, 5.92f, 53.11f), new Vector3(4.84f, 12.00f, 5.59f) };
  static readonly string[] B23_REF_N = { "Platibanda_G82_Oeste", "Casa_G88_Laje", "Casa_G122_Laje", "Casa_G63_Laje" };

  /// <summary>24/11 b23: a cada quadro (fase -1) confere o carregamento em volta do jogador; pronto (ou em 30 s) registra as cenas e chama
  /// Iniciar(). Se o teste não começar, grava o log com o motivo e não mede nada.</summary>
  static void B23Esperar() {
    double e = EditorApplication.timeSinceStartup - b23T0; var p = jog.transform.position;
    int carregadas = 0, pendentes = 0, perto = 0, medio = 0; var nomes = new System.Text.StringBuilder();
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
      if (!s.isLoaded) { pendentes++; continue; }
      carregadas++; if (s.name.StartsWith("Perto_")) perto++; else if (s.name.StartsWith("Medio_")) medio++;
      if (nomes.Length < 260) nomes.Append(s.name).Append(' ');
    }
    bool pronto = true, segurando = false; int doStreaming = -1; string erro = "";
    try { pronto = PipaVerse.Mundo.StreamingSetores.ProntoEm(p, 60f); segurando = PipaVerse.Mundo.StreamingSetores.Segurando; doStreaming = PipaVerse.Mundo.CenasSetores.Carregadas; }
    catch (System.Exception ex) { erro = " (StreamingSetores: " + ex.GetType().Name + ")"; }
    bool chao = Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, 4f, Mask, QueryTriggerInteraction.Ignore);
    int assin = carregadas * 1000 + pendentes; if (assin != b23Assin) { b23Assin = assin; b23Estavel = e; }
    if (pronto && pendentes == 0 && !chao && !b23Reposto && e > 5.0) {   // o "ir" calculou a altura antes de o setor chegar: põe o jogador no chão real
      var hs = Physics.RaycastAll(new Vector3(p.x, p.y + 120f, p.z), Vector3.down, 250f, Mask, QueryTriggerInteraction.Ignore).Where(h => h.normal.y > 0.8f).OrderBy(h => h.point.y).ToArray();
      if (hs.Length > 0) { b23Reposto = true; jog.Teleportar(hs[0].point + Vector3.up * 0.03f); b23Estavel = e; L($"b23 setores: jogador sem chão embaixo em {V(p)} aos {e:0.0} s: levado ao chão real y {hs[0].point.y:0.00}"); return; }
    }
    bool ok = pronto && !segurando && chao && pendentes == 0 && e - b23Estavel >= 2.0 && e >= 3.0;
    if (!ok && e < 30.0) return;
    string estado = $"cenas carregadas {carregadas} (Perto_ {perto}, Medio_ {medio}; CenasSetores.Carregadas {doStreaming}), pendentes {pendentes}, ProntoEm(60 m) {pronto}, segurando {segurando}, chão sob o jogador {chao}{erro}; jogador em {V(p)}";
    L($"b23 setores: {(ok ? "carregamento parado" : "TEMPO MÁXIMO de 30 s SEM o carregamento parar — o teste começa assim mesmo")} aos {e:0.0} s — {estado}");
    L($"b23 setores: cenas: {nomes}");
    string r;
    try { r = Iniciar(); } catch (System.Exception ex) { r = "ERRO " + ex.GetType().Name + ": " + ex.Message; }
    if (fase != 1) {
      L($"b23 setores: TESTE NÃO INICIADO: {r} — {paredes.Count} paredes achadas, {casos.Count} casos; {estado}. NADA foi medido.");
      fase = 0; Fim("TESTE NÃO INICIADO: " + r);
    }
  }

  /// <summary>24/11 b23: compara as paredes achadas com as da rodada b19 (mesmo ponto da Vila). Só registra; não muda o teste.</summary>
  static void B23ConferirParedes() {
    var pj = jog.transform.position; float dv = new Vector2(pj.x - 4.84f, pj.z - 52.04f).magnitude;
    if (dv > 6f) { L($"b23 setores: jogador a {dv:0} m do ponto da Vila (4.84, 52.04): sem paredes de referência para comparar ({paredes.Count} achadas)"); return; }
    int iguais = 0;
    for (int i = 0; i < B23_REF_P.Length; i++) {
      if (i >= paredes.Count) { L($"b23 setores: parede {i}: NÃO ACHADA (na rodada b19 era {B23_REF_N[i]} em {V(B23_REF_P[i])})"); continue; }
      float d = Vector3.Distance(paredes[i].p, B23_REF_P[i]); bool mesmoNome = paredes[i].nome.EndsWith(B23_REF_N[i]); bool igual = d <= 1.5f && mesmoNome;
      if (igual) iguais++;
      L($"b23 setores: parede {i}: {(igual ? "IGUAL à da rodada b19" : "DIFERENTE da rodada b19")} — agora {paredes[i].nome} em {V(paredes[i].p)}; era {B23_REF_N[i]} em {V(B23_REF_P[i])} ({d:0.00} m, nome {(mesmoNome ? "igual" : "diferente")})");
    }
    L(iguais == B23_REF_P.Length && paredes.Count == B23_REF_P.Length
      ? $"b23 setores: as {iguais} paredes são as da rodada b19, na mesma ordem: os ids do lote (w0_ = Platibanda_G82_Oeste/poste, w1_ = Casa_G88_Laje, w2_ = Casa_G122_Laje/borda do patamar) valem"
      : $"b23 setores: ATENÇÃO — só {iguais} de {B23_REF_P.Length} paredes iguais às da rodada b19 ({paredes.Count} achadas): os ids w0_/w1_/w2_ do lote podem ser de OUTRAS paredes; comparar caso a caso só pelo nome da parede no csv");
  }

  /// <summary>24/11 b23: pontos da cauda da pipa (rabiola de laços e/ou ossos cNN_NN da fita do modelo), a até 12 m dela.</summary>
  static void B23Cauda(PipaVerse.Pipa k, List<Vector3> pts) {
    var rab = Get(k, "rabiola");
    if (rab != null && k.tail) {
      var pp = Get(rab, "points") as Vector3[]; var no = Get(rab, "n"); int n = no is int ? (int)no : 0; var lr = Get(rab, "obj") as LineRenderer;
      if (pp != null && lr != null && lr.gameObject.activeInHierarchy) for (int i = 0; i < n && i < pp.Length; i++) pts.Add(pp[i]);
    }
    var km = Get(k, "kiteMesh") as Transform;
    if (km != null) foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      var bones = smr.bones; if (bones == null) continue;
      foreach (var b in bones.Where(x => x != null && System.Text.RegularExpressions.Regex.IsMatch(x.name, @"^c\d\d_\d\d$")).OrderBy(x => x.name)) pts.Add(b.position);
    }
    pts.RemoveAll(x => (x - k.position).sqrMagnitude > 144f);
  }

  static void B23Resultado() { if (b23Pend != null) { L($"      {b23Pend}: {FotoProva.Resultado}"); b23Pend = null; } }

  /// <summary>24/11 b23: pede a foto do caso. Geral: pipa + cauda inteira + superfície embaixo + parede em frente + poste, de lado, a 3–6 m.
  /// De perto: a 1–1,5 m do ponto de maior penetração medido (ou, sem penetração, do ponto da cauda com mais folga até a superfície).
  /// Não mede nada do caso (a folga da foto é só para escolher o ponto e vai só ao log).</summary>
  static void B23Foto(Caso c, bool deperto) {
    string f = "b21_" + (nome == "b21" ? "" : nome + "_") + "rabiola_" + c.id + (deperto ? "_perto" : "_geral") + ".png";
    try {
      var k = c.k; if (k == null || !k.InWorld) { L($"  foto {f} PULADA: a pipa não está no mundo ({(k != null ? k.state.ToString() : "sem pipa")})"); return; }
      var pts = new List<Vector3>(); B23Cauda(k, pts);
      var n = c.w.n; var tang = Vector3.Cross(Vector3.up, n).normalized; string r, oque;
      if (!deperto) {
        var b = new Bounds(k.position, Vector3.zero); foreach (var p in pts) b.Encapsulate(p);
        var km = Get(k, "kiteMesh") as Transform;
        if (km != null) foreach (var mr in km.GetComponentsInChildren<MeshRenderer>(false)) if (mr.enabled && mr.bounds.size.magnitude < 3f && mr.bounds.SqrDistance(k.position) < 4f) b.Encapsulate(mr.bounds);
        float desnivel = b.size.y; int sob = 0; int passo = Mathf.Max(1, pts.Count / 12);
        if (Physics.Raycast(k.position + Vector3.up * 0.05f, Vector3.down, out var hk, 1.5f, Mask, QueryTriggerInteraction.Ignore)) { b.Encapsulate(hk.point); sob++; }
        for (int i = 0; i < pts.Count; i += passo) if (Physics.Raycast(pts[i] + Vector3.up * 0.05f, Vector3.down, out var hp, 1.5f, Mask, QueryTriggerInteraction.Ignore)) { b.Encapsulate(hp.point); sob++; }
        float dw = Vector3.Dot(k.position - c.w.p, n); if (dw > -0.5f && dw < 2f) b.Encapsulate(k.position - n * dw);
        string poste = "";
        foreach (var col in Physics.OverlapSphere(b.center, b.extents.magnitude + 0.6f, Mask, QueryTriggerInteraction.Ignore)) {
          var cb = col.bounds; if (cb.size.x > 1f || cb.size.z > 1f || cb.size.y < 2.5f) continue;   // fino e alto = poste
          var q = cb.ClosestPoint(k.position); float d = (q - k.position).magnitude; foreach (var p in pts) d = Mathf.Min(d, (cb.ClosestPoint(p) - p).magnitude);
          if (d > 0.6f) continue;
          b.Encapsulate(q + Vector3.up * 1.2f); b.Encapsulate(q - Vector3.up * 0.6f); if (poste.Length < 200) poste += $" POSTE no quadro: {Caminho(col.transform)} a {d * 100f:0} cm;";
        }
        float raio = b.extents.magnitude + 0.25f; var cima = Vector3.up * 0.35f;
        r = FotoProva.Pedir(FOTOS + f, b.center, raio, tang * 0.94f + n * 0.35f + cima, 3f, 6f,
          n * 0.35f - tang * 0.94f + cima, n * 0.71f + tang * 0.71f + cima, n * 0.71f - tang * 0.71f + cima, n + cima,
          tang * 0.94f - n * 0.35f + cima, -n * 0.35f - tang * 0.94f + cima, n * 0.5f + Vector3.up, -n * 0.5f + Vector3.up);
        var outras = casos.Where(x => x != c && x.k != null && x.k != k && (x.k.position - b.center).magnitude < raio + 2f).Select(x => x.id).ToArray();
        oque = $"geral: {k.state}, centro {V(b.center)}, raio {raio:0.00} m, {pts.Count} pontos de cauda (desnível pipa+cauda {desnivel:0.00} m{(desnivel > 0.35f ? ": a cauda desce — borda/degrau no quadro" : "")}), superfície achada sob {sob} pontos, pipa a {dw:0.00} m do plano da parede;{poste}{(outras.Length > 0 ? " outras pipas perto: " + string.Join(" ", outras) + ";" : "")}";
      } else {
        Vector3 alvo, nz;
        if (c.zProf > 0.001f) { alvo = c.zP; nz = c.zN.sqrMagnitude > 0.5f ? c.zN.normalized : Vector3.up; oque = $"de perto: maior penetração medida pelo teste, {c.zProf * 1000f:0} mm em {V(c.zP)}"; }
        else {
          float mg = -1f; int qual = -1; alvo = pts.Count > 0 ? pts[pts.Count - 1] : k.position; nz = Vector3.up;
          for (int i = 0; i < pts.Count; i++) if (Physics.Raycast(pts[i] + Vector3.up * 0.02f, Vector3.down, out var hf, 1.0f, Mask, QueryTriggerInteraction.Ignore)) { float g = Mathf.Max(0f, hf.distance - 0.02f); if (g > mg) { mg = g; qual = i; alvo = pts[i]; nz = hf.normal; } }
          oque = qual >= 0 ? $"de perto: sem penetração medida; ponto da cauda com a maior folga até a superfície embaixo, {mg * 1000f:0} mm (ponto {qual} de {pts.Count}, {V(alvo)}; raio para baixo de até 1 m, medida só da foto)"
                           : $"de perto: sem penetração medida e sem superfície a menos de 1 m sob a cauda; {(pts.Count > 0 ? "ponta da cauda" : "centro da pipa")} {V(alvo)}";
        }
        var lado = Mathf.Abs(nz.y) > 0.7f ? n : new Vector3(nz.x, 0f, nz.z).normalized; var tz = Vector3.Cross(Vector3.up, lado).normalized; var sobe = Vector3.up * 0.55f;
        r = FotoProva.Pedir(FOTOS + f, alvo + nz * 0.03f, 0.35f, lado * 0.6f + tz * 0.6f + sobe, 1f, 1.5f,
          lado * 0.6f - tz * 0.6f + sobe, lado + sobe, tz * 0.6f - lado * 0.6f + sobe, -lado * 0.6f - tz * 0.6f + sobe, tz + sobe, -tz + sobe, Vector3.up + lado * 0.3f);
      }
      L($"  foto {f} — {oque} {r}");
      if (FotoProva.Ocupada) b23Pend = "foto " + f;
    } catch (System.Exception ex) { L($"  foto {f} NÃO pedida: ERRO {ex.GetType().Name}: {ex.Message}"); }
  }

'''

# sub   = (nome, "sub", texto de antes — 1 vez —, texto de depois)
# faixa = (nome, "faixa", linha inicial — 1 vez, entra —, linha final — 1 vez, NÃO entra —, md5 da faixa de antes, texto de depois)
A_RUN = '    var mods = PipaVerse.PipasModelos.Todas; modeloCauda = null;\n'
A_VENTO = '    L($"vento base {V(wdir)}; jogador em {V(jog.transform.position)}");\n'
A_TICK = '    double t = EditorApplication.timeSinceStartup - t0; quadro++;\n'
A_FIM = '    EditorApplication.update -= Tick; camPos = null;\n'
A_CHAO = '  static float Chao(Vector3 p) => '


def trechos(bloco):
    return [
        ("1 Run só arma a espera; corpo vira Iniciar()", "sub", A_RUN, RUN + A_RUN),
        ("2 conferir as paredes com as da rodada b19", "sub", A_VENTO, A_VENTO + '    B23ConferirParedes();   // 24/11 b23: as paredes são as mesmas (e na mesma ordem) da rodada b19?\n'),
        ("3 Tick: FotoProva.Passo e espera dos setores", "sub", A_TICK, TICK + A_TICK),
        ("4 fotos dos casos (zoom + frente/lado) por FotoProva", "faixa",
         '      if (fotoIdx >= filaFotos.Count * 2 && zoomIdx < zooms.Count) {\n',
         '    if (fase == 4 || fase == 5 || fase == 6) TickMinha(t, dt);\n', "3c854ab9892b83f32eef1fa177fe5db4", FASE3),
        ("5 fotos do caso do jogador por FotoProva", "faixa",
         '      { var dlg = Get(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); }\n',
         '  static void Medir(Caso c) {\n', "6ab559573730c722074209c229bf70c8", JOGADOR),
        ("6 Fim devolve a câmera", "sub", A_FIM, A_FIM + '    try { FotoProva.Restaurar(); } catch { }   // 24/11 b23: devolve câmera/1ª pessoa/cartão se sobrou foto pendente\n'),
        ("7 funções b23 + bloco FotoProva", "sub", A_CHAO, AJUDA + bloco + "\n" + A_CHAO),
    ]


def md5b(b): return hashlib.md5(b).hexdigest()


def ler(): return io.open(ALVO, "rb").read()


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80])); sys.exit(3)


def novo(bruto):
    """Devolve (bytes novos, lista de problemas). Mantém o fim de linha do arquivo (CRLF ou LF)."""
    s = bruto.decode("utf-8"); crlf = "\r\n" in s; t = s.replace("\r\n", "\n"); ruins = []
    if "B23Esperar" in t or "FotoProva" in t: return None, ["o arquivo JÁ tem o patch das fotos (B23Esperar/FotoProva)"]
    if not os.path.exists(BLOCO_ARQ): return None, ["não existe " + BLOCO_ARQ]
    bb = io.open(BLOCO_ARQ, "rb").read()
    if md5b(bb) != BLOCO_MD5: return None, ["foto_prova_bloco.cs mudou (md5 %s, o compilado era %s): compile de novo (compilar.py) e acerte BLOCO_MD5" % (md5b(bb), BLOCO_MD5)]
    bloco = bb.decode("utf-8").replace("\r\n", "\n")
    for tr in trechos(bloco):
        if tr[1] == "sub":
            nome, _, a, d = tr; n = t.count(a)
            if n != 1: ruins.append("trecho %s: a âncora aparece %d vez(es) (tem de ser 1)" % (nome, n)); continue
            t = t.replace(a, d)
        else:
            nome, _, ini, fim, m, d = tr; n1 = t.count(ini); n2 = t.count(fim)
            if n1 != 1 or n2 != 1: ruins.append("trecho %s: linha inicial %d vez(es), linha final %d vez(es) (tem de ser 1 e 1)" % (nome, n1, n2)); continue
            i = t.find(ini); j = t.find(fim)
            if j <= i: ruins.append("trecho %s: a linha final vem antes da inicial" % nome); continue
            achado = md5b(t[i:j].encode("utf-8"))
            if achado != m: ruins.append("trecho %s: a faixa mudou (md5 %s, esperado %s; %d linhas)" % (nome, achado, m, t[i:j].count("\n"))); continue
            t = t[:i] + d + t[j:]
    return (t.replace("\n", "\r\n") if crlf else t).encode("utf-8"), ruins


def main():
    if not os.path.exists(ALVO): print("RECUSADO: não existe " + ALVO); sys.exit(3)
    bruto = ler()
    if MODO == "--desfazer":
        exigir_trava()
        if not (os.path.exists(REG) and os.path.exists(GUARDA)): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        if md5b(bruto) == r["antes"]: print("já está como antes (%s). Nada a fazer." % r["antes"]); sys.exit(0)
        if md5b(bruto) != r["depois"]: print("RECUSADO: %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (ALVO, md5b(bruto), r["depois"])); sys.exit(3)
        g = io.open(GUARDA, "rb").read()
        if md5b(g) != r["antes"]: print("RECUSADO: a cópia de antes não confere (md5 %s, esperado %s)." % (md5b(g), r["antes"])); sys.exit(3)
        io.open(ALVO, "wb").write(g); print("desfeito %s -> md5 %s (igual ao de antes)" % (ALVO, md5b(ler()))); sys.exit(0)
    n, ruins = novo(bruto)
    if MODO == "--conferir":
        print("SÓ LEITURA: %s md5 %s" % (ALVO, md5b(bruto)))
        for x in ruins: print("  NÃO BATE: " + x)
        if not ruins: print("  os 7 trechos batem (5 âncoras 1 vez cada, 2 faixas com o md5 esperado); depois do --aplicar o md5 seria %s" % md5b(n))
        sys.exit(1 if ruins else 0)
    if MODO != "--aplicar": print(USO); sys.exit(2)
    exigir_trava()
    if ruins:
        for x in ruins: print("RECUSADO: " + x)
        print("Nada foi gravado."); sys.exit(3)
    os.makedirs(ANTES, exist_ok=True)
    io.open(GUARDA, "wb").write(bruto)
    json.dump({"antes": md5b(bruto), "depois": md5b(n), "alvo": ALVO}, io.open(REG, "w", encoding="utf-8"))
    io.open(ALVO, "wb").write(n)
    print("gravado %s %s (antes %s, cópia em %s)" % (ALVO, md5b(ler()), md5b(bruto), GUARDA))


if __name__ == "__main__":
    main()
