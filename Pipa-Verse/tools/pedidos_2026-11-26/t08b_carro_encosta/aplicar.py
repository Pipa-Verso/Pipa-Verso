# -*- coding: utf-8 -*-
# T08b (lote de 26/11/2026) — carro do trânsito que só ENCOSTA no jogador de bike/skate não derruba. Ver PROVA.txt.
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: cada âncora bate 1 vez? mostra md5 de antes/depois
#    python aplicar.py --aplicar               GRAVA (exige tools/.trava_unity/dono.txt com "T08" e o Unity FECHADO)
#    python aplicar.py --desfazer              devolve os .cs idênticos (md5) pela cópia em antes/ e apaga o arquivo novo
#    (qualquer um) --copia PASTA               trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                              a trava só é conferida se existir PASTA\dono.txt
import os, sys, io, json, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "T08"; MARCA = "T08b"
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""

PATCHES = {
    r"GTA4\Veiculos\AtropelamentoTrafego.cs": [
        ("T08b porta do AtropelamentoTrafego (contato varrido)",
         "                    if (vAbs >= vAtropelar && !(atropelado.TryGetValue(c.id, out float t0) && Time.time - t0 < 2f))\n",
         "                    // 26/11/2026 (T08b): jogador de bike/skate só é atropelado se o carro se aproxima dele a >= EncostoMontado.VelAtropela\n"
         "                    // (velocidade relativa ao longo do movimento do carro); devagar só encosta (o Motorista para encostado)\n"
         "                    if (vAbs >= vAtropelar && !(atropelado.TryGetValue(c.id, out float t0) && Time.time - t0 < 2f) && !EncostoMontado.SoEncostou(c.pessoa, V))\n"),
    ],
    r"Trafego\TrafegoCidade.cs": [
        ("T08b porta do Motorista.Andar (passo do carro)",
         "                bool fisico = v >= V_ATROPELA && Atropelar(pessoaG, pontoG);\n",
         "                // 26/11/2026 (T08b): no jogador de bike/skate, encostar devagar (fechamento < EncostoMontado.VelAtropela) = parar encostado\n"
         "                bool fisico = v >= V_ATROPELA && !PipaVerse.GTA4.EncostoMontado.SoEncostou(pessoaG, frenteV * v) && Atropelar(pessoaG, pontoG);\n"),
    ],
}
NOVOS = {r"GTA4\Veiculos\EncostoMontado.cs": "EncostoMontado.cs", r"GTA4\Veiculos\EncostoMontado.cs.meta": "EncostoMontado.cs.meta"}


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
    ARQ = {k: os.path.join(COPIA, os.path.basename(k)) for k in PATCHES}
    DEST = {k: os.path.join(COPIA, os.path.basename(k)) for k in NOVOS}
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_t08b")
else:
    ARQ = {k: os.path.join(SCR, k) for k in PATCHES}
    DEST = {k: os.path.join(SCR, k) for k in NOVOS}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def guarda(k): return os.path.join(ANTES, os.path.basename(k)[:-3] + "_2026-11-26_antes_t08b.cs")
def fonte(k): return io.open(os.path.join(AQUI, NOVOS[k]), "rb").read()


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA not in dono:
        print("RECUSADO: sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (TRAVA, "não existe" if dono is None else "é de: " + dono.strip()[:80])); sys.exit(3)
    if not COPIA:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace")
        if "Unity.exe" in r.stdout: print("RECUSADO: o Unity está aberto (feche antes de gravar .cs). Nada foi gravado."); sys.exit(3)


def novo(k, bruto):
    bom = bruto.startswith(b"\xef\xbb\xbf"); s = bruto.decode("utf-8-sig")
    ruins = []
    if MARCA in s: return None, ["%s JÁ tem o patch %s" % (os.path.basename(k), MARCA)]
    for rot, a, d in PATCHES[k]:
        achou = False
        for fim in ("\r\n", "\n"):
            aa = a.replace("\n", fim); n = s.count(aa)
            if n == 1: s = s.replace(aa, d.replace("\n", fim)); achou = True; break
            if n > 1: ruins.append("%s (%s): âncora aparece %d vezes" % (rot, os.path.basename(k), n)); achou = True; break
        if not achou: ruins.append("%s (%s): âncora não encontrada" % (rot, os.path.basename(k)))
    return ((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8")), ruins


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
        for k in DEST:
            if os.path.exists(DEST[k]) and md5b(io.open(DEST[k], "rb").read()) != r[k]["depois"]:
                print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar. Nada foi gravado." % DEST[k]); sys.exit(3)
        for k in fazer:
            io.open(ARQ[k], "wb").write(io.open(guarda(k), "rb").read()); print("desfeito %s -> md5 %s" % (ARQ[k], md5b(io.open(ARQ[k], "rb").read())))
        for k in DEST:
            if os.path.exists(DEST[k]): os.remove(DEST[k]); print("apagado " + DEST[k])
        return
    out = {}; ruins = []
    for k in ARQ:
        b, rr = novo(k, brutos[k]); ruins += rr; out[k] = b
    for k in DEST:
        if os.path.exists(DEST[k]): ruins.append("%s já existe" % DEST[k])
    if ruins:
        for x in ruins: print("NAO BATE: " + x)
        print("Nada foi gravado."); sys.exit(3)
    if MODO == "--conferir":
        print("ok: todas as âncoras batem 1 vez (nada gravado)")
        for k in ARQ: print("   md5 %s -> ficaria %s  %s" % (md5b(brutos[k]), md5b(out[k]), ARQ[k]))
        for k in DEST: print("   novo md5 %s  %s" % (md5b(fonte(k)), DEST[k]))
        return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(brutos[k])
        reg[k] = {"arquivo": ARQ[k], "antes": md5b(brutos[k]), "depois": md5b(out[k])}
    for k in DEST: reg[k] = {"arquivo": DEST[k], "antes": None, "depois": md5b(fonte(k))}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s md5 %s (antes %s)" % (ARQ[k], md5b(out[k]), reg[k]["antes"]))
    for k in DEST:
        io.open(DEST[k], "wb").write(fonte(k)); print("criado %s md5 %s" % (DEST[k], reg[k]["depois"]))


if __name__ == "__main__":
    main()
