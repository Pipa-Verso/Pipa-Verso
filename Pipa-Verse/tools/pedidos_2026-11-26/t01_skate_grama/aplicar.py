# -*- coding: utf-8 -*-
# T01 (lote de 26/11/2026, 3º agente) — skate "remando em loop sem sair do lugar" na grama. Ver PROVA.txt [3a.4].
# Causa: os raios de chão do skate usam Tri.MascaraCenario, que INCLUI a camada 13 (corpo físico CorpoAtivo do GTA4). O corpo
# físico do jogador ("CorpoAtivo_<nome>", raiz da cena, fora do filtro GetComponentInParent<Jogador>) fica com os pés EM CIMA
# do shape depois de uma queda: as sondas levantam o corpo 21 cm (noAr) / leem o pé como degrau ou parede.
# Correção: Skate.cs, Skateboard.cs e RampaSuperficie.cs passam a usar ChaoMundo.Mascara (cenário sem a camada 13, P09).
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: md5 de partida e contagem de trocas; mostra md5 de antes/depois
#    python aplicar.py --aplicar               GRAVA os .cs (exige tools/.trava_unity/dono.txt com "T01" e o Unity FECHADO)
#    python aplicar.py --desfazer              devolve os .cs idênticos (md5) pela cópia em antes_3a/; recusa se mudaram depois
#    (qualquer um) --copia PASTA               trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                              a trava só é conferida se existir PASTA\dono.txt
import os, sys, io, json, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "T01"
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""

VELHO = "Tri.MascaraCenario"
NOVO = "ChaoMundo.Mascara"
# arquivo (relativo a Scripts) -> (md5 de partida exigido, nº exato de trocas)
ALVOS = {
    r"Skate.cs":           ("7bd5fe455ae39b6b19ac6fe2f31c8b62", 6),
    r"Skateboard.cs":      ("73b0466080250ad5f8a75a56cfa18c55", 4),
    r"RampaSuperficie.cs": ("f99ce04bdf7b53171201babb461dcc98", 6),
}
# comentário que explica a troca, posto 1 vez em cada arquivo logo antes da 1ª linha trocada (mesma indentação)
NOTA = ("// T01 26/11/2026: chão/obstáculo do skate = máscara do ChaoMundo (cenário SEM a camada 13 do corpo físico CorpoAtivo). "
        "Com a máscara crua do Tri os raios acertavam os pés do próprio jogador em cima do shape (raiz \"CorpoAtivo_<nome>\", fora do "
        "filtro de Jogador) e a remada ficava em loop sem sair do lugar.")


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
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_t01_3a")
else:
    ARQ = {k: os.path.join(SCR, k) for k in ALVOS}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes_3a")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def guarda(k): return os.path.join(ANTES, os.path.basename(k)[:-3] + "_2026-11-26_antes_t01_3a.cs")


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
    if NOVO in s or "T01 26/11/2026: chão/obstáculo do skate" in s: return None, ["%s JÁ tem o patch T01 (3º agente)" % nome]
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
