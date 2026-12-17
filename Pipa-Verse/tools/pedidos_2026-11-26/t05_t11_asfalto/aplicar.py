# -*- coding: utf-8 -*-
"""T05/T11 (26/11/2026) - asfalto do jogo inteiro como UM plano so. Aplicador blindado, Unity FECHADO.

O que muda:
  1. 5 materiais (nomes e guids mantidos) -> mesmo conteudo: shader PipaVerse/Triplanar (projecao em coordenadas de MUNDO),
     textura Asphalt026B, 3 m por repeticao, rugosidade 0,57 / suavidade max 0,43:
       Materiais/Ruas/Rua_Asfalto.mat, Rua_Asfalto_Centro.mat, Rua_Asfalto_LajeNova.mat, Rua_Asfalto_Vila.mat, Materiais/Asfalto.002.mat
  2. Gerador tools/ue/rs/ruas_texturas_aplicar.cs: se rodar de novo, refaz os materiais iguais (nao volta a 4 texturas por bairro).
  3. SO COM --com-cena (NAO recomendado, ver PROVA: abre 141 m2 no Centro e 1 915 m2 na Praca onde a tampa e o que se ve):
     Cena Assets/PipaVerse/Cenas/ReeloCity.unity: desliga SO o MeshRenderer (m_Enabled 1 -> 0) dos 2 asfaltos duplicados
     coplanares (o MeshCollider fica, fisica igual):
       ReeloCityBairros/Bairro_Centro/Asfalto_base   (MeshRenderer &188303766)
       ReeloCityBairros/Bairro_Praca/Asfalto_ruas    (MeshRenderer &112419561)
     Troca pontual no texto (2 linhas): a cena tambem e mexida por outras tarefas, entao o desfazer volta SO estas 2 linhas.
NAO mexe em malha nenhuma (Preenchimento_frestas_t18.asset e do T09), faixas, calcadas nem geometria.

Uso:
  python aplicar.py --conferir [--copia PASTA]   mostra o que mudaria, nao grava
  python aplicar.py --aplicar  [--copia PASTA]   grava (projeto: exige tools/.trava_unity/dono.txt com "T05" e Unity fechado)
  python aplicar.py --desfazer [--copia PASTA]   materiais e gerador voltam pelo md5 guardado em antes/; cena: as 2 linhas voltam a 1
  --com-cena: inclui o passo 3 (desligar os 2 renderers duplicados). Sem ele a cena NAO e tocada.
  --copia PASTA: trabalha numa copia (PASTA/<caminho relativo ao repo>); copia os arquivos do projeto para la se faltarem.
Sem modo = so mostra este texto (codigo 2).
"""
import os, sys, io, re, json, shutil, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
NOVOS = os.path.join(AQUI, "novos")
ANTES = os.path.join(AQUI, "antes")
MAT = r"PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity\Materiais"
ARQS = {  # relativo ao repo -> arquivo novo
    MAT + r"\Ruas\Rua_Asfalto.mat": "Rua_Asfalto.mat",
    MAT + r"\Ruas\Rua_Asfalto_Centro.mat": "Rua_Asfalto_Centro.mat",
    MAT + r"\Ruas\Rua_Asfalto_LajeNova.mat": "Rua_Asfalto_LajeNova.mat",
    MAT + r"\Ruas\Rua_Asfalto_Vila.mat": "Rua_Asfalto_Vila.mat",
    MAT + r"\Asfalto.002.mat": "Asfalto.002.mat",
    r"tools\ue\rs\ruas_texturas_aplicar.cs": "ruas_texturas_aplicar.cs",
}
CENA = r"PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity"
RENDS = {"188303766": "ReeloCityBairros/Bairro_Centro/Asfalto_base", "112419561": "ReeloCityBairros/Bairro_Praca/Asfalto_ruas"}
TAREFA = "T05"


def md5(p):
    return hashlib.md5(open(p, "rb").read()).hexdigest()


def uso():
    print(__doc__); sys.exit(2)


def unity_aberto():
    try:
        o = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace").stdout
        return "Unity.exe" in o
    except Exception:
        return True


def bloco_render(txt, fid):
    """(ini, fim) do texto do MeshRenderer &fid e a posicao da linha m_Enabled dele."""
    m = re.search(r"^--- !u!23 &%s\n" % fid, txt, re.M)
    if not m:
        return None
    prox = txt.find("\n--- !u!", m.end())
    fim = prox if prox >= 0 else len(txt)
    e = re.search(r"^  m_Enabled: (\d)$", txt[m.end():fim], re.M)
    if not e:
        return None
    return m.end() + e.start(1), e.group(1)


def main():
    a = sys.argv[1:]
    modos = [x for x in a if x in ("--conferir", "--aplicar", "--desfazer")]
    if len(modos) != 1 or any(x.startswith("--") and x not in ("--conferir", "--aplicar", "--desfazer", "--copia", "--com-cena") for x in a):
        uso()
    modo = modos[0]
    base = RAIZ; copia = None
    if "--copia" in a:
        i = a.index("--copia")
        if i + 1 >= len(a):
            uso()
        copia = base = os.path.abspath(a[i + 1])
        for rel in list(ARQS) + [CENA]:
            d = os.path.join(base, rel)
            if not os.path.exists(d):
                os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(RAIZ, rel), d)
    antes = os.path.join(base if copia else AQUI, "antes") if copia else ANTES
    if modo != "--conferir" and not copia:
        dono = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")
        if not os.path.exists(dono) or TAREFA not in io.open(dono, encoding="utf-8", errors="ignore").read():
            print("RECUSADO: tools/.trava_unity/dono.txt nao existe ou nao contem \"%s\"" % TAREFA); sys.exit(3)
        if unity_aberto():
            print("RECUSADO: Unity aberto (tasklist mostra Unity.exe). Feche o editor antes."); sys.exit(3)
    reg = os.path.join(antes, "md5.json")
    guardado = json.load(open(reg, encoding="utf-8")) if os.path.exists(reg) else {}

    # ---------------- arquivos inteiros (materiais + gerador)
    for rel, novo in ARQS.items():
        alvo = os.path.join(base, rel); pn = os.path.join(NOVOS, novo)
        atual, mn = md5(alvo), md5(pn)
        if modo == "--conferir":
            print("%-70s %s" % (rel, "ja aplicado" if atual == mn else "MUDA (md5 %s -> %s)" % (atual, mn)))
        elif modo == "--aplicar":
            if atual == mn:
                print("ja aplicado:", rel); continue
            os.makedirs(antes, exist_ok=True)
            bk = os.path.join(antes, novo + ".antes")
            shutil.copy2(alvo, bk)
            guardado[rel] = {"antes": atual, "depois": mn, "copia": bk}
            shutil.copyfile(pn, alvo)
            print("gravado:", rel)
        else:
            g = guardado.get(rel)
            if not g:
                print("nada a desfazer:", rel); continue
            if atual != g["depois"]:
                print("RECUSADO desfazer %s: md5 atual %s nao e o que o aplicador gravou (%s) - alguem mexeu depois" % (rel, atual, g["depois"])); continue
            shutil.copyfile(g["copia"], alvo)
            ok = md5(alvo) == g["antes"]
            print("desfeito:", rel, "md5 de antes OK" if ok else "MD5 DIFERENTE")
            if ok:
                del guardado[rel]

    # ---------------- cena: 2 linhas m_Enabled (so com --com-cena; o desfazer olha o registro)
    if "--com-cena" not in a and not any(k.startswith("cena:") for k in guardado):
        if modo != "--conferir":
            os.makedirs(antes, exist_ok=True)
            json.dump(guardado, open(reg, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
        print("cena: nao tocada (sem --com-cena)")
        if modo == "--aplicar":
            print("PRONTO. Abrir o Unity reimporta os 5 .mat. Setores NAO precisam ser regerados (mesmos .mat, cena intacta).")
        sys.exit(0)
    pc = os.path.join(base, CENA)
    txt = io.open(pc, encoding="utf-8", newline="").read()
    trocas = []
    for fid, nome in RENDS.items():
        b = bloco_render(txt, fid)
        if b is None:
            print("RECUSADO: MeshRenderer &%s (%s) nao achado na cena" % (fid, nome)); sys.exit(5)
        pos, val = b
        quer = "0" if modo != "--desfazer" else "1"
        if modo == "--desfazer" and not guardado.get("cena:" + fid):
            print("nada a desfazer na cena:", nome); continue
        if val == quer:
            print("cena: %s ja com m_Enabled %s" % (nome, val)); continue
        trocas.append((pos, quer, fid, nome))
    if modo == "--conferir":
        for _, q, fid, nome in trocas:
            print("cena: MeshRenderer &%s %s  m_Enabled -> %s (MeshCollider fica)" % (fid, nome, q))
    elif trocas:
        for pos, q, fid, nome in sorted(trocas, reverse=True):
            txt = txt[:pos] + q + txt[pos + 1:]
            if modo == "--aplicar":
                guardado["cena:" + fid] = nome
            else:
                guardado.pop("cena:" + fid, None)
            print("cena: %s m_Enabled -> %s" % (nome, q))
        tmp = pc + ".t05tmp"
        io.open(tmp, "w", encoding="utf-8", newline="").write(txt)
        os.replace(tmp, pc)
    if modo != "--conferir":
        os.makedirs(antes, exist_ok=True)
        json.dump(guardado, open(reg, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
        if modo == "--aplicar":
            print("PRONTO. Abrir o Unity reimporta os 5 .mat. Regerar os setores do editor (a build regenera a partir da ReeloCity).")
    sys.exit(0)


if __name__ == "__main__":
    main()
