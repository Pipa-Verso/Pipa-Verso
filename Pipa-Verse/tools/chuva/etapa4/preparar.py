# Chuva etapa 4: gera o ESPELHO (tools/chuva/etapa4/Assets/PipaVerse/...) para compilar fora do Unity e o BACKUP dos arquivos que
# serão alterados. Os arquivos alterados do espelho = arquivo ATUAL do Assets + edições por âncora (ancoras.py).
import os, shutil, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ancoras
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
E = os.path.dirname(os.path.abspath(__file__)); ESP = os.path.join(E, "Assets", "PipaVerse"); BK = os.path.join(E, "backup", time.strftime("%Y%m%d_%H%M"))
os.makedirs(BK, exist_ok=True)
for rel, ed in ancoras.EDICOES.items():
    src = os.path.join(A, rel); t = open(src, encoding="utf-8-sig").read()
    shutil.copy2(src, os.path.join(BK, os.path.basename(rel)))
    novo, rel_ = ancoras.aplicar(t, ed, rel)
    dst = os.path.join(ESP, rel); os.makedirs(os.path.dirname(dst), exist_ok=True)
    open(dst, "w", encoding="utf-8").write(novo)
    print(rel, "|", "; ".join(rel_))
# animações e guarda-chuva exportados do Blender
X = os.path.join(E, "export"); R = os.path.join(ESP, "Resources"); os.makedirs(os.path.join(R, "Chuva"), exist_ok=True)
for f in ("pose_chuva_andar_guarda_chuva.json", "pose_chuva_parado_guarda_chuva.json", "pose_chuva_gola.json"): shutil.copy2(os.path.join(X, f), os.path.join(R, f))
for f in ("objeto_andar_guarda_chuva.json", "objeto_parado_guarda_chuva.json", "GuardaChuva.glb"): shutil.copy2(os.path.join(X, f), os.path.join(R, "Chuva", f))
print("backup em", BK)
