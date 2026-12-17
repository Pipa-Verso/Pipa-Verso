# -*- coding: utf-8 -*-
"""Item 01 (03/12/2026): liga o Read/Write (m_IsReadable: 1, no YAML do .asset) das malhas de fio sem Read/Write.

Lista = varredura (fios_varredura.py: renderizadores com material Cabo_*/CF_Fio* nas cenas/prefabs) + cópias geradas pelo pipeline
web cuja FONTE é malha de fio: WebGerado/MalhaGlb/<guid do RE_Fiacao.glb>_* (o glb só tem materiais Cabo_*) e
WebGerado/Lod/<guid da fonte>_* quando a fonte é malha de fio achada pela varredura.
Cópia de cada arquivo antes de mexer em antes/<projeto>/<caminho>.

Uso: python ligar_read_write.py varredura.json [--aplicar]   (sem --aplicar só simula)
"""
import os, sys, json, shutil, re

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fios_varredura as fv

AQUI = os.path.dirname(os.path.abspath(__file__))
GLB_SO_FIO = ["Assets/PipaVerse/Cenario/RedeEletrica/RE_Fiacao.glb"]   # materiais: Cabo_BT_preto, Cabo_telecom_preto, Cabo_MT_aluminio
RE_LER = re.compile(r"^  m_IsReadable: 0\s*$", re.M)


def guid_de(base, rel):
    with open(os.path.join(base, rel + ".meta"), encoding="utf-8", errors="replace") as h:
        for ln in h:
            if ln.startswith("guid:"):
                return ln.split()[1]
    return None


def ligar(txt, ids):
    """Liga m_IsReadable só nos documentos Mesh (!u!43) de ids (None = todos os Mesh do arquivo). Devolve (texto, nº ligados)."""
    partes = re.split(r"(?m)^(?=--- !u!)", txt)
    n = 0
    for k, p in enumerate(partes):
        m = re.match(r"--- !u!43 &(-?\d+)", p)
        if not m or (ids is not None and m.group(1) not in ids):
            continue
        q, c = RE_LER.subn("  m_IsReadable: 1", p)
        if c: partes[k] = q; n += c
    return "".join(partes), n


def alvos(proj, itens):
    base = fv.PROJETOS[proj]
    arqs = set(i["caminho"] for i in itens if i["tipo"] == "asset")
    fontes = set()
    for c in arqs:
        if not c.startswith("Assets/WebGerado/"):
            g = guid_de(base, c)
            if g: fontes.add(g)
    for rel in GLB_SO_FIO:
        if os.path.exists(os.path.join(base, rel + ".meta")):
            fontes.add(guid_de(base, rel))
    for pasta in ("Assets/WebGerado/MalhaGlb", "Assets/WebGerado/Lod"):
        ab = os.path.join(base, pasta)
        if not os.path.isdir(ab):
            continue
        for f in os.listdir(ab):
            if f.endswith(".asset") and f[:32] in fontes:
                arqs.add(pasta + "/" + f)
    return sorted(arqs)


def main():
    dados = json.load(open(sys.argv[1], encoding="utf-8"))
    aplicar = "--aplicar" in sys.argv
    lista = []
    for proj, itens in dados.items():
        base = fv.PROJETOS[proj]
        mud = 0; tot = 0
        porarq = {}
        for i in itens:
            porarq.setdefault(i["caminho"], set()).add(i["fileID"])
        for rel in alvos(proj, itens):
            ab = os.path.join(base, rel)
            txt = open(ab, encoding="utf-8", errors="surrogateescape", newline="").read()
            ids = porarq.get(rel)
            if txt.count("--- !u!43 ") == 1 or ids is None:
                ids = None if txt.count("--- !u!43 ") == 1 else set()
            novo, n = ligar(txt, ids); tot += 1
            if n == 0:
                continue
            mud += 1
            if aplicar:
                dest = os.path.join(AQUI, "antes", "PipaVerse-Web" if proj == "web" else "PipaVerse-Unity63", rel)
                os.makedirs(os.path.dirname(dest), exist_ok=True)
                if not os.path.exists(dest):
                    shutil.copy2(ab, dest)
                with open(ab, "w", encoding="utf-8", errors="surrogateescape", newline="") as h:
                    h.write(novo)
            lista.append(("PipaVerse-Web/" if proj == "web" else "Pipa-Verse/PipaVerse-Unity63/") + rel)
        print(f"[{proj}] arquivos de malha de fio: {tot}; sem Read/Write: {mud} -> {'LIGADO' if aplicar else 'simulado'}")
    if aplicar:
        with open(os.path.join(AQUI, "arquivos_alterados_malhas.txt"), "w", encoding="utf-8") as h:
            h.write("\n".join(lista) + "\n")


if __name__ == "__main__":
    main()
