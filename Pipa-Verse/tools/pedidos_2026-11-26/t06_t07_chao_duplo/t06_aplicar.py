# T07 (26/11/2026) — aplicador blindado com o editor FECHADO: apaga da cena fonte ReeloCity.unity (YAML) o GameObject
# ReeloCityBairros/Bairro_Praca/Passeio_do_campao (&625838620) e os 4 componentes dele (Transform 625838621, MeshCollider 625838622,
# MeshRenderer 625838623, MeshFilter 625838624) e tira a linha "- {fileID: 625838621}" do m_Children do pai (Bairro_Praca).
# Confere antes que o chão original Praca_piso (GameObject com Transform 1043317002, MeshCollider 1043317003, MeshRenderer 1043317004,
# MeshFilter 1043317005) está ativo e intacto.
# Modos: --conferir (lista, não grava) | --copia PASTA (aplica numa cópia da cena dentro de PASTA e prova o resultado) |
#        --aplicar (dono.txt com "T06" + Unity.exe FECHADO; cópia de antes em antes/ + md5) | --desfazer (volta a cena de antes/
#        se o md5 atual ainda é o gravado depois do aplicar). Sem modo = só mostra o uso.
import sys, os, re, json, hashlib, shutil, subprocess
sys.stdout.reconfigure(encoding="utf-8")
AQUI = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
CENA = os.path.join(REPO, "PipaVerse-Unity63", "Assets", "PipaVerse", "Cenas", "ReeloCity.unity")
ANTES = os.path.join(AQUI, "antes"); REG = os.path.join(ANTES, "t06_md5.json")
GO = "625838620"; COMPS = ["625838621", "625838622", "625838623", "625838624"]
ORIG = {"1043317002": "4", "1043317003": "64", "1043317004": "23", "1043317005": "33"}
HEAD = re.compile(r"^--- !u!(\d+) &(-?\d+)", re.M)


def md5b(b): return hashlib.md5(b).hexdigest()


def docs(txt):
    """[(tipo, id, ini, fim)] de cada documento YAML."""
    ms = list(HEAD.finditer(txt))
    return [(m.group(1), m.group(2), m.start(), ms[i + 1].start() if i + 1 < len(ms) else len(txt)) for i, m in enumerate(ms)]


def analisar(txt):
    D = docs(txt); por_id = {d[1]: d for d in D}
    erros = []; rel = []
    alvo = [GO] + COMPS
    for i in alvo:
        if i not in por_id: erros.append("documento &%s não existe" % i); continue
        t, _, a, b = por_id[i]; corpo = txt[a:b]
        nome = re.search(r"m_Name: (.*)", corpo)
        rel.append("  apagar !u!%s &%s %s (linha %d)" % (t, i, nome.group(1) if nome else corpo.split("\n")[1], txt.count("\n", 0, a) + 1))
    if GO in por_id and "m_Name: Passeio_do_campao" not in txt[por_id[GO][2]:por_id[GO][3]]: erros.append("&%s não é o Passeio_do_campao" % GO)
    pai = None
    if COMPS[0] in por_id:
        f = re.search(r"m_Father: \{fileID: (\d+)\}", txt[por_id[COMPS[0]][2]:por_id[COMPS[0]][3]]); pai = f.group(1) if f else None
    linha_filho = "  - {fileID: %s}\n" % COMPS[0]
    if pai and pai in por_id:
        a, b = por_id[pai][2], por_id[pai][3]
        if txt[a:b].count(linha_filho) != 1: erros.append("m_Children do pai &%s não tem exatamente 1 entrada %s" % (pai, COMPS[0]))
        else: rel.append("  tirar '- {fileID: %s}' do m_Children do pai Transform &%s (linha %d)" % (COMPS[0], pai, txt.count("\n", 0, a + txt[a:b].find(linha_filho)) + 1))
    else: erros.append("pai do Transform não achado")
    # chão original
    for i, t in ORIG.items():
        if i not in por_id or por_id[i][0] != t: erros.append("Praca_piso: falta !u!%s &%s" % (t, i))
    go_orig = None
    if "1043317002" in por_id:
        g = re.search(r"m_GameObject: \{fileID: (\d+)\}", txt[por_id["1043317002"][2]:por_id["1043317002"][3]]); go_orig = g.group(1) if g else None
    if go_orig and go_orig in por_id:
        c = txt[por_id[go_orig][2]:por_id[go_orig][3]]
        ok = "m_Name: Praca_piso" in c and "m_IsActive: 1" in c
        rel.append("  original: GameObject &%s Praca_piso ativo=%s, MeshRenderer &1043317004 e MeshCollider &1043317003 presentes=%s" % (go_orig, ok, all(i in por_id for i in ORIG)))
        if not ok: erros.append("Praca_piso não está ativo")
    else: erros.append("GameObject do Praca_piso não achado")
    return D, por_id, pai, linha_filho, rel, erros


def apagar(txt):
    D, por_id, pai, linha_filho, rel, erros = analisar(txt)
    if erros: return None, rel, erros
    tira = sorted([por_id[i] for i in [GO] + COMPS], key=lambda d: d[2], reverse=True)
    a, b = por_id[pai][2], por_id[pai][3]
    novo_pai = txt[a:b].replace(linha_filho, "", 1)
    partes = []; pos = 0
    eventos = sorted([(d[2], d[3], "") for d in tira] + [(a, b, novo_pai)])
    for ini, fim, sub in eventos:
        partes.append(txt[pos:ini]); partes.append(sub); pos = fim
    partes.append(txt[pos:])
    return "".join(partes), rel, []


def provar(novo, txt_orig):
    refs = re.findall(r"\b(62583862[0-4])\b", novo)
    D2, por2, *_ = analisar(novo)
    orig_ok = all(i in por2 and por2[i][0] == t for i, t in ORIG.items())
    # os documentos do Praca_piso são byte a byte iguais aos de antes
    D1 = {d[1]: d for d in docs(txt_orig)}
    iguais = all(txt_orig[D1[i][2]:D1[i][3]] == novo[por2[i][2]:por2[i][3]] for i in ORIG)
    return ["  referências a 625838620..624 na cópia: %d" % len(refs),
            "  documentos na cópia: %d (antes %d, -%d)" % (len(D2), len(D1), len(D1) - len(D2)),
            "  Praca_piso: componentes presentes=%s, documentos idênticos aos de antes=%s" % (orig_ok, iguais)], (len(refs) == 0 and orig_ok and iguais and len(D1) - len(D2) == 5)


def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout


def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else ""
    if modo == "--desfazer":
        reg = json.load(open(REG, encoding="utf-8")); atual = md5b(open(CENA, "rb").read())
        if atual == reg["antes"]: print("já está como antes"); return
        if atual != reg["depois"]: print("ATENÇÃO: a ReeloCity mudou depois do T07 (md5 %s) — não desfaço; use t06_desfazer.cs" % atual); sys.exit(1)
        if unity_aberto(): print("RECUSADO: Unity.exe aberto"); sys.exit(1)
        shutil.copyfile(os.path.join(ANTES, "ReeloCity_antes_t06.unity"), CENA); print("desfeito (md5 %s)" % md5b(open(CENA, "rb").read())); return
    if modo not in ("--conferir", "--copia", "--aplicar"):
        print("uso: t06_aplicar.py --conferir | --copia PASTA | --aplicar | --desfazer"); sys.exit(2)
    b0 = open(CENA, "rb").read(); m0 = md5b(b0); txt = b0.decode("utf-8")
    print("cena %s md5 %s" % (CENA, m0))
    novo, rel, erros = apagar(txt)
    print("\n".join(rel))
    if erros: print("RECUSADO:", "; ".join(erros)); sys.exit(3)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    if modo == "--copia":
        pasta = os.path.abspath(sys.argv[2]); os.makedirs(pasta, exist_ok=True)
        alvo = os.path.join(pasta, "ReeloCity.unity")
        open(alvo, "w", encoding="utf-8", newline="").write(novo)
        linhas, ok = provar(open(alvo, encoding="utf-8").read(), txt)
        print("cópia gravada em %s md5 %s" % (alvo, md5b(open(alvo, "rb").read())))
        print("\n".join(linhas))
        m1 = md5b(open(CENA, "rb").read())
        print("  md5 da cena original depois: %s (igual ao de antes=%s)" % (m1, m1 == m0))
        print("RESULTADO:", "PASSOU" if ok and m1 == m0 else "FALHOU"); sys.exit(0 if ok and m1 == m0 else 1)
    dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
    if not os.path.exists(dono) or "T06" not in open(dono, encoding="utf-8", errors="ignore").read(): print("RECUSADO: dono.txt sem T06"); sys.exit(1)
    if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(1)
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(CENA, os.path.join(ANTES, "ReeloCity_antes_t06.unity"))
    open(CENA, "w", encoding="utf-8", newline="").write(novo)
    m1 = md5b(open(CENA, "rb").read())
    json.dump({"antes": m0, "depois": m1}, open(REG, "w", encoding="utf-8"), indent=1)
    print("APLICADO: md5 %s -> %s; cópia de antes em antes/ReeloCity_antes_t06.unity. Regerar os setores." % (m0, m1))


if __name__ == "__main__":
    main()
