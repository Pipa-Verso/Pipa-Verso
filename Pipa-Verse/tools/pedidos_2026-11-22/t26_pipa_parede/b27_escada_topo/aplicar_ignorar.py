# -*- coding: utf-8 -*-
# T26 b27 (25/11/2026) — VARIANTE "TOPO INTEIRO": põe/tira o componente NOVO IgnorarJogador.cs (arquivo próprio: um MonoBehaviour por
# arquivo) em PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/, com o .meta de guid FIXO (as cenas Perto_* guardam o guid: tirar e
# pôr de novo não pode trocar o guid). Não muda NENHUM arquivo existente do jogo.
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python aplicar_ignorar.py --conferir      SÓ LEITURA: o arquivo existe? é o nosso (md5)? o guid está livre? quantas cenas o usam?
#    python aplicar_ignorar.py --aplicar       GRAVA o .cs e o .meta. Exige: trava tools/.trava_unity/dono.txt com "T26" ou "RODADA",
#                                              Unity FECHADO (nunca .cs em Assets com o editor em Play), sem tools/.PARAR_MEMORIA,
#                                              e que o arquivo não exista (ou já seja idêntico: aí não faz nada).
#    python aplicar_ignorar.py --desfazer      APAGA o .cs e o .meta. Recusa se: o arquivo não é o nosso (md5), o Unity está aberto,
#                                              ou ALGUMA cena de Gerado/Cidade/Setores ainda usa o guid (desfazer as caixas antes:
#                                              t26_escada_topo_desfazer.cs) — senão as cenas ficariam com script faltando.
#    (qualquer um) --copia PASTA               trabalha em PASTA\IgnorarJogador.cs (+ .meta); sem trava (a não ser que exista
#                                              PASTA\dono.txt), sem olhar o Unity; cenas procuradas em PASTA\cenas (se existir).
import os, sys, io, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
FONTE = os.path.join(AQUI, "IgnorarJogador.cs"); GUID = "70ef49fc614cc94a6b10e15316f46cfe"   # md5("PipaVerse.Mundo.IgnorarJogador b27")
META = ("fileFormatVersion: 2\nguid: %s\n" % GUID).encode("utf-8")
USO = """uso (um modo, sempre):
    python aplicar_ignorar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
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
ASSETS = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse")
if COPIA:
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower().replace("/", "\\")
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or baixo.startswith(os.path.join(RAIZ, "tools", "ue").lower()):
        print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools\\ue."); sys.exit(3)
    DEST = os.path.join(COPIA, "IgnorarJogador.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); CENAS = os.path.join(COPIA, "cenas"); METAS = []
else:
    DEST = os.path.join(ASSETS, r"Scripts\Mundo\IgnorarJogador.cs"); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
    CENAS = os.path.join(ASSETS, r"Gerado\Cidade\Setores"); METAS = [os.path.join(ASSETS, "Scripts"), os.path.join(ASSETS, "Editor")]
DMETA = DEST + ".meta"


def md5b(b): return hashlib.md5(b).hexdigest()


def ler(p): return io.open(p, "rb").read() if os.path.exists(p) else None


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80])); sys.exit(3)


def exigir_unity_fechado():
    if COPIA: return
    try:
        o = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe", "/NH"], capture_output=True, text=True, errors="replace").stdout
    except Exception as ex:
        print("RECUSADO: não consegui conferir se o Unity está aberto (%s). Nada foi gravado." % ex); sys.exit(3)
    if "unity.exe" in o.lower(): print("RECUSADO: há um Unity aberto — %s só com o Unity fechado. Nada foi gravado." % MODO); sys.exit(3)


def cenas_que_usam():
    achadas = []
    if not os.path.isdir(CENAS): return achadas
    g = GUID.encode("ascii")
    for d, _, fs in os.walk(CENAS):
        for f in fs:
            if f.endswith(".unity") and g in io.open(os.path.join(d, f), "rb").read(): achadas.append(os.path.join(d, f))
    return achadas


def guid_em_outro_meta():
    g = GUID.encode("ascii")
    for raiz in METAS:
        for d, _, fs in os.walk(raiz):
            for f in fs:
                p = os.path.join(d, f)
                if f.endswith(".meta") and os.path.normcase(p) != os.path.normcase(DMETA) and g in io.open(p, "rb").read(): return p
    return None


def main():
    fonte = ler(FONTE)
    if fonte is None: print("RECUSADO: não existe " + FONTE); sys.exit(3)
    atual, meta = ler(DEST), ler(DMETA)
    if MODO == "--conferir":
        print("SÓ LEITURA: fonte %s md5 %s" % (FONTE, md5b(fonte)))
        print("  destino %s: %s" % (DEST, "não existe" if atual is None else ("idêntico à fonte" if atual == fonte else "EXISTE E É DIFERENTE (md5 %s)" % md5b(atual))))
        print("  .meta: %s" % ("não existe" if meta is None else ("o nosso (guid %s)" % GUID if meta == META else "EXISTE E É DIFERENTE")))
        o = guid_em_outro_meta(); print("  guid %s %s" % (GUID, "livre em Scripts/ e Editor/" if o is None else "JÁ USADO por " + o))
        u = cenas_que_usam(); print("  cenas de setor que usam o componente: %d%s" % (len(u), "" if not u else " (" + ", ".join(os.path.basename(x) for x in u[:8]) + ("..." if len(u) > 8 else "") + ")"))
        sys.exit(1 if (o is not None or (atual is not None and atual != fonte) or (meta is not None and meta != META)) else 0)
    if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")) and not COPIA: print("RECUSADO: tools/.PARAR_MEMORIA existe. Nada foi gravado."); sys.exit(4)
    exigir_trava(); exigir_unity_fechado()
    if MODO == "--aplicar":
        if atual == fonte and meta == META: print("já está aplicado (%s, md5 %s). Nada a fazer." % (DEST, md5b(fonte))); sys.exit(0)
        if atual is not None or meta is not None: print("RECUSADO: %s (ou o .meta) já existe e não é o nosso. Nada foi gravado." % DEST); sys.exit(3)
        o = guid_em_outro_meta()
        if o is not None: print("RECUSADO: o guid %s já é usado por %s. Nada foi gravado." % (GUID, o)); sys.exit(3)
        if not os.path.isdir(os.path.dirname(DEST)): print("RECUSADO: não existe a pasta " + os.path.dirname(DEST)); sys.exit(3)
        io.open(DEST, "wb").write(fonte); io.open(DMETA, "wb").write(META)
        print("gravado %s (md5 %s) e o .meta (guid %s)" % (DEST, md5b(ler(DEST)), GUID)); sys.exit(0)
    if MODO == "--desfazer":
        if atual is None and meta is None: print("já não existe (%s). Nada a fazer." % DEST); sys.exit(0)
        if atual is not None and atual != fonte: print("RECUSADO: %s não é o nosso (md5 %s, esperado %s). Nada foi apagado." % (DEST, md5b(atual), md5b(fonte))); sys.exit(3)
        if meta is not None and GUID.encode("ascii") not in meta: print("RECUSADO: o .meta não tem o nosso guid. Nada foi apagado."); sys.exit(3)
        u = cenas_que_usam()
        if u: print("RECUSADO: %d cena(s) ainda usam o componente (%s...). Desfazer as caixas antes (t26_escada_topo_desfazer.cs). Nada foi apagado." % (len(u), os.path.basename(u[0]))); sys.exit(3)
        if atual is not None: os.remove(DEST)
        if meta is not None: os.remove(DMETA)
        print("apagados %s e o .meta" % DEST); sys.exit(0)
    print(USO); sys.exit(2)


if __name__ == "__main__":
    main()
