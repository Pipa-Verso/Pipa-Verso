from pathlib import Path
p=Path('tools/revisao_blender.py');s=p.read_text(encoding='utf-8-sig');a=s.index('# Re-export');b=s.index('bpy.ops.wm.read_factory_settings(use_empty=True)');end=s.index('# Seated barber cloth')
Path('tools/revisao_escadas.py').write_text(s[:a]+s[b:end],encoding='utf-8')
p=Path('PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogador.cs');s=p.read_text(encoding='utf-8-sig');s=s.replace('if (escada == null || poseFixa != null || escalada != null || !grounded) SairDaEscada(dt);','if (escada == null || poseFixa != null || escalada != null || !grounded || kite != AcaoPipa.Nenhuma) SairDaEscada(dt);');p.write_text(s,encoding='utf-8')
