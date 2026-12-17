"""Capa sentada em Blender Z-up; a importação FBX conserva a transformação do modelo."""
import bpy, math, pathlib

root = pathlib.Path(__file__).resolve().parents[1]
assets = root / 'PipaVerse-Unity63/Assets/PipaVerse'
bpy.ops.wm.read_factory_settings(use_empty=True)
profile = [(0.53,.09,.08,0),(.46,.24,.16,.015),(.32,.31,.23,.035),
           (.12,.34,.34,.12),(-.03,.38,.46,.22),(-.24,.40,.49,.25),(-.48,.42,.47,.24)]
verts, faces, uv = [], [], []
segments = 64
rings = []
for k in range(len(profile)-1):
    for step in range(4):
        t=step/4
        rings.append(tuple(a+(b-a)*t for a,b in zip(profile[k],profile[k+1])))
rings.append(profile[-1])
for row,(height,rx,rz,cz) in enumerate(rings):
    t=row/(len(rings)-1)
    for i in range(segments):
        angle=math.tau*i/segments
        fold=1+.018*math.cos(angle*12+.15*math.sin(t*math.pi))*t
        # Unity x,y,z => Blender x,-z,y. Do not erase the resulting FBX root rotation.
        verts.append((rx*math.cos(angle)*fold,-(cz+rz*math.sin(angle)*fold),height))
        uv.append((i/segments,1-t))
for row in range(len(rings)-1):
    for i in range(segments):
        a=row*segments+i; b=row*segments+(i+1)%segments
        faces.append((a,a+segments,b+segments,b))
mesh=bpy.data.meshes.new('TecidoCapa'); mesh.from_pydata(verts,[],faces); mesh.update()
obj=bpy.data.objects.new('CapaBarbeiroSentado',mesh); bpy.context.collection.objects.link(obj)
bpy.context.view_layer.objects.active=obj; obj.select_set(True)
for p in mesh.polygons: p.use_smooth=True
layer=mesh.uv_layers.new(name='Tecido')
for p in mesh.polygons:
    for idx in p.loop_indices: layer.data[idx].uv=uv[mesh.loops[idx].vertex_index]
mat=bpy.data.materials.new('TecidoBarbeiro'); mat.diffuse_color=(.04,.042,.045,1); mat.use_nodes=True
mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.97
obj.data.materials.append(mat)
solid=obj.modifiers.new('Espessura tecido','SOLIDIFY'); solid.thickness=.002; solid.use_even_offset=True
bpy.ops.object.modifier_apply(modifier=solid.name)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
dest=assets/'Cenario/RevisaoBlender/toalha_barbeiro_sentado.blend'
bpy.ops.wm.save_as_mainfile(filepath=str(dest))
bpy.ops.export_scene.fbx(filepath=str(assets/'Resources/Visuals/barber_cape.fbx'),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
print('CAPA_GENIES_BLENDER_OK vertices=',len(mesh.vertices),'rings=',len(rings))
