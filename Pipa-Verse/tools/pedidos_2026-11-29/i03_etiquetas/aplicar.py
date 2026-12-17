# -*- coding: utf-8 -*-
# i03 (29/11/2026) — etiquetas de metros das pipas: nunca por cima de uma pipa; sem a pílula branca (só o número em destaque).
# Troca UM arquivo: PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/MetrosPipa.cs pela versão em novo/MetrosPipa.cs.
# Recusa se o arquivo do projeto não tiver o md5 de partida (outra tarefa mexeu nele depois da leitura).
#
# USO (sem modo, com dois modos ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir            SÓ LEITURA: md5 de partida confere? mostra o md5 de hoje e o que ficaria
#    python aplicar.py --aplicar             GRAVA (exige tools/.trava_unity/dono.txt com "i03" e o Unity FECHADO)
#    python aplicar.py --desfazer            devolve o arquivo idêntico (md5) ao de antes; recusa se mudou depois do --aplicar
#    (qualquer um) --copia PASTA             trabalha em PASTA\MetrosPipa.cs (sem tocar no projeto); a trava, se existir
#                                            PASTA\dono.txt, é conferida nele; o Unity aberto não importa na cópia
import os, sys, io, json, hashlib, subprocess
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
TAREFA = "i03"
MD5_PARTIDA = "b1a7c5bef14d06ea9bc3737a0de4931f"     # MetrosPipa.cs lido em 29/11/2026 (commit 403eb2fcb, T25 de 22/11)
NOVO = os.path.join(AQUI, "novo", "MetrosPipa.cs")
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
    ARQ = os.path.join(COPIA, "MetrosPipa.cs"); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i03")
else:
    ARQ = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts\UI\MetrosPipa.cs")
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "i03_md5.json"); GUARDA = os.path.join(ANTES, "MetrosPipa_2026-11-29_antes_i03.cs")


def md5b(b): return hashlib.md5(b).hexdigest()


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


def novo_bytes(antigo):
    """Conteúdo novo com o mesmo fim de linha (CRLF/LF) e BOM do arquivo de hoje."""
    t = io.open(NOVO, "rb").read().decode("utf-8-sig").replace("\r\n", "\n")
    s = antigo.decode("utf-8", errors="replace"); crlf = "\r\n" in s; bom = antigo.startswith(b"\xef\xbb\xbf")
    t = t.replace("\n", "\r\n") if crlf else t
    return (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8")


def main():
    if not os.path.exists(ARQ): print("RECUSADO: não existe " + ARQ); sys.exit(3)
    if not os.path.exists(NOVO): print("RECUSADO: não existe " + NOVO); sys.exit(3)
    hoje = io.open(ARQ, "rb").read(); m = md5b(hoje)
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        if m == r["antes"]: print("já está como antes: %s (md5 %s)" % (ARQ, m)); return
        if m != r["depois"]: print("RECUSADO: %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (ARQ, m, r["depois"])); sys.exit(3)
        g = io.open(GUARDA, "rb").read() if os.path.exists(GUARDA) else b""
        if md5b(g) != r["antes"]: print("RECUSADO: a cópia de antes não confere. Nada foi gravado."); sys.exit(3)
        io.open(ARQ, "wb").write(g)
        m2 = md5b(io.open(ARQ, "rb").read())
        print("desfeito %s -> md5 %s (%s)" % (ARQ, m2, "igual ao de antes" if m2 == r["antes"] else "DIFERENTE")); sys.exit(0 if m2 == r["antes"] else 1)
    novo = novo_bytes(hoje)
    if m == md5b(novo): print("JÁ APLICADO: %s tem o md5 da versão i03 (%s). Nada foi gravado." % (ARQ, m)); sys.exit(3)
    if m != MD5_PARTIDA:
        print("NAO BATE: %s tem md5 %s; o i03 foi feito sobre %s (outra tarefa mexeu no arquivo). Nada foi gravado." % (ARQ, m, MD5_PARTIDA)); sys.exit(1)
    if MODO == "--conferir":
        print("ok: md5 de partida confere (%s) -> ficaria %s  %s  (nada gravado)" % (m, md5b(novo), ARQ)); return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True)
    io.open(GUARDA, "wb").write(hoje)
    if md5b(io.open(GUARDA, "rb").read()) != m: print("cópia de antes não confere: " + GUARDA); sys.exit(1)
    json.dump({"arquivo": ARQ, "antes": m, "depois": md5b(novo)}, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    io.open(ARQ, "wb").write(novo)
    print("gravado %s  md5 %s (antes %s)" % (ARQ, md5b(io.open(ARQ, "rb").read()), m))


if __name__ == "__main__":
    main()
