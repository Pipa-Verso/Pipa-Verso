# -*- coding: utf-8 -*-
# i13 (29/11/2026) — carretel novo na Reelo Pipas em 8 cores (comprar, equipar; a equipada vai na mão do jogador).
# Troca 8 arquivos .cs pela versão em novo/ e cria Demo/CoresCarretel.cs (+ .meta). Recusa se QUALQUER arquivo do projeto não tiver
# o md5 de partida (outra tarefa mexeu nele depois da leitura) ou se o CoresCarretel.cs já existir: aí nada é gravado.
#
# USO (sem modo, com dois modos ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir            SÓ LEITURA: confere os md5 de partida e mostra o que ficaria
#    python aplicar.py --aplicar             GRAVA (exige tools/.trava_unity/dono.txt com "i13" e o Unity FECHADO)
#    python aplicar.py --desfazer            devolve cada arquivo idêntico (md5) ao de antes e apaga os 2 novos; recusa se algo mudou depois
#    (qualquer um) --copia PASTA             trabalha em PASTA\Assets\PipaVerse\Scripts\... (sem tocar no projeto); a trava, se existir
#                                            PASTA\dono.txt, é conferida nele; o Unity aberto não importa na cópia
import os, sys, io, json, hashlib, subprocess
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
TAREFA = "i13"
S = "Assets/PipaVerse/Scripts/"
# arquivo do projeto (relativo a PipaVerse-Unity63) -> md5 de partida (lido em 29/11/2026, todos sem mudança local no git)
TROCA = {
    S + "Historia/Equipamento.cs": "891e1ca99d17c1927e7bed6e656e0230",
    S + "Demo/EstadoDemo.cs": "8e5f79715923eb762cc629bc49a58797",
    S + "Demo/Inventario.cs": "e92a599b62188db424e9f48986d8c699",
    S + "Demo/VitrinePrevia.cs": "112b711345b4f1343db5e35038156379",
    S + "JogoCenasLoja.cs": "0a2d6a313260fd9eb57b85eedcab29ab",
    S + "CarretelNaMao.cs": "97d47b8c4d6c0f2ddb32e169f0b3eaa8",
    S + "JogoEquipamento.cs": "9624c5015b948108b7606ab803fdff5b",
    S + "JogoDemo.cs": "2effed2e0ff458e1ac12965c390b3d48",
}
NOVOS = [S + "Demo/CoresCarretel.cs", S + "Demo/CoresCarretel.cs.meta"]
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
    BASE = COPIA; TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i13")
else:
    BASE = os.path.join(RAIZ, "PipaVerse-Unity63")
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes_aplicado")
REG = os.path.join(ANTES, "i13_md5.json")


def caminho(rel): return os.path.join(BASE, rel.replace("/", os.sep))
def fonte(rel): return os.path.join(AQUI, "novo", os.path.basename(rel))
def guarda(rel): return os.path.join(ANTES, os.path.basename(rel) + ".antes_i13")
def md5b(b): return hashlib.md5(b).hexdigest()
def ler(p): return io.open(p, "rb").read()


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


def novo_bytes(rel, antigo):
    """Conteúdo novo com o mesmo fim de linha (CRLF/LF) e BOM do arquivo de hoje (arquivo novo: como está em novo/)."""
    b = ler(fonte(rel))
    if antigo is None: return b
    t = b.decode("utf-8-sig").replace("\r\n", "\n")
    s = antigo.decode("utf-8", errors="replace"); crlf = "\r\n" in s; bom = antigo.startswith(b"\xef\xbb\xbf")
    t = t.replace("\n", "\r\n") if crlf else t
    return (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8")


def main():
    for rel in list(TROCA) + NOVOS:
        if not os.path.exists(fonte(rel)): print("RECUSADO: não existe " + fonte(rel)); sys.exit(3)
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        for rel, d in r.items():      # tudo conferido antes de gravar qualquer coisa
            p = caminho(rel)
            if not os.path.exists(p): print("RECUSADO: sumiu %s. Nada foi gravado." % p); sys.exit(3)
            m = md5b(ler(p))
            if m != d["depois"]: print("RECUSADO: %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (p, m, d["depois"])); sys.exit(3)
            if d["antes"] and md5b(ler(guarda(rel))) != d["antes"]: print("RECUSADO: a cópia de antes de %s não confere. Nada foi gravado." % rel); sys.exit(3)
        ok = True
        for rel, d in r.items():
            p = caminho(rel)
            if d["antes"] is None: os.remove(p); print("apagado (novo do i13): %s" % p); ok &= not os.path.exists(p); continue
            io.open(p, "wb").write(ler(guarda(rel))); m2 = md5b(ler(p)); ok &= m2 == d["antes"]
            print("desfeito %s -> md5 %s (%s)" % (p, m2, "igual ao de antes" if m2 == d["antes"] else "DIFERENTE"))
        os.remove(REG)
        sys.exit(0 if ok else 1)
    plano = {}
    ja = 0
    for rel, m0 in TROCA.items():
        p = caminho(rel)
        if not os.path.exists(p): print("RECUSADO: não existe " + p); sys.exit(3)
        hoje = ler(p); m = md5b(hoje); nb = novo_bytes(rel, hoje)
        if m == md5b(nb): ja += 1; print("JÁ APLICADO: %s" % p); continue
        if m != m0: print("NAO BATE: %s tem md5 %s; o i13 foi feito sobre %s (outra tarefa mexeu no arquivo). Nada foi gravado." % (p, m, m0)); sys.exit(1)
        plano[rel] = (hoje, nb)
    for rel in NOVOS:
        p = caminho(rel)
        if os.path.exists(p):
            if md5b(ler(p)) == md5b(ler(fonte(rel))): ja += 1; print("JÁ APLICADO: %s" % p); continue
            print("RECUSADO: %s já existe com outro conteúdo. Nada foi gravado." % p); sys.exit(1)
        plano[rel] = (None, ler(fonte(rel)))
    if ja: print("JÁ APLICADO (%d de %d arquivos). Nada foi gravado." % (ja, len(TROCA) + len(NOVOS))); sys.exit(3)
    if MODO == "--conferir":
        for rel, (hoje, nb) in plano.items():
            print("ok: %-45s %s -> %s" % (rel[len(S):], md5b(hoje) if hoje is not None else "(novo)", md5b(nb)))
        print("md5 de partida conferem: %d arquivos trocados + %d novos (nada gravado)" % (len(TROCA), len(NOVOS))); return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True)
    reg = {}
    for rel, (hoje, nb) in plano.items():
        if hoje is not None:
            io.open(guarda(rel), "wb").write(hoje)
            if md5b(ler(guarda(rel))) != md5b(hoje): print("cópia de antes não confere: " + guarda(rel)); sys.exit(1)
        reg[rel] = {"antes": md5b(hoje) if hoje is not None else None, "depois": md5b(nb)}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for rel, (hoje, nb) in plano.items():
        p = caminho(rel); os.makedirs(os.path.dirname(p), exist_ok=True)
        io.open(p, "wb").write(nb)
        print("gravado %s  md5 %s" % (p, md5b(ler(p))))


if __name__ == "__main__":
    main()
