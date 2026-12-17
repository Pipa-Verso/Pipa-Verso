import bpy, pathlib, shutil
root=pathlib.Path.cwd(); assets=root/'PipaVerse-Unity63/Assets/PipaVerse'; source=(assets/'Editor/blender/gerar_assets_revisao.py').read_text(encoding='utf-8-sig')
ns={'__file__':str(assets/'Editor/blender/gerar_assets_revisao.py')}
exec(source[:source.index('\nclear_scene()\ncreate_plants()')],ns)
ns['ROOT']=str(assets/'Cenario/RevisaoBlender');old_export=ns['export_fbx']
def export(obj,path):
 backup=root/'Backups/Revisao-2026-09-27-Codex/Resources'/pathlib.Path(path).name
 if pathlib.Path(path).exists() and not backup.exists():shutil.copy2(path,backup)
 # FBX export already maps Blender Z-up to Unity Y-up; manual swapping doubled the conversion.
 old_export(obj,path)
 bpy.ops.wm.save_as_mainfile(filepath=str(assets/'Cenario/RevisaoBlender'/ (pathlib.Path(path).stem+'.blend')))
ns['export_fbx']=export
ns['clear_scene']();ns['create_plants']()
print('PLANTAS_EXPORTADAS_EIXOS_CORRETOS')



