# -*- coding: utf-8 -*-
# T08c (lote de 26/11/2026) — raios da BIKE que viam o corpo físico do próprio jogador (CorpoAtivo, camada 13). Ver PROVA.txt [3].
# Bicicleta.cs Chao() e Pedalar.cs Livre()/SphereCast da roda da frente usavam Tri.MascaraCenario (inclui a camada 13):
#   - Livre() dava "ocupado" com o corpo físico acordado dentro da cápsula -> o meio-fio não subia -> batida de frente -> QUEDA;
#   - Chao() lia joelho/pé do corpo como topo do degrau -> meio-fio virava parede -> QUEDA;
#   - a roda da frente batia em corpo congelado/caído (que o CharacterController já atravessa) -> QUEDA "do nada".
# Correção: as 3 linhas passam a usar ChaoMundo.Mascara (cenário sem a camada 13, P09) — a mesma do skate desde o T01.
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: md5 de partida e contagem de trocas; mostra md5 de antes/depois
#    python aplicar.py --aplicar               GRAVA os .cs (exige tools/.trava_unity/dono.txt com "T08" e o Unity FECHADO)
#    python aplicar.py --desfazer              devolve os .cs idênticos (md5) pela cópia em antes/; recusa se mudaram depois
#    (qualquer um) --copia PASTA               trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                              a trava só é conferida se existir PASTA\dono.txt
import os, sys, io, json, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "T08"
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""

VELHO = "Tri.MascaraCenario"
NOVO = "ChaoMundo.Mascara"
# arquivo (relativo a Scripts) -> (md5 de partida exigido, nº exato de trocas)
ALVOS = {
    r"Bicicleta.cs": ("e439cfb2529b1c56563d6f3b0aaf393a", 1),
    r"Pedalar.cs":   ("4becf91a6f66dd1526a24256e8e5a7c4", 2),
}
# comentário que explica a troca, posto 1 vez em cada arquivo logo antes da 1ª linha trocada (mesma indentação)
NOTA = ("// T08c 26/11/2026: chão/espaço livre/roda da frente da bike = máscara do ChaoMundo (cenário SEM a camada 13 do corpo "
        "físico CorpoAtivo). Com a máscara crua do Tri o corpo físico do próprio ciclista (raiz \"CorpoAtivo_<nome>\", fora do filtro "
        "de Jogador) dava espaço ocupado/degrau alto/batida e o meio-fio derrubava.")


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
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower()
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo:
        print("RECUSADO: --copia não pode apontar para o projeto do Unity nem o PipaVerse-Web."); sys.exit(3)
    ARQ = {k: os.path.join(COPIA, os.path.basename(k)) for k in ALVOS}
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_t08c")
else:
    ARQ = {k: os.path.join(SCR, k) for k in ALVOS}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def guarda(k): return os.path.join(ANTES, os.path.basename(k)[:-3] + "_2026-11-26_antes_t08c.cs")


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA not in dono:
        print("RECUSADO: sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (TRAVA, "não existe" if dono is None else "é de: " + dono.strip()[:80])); sys.exit(3)
    if not COPIA:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace")
        if "Unity.exe" in r.stdout: print("RECUSADO: o Unity está aberto (feche antes de gravar .cs). Nada foi gravado."); sys.exit(3)


def novo(k, bruto):
    """Devolve (bytes novos, problemas). Exige o md5 de partida e o nº exato de ocorrências; respeita BOM e fim de linha."""
    md5ok, n = ALVOS[k]; nome = os.path.basename(k)
    if md5b(bruto) != md5ok:
        return None, ["%s: md5 %s diferente do de partida %s (o arquivo mudou; refazer a conta antes)" % (nome, md5b(bruto), md5ok)]
    bom = bruto.startswith(b"\xef\xbb\xbf"); s = bruto[3:].decode("utf-8") if bom else bruto.decode("utf-8")
    if NOVO in s or "T08c 26/11/2026" in s: return None, ["%s JÁ tem o patch T08c" % nome]
    c = s.count(VELHO)
    if c != n: return None, ["%s: %s aparece %d vezes (esperado %d)" % (nome, VELHO, c, n)]
    fim = "\r\n" if "\r\n" in s else "\n"
    linhas = s.split(fim); feito = False
    for i, ln in enumerate(linhas):
        if VELHO in ln:
            if not feito:
                ind = ln[:len(ln) - len(ln.lstrip())]
                linhas[i] = ind + NOTA + fim + ln.replace(VELHO, NOVO); feito = True
            else:
                linhas[i] = ln.replace(VELHO, NOVO)
    s2 = fim.join(linhas)
    assert VELHO not in NOTA and NOVO not in NOTA
    if s2.count(NOVO) != n or VELHO in s2: return None, ["%s: troca incompleta" % nome]
    return ((b"\xef\xbb\xbf" if bom else b"") + s2.encode("utf-8")), []


def main():
    for k in ARQ:
        if not os.path.exists(ARQ[k]): print("RECUSADO: não existe " + ARQ[k]); sys.exit(3)
    brutos = {k: io.open(ARQ[k], "rb").read() for k in ARQ}
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8")); fazer = []
        for k in ARQ:
            m = md5b(brutos[k])
            if m == r[k]["antes"]: print("já está como antes: " + ARQ[k]); continue
            if m != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s). Nada foi gravado." % (ARQ[k], m)); sys.exit(3)
            if md5b(io.open(guarda(k), "rb").read()) != r[k]["antes"]: print("RECUSADO: cópia de antes de %s não confere." % ARQ[k]); sys.exit(3)
            fazer.append(k)
        for k in fazer:
            io.open(ARQ[k], "wb").write(io.open(guarda(k), "rb").read()); print("desfeito %s -> md5 %s" % (ARQ[k], md5b(io.open(ARQ[k], "rb").read())))
        return
    out = {}; ruins = []
    for k in ARQ:
        b, r = novo(k, brutos[k]); ruins += r; out[k] = b
    if ruins:
        for x in ruins: print("NAO BATE: " + x)
        print("Nada foi gravado."); sys.exit(3)
    if MODO == "--conferir":
        print("ok: md5 de partida e contagem batem (nada gravado)")
        for k in ARQ: print("   %d trocas  md5 %s -> ficaria %s  %s" % (ALVOS[k][1], md5b(brutos[k]), md5b(out[k]), ARQ[k]))
        return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(brutos[k])
        reg[k] = {"arquivo": ARQ[k], "antes": md5b(brutos[k]), "depois": md5b(out[k])}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s md5 %s (antes %s)" % (ARQ[k], md5b(out[k]), reg[k]["antes"]))


if __name__ == "__main__":
    main()
