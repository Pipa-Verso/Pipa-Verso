# -*- coding: utf-8 -*-
# T01 + T08 (lote de 26/11/2026) — skate na grama e quedas do skate/bike. Ver PROVA.txt.
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: cada âncora bate 1 vez? mostra md5 de antes/depois
#    python aplicar.py --aplicar               GRAVA os .cs (exige tools/.trava_unity/dono.txt com "T01" e o Unity FECHADO)
#    python aplicar.py --desfazer              devolve os .cs idênticos (md5) pela cópia em antes/; recusa se mudaram depois
#    (qualquer um) --copia PASTA               trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                              a trava só é conferida se existir PASTA\dono.txt
import os, sys, io, json, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "T01"
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""

# arquivo (relativo a Scripts) -> lista de (rótulo, âncora, troca). Âncoras com "\n"; o fim de linha do arquivo é respeitado.
PATCHES = {
    r"Skate.cs": [
        ("T08 campos da queda (Inspector)",
         "        public float paredeNormalY = 0.6f;\n",
         "        public float paredeNormalY = 0.6f;\n"
         "        /// <summary>26/11/2026 (T08, Eduardo: \"só de encostar nas placas e nos carros tá caindo muito fácil\"): só é batida de verdade\n"
         "        /// (o QuedaBicicleta pode derrubar) se a velocidade CONTRA o obstáculo (m/s, |v|·sen da incidência) passar disto numa batida\n"
         "        /// de frente (incidência acima de paredeDeslizaAng). 7 m/s = 25 km/h: abaixo disso o skatista desce correndo/pulando.\n"
         "        /// Remada normal vai a 8 m/s e o Shift a 12 m/s (VEL_MAX_REMADA × shiftTeto): de frente a toda, cai; raspando, nunca.</summary>\n"
         "        [Header(\"Queda (T08 26/11/2026)\")] public float velQuedaFrontal = 7f;\n"
         "        /// <summary>26/11/2026 (T08): Time.time da última batida de frente forte (o QuedaBicicleta só derruba logo depois dela).</summary>\n"
         "        public float UltimoImpactoReal { get; private set; } = -9f;\n"),
        ("T08 rebote marca a batida real só se forte",
         "            else { v = -v * paredeRebote; Rebotes++; }\n",
         "            else { if (Mathf.Abs(v) * -d >= velQuedaFrontal) UltimoImpactoReal = Time.time; v = -v * paredeRebote; Rebotes++; }   // T08 26/11: -d = sen(incidência)\n"),
    ],
    r"GTA4\Corpo\QuedaBicicleta.cs": [
        ("T08 skate só cai com batida real",
         "            bool soRaspao = pdq != null && pdq.Ativo && (pdq.AbsorveuBatida || Time.time - pdq.UltimoImpactoReal > 0.2f);\n",
         "            bool soRaspao = pdq != null && pdq.Ativo && (pdq.AbsorveuBatida || Time.time - pdq.UltimoImpactoReal > 0.2f);\n"
         "            // 26/11/2026 (T08, Eduardo: \"só de encostar nas placas e nos carros tá caindo muito fácil\"): no skate também só cai logo\n"
         "            // depois de uma batida de frente forte (Skate.UltimoImpactoReal). Antes qualquer parada do CharacterController a > 5 m/s\n"
         "            // (encostar de lado num poste/placa/carro, ou o rebote de 30% de uma batida devagar) derrubava.\n"
         "            if (!soRaspao && sk != null && sk.Ativo && Time.time - sk.UltimoImpactoReal > 0.2f) soRaspao = true;\n"),
    ],
    r"Bike\AjustesBike.cs": [
        ("T08 limiar da bike 5,5 -> 7 m/s",
         "        public float velQuedaFrontal = 5.5f;\n",
         "        public float velQuedaFrontal = 7f;   // 26/11/2026 (T08): era 5,5. 7 m/s = 25 km/h contra o obstáculo; W anda a 4,5 e o Shift vai a 11\n"),
    ],
}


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
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_t01")
else:
    ARQ = {k: os.path.join(SCR, k) for k in PATCHES}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def guarda(k): return os.path.join(ANTES, os.path.basename(k)[:-3] + "_2026-11-26_antes_t01.cs")


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA not in dono:
        print("RECUSADO: sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (TRAVA, "não existe" if dono is None else "é de: " + dono.strip()[:80])); sys.exit(3)
    if not COPIA:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace")
        if "Unity.exe" in r.stdout: print("RECUSADO: o Unity está aberto (feche antes de gravar .cs). Nada foi gravado."); sys.exit(3)


def novo(k, bruto):
    """Devolve (bytes novos, problemas). Cada âncora tem de aparecer 1 vez (com LF ou CRLF, como estiver no arquivo)."""
    s = bruto.decode("utf-8-sig") if bruto.startswith(b"\xef\xbb\xbf") else bruto.decode("utf-8"); bom = bruto.startswith(b"\xef\xbb\xbf")
    ruins = []
    if "T08 26/11" in s or "(T08" in s: return None, ["%s JÁ tem o patch T08" % os.path.basename(k)]
    for rot, a, d in PATCHES[k]:
        achou = False
        for fim in ("\r\n", "\n"):
            aa = a.replace("\n", fim)
            n = s.count(aa)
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
        print("ok: todas as âncoras batem 1 vez (nada gravado)")
        for k in ARQ: print("   md5 %s -> ficaria %s  %s" % (md5b(brutos[k]), md5b(out[k]), ARQ[k]))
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
