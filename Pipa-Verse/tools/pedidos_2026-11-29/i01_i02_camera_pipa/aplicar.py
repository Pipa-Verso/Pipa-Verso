# -*- coding: utf-8 -*-
# i01_i02 (29/11/2026) — item 1: câmera da 1ª pessoa com a pipa mais afastada (mão com a linha e carretel inteiros; as mãos não mudam)
#                        item 2: pipa de NPC some da câmera pela distância (rótulo de metros sozinho no céu)
# Troca 7 arquivos de PipaVerse-Unity63/Assets/PipaVerse/Scripts pelas versões em novo/ (mesmo fim de linha e BOM do arquivo de hoje).
# Recusa TUDO (não grava nenhum) se QUALQUER arquivo do projeto não tiver o md5 de partida (outra tarefa mexeu nele depois da leitura).
#
# USO (sem modo, com dois modos ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir            SÓ LEITURA: md5 de partida confere? mostra o que ficaria
#    python aplicar.py --aplicar             GRAVA (exige tools/.trava_unity/dono.txt contendo "i01" e o Unity FECHADO)
#    python aplicar.py --desfazer            devolve os 7 arquivos idênticos (md5) aos de antes; recusa se algum mudou depois do --aplicar
#    (qualquer um) --copia PASTA             trabalha em PASTA\<caminho relativo a Scripts> (sem tocar no projeto); a trava, se existir
#                                            PASTA\dono.txt, é conferida nela; o Unity aberto não importa na cópia
import os, sys, io, json, hashlib, subprocess
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
TAREFA = "i01"
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
# caminho relativo a Scripts -> (md5 de partida lido em 29/11/2026, arquivo em novo/)
ARQS = {
    r"CameraRig.cs":               ("d0c0266573b5ca143f98eee45f55d665", "CameraRig.cs"),
    r"MaosPipaPrimeiraPessoa.cs":  ("4ad67c000beed99a2944afcdb2d9e148", "MaosPipaPrimeiraPessoa.cs"),
    r"AjustesPipaJogador.cs":      ("2541a328971a3ded384a4c20b1ccf588", "AjustesPipaJogador.cs"),
    r"JogoPipaJogabilidade.cs":    ("bfa9d93999a939b10b89905cd4104efe", "JogoPipaJogabilidade.cs"),
    r"Pipa.cs":                    ("7c95acf7a040c1fc154157f6b5822d11", "Pipa.cs"),
    r"Demo\Missao.cs":             ("ae02648c9cfbffe236d2881a373699ae", "Missao.cs"),
    r"Mundo\StreamingSetores.cs":  ("f8e170ce2e95bb6eb26a83b1a19806b2", "StreamingSetores.cs"),
}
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
    BASE = COPIA; TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i01")
else:
    BASE = SCR; TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "i01_md5.json")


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


def novo_bytes(antigo, nome):
    """Conteúdo novo com o mesmo fim de linha (CRLF/LF) e BOM do arquivo de hoje."""
    t = io.open(os.path.join(AQUI, "novo", nome), "rb").read().decode("utf-8-sig").replace("\r\n", "\n")
    s = antigo.decode("utf-8", errors="replace"); crlf = "\r\n" in s; bom = antigo.startswith(b"\xef\xbb\xbf")
    t = t.replace("\n", "\r\n") if crlf else t
    return (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8")


def guarda(rel): return os.path.join(ANTES, rel.replace("\\", "__") + ".antes_i01")


def main():
    hoje = {}
    for rel, (_, nome) in ARQS.items():
        arq = os.path.join(BASE, rel)
        if not os.path.exists(arq): print("RECUSADO: não existe " + arq); sys.exit(3)
        if not os.path.exists(os.path.join(AQUI, "novo", nome)): print("RECUSADO: não existe novo/" + nome); sys.exit(3)
        hoje[rel] = io.open(arq, "rb").read()
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        for rel, (a, d) in r.items():
            m = md5b(hoje[rel])
            if m not in (a, d): print("RECUSADO: %s mudou depois do --aplicar (md5 %s). Nada foi gravado." % (rel, m)); sys.exit(3)
            if md5b(io.open(guarda(rel), "rb").read() if os.path.exists(guarda(rel)) else b"") != a: print("RECUSADO: a cópia de antes de %s não confere. Nada foi gravado." % rel); sys.exit(3)
        ok = True
        for rel, (a, d) in r.items():
            arq = os.path.join(BASE, rel)
            if md5b(hoje[rel]) == a: print("já como antes: " + rel); continue
            io.open(arq, "wb").write(io.open(guarda(rel), "rb").read())
            m2 = md5b(io.open(arq, "rb").read()); ok &= m2 == a
            print("desfeito %s -> md5 %s (%s)" % (rel, m2, "igual ao de antes" if m2 == a else "DIFERENTE"))
        sys.exit(0 if ok else 1)
    novos = {rel: novo_bytes(hoje[rel], nome) for rel, (_, nome) in ARQS.items()}
    if all(md5b(hoje[rel]) == md5b(novos[rel]) for rel in ARQS): print("JÁ APLICADO: os 7 arquivos já têm a versão i01_i02. Nada foi gravado."); sys.exit(3)
    ruins = [(rel, md5b(hoje[rel])) for rel, (p, _) in ARQS.items() if md5b(hoje[rel]) != p]
    if ruins:
        for rel, m in ruins: print("NAO BATE: %s tem md5 %s; o i01_i02 foi feito sobre %s (outra tarefa mexeu no arquivo)." % (rel, m, ARQS[rel][0]))
        print("Nada foi gravado."); sys.exit(1)
    if MODO == "--conferir":
        for rel in ARQS: print("ok: %-28s md5 de partida confere (%s) -> ficaria %s" % (rel, md5b(hoje[rel]), md5b(novos[rel])))
        print("(nada gravado)"); return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True)
    reg = {}
    for rel in ARQS:
        io.open(guarda(rel), "wb").write(hoje[rel])
        if md5b(io.open(guarda(rel), "rb").read()) != md5b(hoje[rel]): print("cópia de antes não confere: " + guarda(rel)); sys.exit(1)
        reg[rel] = [md5b(hoje[rel]), md5b(novos[rel])]
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for rel in ARQS:
        arq = os.path.join(BASE, rel)
        io.open(arq, "wb").write(novos[rel])
        print("gravado %-28s md5 %s (antes %s)" % (rel, md5b(io.open(arq, "rb").read()), reg[rel][0]))


if __name__ == "__main__":
    main()
