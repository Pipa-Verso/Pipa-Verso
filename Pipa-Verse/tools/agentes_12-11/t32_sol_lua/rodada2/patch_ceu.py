# t32 rodada2 — edição MÍNIMA no CeuNublado.shader: o disco do sol/lua passa a SUMIR aos poucos de verdade.
# Antes: foto += vis × disco × 9 (sol) / × 1,8 (lua). Com o ×9 em HDR o disco satura no tonemapping: com vis 0,5 (17h15, 06h45)
# ficava IGUAL ao meio-dia (pixel 225 nas 3 fotos da Fase B) e só apagava nos últimos ~40 s reais antes das 18h.
# Depois: o disco é misturado por cima do céu (opacidade = vis) com intensidade 9·vis² — vis 1 = igual a antes (branco),
# vis 0,5 = meio transparente e mais fraco, vis 0,26 = quase sumido, 0 = some. Lua igual (1,8·vis). Halo continua × vis.
# Uso: python patch_ceu.py <arquivo>  (troca as 2 linhas; falha sem gravar se alguma não bater exatamente 1 vez)
import sys
p = sys.argv[1]
s = open(p, encoding="utf-8", newline="").read()
A_LUA = "                foto += visLua * (luaDisco * 1.8 + luaHalo * 0.12) * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);"
B_LUA = ("                // 12/11 t32 rodada2: disco misturado (opacidade = vis) para a lua ir sumindo de verdade (somado, saturava)\n"
         "                foto = lerp(foto, half3(0.85, 0.9, 1.0) * 1.8 * visLua, saturate(luaDisco * visLua * (1.0 - cob * 0.7))) + visLua * luaHalo * 0.12 * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);")
A_SOL = "                foto += visSol * (solDisco * 9.0 + solHalo * 0.7) * half3(1.0, 0.93, 0.78) * acima;"
B_SOL = ("                // 12/11 t32 rodada2: disco misturado (opacidade = vis) e força 9·vis² — com vis 0,5 o somado ×9 ficava branco igual ao meio-dia\n"
         "                foto = lerp(foto, half3(1.0, 0.93, 0.78) * 9.0 * visSol * visSol, saturate(solDisco * visSol * acima)) + visSol * solHalo * 0.7 * half3(1.0, 0.93, 0.78) * acima;")
if B_LUA in s and B_SOL in s:
    print("já aplicado"); sys.exit(0)
for a in (A_LUA, A_SOL):
    n = s.count(a)
    if n != 1: print(f"FALHOU: trecho achado {n} vezes: {a.strip()[:60]}"); sys.exit(1)
s = s.replace(A_LUA, B_LUA).replace(A_SOL, B_SOL)
open(p, 'w', encoding='utf-8', newline='').write(s)
print("aplicado em", p)
