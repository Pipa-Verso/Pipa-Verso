import bpy, math
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\dirigir_clipes.py", encoding="utf-8").read()
src = src[:src.index("SO = bpy.app.driver_namespace")]
ns = {"__name__": "__sonda__", "bpy": bpy}; exec(compile(src, "dirigir_clipes.py", "exec"), ns)
G = ns["G"]
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = None
orig = ns["colocar_pe"]
def sem_entrar(l, cal, bola):
    orig(l, cal, bola)
    for it in range(12):
        d, n = ns["penetracao"](l); dc, nc = ns["penetracao_carro"](l)
        print("  it", it, l, "sapata %.1f mm" % (d * 1000), "malha %.1f mm" % (dc * 1000), tuple(round(x, 2) for x in (nc if dc > d else n or (0, 0, 0))))
        if d <= 0.0005 and dc <= 0.0005: break
        if dc > d: d, n = dc, nc
        bola = bola + n * (d + 0.003); cal = cal + n * (d + 0.003); orig(l, cal, bola)
ns["colocar_pe_sem_entrar"] = sem_entrar
est = ns["CLIPES"]["pe_acel_freio_onibus"][1]
for q in (3, 4, 5):
    print("q", q); ns["quadro"](q / 60.0, est(q))
for t in G.animation_data.nla_tracks: t.mute = False
