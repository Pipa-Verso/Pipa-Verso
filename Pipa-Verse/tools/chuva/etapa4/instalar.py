# Chuva etapa 4 — INSTALAR (só com o "pode" do coordenador/Eduardo). Fora do Play (instalar.sh confere antes).
# 1) backup datado dos 3 arquivos que mudam; 2) edições POR ÂNCORA sobre o arquivo ATUAL do Assets (não copia o arquivo inteiro);
# 3) copia os arquivos NOVOS (scripts da pasta Scripts/GTA4/Chuva e os Resources exportados do Blender). Nada na cena.
import os, shutil, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ancoras
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
E = os.path.dirname(os.path.abspath(__file__)); ESP = os.path.join(E, "Assets", "PipaVerse")
BK = os.path.join(E, "backup", "instalacao_" + time.strftime("%Y%m%d_%H%M%S")); os.makedirs(BK)
NOVOS = ["Scripts/GTA4/Chuva/" + f for f in ("ChuvaPopulacao.cs", "AbrigosChuva.cs", "ChuvaNoNpc.cs", "ChuvaPedestres.cs", "ChuvaTransito.cs", "ChuvaAnimais.cs")] + \
        ["Resources/pose_chuva_andar_guarda_chuva.json", "Resources/pose_chuva_parado_guarda_chuva.json", "Resources/pose_chuva_gola.json",
         "Resources/Chuva/objeto_andar_guarda_chuva.json", "Resources/Chuva/objeto_parado_guarda_chuva.json", "Resources/Chuva/GuardaChuva.glb"]
# tudo checado ANTES de gravar qualquer coisa
novos_textos = {}
for rel, ed in ancoras.EDICOES.items():
    t = open(os.path.join(A, rel), encoding="utf-8-sig").read()
    novos_textos[rel] = ancoras.aplicar(t, ed, rel)
for rel in NOVOS:
    if os.path.exists(os.path.join(A, rel)) and rel.endswith(".cs"):
        if open(os.path.join(A, rel), "rb").read() != open(os.path.join(ESP, rel), "rb").read(): print("aviso: já existe e é diferente (será trocado):", rel)
for rel, (t, rel_) in novos_textos.items():
    shutil.copy2(os.path.join(A, rel), os.path.join(BK, os.path.basename(rel)))
    open(os.path.join(A, rel), "w", encoding="utf-8").write(t); print("editado", rel, "|", "; ".join(rel_))
for rel in NOVOS:
    d = os.path.join(A, rel); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(ESP, rel), d); print("copiado", rel)
print("backup:", BK)
