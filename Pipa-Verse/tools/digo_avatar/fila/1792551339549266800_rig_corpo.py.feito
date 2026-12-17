# Passo E (20/10/2026): prende o Digo novo (pele, olhos, boca) no esqueleto do Digo (Digo_novo_rig, 56 ossos),
# para tocar as 14 animações aprovadas. Pesos = os do próprio Genies, osso a osso para o osso equivalente do Digo.
import bpy, re
rig = bpy.data.objects['Digo_novo_rig']
CAB = {'FaceBind', 'JawBind', 'MouthBind', 'MouthInnerBind', 'NoseBind', 'LeftEyeBind', 'RightEyeBind', 'LeftEyeSocketBind',
       'RightEyeSocketBind', 'LeftBrowBind', 'RightBrowBind'}


def alvo(n):
    if n in CAB: return 'Head'
    m = re.match(r'(Left|Right)(ArmTwist|ForeArmTwist|UpLegTwist|LegTwist)\dBind', n)
    if m: return m.group(1) + {'ArmTwist': 'ArmTwist', 'ForeArmTwist': 'ForeArm', 'UpLegTwist': 'UpLeg', 'LegTwist': 'Leg'}[m.group(2)]
    return n[:-4] if n.endswith('Bind') else n


ossos = {b.name for b in rig.data.bones}
for nome in ['D_corpo', 'D_rosto', 'D_olhoE', 'D_olhoD', 'D_dentes', 'D_gengiva', 'D_lingua', 'D_cilios']:
    ob = bpy.data.objects[nome]; me = ob.data
    velhos = [g.name for g in ob.vertex_groups]
    pesos = {}
    for v in me.vertices:
        for g in v.groups:
            a = alvo(velhos[g.group])
            assert a in ossos, (nome, velhos[g.group], a)
            pesos.setdefault(a, {}); pesos[a][v.index] = pesos[a].get(v.index, 0) + g.weight
    ob.vertex_groups.clear()
    for a, d in pesos.items():
        vg = ob.vertex_groups.new(name=a)
        for i, w in d.items(): vg.add([i], w, 'REPLACE')
    ob.parent = rig; ob.matrix_parent_inverse = rig.matrix_world.inverted()
    for md in list(ob.modifiers):
        if md.type == 'ARMATURE': ob.modifiers.remove(md)
    md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = rig
    print(nome, 'grupos', sorted(pesos.keys())[:6], '...', len(pesos))
rig.hide_set(False)
print('ok')
