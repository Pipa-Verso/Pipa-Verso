# P05_VILA_ISOLADOR: acerta a marca Gerado/Cidade/geracao.json SÓ se (a) a fonte de antes da rodada = marca e (b) os 126 postes iguais
# (conferir_fonte.json) e os cabos desta rodada com a mesma malha na fonte e no setor (iso_fonte_setor.txt). Uso: python iso_marca.py <cópia de antes>
import json, os, sys, shutil, datetime
M = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/geracao.json"; F = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
tk = lambda p: os.stat(p).st_mtime_ns // 100 + 621355968000000000
g = json.load(open(M, encoding="utf-8")); A = sys.argv[1]
ok_a = os.path.getsize(A) == g["fonteBytes"] and tk(A) == g["fonteData"]
c = json.load(open("conferir_fonte.json")); ok_b = not c["postes_acima_1cm"] and not c["faltando"]
ok_c = "diferentes: []" in open("medidas/iso_fonte_setor.txt", encoding="utf-8").read()
print(f"(a) fonte de antes = marca: {ok_a} | (b) postes iguais: {ok_b} | (c) cabos da rodada fonte = setor: {ok_c}")
if not (ok_a and ok_b and ok_c): print("NÃO acerto a marca"); sys.exit(2)
if not os.path.isdir("D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"): print("sem trava: não gravo"); sys.exit(3)
shutil.copy2(M, "antes/geracao_antes_marca_ISO.json"); st = os.stat(F)
g["fonteBytes"] = st.st_size; g["fonteData"] = tk(F)
g["resumo"] += f" | {datetime.datetime.now():%d/%m %H:%M} P05_VILA_ISOLADOR: pontas da rede da Vila do tronco para a cruzeta (fonte + setores); marca acertada"
json.dump(g, open(M, "w", encoding="utf-8"), indent=4, ensure_ascii=False); print("marca gravada", g["fonteBytes"], g["fonteData"])
