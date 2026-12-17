from pathlib import Path
import json
for name in ['tools/revisao_blender.py','tools/revisao_escadas.py']:
 p=Path(name);s=p.read_text(encoding='utf-8-sig').replace('tri.extend(reversed(t.vertices))','tri.extend(t.vertices)').replace('for i in reversed(tri.vertices)','for i in tri.vertices');p.write_text(s,encoding='utf-8')
p=Path('PipaVerse-Unity63/Assets/PipaVerse/Cenario/RevisaoBlender/escadas_blender.json');d=json.loads(p.read_text())
for m in d['malhas']:
 t=m['triangulos']
 for i in range(0,len(t),3):t[i],t[i+2]=t[i+2],t[i]
p.write_text(json.dumps(d))
