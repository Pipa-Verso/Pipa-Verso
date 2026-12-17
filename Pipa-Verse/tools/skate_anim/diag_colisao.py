import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
ACAO = globals().get("ACAO", "xl_remar")
arm.animation_data.action = bpy.data.actions[ACAO]; n = int(bpy.data.actions[ACAO].frame_range[1])
for f in range(0, n + 1, 2):
    sc.frame_set(f); upd(); r = medir_todos(); linha = []
    for mb, v in r.items():
        for alvo, (pen, nrm, cont, fundo) in v.items():
            if pen > 0.002: linha.append(f"{mb}×{alvo} {round(pen*1000)}mm({cont}v)")
    print(f"q{f}:", " | ".join(linha) or "ok")
