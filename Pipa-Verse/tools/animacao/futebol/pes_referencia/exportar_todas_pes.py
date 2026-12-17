# Exporta as 112 Actions PES_*_APROVADA (avatar original "Genies") para a pasta de ESPERA (não é Assets):
#   tools/animacao/export_unity/futebol_pes/pose_pes_<pasta>[__<ID>].json  (formato de PoseCalculadaGenies.cs)
#   meta_pes_<...>.json (clipe, fps, quadros, contatos, fases, bola de referência) + indice_futebol_pes.json
import bpy, os, json, re
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\pes_referencia\exportar_pose_json_pes.py", encoding="utf-8").read())
RAIZ = r"C:\tools\pes\referencia_animacoes"
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\export_unity\futebol_pes"; os.makedirs(SAI, exist_ok=True)
G = bpy.data.objects["Genies"]; G.hide_set(False)
for pb in G.pose.bones: pb.rotation_mode = 'QUATERNION'
todas = sorted([d for d in os.listdir(RAIZ) if re.match(r"^\d\d[a-z]?_", d)], key=lambda d: (int(d[:2]), d[2] if d[2] != "_" else ""))
indice = []
for p in todas:
    its = [(p, os.path.join(RAIZ, p), None)]
    vd = os.path.join(RAIZ, p, "variantes")
    if os.path.isdir(vd): its += [(p + "__" + v, os.path.join(vd, v), v) for v in sorted(os.listdir(vd)) if os.path.isfile(os.path.join(vd, v, "ref.json"))]
    for chave, dj, vid in its:
        ref = json.load(open(os.path.join(dj, "ref.json"), encoding="utf-8"))
        acao = "PES_" + chave + "_APROVADA"; base = "pes_" + chave
        d = exportar(acao, G, os.path.join(SAI, "pose_" + base + ".json"))
        nome_obj = "PES_" + chave.split("_")[0] + ("_" + vid if vid else "")
        bola = bpy.data.objects.get(nome_obj + "_bola"); bola_d = None
        if bola is not None:
            l = bola.location; c = next(c for c in ref["contatos"] if c["quadro"] is not None)
            bola_d = {"quadro": c["quadro"], "parte": c["parte"], "centro": [round(-l.x, 4), round(l.z, 4), round(-l.y, 4)], "raio_m": 0.11,
                      "espaco": "armature do avatar (mesmo do 'quadril' do pose), eixos do Unity"}
        meta = {"pose": "pose_" + base, "acao": acao, "pasta": p, "variante": vid, "principal": vid is None, "animacao": ref.get("animacao"),
                "clipe_id": ref.get("clipe_id"), "fps": ref.get("fps", 30), "quadros": d["quadros"],
                "contatos": [{"quadro": c.get("quadro"), "parte": c.get("parte"), "vel_parte_rel_quadril_m_s": c.get("vel_parte_rel_quadril_m_s"),
                              "janela": c.get("janela"), "origem": c.get("origem")} for c in ref.get("contatos", [])],
                "fases": ref.get("fases", []), "eventos": ref.get("eventos", []), "bola_referencia": bola_d,
                "fonte": "PES 2013 (referência medida), aprovada pelo Eduardo no Blender em 15/10/2026 (futebol_pes_aprovada_2026-10-15.blend)"}
        json.dump(meta, open(os.path.join(SAI, "meta_" + base + ".json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        indice.append({"pose": "pose_" + base, "meta": "meta_" + base, "pasta": p, "variante": vid, "animacao": ref.get("animacao"),
                       "clipe_id": ref.get("clipe_id"), "quadros": d["quadros"], "tem_bola": bola_d is not None})
json.dump({"total": len(indice), "pasta_destino_unity": "Assets/PipaVerse/Resources/FutebolPES/", "itens": indice},
          open(os.path.join(SAI, "indice_futebol_pes.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
G.hide_set(True)
print("exportadas:", len(indice), "→", SAI)
