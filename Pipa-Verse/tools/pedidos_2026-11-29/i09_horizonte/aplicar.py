# -*- coding: utf-8 -*-
# i09 (29/11/2026) — horizonte de silhuetas (prédios distantes bem leves, sempre visíveis, sem "pop" no gramado).
# Só ACRESCENTA 4 arquivos novos (nenhum arquivo existente do projeto é alterado):
#   Assets/PipaVerse/Scripts/Mundo/HorizonteSilhuetas.cs (+ .meta)      componente que nasce com a cena ReeloCity
#   Assets/PipaVerse/Shaders/HorizonteSilhueta.shader   (+ .meta)      shader URP sem luz, vértice puxado até o corte
# Depois, com o editor ABERTO e fora do Play: bash tools/rs.sh ".../i09_horizonte/i09_gerar.cs" 900  (gera a malha e o material em
# Assets/PipaVerse/Resources/Horizonte/). O --desfazer tira os 4 arquivos E os 2 assets gerados (com os .meta e a pasta).
#
# USO (sem modo, com dois modos ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir            SÓ LEITURA: destinos livres? guids livres? mostra o que seria gravado
#    python aplicar.py --aplicar             GRAVA (exige tools/.trava_unity/dono.txt com "i09" e o Unity FECHADO)
#    python aplicar.py --desfazer            apaga o que o --aplicar pôs (só se o md5 ainda for o gravado) e os assets gerados
#    (qualquer um) --copia PASTA             trabalha em PASTA\Assets\PipaVerse\... (sem tocar no projeto); a trava, se existir
#                                            PASTA\dono.txt, é conferida nele; o Unity aberto não importa na cópia
import os, sys, io, json, hashlib, subprocess
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
TAREFA = "i09"
NOVO = os.path.join(AQUI, "novo")
ARQS = [r"Scripts\Mundo\HorizonteSilhuetas.cs", r"Scripts\Mundo\HorizonteSilhuetas.cs.meta",
        r"Shaders\HorizonteSilhueta.shader", r"Shaders\HorizonteSilhueta.shader.meta"]
GERADOS = [r"Resources\Horizonte\HorizonteSilhuetas.asset", r"Resources\Horizonte\HorizonteSilhuetas.asset.meta",
           r"Resources\Horizonte\HorizonteSilhueta.mat", r"Resources\Horizonte\HorizonteSilhueta.mat.meta"]
PASTA_GERADA = r"Resources\Horizonte"
GUIDS = {"ca4cfb65cfc547839f7bebc18aedc1b5": "HorizonteSilhuetas.cs", "6285019788204874870dbf97365ff484": "HorizonteSilhueta.shader"}
USO = """uso (um modo, sempre):
    python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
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
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo:
        print("RECUSADO: --copia não pode apontar para o projeto do Unity nem o PipaVerse-Web."); sys.exit(3)
    PV = os.path.join(COPIA, r"Assets\PipaVerse"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i09")
else:
    PV = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse")
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "i09_md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def md5f(p): return md5b(io.open(p, "rb").read())


def unity_aberto():
    try:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="replace")
        return "Unity.exe" in r.stdout
    except Exception:
        return True     # sem como conferir = trata como aberto (não grava)


def exigir_trava():
    if COPIA:
        if not os.path.exists(TRAVA): return
    else:
        if unity_aberto(): print("RECUSADO: o Unity está ABERTO (tasklist). Feche o editor antes de %s. Nada foi gravado." % MODO); sys.exit(3)
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA.lower() not in dono.lower():
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80])); sys.exit(3)


def guids_em_uso():
    """guids dos nossos .meta já usados por OUTRO arquivo em Assets/PipaVerse (não deveria acontecer)."""
    achou = []
    for d, _, fs in os.walk(PV):
        for f in fs:
            if not f.endswith(".meta"): continue
            p = os.path.join(d, f); rel = os.path.relpath(p, PV)
            if rel in ARQS or rel in GERADOS: continue
            try:
                with io.open(p, "rb") as h: cab = h.read(200).decode("utf-8", "ignore")
            except Exception: continue
            for g in GUIDS:
                if g in cab: achou.append("%s em %s" % (g, rel))
    return achou


def main():
    for a in ARQS:
        if not os.path.exists(os.path.join(NOVO, a)): print("RECUSADO: falta " + os.path.join(NOVO, a)); sys.exit(3)
    if not os.path.isdir(os.path.join(PV, "Scripts", "Mundo")) or not os.path.isdir(os.path.join(PV, "Shaders")):
        print("RECUSADO: não achei %s\\Scripts\\Mundo e Shaders" % PV); sys.exit(3)
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        mudou = [a for a in ARQS if os.path.exists(os.path.join(PV, a)) and md5f(os.path.join(PV, a)) != r["md5"][a]]
        if mudou: print("RECUSADO: mudaram depois do --aplicar (outra tarefa?): %s. Nada foi apagado." % ", ".join(mudou)); sys.exit(3)
        apagados = []
        for a in ARQS + GERADOS:
            p = os.path.join(PV, a)
            if os.path.exists(p): os.remove(p); apagados.append(a)
        pg = os.path.join(PV, PASTA_GERADA)
        if os.path.isdir(pg) and not os.listdir(pg):
            os.rmdir(pg); apagados.append(PASTA_GERADA + "\\")
            if os.path.exists(pg + ".meta"): os.remove(pg + ".meta"); apagados.append(PASTA_GERADA + ".meta")
        elif os.path.isdir(pg): print("aviso: %s tem outros arquivos, a pasta ficou: %s" % (pg, os.listdir(pg)))
        os.remove(REG)
        print("desfeito: apagados %d -> %s" % (len(apagados), ", ".join(apagados))); return
    ja = []; ocupado = []
    for a in ARQS:
        p = os.path.join(PV, a)
        if os.path.exists(p):
            (ja if md5f(p) == md5f(os.path.join(NOVO, a)) else ocupado).append(a)
    if len(ja) == len(ARQS): print("JÁ APLICADO: os 4 arquivos do i09 já estão no projeto, idênticos. Nada foi gravado."); sys.exit(3)
    if ocupado or ja: print("RECUSADO: já existe arquivo com o nome do i09 (diferente: %s; igual: %s). Nada foi gravado." % (ocupado, ja)); sys.exit(1)
    usados = guids_em_uso()
    if usados: print("RECUSADO: guid do i09 já usado: %s. Nada foi gravado." % usados); sys.exit(1)
    if MODO == "--conferir":
        for a in ARQS: print("  gravaria %s  (md5 %s)" % (os.path.join(PV, a), md5f(os.path.join(NOVO, a))))
        print("ok: os 4 destinos estão livres e os guids não são usados (nada gravado). Depois: editor aberto + rs.sh i09_gerar.cs"); return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True)
    reg = {"tarefa": TAREFA, "md5": {}}
    for a in ARQS:
        b = io.open(os.path.join(NOVO, a), "rb").read(); p = os.path.join(PV, a)
        io.open(p, "wb").write(b); reg["md5"][a] = md5b(b)
        if md5f(p) != md5b(b): print("FALHA ao gravar " + p); sys.exit(1)
        print("gravado %s  md5 %s" % (p, md5b(b)))
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("ok: 4 arquivos novos. PRÓXIMO PASSO: abrir o editor, esperar compilar e rodar bash tools/rs.sh \"%s\" 900" % os.path.join(AQUI, "i09_gerar.cs").replace("\\", "/"))


if __name__ == "__main__":
    main()
