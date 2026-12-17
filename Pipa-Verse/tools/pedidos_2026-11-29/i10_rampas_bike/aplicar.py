# -*- coding: utf-8 -*-
# i10 (lote de 29/11/2026) — bike nas rampas da Praça do Vento: quina/coping, borda do bowl, travadinhas no quarter, câmera na árvore.
# Ver PROVA.txt. Só código (3 .cs); nada em cena, prefab ou ProjectSettings; não precisa regerar os setores.
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir                SÓ LEITURA: md5 de partida/trechos; mostra md5 de antes/depois
#    python aplicar.py --aplicar                 GRAVA os .cs (exige tools/.trava_unity/dono.txt com "i10" e o Unity FECHADO)
#    python aplicar.py --desfazer                devolve os .cs idênticos (md5) pela cópia em antes/; recusa se mudaram depois
#    (qualquer um) --copia PASTA                 trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                                a trava só é conferida se existir PASTA\dono.txt
#    (opcional)    --sobre-outra                 se o md5 de partida de algum arquivo mudou (outra tarefa gravou nele depois), aplica
#                                                por TRECHOS ancorados (cada trecho antigo tem de aparecer exatamente 1 vez); sem esta
#                                                opção, md5 diferente = RECUSADO.
# O md5 de partida de cada arquivo é o de base/ (cópia do projeto em 30/11/2026); a versão nova é novo/.
import os, sys, io, json, hashlib, subprocess, difflib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "i10"
ARQS = ["Pedalar.cs", "RampaSuperficie.cs", "CameraRig.cs"]
MARCA = "i10 29/11/2026"
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA] [--sobre-outra]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""


def _modo(args):
    modos = []; copia = None; sobre = False; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a == "--sobre-outra":
            if sobre: return None
            sobre = True; i += 1; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia, sobre) if len(modos) == 1 else None


_m = _modo(sys.argv[1:])
if _m is None: print(USO); sys.exit(2)
MODO, COPIA, SOBRE = _m
if COPIA:
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower()
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo:
        print("RECUSADO: --copia não pode apontar para o projeto do Unity nem o PipaVerse-Web."); sys.exit(3)
    ARQ = {k: os.path.join(COPIA, k) for k in ARQS}
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i10")
else:
    ARQ = {k: os.path.join(SCR, k) for k in ARQS}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def ler(p): return io.open(p, "rb").read()
def guarda(k): return os.path.join(ANTES, k[:-3] + "_2026-11-30_antes_i10.cs")


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA.lower() not in dono.lower():
        print("RECUSADO: sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (TRAVA, "não existe" if dono is None else "é de: " + dono.strip()[:80])); sys.exit(3)
    if not COPIA:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace")
        if "Unity.exe" in r.stdout: print("RECUSADO: o Unity está aberto (feche antes de gravar .cs). Nada foi gravado."); sys.exit(3)


def trechos(velho, novo, ctx=2):
    """Trechos (antigo, novo) com ctx linhas de contexto de cada lado, a partir do diff base -> novo (texto, fins de linha mantidos)."""
    a = velho.splitlines(True); b = novo.splitlines(True); out = []
    for grupo in difflib.SequenceMatcher(None, a, b, autojunk=False).get_grouped_opcodes(ctx):   # mudanças com contexto em comum = 1 trecho
        i1, j1 = grupo[0][1], grupo[0][3]; i2, j2 = grupo[-1][2], grupo[-1][4]
        out.append(("".join(a[i1:i2]), "".join(b[j1:j2])))
    return out


def novo(k, bruto):
    """Devolve (bytes novos, problemas, como)."""
    base = ler(os.path.join(AQUI, "base", k)); alvo = ler(os.path.join(AQUI, "novo", k))
    if MARCA.encode("utf-8") in bruto: return None, ["%s JÁ tem o patch i10" % k], ""
    if bruto == base: return alvo, [], "md5 de partida"
    if not SOBRE: return None, ["%s: md5 %s diferente do de partida %s (outra tarefa gravou nele; use --sobre-outra para aplicar por trechos)" % (k, md5b(bruto), md5b(base))], ""
    bom = bruto.startswith(b"\xef\xbb\xbf")
    s = bruto.decode("utf-8-sig"); sb = base.decode("utf-8-sig"); sn = alvo.decode("utf-8-sig")
    for antigo, troca in trechos(sb, sn):
        c = s.count(antigo)
        if c != 1: return None, ["%s: trecho de partida aparece %d vezes (esperado 1): %r" % (k, c, antigo[:120])], ""
        s = s.replace(antigo, troca)
    return (b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"), [], "por trechos (--sobre-outra)"


def main():
    for k in ARQ:
        if not os.path.exists(ARQ[k]): print("RECUSADO: não existe " + ARQ[k]); sys.exit(3)
    brutos = {k: ler(ARQ[k]) for k in ARQ}
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8")); fazer = []
        for k in ARQ:
            m = md5b(brutos[k])
            if m == r[k]["antes"]: print("já está como antes: " + ARQ[k]); continue
            if m != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s). Nada foi gravado." % (ARQ[k], m)); sys.exit(3)
            if md5b(ler(guarda(k))) != r[k]["antes"]: print("RECUSADO: cópia de antes de %s não confere." % ARQ[k]); sys.exit(3)
            fazer.append(k)
        for k in fazer:
            io.open(ARQ[k], "wb").write(ler(guarda(k))); print("desfeito %s -> md5 %s" % (ARQ[k], md5b(ler(ARQ[k]))))
        return
    out = {}; ruins = []; como = {}
    for k in ARQ:
        b, r, c = novo(k, brutos[k]); ruins += r; out[k] = b; como[k] = c
    if ruins:
        for x in ruins: print("NAO BATE: " + x)
        print("Nada foi gravado."); sys.exit(3)
    if MODO == "--conferir":
        print("ok: tudo bate (nada gravado)")
        for k in ARQ: print("   %-20s md5 %s -> ficaria %s  [%s]  %s" % (k, md5b(brutos[k]), md5b(out[k]), como[k], ARQ[k]))
        return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(brutos[k])
        reg[k] = {"arquivo": ARQ[k], "antes": md5b(brutos[k]), "depois": md5b(out[k]), "como": como[k]}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s md5 %s (antes %s, %s)" % (ARQ[k], md5b(out[k]), reg[k]["antes"], como[k]))


if __name__ == "__main__":
    main()
