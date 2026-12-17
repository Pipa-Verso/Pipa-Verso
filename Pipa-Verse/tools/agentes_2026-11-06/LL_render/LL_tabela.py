# agente LL 06/11/2026: tabela antes/depois dos custos (ms/quadro TOTAL) a partir das árvores do perfil (LL_arvore.cs).
# Uso: python LL_tabela.py antes depois1 [depois2 ...]  -> imprime e grava render-2026-11-06/tabela_<últimos>.txt
import sys, re
E = r"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/render-2026-11-06/"
ITENS = [
    ("PlayerLoop (inclui ~4,9 do Profiler)", ["PlayerLoop"]),
    ("Render URP (FinishFrameRendering)", ["PlayerLoop", "PostLateUpdate.FinishFrameRendering"]),
    ("  BeginCameraRendering (desenhos por instância)", ["Inl_RenderPipeline.BeginCameraRendering"]),
    ("    PV.Aberturas.Desenhar", ["PV.Aberturas.Desenhar"]),
    ("    PV.Floresta.Desenhar", ["PV.Floresta.Desenhar"]),
    ("    PV.Vegetacao.Desenhar", ["PV.Vegetacao.Desenhar"]),
    ("  Culling (CullScriptable)", ["CullScriptable"]),
    ("    CreateSharedRendererScene (fora do GRD)", ["CullResults.CreateSharedRendererScene"]),
    ("    SceneCulling", ["SceneCulling"]),
    ("  Envio (ScriptableRenderContext.Submit)", ["Inl_ScriptableRenderContext.Submit"]),
    ("    IMGUI (GUI.Repaint)", ["GUI.Repaint"]),
    ("  RecordRenderGraph", ["Inl_RecordRenderGraph"]),
    ("  EndContextRendering", ["Inl_RenderPipeline.EndContextRendering"]),
    ("GPU Resident Drawer", ["PlayerLoop", "GPUResidentDrawer"]),
    ("UpdateAllRenderers (bounds/skinning)", ["PlayerLoop", "PostLateUpdate.UpdateAllRenderers"]),
    ("Física (PhysicsFixedUpdate)", ["PlayerLoop", "FixedUpdate.PhysicsFixedUpdate"]),
    ("NavMesh (NavMeshManager)", ["PreUpdate.AIUpdate", "NavMeshManager"]),
    ("FixedUpdate dos scripts", ["PlayerLoop", "FixedUpdate.ScriptRunBehaviourFixedUpdate"]),
    ("TextureStreaming", ["PlayerLoop", "EarlyUpdate.UpdateTextureStreamingManager"]),
]
def ler(nome):
    linhas = open(E + "arvore_" + nome + ".txt", encoding="utf-8").read().splitlines()[1:]
    pilha = []; dados = []
    for l in linhas:
        m = re.match(r"\s*([\d,]+)\s+([\d,]+)x (\s*)(.*)$", l)
        if not m: continue
        v = float(m.group(1).replace(",", ".")); nivel = len(m.group(3)) // 2; nome2 = m.group(4).strip()
        pilha = pilha[:nivel] + [nome2]
        dados.append((list(pilha), v))
    return dados
def valor(dados, chave):
    # soma de todas as ocorrências cujo caminho termina com a sequência 'chave' (subsequência final contígua)
    t = 0.0; achou = False
    for cam, v in dados:
        if cam[-len(chave):] == chave: t += v; achou = True
    return t if achou else None
def esperas(dados):
    t = 0.0
    for cam, v in dados:
        if cam[-1] == "WaitForJobGroupID" and "WaitForJobGroupID" not in cam[:-1]: t += v
    return t
nomes = sys.argv[1:]
ds = [ler(n) for n in nomes]
out = ["custo (ms/quadro, build dev, -percurso-curto Alta, últimos 1500 quadros) | " + " | ".join(nomes)]
for rot, ch in ITENS:
    vs = [valor(d, ch) for d in ds]
    out.append(f"{rot:52s} | " + " | ".join("-" if v is None else f"{v:6.3f}" for v in vs))
out.append(f"{'Esperas de jobs (WaitForJobGroupID, somadas)':52s} | " + " | ".join(f"{esperas(d):6.3f}" for d in ds))
txt = "\n".join(out); print(txt)
open(E + "tabela_" + "_".join(nomes) + ".txt", "w", encoding="utf-8").write(txt + "\n")
