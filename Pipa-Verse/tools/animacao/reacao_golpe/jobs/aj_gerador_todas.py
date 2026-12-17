p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
a = '''"empurrao_f": "reacao_empurrao_frente_APROVADA_fonte.py"}'''
assert s.count(a) == 1
s = s.replace(a, '''"empurrao_f": "reacao_empurrao_frente_APROVADA_fonte.py",
              "empurrao_b": "reacao_empurrao_costas_APROVADA_fonte.py"}
# 16/10 (ordem do Eduardo, PC travou com vários Blenders): tudo num arquivo só, um Blender só
ARQ_TODAS = "golpes_genies_TODAS_GTA4_2026-10-16.blend"
if not bpy.data.filepath.endswith(ARQ_TODAS):
    raise SystemExit("gerador das reações só roda no " + ARQ_TODAS + " (aberto: " + bpy.data.filepath + ")")''')
b = 'G.animation_data.action = acao; sc.frame_set(0)\n'
assert s.count(b) == 1
s = s.replace(b, b + 'bpy.ops.wm.save_mainfile(); print("salvo em", bpy.data.filepath)   # salva após cada geração\n')
open(p, "w", encoding="utf-8").write(s); print("ok")
