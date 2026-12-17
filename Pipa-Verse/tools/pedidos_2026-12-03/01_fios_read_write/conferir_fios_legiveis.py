# -*- coding: utf-8 -*-
"""Conferência do item 01 (03/12/2026, "fios que ainda podem virar pontinho de longe").

Lê só do disco (sem Unity) e REPROVA (código 1) se:
  1. alguma malha de fio (renderizador com material Cabo_*/CF_Fio* nas cenas/prefabs do jogo — mesma regra do FiosLod.EhFio),
     ou cópia gerada pelo pipeline web a partir de malha de fio (WebGerado/MalhaGlb do RE_Fiacao.glb, WebGerado/Lod), estiver
     sem Read/Write (m_IsReadable: 0 / isReadable: 0), no PipaVerse-Unity63 ou no PipaVerse-Web;
  2. a exceção dos fios sumir dos .cs do pipeline web (WebMalhasLegiveis, WebSetoresCenas, WebGlbNaoLegivel, WebGlbNaoLegivelCenas);
  3. a regra do FiosLod.EhFio deixar de ser Cabo_/CF_Fio (a exceção do pipeline tem que bater com ela).
Uso: python conferir_fios_legiveis.py
"""
import os, re, sys, json

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fios_varredura as fv
import ligar_read_write as lr

falhas = []


def ok(cond, msg):
    print(("  OK    " if cond else "  FALHA ") + msg)
    if not cond:
        falhas.append(msg)


def ler(p):
    try:
        return open(p, encoding="utf-8", errors="replace").read()
    except OSError:
        return None


def legiveis_no_arquivo(base, rel, ids):
    """Para cada Mesh do arquivo (só ids, se o arquivo tem várias), o m_IsReadable."""
    txt = ler(os.path.join(base, rel)) or ""
    partes = re.split(r"(?m)^(?=--- !u!)", txt)
    um = txt.count("--- !u!43 ") == 1
    out = []
    for p in partes:
        m = re.match(r"--- !u!43 &(-?\d+)", p)
        if not m or (not um and ids is not None and m.group(1) not in ids):
            continue
        r = re.search(r"(?m)^  m_IsReadable: (\d)", p)
        out.append((m.group(1), int(r.group(1)) if r else None))
    return out


print("== 1. malhas de fio com Read/Write (lido do YAML do disco)")
for proj in ("unity63", "web"):
    base = fv.PROJETOS[proj]
    ms = fv.varrer(proj, log=lambda s: print("  " + s))
    itens = list(ms.values())
    ok(len(itens) > 0, f"[{proj}] varredura achou malhas de fio ({len(itens)} malhas, {sum(i['renderers'] for i in itens)} renderizadores)")
    sem = [i for i in itens if i["legivel"] != 1]
    for i in sem[:15]:
        print(f"        sem Read/Write: {i['caminho']} (fileID {i['fileID']}, {i['tipo']}, ex.: {i['exemplo']})")
    ok(not sem, f"[{proj}] malhas de fio usadas nas cenas/prefabs sem Read/Write: {len(sem)}")
    # cópias do pipeline (MalhaGlb do RE_Fiacao, Lod de fonte de fio), inclusive as que nenhuma cena usa hoje
    porarq = {}
    for i in itens:
        porarq.setdefault(i["caminho"], set()).add(i["fileID"])
    js = [{"caminho": i["caminho"], "tipo": i["tipo"], "fileID": i["fileID"]} for i in itens]
    extra = [a for a in lr.alvos(proj, js) if a.startswith("Assets/WebGerado/") and a not in porarq]
    sem2 = [a for a in extra if any(v != 1 for _, v in legiveis_no_arquivo(base, a, None))]
    for a in sem2[:10]:
        print(f"        cópia sem Read/Write: {a}")
    ok(not sem2, f"[{proj}] cópias geradas de malha de fio (MalhaGlb/Lod) fora das cenas: {len(extra)}; sem Read/Write: {len(sem2)}")

print("== 2. exceção dos fios no pipeline web (PipaVerse-Web/Assets/WebOtimizar/Editor)")
W = fv.PROJETOS["web"] + "/Assets/WebOtimizar/Editor/"
ml = ler(W + "WebMalhasLegiveis.cs") or ""
ok(re.search(r'PrefixosFio\s*=\s*\{\s*"Cabo_"\s*,\s*"CF_Fio"\s*\}', ml) is not None, 'WebMalhasLegiveis.PrefixosFio = { "Cabo_", "CF_Fio" }')
ok("public static bool EhRendererDeFio(Renderer r)" in ml, "WebMalhasLegiveis.EhRendererDeFio existe")
ok(re.search(r"EhRendererDeFio\(go\.GetComponent<MeshRenderer>\(\)\)\)\s*\n\s*Guardar\(fica, mf\.sharedMesh", ml) is not None,
   "WebMalhasLegiveis.Rodar guarda (exceção) a malha de todo renderizador de fio das cenas")
sc = ler(W + "WebSetoresCenas.cs") or ""
ok("LidaPelaCorrecaoMalhas(r.name, m.name) || WebMalhasLegiveis.EhRendererDeFio(r)" in sc, "WebSetoresCenas.RecortarPisos: pedaço de fio fica legível")
ok("m.isReadable || malhasFio.Contains(m)" in sc and "WebMalhasLegiveis.EhRendererDeFio(mr)" in sc,
   "WebSetoresCenas.ExtrairMalhasDeModelo: cópia .asset de malha de fio fica legível")
for n in ("WebGlbNaoLegivel.cs", "WebGlbNaoLegivelCenas.cs"):
    t = ler(W + n) or ""
    ok("if (WebMalhasLegiveis.EhRendererDeFio(mf.GetComponent<MeshRenderer>())) continue;" in t, f"{n}: não troca a malha de fio por cópia sem Read/Write")
u = fv.PROJETOS["unity63"] + "/Assets/WebOtimizar"
print(f"  info  PipaVerse-Unity63/Assets/WebOtimizar existe? {os.path.isdir(u)} (o pipeline web só existe na cópia PipaVerse-Web)")

print("== 3. regra do FiosLod.EhFio igual à da exceção")
for proj in ("unity63", "web"):
    t = ler(fv.PROJETOS[proj] + "/Assets/PipaVerse/Scripts/FiosLod.cs") or ""
    ok('m.name.StartsWith("Cabo_") || m.name.StartsWith("CF_Fio")' in t and "m.isReadable" in t, f"[{proj}] FiosLod.EhFio = Cabo_/CF_Fio e engrossa só malha legível")

print()
if falhas:
    print(f"REPROVADO: {len(falhas)} falha(s)")
    sys.exit(1)
print("APROVADO: toda malha de fio com Read/Write nos dois projetos e a exceção no pipeline web")
sys.exit(0)
