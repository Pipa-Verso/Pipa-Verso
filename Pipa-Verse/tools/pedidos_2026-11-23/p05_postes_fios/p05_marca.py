# P05 (24/11 21:05) — ALTERNATIVA SEM GERAR: acerta a marca Gerado/Cidade/geracao.json para a fonte de agora (como o P02 fez em 23/11 18:05,
# "marca acertada"), SÓ se provar pelo disco que a única mudança da fonte desde a geração é a do P05, já aplicada nos setores:
#   (a) a fonte ANTES do P05 (antes/ReeloCity_fonte_20261124_1817.unity) tem o tamanho e a data da marca (= é a fonte gerada);
#   (b) conferir_fonte.py: 126 postes e 158 cabos da fonte = setores, 0 diferenças.
# Com a trava na mão e o Unity FECHADO. Grava cópia da marca em antes/. Uso: python p05_marca.py [aplicar]
import json, os, sys, shutil, subprocess, datetime
def ticks(p): return os.stat(p).st_mtime_ns // 100 + 621355968000000000   # = FileInfo.LastWriteTimeUtc.Ticks
R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"; M = R + "Gerado/Cidade/geracao.json"; F = R + "Cenas/ReeloCity.unity"
ANTES = sys.argv[2] if len(sys.argv) > 2 else "antes/ReeloCity_fonte_20261124_1817.unity"   # 2º argumento: cópia da fonte de ANTES da gravação
g = json.load(open(M, encoding="utf-8"))
ta = ticks(ANTES); ok_a = os.path.getsize(ANTES) == g["fonteBytes"] and ta == g["fonteData"]
print(f"(a) fonte antes do P05: {os.path.getsize(ANTES)} bytes / marca {g['fonteBytes']}; data {ta} / {g['fonteData']} -> {'IGUAL' if ok_a else 'DIFERENTE'}")
r = subprocess.run([sys.executable, "conferir_fonte.py"], capture_output=True, text=True, encoding="utf-8"); print("(b)", r.stdout.strip())
c = json.load(open("conferir_fonte.json")); ok_b = not c["postes_acima_1cm"] and not c["faltando"] and not c["cabos_diferentes"] and c["cabos_mesma_malha"] == c["cabos"]
if not (ok_a and ok_b): print("NÃO acerto a marca: precisa gerar (p05_gerar.sh)"); sys.exit(2)
st = os.stat(F); novo_t = st.st_mtime_ns // 100 + 621355968000000000   # LastWriteTimeUtc.Ticks (exato, em 100 ns)
print(f"marca nova: fonteBytes {st.st_size}, fonteData {novo_t}")
if len(sys.argv) > 1 and sys.argv[1] == "aplicar":
    if os.path.isdir("D:/Pipa Verse/Pipa-Verse/tools/.trava_unity") is False: print("sem trava: não gravo"); sys.exit(3)
    shutil.copy2(M, "antes/geracao_antes_marca_P05.json")
    g["fonteBytes"] = st.st_size; g["fonteData"] = novo_t
    g["resumo"] += f" | 24/11 P05: postes/cabos/7 luzes (fonte 18:18 e 18:42 + setores, conferir_fonte 0 diferenças); marca acertada {datetime.datetime.now():%d/%m %H:%M}"
    json.dump(g, open(M, "w", encoding="utf-8"), indent=4, ensure_ascii=False); print("marca gravada")
