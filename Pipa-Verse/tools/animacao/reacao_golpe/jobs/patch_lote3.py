# Acrescenta ao reacao.py os modos do LOTE 3 (16/10/2026) e o braço com alvo no mundo.
import shutil
D = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/"
p = D + "reacao.py"
shutil.copy(p, D + "reacao_antes_lote3_2026-10-16.py")
s = open(p, encoding="utf-8").read()
def R(a, b):
    global s
    assert s.count(a) == 1, (s.count(a), a[:80]); s = s.replace(a, b)

R('''        else:
            alvo = sh + F * r.x + fora_de(l) * r.y + U * r.z; polo = sh + F * q.x + fora_de(l) * q.y + U * q.z''',
'''        elif s["rel"] == "mundo":                      # alvo fixo no mundo (frente, lado p/ fora, altura absoluta); polo rel. ombro
            alvo = O + F * r.x + fora_de(l) * r.y; alvo = Vector((alvo.x, alvo.y, O.z + r.z)); polo = sh + F * q.x + fora_de(l) * q.y + U * q.z
        else:
            alvo = sh + F * r.x + fora_de(l) * r.y + U * r.z; polo = sh + F * q.x + fora_de(l) * q.y + U * q.z''')

NOVO = open(D + "jobs/modos_lote3.txt", encoding="utf-8").read()
alvo = '''elif REACAO in ("bloq_frente", "bloq_esq", "bloq_dir"):'''
R(alvo, NOVO + alvo)
open(p, "w", encoding="utf-8").write(s)
print("ok")
