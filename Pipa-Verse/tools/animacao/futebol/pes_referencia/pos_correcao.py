# Depois da correção de proporção: para cada item que MUDOU (correcao_proporcao.json → "mudou": true) refaz a bola de referência,
# reexporta pose + meta para a pasta de espera e atualiza o índice. Uso pela fila: exec(open(este).read())
import bpy, os, json
PR = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\pes_referencia"
res = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos_pes\correcao_proporcao.json", encoding="utf-8"))
MUDOU = [k for k, v in res.items() if v.get("mudou")]
src = open(os.path.join(PR, "carregar_pes.py"), encoding="utf-8").read(); exec(src[:src.index("todas = pastas_disco()")])
RAIZ = r"C:\tools\pes\referencia_animacoes"
bolas = {}
for k in MUDOU:
    p = k.split("__")[0]; vid = k.split("__")[1] if "__" in k else None
    dj = os.path.join(RAIZ, p, "variantes", vid) if vid else os.path.join(RAIZ, p)
    ref = json.load(open(os.path.join(dj, "ref.json"), encoding="utf-8"))
    arm = bpy.data.objects["PES_" + k.split("_")[0] + ("_" + vid if vid else "")]
    bolas[k] = bola(arm, arm.name[4:], ref)
exec(open(os.path.join(PR, "exportar_pose_json_pes.py"), encoding="utf-8").read())
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\export_unity\futebol_pes"
G = bpy.data.objects["Genies"]; G.hide_set(False)
for k in MUDOU:
    d = exportar(f"PES_{k}_APROVADA", G, os.path.join(SAI, f"pose_pes_{k}.json"))
    mp = os.path.join(SAI, f"meta_pes_{k}.json"); meta = json.load(open(mp, encoding="utf-8"))
    nome_obj = "PES_" + k.split("_")[0] + ("_" + k.split("__")[1] if "__" in k else "")
    b = bpy.data.objects.get(nome_obj + "_bola")
    if b is not None and meta.get("bola_referencia"):
        l = b.location; meta["bola_referencia"]["centro"] = [round(-l.x, 4), round(l.z, 4), round(-l.y, 4)]
    r = res[k]
    meta["correcao_proporcao_2026_10_15"] = {"chao": "Hips só na vertical (pé de apoio a 2 mm, nada abaixo do chão)",
                                            "hips_ajuste_cm": r.get("hips_ajuste_cm"), "giro_por_junta_graus": r.get("giro_por_junta"),
                                            "colisao_resolvida": r.get("colisao_resolvida")}
    json.dump(meta, open(mp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
G.hide_set(True)
G.animation_data.action = None
print("reexportadas:", len(MUDOU)); print("bolas:", {k: v for k, v in bolas.items() if v})
