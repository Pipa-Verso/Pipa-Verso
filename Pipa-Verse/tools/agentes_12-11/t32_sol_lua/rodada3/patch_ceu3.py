# t32 rodada3 — CeuNublado.shader: curva do disco do sol/lua para sumir AOS POUCOS durante toda a faixa 16h30–18h00 (e 04h30–06h00
# / 18h00–19h30 da lua), sem disco mais escuro que o céu.
# Medido na Fase C (rodada2 aplicada, rodada2/prova2.txt): disco do sol 225 às 12h00, 16h45 e 17h15 (vis 0,50 = ainda igual ao
# meio-dia), 167 às 17h30, 128 às 17h45 (céu 123) → some só em ~30 min do jogo (~64 s reais), começando tarde.
# Simulação fora do Unity (ACES + sRGB, céu HDR 0,2–0,3 achado pelos próprios pixels; o modelo previu 157 onde a foto deu 167):
#   hora   vis   antigo  rodada2  rodada3   (céu 131)
#   16h45  0,93   225     225      222
#   17h00  0,74   225     221      200
#   17h15  0,50   223     207      179
#   17h30  0,26   218     155      157
#   17h45  0,07   199     128      138
#   18h00  0,00   131     131      131
# Fórmula: força do disco D = 0,5 + 0,6·vis + 7,9·vis¹² (vis 1 = 9,0 como antes → o bloom continua ao meio-dia), opacidade = vis,
# e max(..., foto) para o disco nunca ficar mais escuro que o céu atrás. Lua: D = 0,35 + 1,45·vis² (vis 1 = 1,8 como antes).
# Uso: python patch_ceu3.py <arquivo>. Aceita o arquivo com a rodada2 aplicada (o que está em Assets desde a Fase C) ou o original.
import sys
p = sys.argv[1]
s = open(p, encoding="utf-8", newline="").read()
NOVO_LUA = ("                // 13/11 t32 rodada3: disco da lua some aos poucos (força 0,35+1,45·vis², opacidade vis, nunca mais escuro que o céu)\n"
            "                foto = lerp(foto, max(half3(0.85, 0.9, 1.0) * (0.35 + 1.45 * visLua * visLua), foto), saturate(luaDisco * visLua * (1.0 - cob * 0.7))) + visLua * luaHalo * 0.12 * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);")
NOVO_SOL = ("                // 13/11 t32 rodada3: disco do sol some aos poucos de 16h30 a 18h00 (força 0,5+0,6·vis+7,9·vis¹²; vis 1 = 9 como antes; nunca mais escuro que o céu)\n"
            "                foto = lerp(foto, max(half3(1.0, 0.93, 0.78) * (0.5 + 0.6 * visSol + 7.9 * pow(visSol, 12.0)), foto), saturate(solDisco * visSol * acima)) + visSol * solHalo * 0.7 * half3(1.0, 0.93, 0.78) * acima;")
VELHOS_LUA = [
    "                // 12/11 t32 rodada2: disco misturado (opacidade = vis) para a lua ir sumindo de verdade (somado, saturava)\n"
    "                foto = lerp(foto, half3(0.85, 0.9, 1.0) * 1.8 * visLua, saturate(luaDisco * visLua * (1.0 - cob * 0.7))) + visLua * luaHalo * 0.12 * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);",
    "                foto += visLua * (luaDisco * 1.8 + luaHalo * 0.12) * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);"]
VELHOS_SOL = [
    "                // 12/11 t32 rodada2: disco misturado (opacidade = vis) e força 9·vis² — com vis 0,5 o somado ×9 ficava branco igual ao meio-dia\n"
    "                foto = lerp(foto, half3(1.0, 0.93, 0.78) * 9.0 * visSol * visSol, saturate(solDisco * visSol * acima)) + visSol * solHalo * 0.7 * half3(1.0, 0.93, 0.78) * acima;",
    "                foto += visSol * (solDisco * 9.0 + solHalo * 0.7) * half3(1.0, 0.93, 0.78) * acima;"]
if NOVO_LUA in s and NOVO_SOL in s:
    print("já aplicado"); sys.exit(0)
for velhos, novo, nome in ((VELHOS_LUA, NOVO_LUA, "lua"), (VELHOS_SOL, NOVO_SOL, "sol")):
    achou = [v for v in velhos if s.count(v) == 1]
    if not achou: print(f"FALHOU: trecho da {nome} não achado (nem rodada2 nem original) — nada gravado"); sys.exit(1)
    s = s.replace(achou[0], novo)
open(p, "w", encoding="utf-8", newline="").write(s)
print("aplicado em", p)
