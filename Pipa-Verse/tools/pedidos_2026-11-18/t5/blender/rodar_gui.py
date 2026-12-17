# T5: roda o gerador num Blender com janela (ao vivo), exporta os .glb, salva o .blend de aprovação e tira as fotos.
# Uso: blender.exe --python rodar_gui.py   (nunca -b)
import bpy, os
B = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t5/blender/"
OUT = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t5/glb/"
BLEND = "D:/Pipa Verse/Pipa-Verse/cenarios/Lojas/Carreteis_Quebrada_APROVAR_2026-11-18.blend"
LOG = B + "rodar_gui.log"

def log(s):
    with open(LOG, "a", encoding="utf-8") as f: f.write(s + "\n")

def passo():
    try:
        win = bpy.context.window_manager.windows[0]
        sc = bpy.data.scenes.get("T5_Carreteis") or bpy.data.scenes.new("T5_Carreteis")
        win.scene = sc
        velha = bpy.data.scenes.get("Scene")
        if velha is not None and velha != sc:
            for o in list(velha.objects): bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.scenes.remove(velha)
        with bpy.context.temp_override(window=win, scene=sc, view_layer=sc.view_layers[0]):
            exec(open(B + "gerar_carreteis.py", encoding="utf-8").read(), {"__name__": "gerar"})
        sc.view_layers[0].update()
        log("gerado")
        vl = win.view_layer
        os.makedirs(OUT, exist_ok=True)
        for nome in ["carretel_latinha", "carretel_pet", "carretel_lata"]:
            o = bpy.data.objects[nome]; loc = o.location.copy(); o.location = (0, 0, 0)
            for x in sc.objects: x.select_set(False)
            o.select_set(True); vl.objects.active = o
            with bpy.context.temp_override(window=win, scene=sc, view_layer=vl, active_object=o, object=o, selected_objects=[o]):
                bpy.ops.export_scene.gltf(filepath=OUT + nome + ".glb", use_selection=True, export_format='GLB', export_apply=True, export_yup=True)
            o.location = loc
            log(f"{nome}: {os.path.getsize(OUT + nome + '.glb')} bytes, {len(o.data.polygons)} faces")
        ns = {}
        exec(open(B + "fotos.py", encoding="utf-8").read(), ns)
        ns["foto"]((0.62, -0.45, 0.30), (0, 0, 0), B + "foto_34.png")
        ns["foto"]((-0.62, 0.40, 0.20), (0, 0, 0), B + "foto_tras.png")
        ns["foto"]((0.0, -0.55, 0.05), (0, 0, 0), B + "foto_lado.png")
        bpy.ops.wm.save_as_mainfile(filepath=BLEND)
        # vista: câmera da área 3D enquadrando os três
        for area in win.screen.areas:
            if area.type == 'VIEW_3D':
                with bpy.context.temp_override(window=win, area=area, region=[r for r in area.regions if r.type == 'WINDOW'][0]):
                    for o in sc.objects: o.select_set(o.type == 'MESH')
                    bpy.ops.view3d.view_selected()
                area.spaces[0].shading.type = 'MATERIAL'
        log("PRONTO")
    except Exception as e:
        import traceback; log("ERRO " + traceback.format_exc())
    return None

bpy.app.timers.register(passo, first_interval=2.0)
