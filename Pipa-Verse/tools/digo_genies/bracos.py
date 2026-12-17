# 11/11/2026 — juntas do braço do Digo no centro da pele (Eduardo: "corrija isso sim").
# Na forma 'Digo' (corpo Forte + campo do Digo) a pele do braço inteiro fica ~4,3 cm para fora das juntas do esqueleto do
# Genies (ombro +4,6, cotovelo +4,2, punho +4,3 cm, medido pelo centro do anel de pele em volta de cada junta, Base x Digo):
# o punho dobrava dentro do antebraço e o cotovelo antes da dobra da pele. Aqui as JUNTAS vão para a pele (a pele, as roupas
# e as mãos aprovadas não mudam): ombro (ArmTwist1), cotovelo (ForeArmTwist1), punho (HandBind) pelo anel de pele; os twists
# no meio de cada segmento por interpolação; dedos com o mesmo deslocamento do punho usado nas mãos aprovadas (T), assim cada
# dedo fica exatamente na junta da pele que maos.juntas_no_anel achou. Ossos só transladam (a orientação fica a mesma, então a
# rotação das bindposes do catálogo vale). No Unity: unity/juntas_bracos.json -> digo2_montar.cs (bindposes + esqueleto).
import bpy, json, numpy as np

ESQ = 'Esq_Digo_genies'
OMBRO = np.array([0.0463, 0.0003, 0.0012])     # anel da pele no ombro (lado E), Digo - Base
COTOVELO = np.array([0.0415, 0.0049, -0.0014])
PUNHO_T = np.array([0.0426, -0.0046, 0.0087])  # o mesmo T de maos.py (dedos e punho)
V14 = r"D:/Pipa Verse/Pipa-Verse/Avatar/Digo_Genies_v14_conjuntos_bones_2026-10-30.blend"
SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies/unity/juntas_bracos.json"


def deslocamentos(arm, lado):
    sg = 1 if lado == 'Left' else -1
    m = lambda v: v * np.array([sg, 1, 1])
    bo = arm.data.bones
    d = {}
    seg_braco = [f'{lado}ArmTwist1Bind', f'{lado}ArmTwist2Bind', f'{lado}ArmTwist3Bind']
    seg_ante = [f'{lado}ForeArmTwist1Bind', f'{lado}ForeArmTwist2Bind', f'{lado}ForeArmTwist3Bind']
    S = np.array(bo[seg_braco[0]].head_local); E = np.array(bo[seg_ante[0]].head_local); W = np.array(bo[f'{lado}HandBind'].head_local)
    for n in seg_braco:
        t = np.clip((np.array(bo[n].head_local) - S) @ (E - S) / np.dot(E - S, E - S), 0, 1)
        d[n] = m(OMBRO * (1 - t) + COTOVELO * t)
    for n in seg_ante:
        t = np.clip((np.array(bo[n].head_local) - E) @ (W - E) / np.dot(W - E, W - E), 0, 1)
        d[n] = m(COTOVELO * (1 - t) + PUNHO_T * t)
    for b in bo:
        if b.name.startswith(lado + 'Hand'): d[b.name] = m(PUNHO_T)
    return d


def aplicar():
    arm = bpy.data.objects[ESQ]
    d = {}
    for lado in ('Left', 'Right'): d.update(deslocamentos(arm, lado))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    for n, v in d.items():
        b = arm.data.edit_bones[n]; b.head = b.head + __import__('mathutils').Vector(v); b.tail = b.tail + __import__('mathutils').Vector(v)
    bpy.ops.object.mode_set(mode='OBJECT')
    return {k: np.round(v, 4).tolist() for k, v in d.items()}


def exportar_json():
    """antes = juntas do catálogo (Genies, as do v14); depois = as deste arquivo; espaço do Unity (b2u)."""
    with bpy.data.libraries.load(V14) as (src, dst): dst.armatures = [ESQ]
    old = dst.armatures[0]; new = bpy.data.objects[ESQ].data
    b2u = lambda v: [-v[0], v[2], -v[1]]
    out = {}
    for b in new.bones:
        o = old.bones[b.name].head_local; n = b.head_local
        if (n - o).length > 1e-5: out[b.name] = dict(antes=b2u(o), depois=b2u(n), delta=[round(x, 6) for x in b2u(n - o)])
    bpy.data.armatures.remove(old)
    json.dump(out, open(SAIDA, 'w'), indent=1)
    return len(out)
