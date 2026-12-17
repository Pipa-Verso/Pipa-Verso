# -*- coding: utf-8 -*-
# T26 b27 (25/11/2026) — CASOS MIRADOS NAS MÃOS-FRANCESAS DAS ESCADAS DE MÃO. Patch pequeno (4 trechos) de tools/ue/rs/t26_teste.cs.
# O teste só cria casos nas paredes que ele mesmo acha (3 tipos x 4 ângulos por parede): a rabiola só encosta numa escada por acaso
# (w1_V-45 na 4027, rodada cq12). Com o patch, o teste lê tools/.t26_mirado.txt (ids de escadas de Resources/escadas_mao.json,
# separados por espaço/vírgula) e, para cada escada, acrescenta 4 casos, sem mudar a posição de nenhum outro:
#     e<id>_Ctopo  e<id>_Vtopo    mão-francesa de CIMA (laje - 0,12; escadas_mao_blender.py:80)
#     e<id>_Cmeio  e<id>_Vmeio    mão-francesa do MEIO (chão + 0,35 + k x 1,5)
#   C = pipa cortada descendo a 45° para a parede, de 1,3 m, em cima da mão-francesa; V = pipa voando na horizontal a 45° da parede
#   (a direção do w1_V-45), de 3,5 m. Alvo = o meio da mão-francesa do lado +tg (o lado em que a rabiola entrou na 4027).
#   O log ganha "b27 mirado <id>: ..." na criação e na medida (a menor distância da PIPA ao alvo durante o caso e onde parou).
#   A parede do caso é fictícia (nome "mirado:EscadaMao_<id>", alto 99 só para o teste escolher estes casos para as fotos).
#   SEM o arquivo tools/.t26_mirado.txt (ou vazio) o teste roda como antes. NADA do jogo muda (só o script de teste).
# Vale por cima do t26_teste.cs atual ou do já alterado pelo lote (b20) e pelas fotos (b23): as 4 âncoras aparecem 1 vez em todos.
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python mirado.py --conferir               SÓ LEITURA: cada âncora bate 1 vez? mostra os md5
#    python mirado.py --aplicar                GRAVA tools/ue/rs/t26_teste.cs (exige tools/.trava_unity/dono.txt com "T26" ou "RODADA")
#    python mirado.py --desfazer               devolve idêntico (md5) o arquivo de antes; recusa se o arquivo mudou depois do --aplicar
#    (qualquer um) --copia PASTA               trabalha em PASTA\t26_teste.cs, sem tocar no projeto; sem trava, a não ser que exista
#                                              PASTA\dono.txt. A cópia de antes fica em PASTA\antes_mirado.
# ORDEM: aplicar lote -> fotos -> MIRADO; desfazer MIRADO -> fotos -> lote (ninguém sobrescreve arquivo que mudou depois).
import os, sys, io, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
USO = """uso (um modo, sempre):
    python mirado.py --conferir | --aplicar | --desfazer   [--copia PASTA]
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
    ALVO = os.path.join(COPIA, "t26_teste.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_mirado")
else:
    ALVO = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
GUARDA = os.path.join(ANTES, "t26_teste_2026-11-25_antes_b27_mirado.cs"); REG = os.path.join(ANTES, "mirado_md5.json")

AJUDA = r'''  // ---------------------------------------------------------------- 25/11 b27: casos mirados nas mãos-francesas das escadas de mão (tools/.t26_mirado.txt)
  const string B27_ARQ = "D:/Pipa Verse/Pipa-Verse/tools/.t26_mirado.txt";
  static readonly Dictionary<string, Vector3> b27Alvo = new Dictionary<string, Vector3>(); static readonly Dictionary<string, float> b27Perto = new Dictionary<string, float>();
  /// <summary>25/11 b27: para cada escada de tools/.t26_mirado.txt cria 4 casos (C e V na mão-francesa de cima e na do meio). Sem o arquivo, nada.</summary>
  static void B27Mirados() {
    b27Alvo.Clear(); b27Perto.Clear();
    if (!System.IO.File.Exists(B27_ARQ)) return;
    foreach (var tk in System.IO.File.ReadAllText(B27_ARQ).Split(new[] { ' ', '\t', ',', ';', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries)) {
      if (!int.TryParse(tk, out int id)) continue;
      var e = PipaVerse.EscadasMao.Todas.FirstOrDefault(x => x.id == id);
      if (e == null) { L($"b27 mirado: a escada {id} não existe em Resources/escadas_mao.json — sem caso mirado nela"); continue; }
      var n = e.Normal; var tg = new Vector3(e.nz, 0f, -e.nx);
      int nm = (int)((e.topo - e.chao - 0.6f) / 1.5f) + 1;   // quantas de 1,5 em 1,5 m (tools/escadas_mao_blender.py:80)
      float yTopo = e.topo - 0.12f, yMeio = e.chao + 0.35f + (nm / 2) * 1.5f;
      var w = new Parede { p = e.Pe + Vector3.up * yMeio, n = n, nome = "mirado:EscadaMao_" + id, alto = 99f, chao = e.chao };
      foreach (var (rot, y) in new[] { ("topo", yTopo), ("meio", yMeio) }) foreach (var tp in new[] { "C", "V" }) {
        var alvo = e.Pe + n * (e.afasta * 0.5f) + tg * e.meia_largura; alvo.y = y;
        Vector3 dir = tp == "C" ? (-n + Vector3.down).normalized : (-n + tg).normalized;
        Vector3 ini = alvo - dir * (tp == "C" ? 1.3f : 3.5f);
        bool tapado = Physics.Linecast(ini, alvo + n * 0.3f, Mask, QueryTriggerInteraction.Ignore);
        var c = new Caso { id = $"e{id}_{tp}{rot}", tipo = tp, w = w, ini = ini, vel = dir * (tp == "V" ? 7f : 5f) };
        c.mao = alvo + n * 25f; c.mao.y = Chao(c.mao) + 1.2f;
        Criar(c); casos.Add(c); b27Alvo[c.id] = alvo; b27Perto[c.id] = Vector3.Distance(ini, alvo);
        L($"b27 mirado {c.id}: alvo = mão-francesa {(rot == "topo" ? "de CIMA" : "do MEIO")} da escada {id} em {V(alvo)} (laje {e.topo:0.00}, chão {e.chao:0.00}); pipa sai de {V(ini)} com velocidade {V(c.vel)}{(tapado ? " — ATENÇÃO: há colisor entre a saída e o alvo" : "")}");
      }
    }
  }
  /// <summary>25/11 b27: a cada quadro, a menor distância da PIPA de cada caso mirado ao alvo dele.</summary>
  static void B27Acompanhar() {
    if (b27Alvo.Count == 0) return;
    foreach (var c in casos) if (!c.fim && c.k != null && b27Alvo.TryGetValue(c.id, out var a)) { float d = Vector3.Distance(c.k.position, a); if (d < b27Perto[c.id]) b27Perto[c.id] = d; }
  }

'''

# (nome, texto de antes — tem de existir 1 vez —, texto de depois)
TRECHOS = [
    ("1 criar os casos mirados",
     '    L($"{casos.Count} pipas de teste lançadas");\n',
     '    B27Mirados();   // 25/11 b27: casos mirados nas mãos-francesas das escadas de tools/.t26_mirado.txt (sem o arquivo, nada)\n'
     '    L($"{casos.Count} pipas de teste lançadas");\n'),
    ("2 acompanhar a cada quadro",
     '    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }\n',
     '    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }\n'
     '    B27Acompanhar();   // 25/11 b27: menor distância da pipa mirada ao alvo\n'),
    ("3 registrar na medida",
     '    float pc = PenCorpo(k, 1), pca = PenCauda(k), pl = PenLinha(k, c.mao);\n',
     '    float pc = PenCorpo(k, 1), pca = PenCauda(k), pl = PenLinha(k, c.mao);\n'
     '    if (b27Alvo.TryGetValue(c.id, out var b27a)) L($"    b27 mirado {c.id}: a pipa chegou a {b27Perto[c.id] * 1000f:0} mm do alvo {V(b27a)} e parou a {Vector3.Distance(p, b27a) * 1000f:0} mm dele, em {V(p)}");\n'),
    ("4 funções dos casos mirados",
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
    if "B27Mirados" in t: return None, ["o arquivo JÁ tem o patch dos casos mirados (B27Mirados)"]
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
