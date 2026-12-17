# -*- coding: utf-8 -*-
# T26 b32 — coleta_aplicar.py: patch SÓ DE TESTE (não muda o jogo). Sobre tools/ue/rs/t26_teste.cs (md5 d35f157f…, laço + corpo já
# aplicados), acrescenta a COLETA dos dados que faltaram nos logs para simular o pouso da fita fora do Unity (sim.py --coleta):
#   - a pele da cauda: por vértice, até 4 influências (osso, peso, posição do vértice no espaço do osso = bindpose · vértice);
#   - por caso, a pose final de TODOS os ossos (posição, rotação, escala) — inclusive os que estão a <= 8 mm, que o b31 não listava;
#   - por osso da corrente: a superfície embaixo (raio para baixo, 0,3 m: ponto, normal, colisor), 9 amostras do apoio em volta
#     (sob o osso, a 0,09 m e a 0,18 m nos 4 lados: acha a beira da laje / o degrau) e as faces ao lado (4 raios rentes, 0,30 m);
#   - conferência no próprio Unity: a fórmula que o simulador usa (soma peso · (osso + R · escala · d)) contra o BakeMesh, em mm.
# Grava <nome>_b32_coleta.txt ao lado do log e, no log, "RESUMO b32 coleta" e "VEREDITO b32 coleta: SERVE / NÃO SERVE".
#
#   python coleta_aplicar.py --conferir            SÓ LEITURA: md5 esperado? cada âncora bate 1 vez e fora de comentário?
#   python coleta_aplicar.py --aplicar             grava (guarda o de antes em antes/); exige a trava (dono.txt com "T26" ou "RODADA")
#   python coleta_aplicar.py --desfazer            devolve o arquivo idêntico (md5); recusa se ele mudou depois do --aplicar
#   (qualquer um) --copia PASTA                    trabalha em PASTA/t26_teste.cs, sem tocar no projeto; a trava só vale se existir
#                                                  PASTA/dono.txt (aí tem de conter "T26" ou "RODADA")
# Códigos de saída: 0 ok; 1 erro; 2 uso; 3 recusado.
import os, sys, io, re, json, hashlib, datetime
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = r"D:\Pipa Verse\Pipa-Verse"
MD5_TESTE = "d35f157f31c65a0fb646fc325f1b2ffa"
USO = "uso: python coleta_aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]"

A_CHAMADA = "    float pc = PenCorpo(k, 1), pca = PenCauda(k), pl = PenLinha(k, c.mao);\n"
N_CHAMADA = A_CHAMADA + '    try { ColetaB32(c); } catch (System.Exception e32) { L($"    {c.id} b32 COLETA ERRO: {e32.GetType().Name} {e32.Message}"); }   // 25/11/2026 (T26 b32): só coleta\n'

A_METODO = "  static void Medir(Caso c) {\n"
N_METODO = r'''  // ------------------------------------------------------------------ 25/11/2026 (T26 b32) — SÓ COLETA, não muda o jogo
  // Grava a pele (influências), a pose final de todos os ossos e, por osso da corrente, o apoio embaixo, 9 amostras em volta e as
  // faces ao lado: é o que o simulador fora do Unity (b32_fita/sim.py --coleta) precisa para aplicar a regra do pouso.
  static readonly System.Text.StringBuilder col32 = new System.Text.StringBuilder(); static readonly HashSet<string> pele32 = new HashSet<string>();
  static int casos32, ossos32, apoio32, verts32, lados32, semPele32; static float dif32;
  static readonly System.Globalization.CultureInfo CI32 = System.Globalization.CultureInfo.InvariantCulture;
  static string F32(Vector3 v) => string.Format(CI32, "{0:0.0000};{1:0.0000};{2:0.0000}", v.x, v.y, v.z);
  static int Bi32(BoneWeight w, int j) => j == 0 ? w.boneIndex0 : j == 1 ? w.boneIndex1 : j == 2 ? w.boneIndex2 : w.boneIndex3;
  static float Pw32(BoneWeight w, int j) => j == 0 ? w.weight0 : j == 1 ? w.weight1 : j == 2 ? w.weight2 : w.weight3;
  static void ColetaB32(Caso c) {
    var k = c.k; var km = Get(k, "kiteMesh") as Transform; if (km == null) return;
    if (km.GetComponentInChildren<PipaVerse.CaudaFisica>(false) == null) return;
    const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
    casos32++; int si = -1;
    foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!smr.isVisible && !smr.enabled) continue;
      var bones = smr.bones; var sm = smr.sharedMesh; if (bones == null || bones.Length == 0 || sm == null) continue;
      si++;
      string malha = (smr.name + "_" + sm.name + "_" + sm.vertexCount).Replace(';', ',');
      var rest = new List<Vector3>(); BoneWeight[] bw = null; Matrix4x4[] bind = null;
      try { if (sm.isReadable) { sm.GetVertices(rest); bw = sm.boneWeights; bind = sm.bindposes; } } catch { }
      if (bw == null || bw.Length != rest.Count || bind == null || bind.Length != bones.Length) { semPele32++; L($"    {c.id} b32 COLETA: malha {malha} sem pesos legíveis (isReadable={sm.isReadable}) — pele NÃO gravada"); continue; }
      if (pele32.Add(malha)) {
        col32.AppendLine("PELE;" + malha + ";" + rest.Count);
        for (int i = 0; i < rest.Count; i++) {
          var sb = new System.Text.StringBuilder(); int ni = 0;
          for (int j = 0; j < 4; j++) {
            int bi = Bi32(bw[i], j); float pw = Pw32(bw[i], j); if (pw <= 0f || bi < 0 || bi >= bind.Length) continue;
            ni++; sb.Append(string.Format(CI32, ";{0};{1:0.00000};", bi, pw)).Append(F32(bind[bi].MultiplyPoint3x4(rest[i])));
          }
          col32.Append("V;").Append(malha).Append(';').Append(i).Append(';').Append(ni).Append(sb.ToString()).AppendLine(); verts32++;
        }
      }
      // conferência: a fórmula do simulador contra a malha assada (1 vértice a cada 5)
      var mesh = new Mesh(); smr.BakeMesh(mesh, false); mesh.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      for (int i = 0; i < vs.Count && i < rest.Count; i += 5) {
        Vector3 s = Vector3.zero; float tot = 0f;
        for (int j = 0; j < 4; j++) {
          int bi = Bi32(bw[i], j); float pw = Pw32(bw[i], j); if (pw <= 0f || bi < 0 || bi >= bind.Length || bones[bi] == null) continue;
          var t = bones[bi]; s += pw * (t.position + t.rotation * Vector3.Scale(t.lossyScale, bind[bi].MultiplyPoint3x4(rest[i]))); tot += pw;
        }
        if (tot > 0.999f) dif32 = Mathf.Max(dif32, Vector3.Distance(s, M.MultiplyPoint3x4(vs[i])));
      }
      Object.Destroy(mesh);
      col32.AppendLine("CASO;" + c.id + ";" + si + ";" + malha + ";" + bones.Length + ";" + F32(k.position));
      int nC = 0, nA = 0, nL = 0;
      for (int b = 0; b < bones.Length; b++) {
        var t = bones[b]; if (t == null) continue; var p = t.position; var q = t.rotation;
        bool cad = System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^c\d\d_\d\d$"); string ap = "0;0;0;0;0;0;0;-1;-"; RaycastHit h = default(RaycastHit); bool tem = false;
        if (cad) {
          nC++; tem = Physics.Raycast(p + Vector3.up * 0.05f, Vector3.down, out h, 0.35f, Mask, QT);
          if (tem) { nA++; ap = "1;" + F32(h.point) + ";" + F32(h.normal) + ";" + (h.distance - 0.05f).ToString("0.0000", CI32) + ";" + Caminho(h.collider.transform).Replace(';', ','); }
        }
        col32.AppendLine(string.Format(CI32, "OSSO;{0};{1};{2};{3};{4};{5:0.000000};{6:0.000000};{7:0.000000};{8:0.000000};{9};{10}", c.id, si, b, t.name.Replace(';', ','), F32(p), q.x, q.y, q.z, q.w, F32(t.lossyScale), ap));
        if (!tem) continue;
        Vector3 n = h.normal, ex = Vector3.ProjectOnPlane(Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.forward, n).normalized, ez = Vector3.Cross(n, ex);
        for (int j = 0; j < 9; j++) {   // 0 = sob o osso; 1 a 4 = a 0,09 m; 5 a 8 = a 0,18 m (a meia-largura da fita)
          float r = j == 0 ? 0f : j < 5 ? 0.09f : 0.18f; int d4 = (j + 3) % 4; var dir = d4 == 0 ? ex : d4 == 1 ? -ex : d4 == 2 ? ez : -ez;
          var o = h.point + n * 0.05f + dir * r; bool hit = Physics.Raycast(o, -n, out var ha, 0.35f, Mask, QT);
          col32.AppendLine("AMOSTRA;" + c.id + ";" + si + ";" + b + ";" + j + ";" + F32(o) + ";" + (hit ? "1" : "0") + ";" + F32(hit ? ha.point : Vector3.zero) + ";" + F32(hit ? ha.normal : Vector3.zero));
        }
        for (int j = 0; j < 4; j++) {   // faces ao lado, rentes ao apoio (10 mm acima)
          var dir = j == 0 ? ex : j == 1 ? -ex : j == 2 ? ez : -ez;
          if (!Physics.Raycast(h.point + n * 0.010f, dir, out var hl, 0.30f, Mask, QT)) continue;
          nL++; col32.AppendLine("LADO;" + c.id + ";" + si + ";" + b + ";" + j + ";" + F32(hl.point) + ";" + F32(hl.normal) + ";" + hl.distance.ToString("0.0000", CI32));
        }
      }
      ossos32 += nC; apoio32 += nA; lados32 += nL;
      L($"    {c.id} b32 COLETA: {malha}: ossos da corrente {nC}, com superfície a <= 0,3 m embaixo {nA}, faces ao lado {nL}");
    }
  }
  static void FimColetaB32() {
    L(string.Format(CI32, "RESUMO b32 coleta: casos com cauda {0}; ossos da corrente {1}, com superfície a <= 0,3 m embaixo {2}; faces ao lado {3}; vértices da pele gravados {4} em {5} malhas ({6} malhas sem pesos legíveis); fórmula do simulador x BakeMesh: máx {7:0.0} mm",
      casos32, ossos32, apoio32, lados32, verts32, pele32.Count, semPele32, dif32 * 1000f));
    bool serve = casos32 > 0 && ossos32 > 0 && apoio32 > 0 && verts32 > 0 && dif32 < 0.002f;
    L(serve ? "VEREDITO b32 coleta: SERVE — rodar: python b32_fita/sim.py --coleta <este>_b32_coleta.txt"
            : "VEREDITO b32 coleta: NÃO SERVE (sem casos com cauda, sem ossos com apoio, pele não gravada ou fórmula x BakeMesh >= 2 mm) — o simulador não pode ser usado");
    System.IO.File.WriteAllText(DIR + nome + "_b32_coleta.txt", col32.ToString());
    col32.Length = 0; pele32.Clear(); casos32 = ossos32 = apoio32 = verts32 = lados32 = semPele32 = 0; dif32 = 0f;
  }

''' + A_METODO

A_FIM = '    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());\n'
N_FIM = '    try { FimColetaB32(); } catch (System.Exception e32) { L("b32 COLETA ERRO no fim: " + e32.Message); }   // 25/11/2026 (T26 b32): só coleta\n' + A_FIM

TRECHOS = [("chamada em Medir", A_CHAMADA, N_CHAMADA), ("métodos da coleta", A_METODO, N_METODO), ("gravação no Fim", A_FIM, N_FIM)]
# instruções que têm de existir 1 vez no arquivo SEM os comentários (o b28 compilou com a instrução nova dentro de um "//")
PROVAS = ["try { ColetaB32(c); }", "try { FimColetaB32(); }", "static void ColetaB32(Caso c) {", 'System.IO.File.WriteAllText(DIR + nome + "_b32_coleta.txt", col32.ToString());', "VEREDITO b32 coleta: SERVE"]


def md5b(b): return hashlib.md5(b).hexdigest()
def ler(p): return io.open(p, "rb").read()
def sem_comentarios(t): return "\n".join(re.sub(r"//.*$", "", l) for l in t.split("\n"))


def modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args): return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


def novo(bruto):
    """Devolve (bytes novos, erros). Cada âncora 1 vez, fora de comentário; o código novo fica fora de comentário."""
    crlf = b"\r\n" in bruto; t = bruto.decode("utf-8").replace("\r\n", "\n"); erros = []
    for nome, a, n in TRECHOS:
        q = t.count(a)
        if q != 1: erros.append("âncora \"%s\" bate %d vez(es) (tem de ser 1)" % (nome, q)); continue
        pos = t.index(a); ini = t.rfind("\n", 0, pos) + 1
        if "//" in t[ini:pos] or t[max(0, ini - 3):ini].rstrip().endswith("\\"): erros.append("âncora \"%s\" está dentro de um comentário" % nome); continue
        t = t.replace(a, n)
    if not erros:
        s = sem_comentarios(t)
        for p in PROVAS:
            if s.count(p) != 1: erros.append("depois de aplicar, \"%s\" aparece %d vez(es) fora de comentário (tem de ser 1)" % (p, s.count(p)))
    return (t.replace("\n", "\r\n") if crlf else t).encode("utf-8"), erros


def main():
    m = modo(sys.argv[1:])
    if m is None: print(USO); sys.exit(2)
    qual, copia = m
    if copia:
        copia = os.path.abspath(copia); baixo = copia.replace("\\", "/").lower()
        if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or "/tools/ue" in baixo: print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools/ue."); sys.exit(3)
        arq = os.path.join(copia, "t26_teste.cs"); antes = os.path.join(copia, "antes_b32"); dono = os.path.join(copia, "dono.txt"); exige = os.path.exists(dono)
    else:
        arq = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"); antes = os.path.join(AQUI, "antes"); dono = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); exige = True
    reg = os.path.join(antes, "b32_coleta_md5.json"); guarda = os.path.join(antes, "t26_teste_2026-11-25_antes_b32_coleta.cs")
    if not os.path.exists(arq): print("ERRO: não existe " + arq); sys.exit(1)
    atual = md5b(ler(arq))

    def trava():
        if not exige: return
        txt = io.open(dono, encoding="utf-8", errors="replace").read() if os.path.exists(dono) else ""
        if "T26" not in txt and "RODADA" not in txt:
            print("RECUSADO: a trava (%s) não é nossa — precisa conter \"T26\" ou \"RODADA\". Está: %s. Nada foi gravado." % (dono, txt.strip() or "(sem trava)")); sys.exit(3)

    if qual == "--desfazer":
        if not os.path.exists(reg): print("nada a desfazer (não há registro em %s); arquivo md5 %s" % (reg, atual)); sys.exit(0 if atual == MD5_TESTE else 1)
        r = json.load(io.open(reg, encoding="utf-8"))
        if atual == r["antes"]: os.remove(reg); print("já estava desfeito: md5 %s" % atual); sys.exit(0)
        if atual != r["depois"]: print("RECUSADO: %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (arq, atual, r["depois"])); sys.exit(3)
        if not os.path.exists(guarda) or md5b(ler(guarda)) != r["antes"]: print("RECUSADO: a cópia de antes não confere (%s). Nada foi gravado." % guarda); sys.exit(3)
        trava(); io.open(arq, "wb").write(ler(guarda)); fim = md5b(ler(arq)); os.remove(reg)
        print("desfeito %s -> md5 %s (%s)" % (arq, fim, "igual ao de antes" if fim == r["antes"] else "DIFERENTE")); sys.exit(0 if fim == r["antes"] else 1)

    if atual != MD5_TESTE:
        print("RECUSADO: %s tem md5 %s; a coleta b32 só entra sobre %s (t26_teste.cs com laço + corpo, sem b19 fita/b31/lote/fotos). Nada foi gravado." % (arq, atual, MD5_TESTE)); sys.exit(3)
    saida, erros = novo(ler(arq))
    if erros:
        for e in erros: print("RECUSADO: " + e)
        print("Nada foi gravado."); sys.exit(3)
    if qual == "--conferir":
        print("conferido (só leitura): %d trechos, cada âncora 1 vez e fora de comentário; %d instruções novas fora de comentário" % (len(TRECHOS), len(PROVAS)))
        print("   teste md5 %s -> ficaria %s  %s" % (atual, md5b(saida), arq)); print("   o jogo (CaudaFisica.cs, Pipa.cs, PipaParede.cs) NÃO é tocado por este patch"); sys.exit(0)
    trava()
    if not os.path.isdir(antes): os.makedirs(antes)
    io.open(guarda, "wb").write(ler(arq))
    if md5b(ler(guarda)) != atual: print("ERRO: a cópia de antes não confere: " + guarda); sys.exit(1)
    json.dump({"antes": atual, "depois": md5b(saida), "quando": datetime.datetime.now().strftime("%d/%m/%Y %H:%M:%S"), "arquivo": arq}, io.open(reg, "w", encoding="utf-8"))
    io.open(arq, "wb").write(saida)
    print("gravado %s  md5 %s (antes %s); desfazer: python coleta_aplicar.py --desfazer%s" % (arq, md5b(ler(arq)), atual, (' --copia "%s"' % copia) if copia else "")); sys.exit(0)


if __name__ == "__main__":
    main()
