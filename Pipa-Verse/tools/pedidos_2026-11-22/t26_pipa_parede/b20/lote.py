# -*- coding: utf-8 -*-
# T26 b20 (24/11/2026) — TESTE EM LOTES COM TETO DE MEMÓRIA. Patch pequeno (5 trechos) de tools/ue/rs/t26_teste.cs.
# O teste não tem argumento para rodar um subconjunto: o ARG só dá o nome da rodada (t26_teste.cs:56) e todos os casos de todas as
# paredes são criados de uma vez (laço de casos, "Criar(c); casos.Add(c);"). Com o patch, o teste lê tools/.t26_lote.txt:
#     w0_M45 w2_V0 w1_M0 w1_Mdesc teto=6500        casos pelo id (o mesmo id da rodada completa: a posição de cada caso não muda)
#     M teto=6500                                  todos os casos de um tipo (C, M = fita, V)
#     w1 teto=6500                                 todos os casos de uma parede
#     * teto=6500                                  todos os casos, só com o teto            (linhas com # são comentário)
#   teto=N (MB): memória do processo do editor (o maior entre working set e bytes privados). Se já está acima ao começar, o teste
#   NÃO começa e sai do Play; se passar durante o teste (conferido a cada 20 quadros), grava o log/csv do que mediu e sai do Play.
#   SEM o arquivo tools/.t26_lote.txt o teste roda como antes (todos os casos, sem teto).
# Vale por cima do t26_teste.cs atual OU do já alterado pelo b19 (as âncoras são de trechos que o b19 não muda).
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python lote.py --conferir                 SÓ LEITURA: cada âncora bate 1 vez? mostra os md5
#    python lote.py --aplicar                  GRAVA tools/ue/rs/t26_teste.cs (exige tools/.trava_unity/dono.txt com "T26" ou "RODADA")
#    python lote.py --desfazer                 devolve idêntico (md5) o arquivo de antes; recusa se o arquivo mudou depois do --aplicar
#    (qualquer um) --copia PASTA               trabalha em PASTA\t26_teste.cs, sem tocar no projeto; sem trava, a não ser que exista
#                                              PASTA\dono.txt (aí a trava é conferida nele). A cópia de antes fica em PASTA\antes_lote.
# ORDEM com o b19: aplicar o b19 e DEPOIS o lote; desfazer o lote e DEPOIS o b19 (o b19 não sobrescreve arquivo que mudou depois).
import os, sys, io, json, shutil, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
USO = """uso (um modo, sempre):
    python lote.py --conferir | --aplicar | --desfazer   [--copia PASTA]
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
    ALVO = os.path.join(COPIA, "t26_teste.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_lote")
else:
    ALVO = os.path.join(RAIZ, r"tools\ue\rs\t26_teste.cs"); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
GUARDA = os.path.join(ANTES, "t26_teste_2026-11-24_antes_b20_lote.cs"); REG = os.path.join(ANTES, "lote_md5.json")

AJUDA = r'''  // ---------------------------------------------------------------- 24/11 b20: lote de casos e teto de memória (tools/.t26_lote.txt)
  const string B20_ARQ = "D:/Pipa Verse/Pipa-Verse/tools/.t26_lote.txt";
  static string[] b20Lote; static int b20Teto, b20Fora, b20Pico, b20Q;
  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
  struct B20Mem { public uint cb, PageFaultCount; public System.UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentProcess();
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(System.IntPtr h, out B20Mem m, uint cb);
  /// <summary>24/11 b20: memória do processo do editor em MB (o maior entre working set e bytes privados); sem resposta do Windows, o reservado pelo Unity.</summary>
  static int B20MemMb() {
    try {
      B20Mem m; uint cb = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(B20Mem));
      if (K32GetProcessMemoryInfo(GetCurrentProcess(), out m, cb)) return (int)(System.Math.Max(m.WorkingSetSize.ToUInt64(), m.PrivateUsage.ToUInt64()) / (1024UL * 1024UL));
    } catch { }
    return (int)(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L));
  }
  /// <summary>24/11 b20: lê o lote e o teto; devolve o motivo da recusa (memória já acima do teto: sai do Play) ou null.</summary>
  static string B20LerLote() {
    b20Lote = null; b20Teto = 0; b20Fora = 0; b20Pico = 0; b20Q = 0;
    if (!System.IO.File.Exists(B20_ARQ)) return null;
    var ids = new List<string>();
    foreach (var linha in System.IO.File.ReadAllLines(B20_ARQ)) {
      if (linha.TrimStart().StartsWith("#")) continue;
      foreach (var tk in linha.Split(new[] { ' ', '\t', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries)) {
        if (tk.StartsWith("teto=")) { if (!int.TryParse(tk.Substring(5), out b20Teto) || b20Teto < 0) return "b20 lote: teto inválido em tools/.t26_lote.txt (" + tk + ") — teste NÃO iniciado"; }
        else ids.Add(tk);
      }
    }
    b20Lote = ids.Count == 0 || ids.Contains("*") || ids.Contains("todos") ? new[] { "*" } : ids.ToArray();
    int mb = B20MemMb(); b20Pico = mb;
    if (b20Teto > 0 && mb >= b20Teto) { EditorApplication.isPlaying = false; return $"b20 lote: RECUSADO — o processo já está com {mb} MB, teto {b20Teto} MB; teste NÃO iniciado, saindo do Play"; }
    return null;
  }
  /// <summary>24/11 b20: o caso entra no lote? (id exato, tipo "C"/"M"/"V", parede "w0".., ou "*").</summary>
  static bool B20NoLote(string id, string tipo, int parede) {
    if (b20Lote == null) return true;
    foreach (var tk in b20Lote) if (tk == "*" || tk == id || tk == tipo || tk == "w" + parede) return true;
    return false;
  }
  /// <summary>24/11 b20: a cada 20 quadros confere o teto; acima dele grava o que mediu (Fim) e sai do Play. Devolve true se parou.</summary>
  static bool B20Teto() {
    if (b20Teto <= 0 || (++b20Q % 20) != 0) return false;
    int mb = B20MemMb(); if (mb > b20Pico) b20Pico = mb;
    if (mb < b20Teto) return false;
    L($"b20 lote: TETO DE MEMÓRIA — processo com {mb} MB >= teto {b20Teto} MB na fase {fase}; casos medidos {casos.Count(c => c.fim)} de {casos.Count}; saindo do Play");
    Fim($"TETO DE MEMÓRIA {mb} MB >= {b20Teto} MB");
    EditorApplication.isPlaying = false;
    return true;
  }

'''

# (nome, texto de antes — tem de existir 1 vez —, texto de depois)
TRECHOS = [
    ("1 ler o lote",
     '    if (paredes.Count == 0) return "sem parede perto";\n',
     '    if (paredes.Count == 0) return "sem parede perto";\n'
     '    { string b20r = B20LerLote(); if (b20r != null) return b20r; }   // 24/11 b20: lote de casos e teto de memória\n'),
    ("2 filtrar o caso",
     '        Criar(c); casos.Add(c);\n',
     '        if (!B20NoLote(c.id, tp, wi)) { b20Fora++; continue; }   // 24/11 b20: fora do lote (a posição dos outros casos não muda)\n'
     '        Criar(c); casos.Add(c);\n'),
    ("3 registrar o lote",
     '    L($"{casos.Count} pipas de teste lançadas");\n',
     '    L($"{casos.Count} pipas de teste lançadas");\n'
     '    L(b20Lote == null ? "b20 lote: sem tools/.t26_lote.txt — todos os casos, sem teto" : $"b20 lote: [{string.Join(" ", b20Lote)}] — {casos.Count} casos lançados ({string.Join(" ", casos.Select(x => x.id))}), {b20Fora} fora do lote; teto {(b20Teto > 0 ? b20Teto + " MB" : "nenhum")}; processo agora {B20MemMb()} MB");\n'
     '    if (b20Lote != null && casos.Count == 0) return "b20 lote: nenhum caso do lote existe nestas paredes (" + string.Join(" ", b20Lote) + ") — teste NÃO iniciado";\n'),
    ("4 teto a cada quadro",
     '    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }\n',
     '    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }\n'
     '    if (B20Teto()) return;   // 24/11 b20: acima do teto de memória -> grava o que mediu e sai do Play\n'),
    ("5 funções do lote e pico no fim",
     '  static void Fim(string porque) {\n',
     AJUDA +
     '  static void Fim(string porque) {\n'
     '    if (b20Lote != null) L($"b20 lote: pico do processo visto {Mathf.Max(b20Pico, B20MemMb())} MB (teto {(b20Teto > 0 ? b20Teto + " MB" : "nenhum")})");\n'),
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
    if "B20LerLote" in t: return None, ["o arquivo JÁ tem o patch do lote (B20LerLote)"]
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
