# Exporta as 6 animações do motorista de um carro sem marca para o Unity (Resources/Motorista/pose_<clipe>_<carro>.json,
# mesmo formato lido por PoseCalculadaGenies: 52 ossos = corpo + dedos) e converte as curvas das peças
# ({"Pedal_Acel": [[x, y], ...]}) para o formato do MotoristaVeiculo ({acel, freio, embr, alav_x, alav_y}).
import bpy, json, os
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Chevette"); c = CARRO.lower()
D = r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot"
R = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Motorista"
g = {"__name__": "__lib__", "bpy": bpy}
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\exportar_pose_json_skate.py", encoding="utf-8").read(), g)
g["OSSOS"][:] = [n for n in g["OSSOS"] if "Twist" not in n]          # mesmos 52 ossos das poses aprovadas
G = bpy.data.objects["Genies"]
mudas = [t for t in G.animation_data.nla_tracks]
for t in mudas: t.mute = True
for clipe in ("dirigir", "frear", "pe_acel_freio", "marcha_1_2", "marcha_2_3", "marcha_3_4"):
    nome = f"{clipe}_{c}"
    d = g["exportar"](nome, G, os.path.join(R, f"pose_{nome}.json"))
    cur = json.load(open(os.path.join(D, f"pecas_{nome}.json")))
    un = {"acel": [p[0] for p in cur["Pedal_Acel"]], "freio": [p[0] for p in cur["Pedal_Freio"]], "embr": [p[0] for p in cur["Pedal_Embr"]],
          "alav_x": [p[0] for p in cur["Alavanca"]], "alav_y": [p[1] for p in cur["Alavanca"]]}
    json.dump(un, open(os.path.join(R, f"pecas_{nome}.json"), "w"))
    print(nome, d["quadros"], "quadros,", len(d["ossos"]), "ossos")
G.animation_data.action = None
for t in mudas: t.mute = False
