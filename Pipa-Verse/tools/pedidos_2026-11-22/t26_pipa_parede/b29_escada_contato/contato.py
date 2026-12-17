# -*- coding: utf-8 -*-
# T26 b29 (25/11/2026) — CONTATO IMPOSTO DA RABIOLA NA MÃO-FRANCESA DA ESCADA DE MÃO. Patch de 5 trechos de tools/ue/rs/t26_teste.cs
# (SÓ o script de teste; NADA do jogo muda). Vale por cima do teste com o lote (b20) e as fotos (b23) — usa FotoProva e a espera
# dos setores do b23; sem as fotos o --conferir acusa (âncora 2 não existe).
# Com o patch, o teste chamado com o nome "b29" e com tools/.t26_contato.txt = id de uma escada (Resources/escadas_mao.json):
#   - NÃO procura paredes nem lança os casos de parede; cria pipas PARADAS (nunca chama Pipa.Update nelas) com a raiz da cauda
#     junto da mão-francesa de CIMA (laje - 0,12) e da do MEIO (chão + 0,35 + k x 1,5), em 2 modos:
#         A = raiz 0,40 m ACIMA do alvo (cauda cai por cima da peça)      B = raiz NO alvo (6 cm acima do meio da peça: pousada nela)
#     e, em cada um, as 2 caudas do jogo: L = rabiola de LAÇOS (lado +tg, o da rodada cq12) e F = FITA/cauda do modelo
#     (CaudaFisica; lado -tg, a outra mão-francesa do mesmo nível) -> até 8 pipas, 4 casos (topoA topoB meioA meioB).
#   - a cauda começa ESTICADA NO AR LIVRE, para cima e para fora da parede (nenhum ponto nasce dentro de nada: o log conta), e
#     cai só pela física do jogo, sem vento (pousada = true): Rabiola.Update(dt, raiz) e CaudaFisica.Avancar(dt, true).
#   - 7 s com as caixas T26_ColisorEscada LIGADAS (fase "com"), fotos; depois as caixas DESTA escada desligadas só no Play
#     (BoxCollider.enabled = false; religadas no fim e no Fim() do teste; nada é salvo em cena), pipas novas, 7 s (fase "sem"), fotos.
#   - por pipa e fase, linha "B29;..." no log: menor distância de qualquer ponto/osso da cauda à MALHA DESENHADA da escada e às
#     caixas; penetração máxima e final no colisor do jogo e na malha desenhada da escada (PenCauda do próprio teste).
# Sem o arquivo tools/.t26_contato.txt (ou com outro nome de teste) o teste roda como antes.
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python contato.py --conferir              SÓ LEITURA: cada âncora bate 1 vez? mostra os md5
#    python contato.py --aplicar               GRAVA tools/ue/rs/t26_teste.cs (exige tools/.trava_unity/dono.txt com "T26" ou "RODADA")
#    python contato.py --desfazer              devolve idêntico (md5) o arquivo de antes; recusa se o arquivo mudou depois do --aplicar
#    (qualquer um) --copia PASTA               trabalha em PASTA\t26_teste.cs, sem tocar no projeto; sem trava, a não ser que exista
#                                              PASTA\dono.txt. A cópia de antes fica em PASTA\antes_contato.
# ORDEM: aplicar lote -> fotos -> CONTATO; desfazer CONTATO -> fotos -> lote. NÃO combina com o mirado.py do b27 (um ou outro).
import os, sys, io, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
USO = """uso (um modo, sempre):
    python contato.py --conferir | --aplicar | --desfazer   [--copia PASTA]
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
    ALVO = os.path.join(COPIA, "t26_teste.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_contato")
else:
    ALVO = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
GUARDA = os.path.join(ANTES, "t26_teste_2026-11-25_antes_b29_contato.cs"); REG = os.path.join(ANTES, "contato_md5.json")

AJUDA = r'''  // ---------------------------------------------------------------- 25/11 b29: CONTATO IMPOSTO da cauda na mão-francesa da escada de mão (tools/.t26_contato.txt)
  const string B29_ARQ = "D:/Pipa Verse/Pipa-Verse/tools/.t26_contato.txt";
  const float B29_DUR = 7f;   // s de física por fase
  class B29Caso {
    public string id, lugar, modo, cauda; public Caso c; public Vector3 alvo, raiz; public Transform km; public PipaVerse.CaudaFisica cf; public object rab;
    public float dMalha = 9f, dCaixa = 9f, tMin, colMax, colFim, visMax, visFim; public Vector3 pMin; public string hitCol = "", hitVis = "", nota = ""; public int iniDentro, pontos;
  }
  static readonly List<B29Caso> b29 = new List<B29Caso>(), b29Fotos = new List<B29Caso>(); static readonly List<BoxCollider> b29Caixas = new List<BoxCollider>();
  static readonly List<Vector3> b29Pts = new List<Vector3>(); static Vector3[] b29Dirs;
  static int b29Id, b29Passo, b29Q, b29FotoI; static float b29T, b29Topo, b29Chao, b29Afasta, b29Meia, b29YTopo, b29YMeio; static string b29Fase = "com"; static bool b29Desligadas, b29Rodou, b29Acabou;
  static Vector3 b29Pe, b29N, b29Tg; static Bounds b29Lim;

  /// <summary>25/11 b29: o teste foi chamado como "b29" e tools/.t26_contato.txt traz o id de uma escada?</summary>
  static bool B29Ativo() {
    b29Id = 0; if (nome != "b29" || !System.IO.File.Exists(B29_ARQ)) return false;
    foreach (var tk in System.IO.File.ReadAllText(B29_ARQ).Split(new[] { ' ', '\t', ',', ';', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries)) if (int.TryParse(tk, out int id)) { b29Id = id; break; }
    return b29Id > 0;
  }
  static object B29Chamar(object o, string m, params object[] a) { var mi = o.GetType().GetMethod(m, F, null, a.Select(v => v.GetType()).ToArray(), null); return mi != null ? mi.Invoke(o, a) : null; }

  /// <summary>25/11 b29: acha a escada, monta a malha desenhada dela (colisores temporários fora da máscara do cenário), acha as caixas e cria os casos da fase "com".</summary>
  static string B29Iniciar() {
    b29.Clear(); b29Caixas.Clear(); b29Fase = "com"; b29Desligadas = false; b29Passo = 0; b29Rodou = true; b29Acabou = false;
    var e = PipaVerse.EscadasMao.Todas.FirstOrDefault(x => x.id == b29Id);
    if (e == null) return $"b29: a escada {b29Id} não existe em Resources/escadas_mao.json";
    b29Pe = e.Pe; b29N = e.Normal; b29Tg = new Vector3(e.nz, 0f, -e.nx); b29Topo = e.topo; b29Chao = e.chao; b29Afasta = e.afasta; b29Meia = e.meia_largura;
    int nm = (int)((e.topo - e.chao - 0.6f) / 1.5f) + 1;   // mãos-francesas de 1,5 em 1,5 m (tools/escadas_mao_blender.py:80)
    b29YTopo = e.topo - 0.12f; b29YMeio = e.chao + 0.35f + (nm / 2) * 1.5f;
    int nv = B29MontarMalha();
    if (nv == 0) return $"b29: a MALHA DESENHADA da escada {b29Id} não está carregada/visível (jogador em {V(jog.transform.position)}, pé da escada {V(b29Pe)}) — sem medida possível";
    foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) if (b != null && b.name == "T26_ColisorEscada" && b.transform.parent != null && b.transform.parent.name.EndsWith("EscadaMao_" + b29Id)) b29Caixas.Add(b);
    L($"b29 contato: escada {b29Id} pé {V(b29Pe)} normal {V(b29N)} laje {b29Topo:0.00} chão {b29Chao:0.00} afasta {b29Afasta:0.000} meia-largura {b29Meia:0.000}; mão-francesa de CIMA y {b29YTopo:0.00}, do MEIO y {b29YMeio:0.00}; malhas desenhadas {nv}; caixas T26_ColisorEscada {b29Caixas.Count} (ligadas {b29Caixas.Count(x => x.enabled)}): {string.Join(" | ", b29Caixas.Select(x => V(x.bounds.min) + ".." + V(x.bounds.max)))}; jogador a {Vector3.Distance(jog.transform.position, b29Pe + Vector3.up * b29Chao):0.0} m do pé; modelo da fita: {modeloCauda}");
    B29Criar();
    t0 = EditorApplication.timeSinceStartup; fase = 29;
    return "b29 contato imposto: " + b29.Count + " pipas paradas na escada " + b29Id;
  }

  /// <summary>25/11 b29: a malha DESENHADA da escada (LOD 0, visível) vira MeshCollider temporário na lista "vis" do teste, numa camada FORA da
  /// máscara do cenário (a física da cauda não bate nele: só Collider.Raycast do teste o consulta). Em lote estático, recorta os submeshes dela.</summary>
  static int B29MontarMalha() {
    LimparVisual(); string chave = "EscadaMao_" + b29Id; bool tem = false;
    int cam = (Mask & (1 << 2)) == 0 ? 2 : Enumerable.Range(1, 31).FirstOrDefault(i => (Mask & (1 << i)) == 0);
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy || mr.forceRenderingOff || !NoLod0(mr)) continue;
      if (!Caminho(mr.transform).Split('/').Any(s => s.EndsWith(chave))) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
      var go = new GameObject("vis:" + Caminho(mr.transform)); go.hideFlags = HideFlags.DontSave; go.layer = cam; Mesh m = mf.sharedMesh; string como = "malha própria";
      if (!mr.isPartOfStaticBatch) { go.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation); go.transform.localScale = mr.transform.lossyScale; }
      else {
        try {
          int s0 = mr.subMeshStartIndex, sn = Mathf.Max(1, mr.sharedMaterials.Length); var tr = new List<int>();
          for (int s = s0; s < s0 + sn && s < m.subMeshCount; s++) tr.AddRange(m.GetTriangles(s));
          var nmh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; nmh.vertices = m.vertices; nmh.triangles = tr.ToArray(); nmh.RecalculateBounds(); m = nmh; como = $"recorte do lote estático (submeshes {s0}..{s0 + sn - 1}, {tr.Count / 3} triângulos)";
        } catch (System.Exception ex) { como = "LOTE ESTÁTICO INTEIRO (não deu para recortar: " + ex.GetType().Name + ") — a distância pode ser a de outra peça do lote"; }
      }
      var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m; vis.Add(mc);
      if (!tem) { b29Lim = mr.bounds; tem = true; } else b29Lim.Encapsulate(mr.bounds);
      L($"b29 contato: malha desenhada {Caminho(mr.transform)} caixa {V(mr.bounds.min)}..{V(mr.bounds.max)} — {como}; colisor temporário na camada {cam} (fora da máscara do cenário: {(Mask & (1 << cam)) == 0})");
    }
    Physics.SyncTransforms();
    return vis.Count;
  }

  /// <summary>25/11 b29: cria as pipas PARADAS da fase atual (nunca recebem Pipa.Update): raiz imposta, cauda esticada no ar livre.</summary>
  static void B29Criar() {
    var w = new Parede { p = b29Pe + Vector3.up * b29YMeio, n = b29N, nome = "contato:EscadaMao_" + b29Id, alto = 99f, chao = b29Chao };
    foreach (var (lugar, y) in new[] { ("topo", b29YTopo), ("meio", b29YMeio) }) foreach (var modo in new[] { "A", "B" }) foreach (var cauda in new[] { "L", "F" }) {
      if (cauda == "F" && modeloCauda == null) continue;
      var tgl = b29Tg * (cauda == "L" ? 1f : -1f);
      var alvo = b29Pe + b29N * (b29Afasta * 0.5f) + tgl * b29Meia; alvo.y = y;
      var raiz = alvo + Vector3.up * (modo == "A" ? 0.40f : 0.06f); int sub = 0;
      while (sub < 30 && Physics.CheckSphere(raiz, 0.02f, Mask, QueryTriggerInteraction.Ignore)) { raiz += Vector3.up * 0.01f; sub++; }   // a raiz nasce FORA de colisor
      var c = new Caso { id = $"x{b29Id}_{lugar}{modo}_{cauda}", tipo = cauda == "L" ? "C" : "M", w = w, ini = raiz, vel = Vector3.zero };
      c.mao = alvo + b29N * 25f; c.mao.y = Chao(c.mao) + 1.2f;
      Criar(c);
      var k = c.k; k.velocity = Vector3.zero; k.position = raiz; Set(k, "prev", raiz); k.state = PipaVerse.EstadoPipa.Perdida;   // parada; o teste NÃO chama Pipa.Update nela
      var x = new B29Caso { id = c.id, lugar = lugar, modo = modo, cauda = cauda, c = c, alvo = alvo, raiz = raiz, km = Get(k, "kiteMesh") as Transform };
      if (x.km != null) x.km.SetPositionAndRotation(raiz + Vector3.up * 0.33f, Quaternion.LookRotation(b29N, Vector3.up));   // corpo em pé, de costas na parede (só suporte: não é medido)
      var d0 = (b29N * 0.45f + tgl * 0.25f + Vector3.up * 0.86f).normalized;   // cauda esticada para cima e para fora: ar livre
      try { if (cauda == "L") B29PorLaco(x, d0); else B29PorFita(x, d0); } catch (System.Exception ex) { x.nota = "ERRO ao impor a cauda: " + ex.GetType().Name + " " + ex.Message; }
      b29.Add(x);
      L($"b29 contato [{b29Fase} caixas] {x.id}: alvo = mão-francesa {(lugar == "topo" ? "de CIMA" : "do MEIO")} lado {(cauda == "L" ? "+tg" : "-tg")} em {V(alvo)}; raiz da cauda em {V(raiz)} ({(raiz.y - alvo.y) * 1000f:0} mm acima do alvo{(sub > 0 ? $", subiu {sub} cm para sair de colisor" : "")}), a {B29Dist(raiz) * 1000f:0} mm da malha da escada; {x.pontos} pontos de cauda esticados na direção {V(d0)}, {x.iniDentro} já dentro de colisor no início {x.nota}");
    }
    b29T = 0f; b29Q = 0;
  }
  /// <summary>25/11 b29: rabiola de LAÇOS (Pipa.cs, classe Rabiola): sem vento (pousada), visível, pontos e pontos anteriores esticados a partir da raiz.</summary>
  static void B29PorLaco(B29Caso x, Vector3 d0) {
    var rab = Get(x.c.k, "rabiola"); if (rab == null) { x.nota = "SEM rabiola"; return; }
    x.rab = rab; Set(rab, "pousada", true); B29Chamar(rab, "SetVisible", true); B29Chamar(rab, "Update", 0.0005f, x.raiz);
    var pts = Get(rab, "points") as Vector3[]; var prev = Get(rab, "prev") as Vector3[]; var ok = Get(rab, "okR") as Vector3[]; var cn = Get(rab, "cnR") as Vector3[];
    int n = Get(rab, "n") is int nn ? nn : 0; float seg = Get(rab, "SEG") is float sg ? sg : 0.3f;
    if (pts == null || prev == null) { x.nota = "SEM os pontos da rabiola"; x.rab = null; return; }
    for (int i = 0; i < n && i < pts.Length; i++) {
      var p = x.raiz + d0 * (seg * i); pts[i] = p; prev[i] = p; if (ok != null && i < ok.Length) ok[i] = p; if (cn != null && i < cn.Length) cn[i] = Vector3.zero;
      if (i > 0 && Physics.CheckSphere(p, 0.02f, Mask, QueryTriggerInteraction.Ignore)) x.iniDentro++;
      x.pontos++;
    }
  }
  /// <summary>25/11 b29: FITA/cauda do modelo (CaudaFisica): o LateUpdate dela é desligado (o teste chama Avancar(dt, true) todo quadro),
  /// sem vento (pousada), raízes das cadeias levadas à raiz imposta e cada cadeia esticada com os comprimentos de repouso.</summary>
  static void B29PorFita(B29Caso x, Vector3 d0) {
    var cf = x.km != null ? x.km.GetComponentInChildren<PipaVerse.CaudaFisica>(true) : null; if (cf == null) { x.nota = "SEM CaudaFisica no modelo"; return; }
    x.cf = cf; cf.enabled = false; cf.pousada = true; Set(cf, "iniciado", false); cf.Avancar(0.0001f, true);
    var cad = Get(cf, "cadeias") as System.Collections.IList; if (cad == null || cad.Count == 0) { x.nota = "SEM cadeias na CaudaFisica"; x.cf = null; return; }
    Vector3 soma = Vector3.zero; int nr = 0;
    foreach (var ch in cad) { var p = Get(ch, "p") as Vector3[]; int pai = Get(ch, "pai") is int pi ? pi : -1; if (p != null && p.Length > 0 && pai < 0) { soma += p[0]; nr++; } }
    var delta = nr > 0 ? x.raiz - soma / nr : Vector3.zero; x.km.position += delta; Set(cf, "ultimaRaiz", cf.transform.position);
    var feitos = new List<Vector3[]>();
    foreach (var ch in cad) {
      var p = Get(ch, "p") as Vector3[]; var prev = Get(ch, "prev") as Vector3[]; var ok = Get(ch, "ok") as Vector3[]; var cn = Get(ch, "cn") as Vector3[];
      if (p == null || prev == null || p.Length == 0) { feitos.Add(null); continue; }
      int pai = Get(ch, "pai") is int pi ? pi : -1, os = Get(ch, "osPai") is int oi ? oi : 0;
      var novo = new Vector3[p.Length];
      novo[0] = pai >= 0 && pai < feitos.Count && feitos[pai] != null ? feitos[pai][Mathf.Clamp(os, 0, feitos[pai].Length - 1)] : p[0] + delta;
      for (int i = 1; i < p.Length; i++) novo[i] = novo[i - 1] + d0 * Vector3.Distance(p[i], p[i - 1]);
      for (int i = 0; i < p.Length; i++) {
        p[i] = novo[i]; prev[i] = novo[i]; if (ok != null && i < ok.Length) ok[i] = novo[i]; if (cn != null && i < cn.Length) cn[i] = Vector3.zero;
        if (i > 0 && Physics.CheckSphere(novo[i], 0.02f, Mask, QueryTriggerInteraction.Ignore)) x.iniDentro++;
        x.pontos++;
      }
      feitos.Add(novo);
    }
  }
  /// <summary>25/11 b29: menor distância (m) de p à malha desenhada da escada, por 26 raios de até 0,4 m (faces de trás valem): é um LIMITE
  /// SUPERIOR da distância real (se deu 0,05, a malha está a 0,05 ou menos). 9 = nada a 0,4 m.</summary>
  static float B29Dist(Vector3 p) {
    if (b29Dirs == null) { var l = new List<Vector3>(); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++) if (a != 0 || b != 0 || c != 0) l.Add(new Vector3(a, b, c).normalized); b29Dirs = l.ToArray(); }
    if (b29Lim.SqrDistance(p) > 0.16f) return 9f;
    float best = 0.4f; bool achou = false; bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    try { foreach (var d in b29Dirs) foreach (var mc in vis) if (mc != null && mc.Raycast(new Ray(p, d), out var h, best)) { best = h.distance; achou = true; } }
    finally { Physics.queriesHitBackfaces = bf; }
    return achou ? best : 9f;
  }
  static void B29Pontos(B29Caso x) {
    b29Pts.Clear();
    if (x.rab != null) { var pts = Get(x.rab, "points") as Vector3[]; int n = Get(x.rab, "n") is int nn ? nn : 0; for (int i = 0; pts != null && i < n && i < pts.Length; i++) b29Pts.Add(pts[i]); }
    if (x.cf != null && x.km != null) foreach (var smr in x.km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { var bones = smr.bones; if (bones == null) continue; foreach (var b in bones) if (b != null && System.Text.RegularExpressions.Regex.IsMatch(b.name, @"^c\d\d_\d\d$")) b29Pts.Add(b.position); }
  }
  /// <summary>25/11 b29: distância de cada ponto/osso da cauda à malha desenhada e às caixas ligadas; com pens, a penetração pelo PenCauda do teste
  /// (colisores do jogo; e, com usarVisual, só a malha desenhada DESTA escada, que é o que está na lista "vis").</summary>
  static void B29Medir(B29Caso x, bool pens, bool fim) {
    B29Pontos(x);
    foreach (var p in b29Pts) {
      float d = B29Dist(p); if (d < x.dMalha) { x.dMalha = d; x.pMin = p; x.tMin = b29T; }
      foreach (var b in b29Caixas) if (b != null && b.enabled) { float dc = Vector3.Distance(b.ClosestPoint(p), p); if (dc < x.dCaixa) x.dCaixa = dc; }
    }
    if (!pens) return;
    var k = x.c.k; pior = ""; usarVisual = false; float pc = PenCauda(k); if (pc > x.colMax) { x.colMax = pc; x.hitCol = pior; }
    pior = ""; usarVisual = true; float pv = 0f; try { pv = PenCauda(k); } finally { usarVisual = false; }
    if (pv > x.visMax) { x.visMax = pv; x.hitVis = pior; }
    if (fim) { x.colFim = pc; x.visFim = pv; }
  }
  static void B29Ligar(bool sim) {
    foreach (var b in b29Caixas) if (b != null) b.enabled = sim;
    b29Desligadas = !sim; Physics.SyncTransforms();
    L($"b29 contato: caixas T26_ColisorEscada da escada {b29Id} {(sim ? "RELIGADAS" : "DESLIGADAS só no Play (enabled = false; nada salvo em cena)")}: {b29Caixas.Count(x => x != null)} caixas, ligadas agora {b29Caixas.Count(x => x != null && x.enabled)}");
  }
  static void B29Destruir() { foreach (var x in b29) { try { if (x.c != null && x.c.k != null) x.c.k.Destruir(); } catch { } } b29.Clear(); }
  /// <summary>25/11 b29: chamado no começo do Fim() do teste, em qualquer saída: religa as caixas e tira as pipas.</summary>
  static void B29Fim() {
    if (!b29Rodou) return;
    if (b29Desligadas) B29Ligar(true);
    B29Destruir();
    if (!b29Acabou) L("B29 INCOMPLETO: o teste terminou antes das duas fases (sem prova)");
    b29Rodou = false;
  }
  static void B29Foto(int i) {
    string f; Vector3 ponto, lado; float raio, dmin, dmax; string oque;
    if (i < b29Fotos.Count) {
      var x = b29Fotos[i]; lado = b29Tg * (x.cauda == "L" ? 1f : -1f); ponto = x.dMalha < 1f ? x.pMin : x.alvo; raio = 0.45f; dmin = 1f; dmax = 1.6f;
      f = $"b29_contato_{b29Fase}_{x.id}_perto.png"; oque = x.dMalha < 1f ? $"de perto: ponto da cauda que chegou mais perto da malha da escada ({x.dMalha * 1000f:0} mm aos {x.tMin:0.0} s) {V(x.pMin)}" : $"de perto: a cauda NÃO chegou a 0,4 m da malha; alvo {V(x.alvo)}";
    } else {
      string lugar = i - b29Fotos.Count == 0 ? "topo" : "meio"; lado = b29Tg; ponto = b29Pe + b29N * (b29Afasta * 0.5f); ponto.y = (lugar == "topo" ? b29YTopo : b29YMeio) - 0.5f; raio = 1.6f; dmin = 3f; dmax = 5f;
      f = $"b29_contato_{b29Fase}_{lugar}_geral.png"; oque = $"geral da escada na altura da mão-francesa {(lugar == "topo" ? "de CIMA" : "do MEIO")}, centro {V(ponto)}";
    }
    var sobe = Vector3.up * 0.35f;
    try {
      string r = FotoProva.Pedir(FOTOS + f, ponto, raio, lado * 0.7f + b29N * 0.6f + sobe, dmin, dmax, b29N + sobe, -lado * 0.7f + b29N * 0.6f + sobe, lado + b29N * 0.3f + sobe, b29N * 0.6f + Vector3.up);
      L($"  foto {f} — {oque} {r}"); if (FotoProva.Ocupada) b23Pend = "foto " + f;
    } catch (System.Exception ex) { L($"  foto {f} NÃO pedida: ERRO {ex.GetType().Name}: {ex.Message}"); }
  }
  /// <summary>25/11 b29: a cada quadro (fase 29). Passo 0 = física + medidas por B29_DUR s; passo 1 = fotos; depois a fase "sem" e o fim.</summary>
  static void B29Tick(float dt) {
    foreach (var x in b29) { try { if (x.rab != null) B29Chamar(x.rab, "Update", dt, x.raiz); if (x.cf != null) x.cf.Avancar(dt, true); } catch (System.Exception ex) { if (x.nota.Length < 200) x.nota += " ERRO na física: " + ex.GetType().Name; } }
    if (b29Passo == 0) {
      b29T += dt; b29Q++; bool fim = b29T >= B29_DUR, pens = fim || (b29Q % 20) == 0;
      if (fim || (b29Q & 1) == 0) foreach (var x in b29) { try { B29Medir(x, pens, fim); } catch (System.Exception ex) { if (x.nota.Length < 200) x.nota += " ERRO na medida: " + ex.GetType().Name + " " + ex.Message; } }
      if (!fim) return;
      int lig = b29Caixas.Count(b => b != null && b.enabled);
      foreach (var x in b29)
        L($"B29;{b29Fase};{x.id};{x.lugar};{x.modo};{x.cauda};{lig};{x.dMalha * 1000f:0};{x.dCaixa * 1000f:0};{x.tMin:0.0};{x.colMax * 1000f:0};{x.colFim * 1000f:0};{x.visMax * 1000f:0};{x.visFim * 1000f:0};{x.iniDentro};{x.pontos};{V(x.raiz)};{V(x.pMin)};col: {x.hitCol.Replace(';', ',')} | malha: {x.hitVis.Replace(';', ',')} | {x.nota.Replace(';', ',')}");
      b29Fotos.Clear();
      foreach (var g in b29.GroupBy(x => x.lugar + x.modo)) b29Fotos.Add(g.OrderBy(x => Mathf.Min(x.dMalha, x.dCaixa) - x.visMax).First());
      L($"b29 contato: fase '{b29Fase}' medida em {b29T:0.0} s ({b29Q} quadros); fotos: {b29Fotos.Count} de perto + 2 gerais");
      b29FotoI = 0; b29Passo = 1; return;
    }
    if (FotoProva.Ocupada) return;
    B23Resultado();
    if (b29FotoI < b29Fotos.Count + 2) { B29Foto(b29FotoI); b29FotoI++; return; }
    if (b29Fase == "com") { B29Destruir(); B29Ligar(false); b29Fase = "sem"; B29Criar(); b29Passo = 0; }
    else { B29Ligar(true); b29Acabou = true; L($"B29 FIM: duas fases medidas na escada {b29Id} (com e sem caixas), {B29_DUR:0} s cada"); fase = 9; }
  }

'''

# (nome, texto de antes — tem de existir 1 vez —, texto de depois)
TRECHOS = [
    ("1 em vez das paredes, os casos de contato",
     '    AcharParedes(jog.transform.position);\n',
     '    if (B29Ativo()) return B29Iniciar();   // 25/11 b29: contato imposto na escada de tools/.t26_contato.txt (só no teste "b29")\n'
     '    AcharParedes(jog.transform.position);\n'),
    ("2 a espera dos setores aceita a fase 29",
     '    if (fase != 1) {\n',
     '    if (fase != 1 && fase != 29) {   // 25/11 b29: 29 = contato imposto em andamento\n'),
    ("3 a cada quadro",
     '    if (fase == 9) Fim("ok");\n',
     '    if (fase == 29) B29Tick(dt);   // 25/11 b29: física + medidas + fotos das duas fases\n'
     '    if (fase == 9) Fim("ok");\n'),
    ("4 no fim, religar as caixas",
     '  static void Fim(string porque) {\n',
     '  static void Fim(string porque) {\n'
     '    B29Fim();   // 25/11 b29: religa as caixas da escada e tira as pipas de contato (em qualquer saída)\n'),
    ("5 funções do contato imposto",
     '  static void Criar(Caso c) {\n',
     AJUDA +
     '  static void Criar(Caso c) {\n'),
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
    if "B29Ativo" in t: return None, ["o arquivo JÁ tem o patch do contato imposto (B29Ativo)"]
    if "B27Mirados" in t: ruins.append("o arquivo tem o patch do mirado (b27): desfazer o mirado antes (um ou outro)")
    if "FotoProva" not in t: ruins.append("o arquivo NÃO tem as fotos do b23 (FotoProva): aplicar antes b20/lote.py e b23_fotos/fotos.py")
    for nome, a, d in TRECHOS:
        n = t.count(a)
        if n != 1: ruins.append("trecho %s: a âncora aparece %d vez(es) (tem de ser 1)" % (nome, n)); continue
        t = t.replace(a, d)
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
        if not ruins: print("  os %d trechos batem 1 vez cada; depois do --aplicar o md5 seria %s" % (len(TRECHOS), md5b(n)))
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
