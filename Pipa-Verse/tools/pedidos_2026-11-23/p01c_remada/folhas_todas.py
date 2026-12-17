# P01c: monta todas as folhas antes/depois.
exec(open('folha.py', encoding='utf-8').read().split('if __name__')[0])
F = [0, 3, 6, 9, 12, 14, 20, 26, 29, 32, 35, 38]
for v in ("lado", "frente", "cima"):
    folha(f"folha_remar_{v}_a.jpg", "remar", F[:6], v); folha(f"folha_remar_{v}_b.jpg", "remar", F[6:], v)
for v in ("zfrente", "zlado", "ztras", "zbaixo"): folha(f"folha_remar_{v}.jpg", "remar", [1, 3, 26, 30, 32, 35, 39], v, esc=0.42)
for v in ("zfrente", "zlado", "ztras"): folha(f"folha_remar_juntas_{v}.jpg", "remar_juntas", [6, 26, 33, 35, 38], v, esc=0.6)
for v in ("lado", "frente", "cima"): folha(f"folha_entra_{v}.jpg", "entra", [0, 2, 4, 6, 9, 11, 13], v)
for v in ("zfrente", "zlado", "ztras", "zbaixo"): folha(f"folha_entra_{v}.jpg", "entra", [3, 4, 5, 7, 9, 13], v, esc=0.45)
for v in ("lado", "frente", "cima"): folha(f"folha_sai_{v}.jpg", "sai", [0, 2, 5, 10, 15, 20], v)
for v in ("zfrente", "zlado", "ztras", "zbaixo"): folha(f"folha_sai_{v}.jpg", "sai", [0, 1, 2], v, esc=0.7)
for v in ("zfrente", "zlado", "ztras", "zbaixo"): folha(f"folha_sai_pes_{v}.jpg", "sai_pes", [5, 12, 13, 16, 18, 20], v, esc=0.45)
import json
QM = json.load(open("q_mao.json"))
for v in ("lado", "frente", "cima"): folha(f"folha_andar_{v}.jpg", "andar", [0, 75, 150, 225, 299], v)
for v in ("zfrente", "zlado", "ztras", "zbaixo"): folha(f"folha_andar_pes_{v}.jpg", "andar", [0, 100, 200], v, esc=0.7)
for v in ("zfrente", "zlado", "zladoE", "ztras"): folha(f"folha_andar_maos_{v}.jpg", "andar_maos", QM, v, esc=0.6)
