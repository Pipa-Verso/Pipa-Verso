import os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = open('gerar_hall.py', encoding='utf-8').read()
i = t.index('# ------------------------------------------------------------------ fotografias das equipes (imagens geradas)')
j = t.index('# ======================================================================= referência')
funcs = t[i:j]
t = t[:i] + ('# fotografias e placas: geradas fora do Blender por imagens_hall.py (o Python do Blender não tem PIL)\n'
             'def foto_equipe(arq, *a): return os.path.join(TEXDIR, arq)\n'
             'def placa_img(arq, *a): return os.path.join(TEXDIR, arq)\n\n\n') + t[j:]
t = t.replace('            l = bpy.data.objects.new(f"{nome}_laco{i}", None)\n            bml', '            bml')
open('gerar_hall.py', 'w', encoding='utf-8').write(t)
cab = ('"""Gera as fotografias das equipes e as placas do Hall da Fama (Python normal, antes do gerar_hall.py)."""\n'
       'import os, random\n'
       'TEXDIR = r"D:\\Pipa Verse\\Pipa-Verse\\cenarios\\hall\\texturas"\n'
       'os.makedirs(TEXDIR, exist_ok=True)\nrandom.seed(11)\n\n\n')
fim = '''
campeoes = [("Os Ventania", 1998, (0.9, 0.2, 0.2)), ("Linha Fina da Vila", 2003, (0.95, 0.8, 0.15)), ("Céu de Lata", 2007, (0.2, 0.5, 0.9)),
            ("Rabiola Brava", 2011, (0.3, 0.75, 0.35)), ("Linha de Frente", 2019, (0.12, 0.12, 0.15)), ("Linha de Frente", 2021, (0.12, 0.12, 0.15)),
            ("Linha de Frente", 2023, (0.12, 0.12, 0.15))]
for i, (nome, ano, cor) in enumerate(campeoes):
    foto_equipe(f"foto_{i}.png", ano, tuple(int(c * 255) for c in cor), random.randint(4, 6), i + 3)
    placa_img(f"placa_{i}.png", [nome, f"Campeão do Grande Rélo · {ano}"])
placa_img("placa_reservada.png", ["Próximo campeão", "Grande Rélo de Reelo City"], (70, 50, 20))
print("imagens ok", sorted(os.listdir(TEXDIR)))
'''
open('imagens_hall.py', 'w', encoding='utf-8').write(cab + funcs + fim)
print('separado')
