# -*- coding: utf-8 -*-
"""P04 (25/11): ajusta a vaga_sola.sh (em arquivo, porque o heredoc engole barras invertidas):
1) dublê do ensaio: linhas do Digo (sem PesNoChaoNpc antes; com, no depois do caso feliz) e tornozelo fora no antes / dentro no depois do feliz;
2) teto do item: desfaz TAMBÉM o tornozelo e o Digo (não só a SOLA) se estiverem aplicados."""
import os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "vaga_sola.sh"); s = open(p, encoding="utf-8").read()
a = '        for i in range(30): fo.write(f"{i*0.1:.2f};{n};pipa_parado;{b+sobe+random.uniform(-0.002,0.002):.4f};pedra;6.000;0.079;1;0.0\\n")\n'
assert s.count(a) == 1, ("dublê", s.count(a))
s = s.replace(a, a + '    for i in range(30): fo.write(f"{i*0.1:.2f};Digo;idle_peso;{(0.000 if sobe else 0.016)+random.uniform(-0.002,0.002):.4f};pedra;6.000;0.079;{1 if sobe else 0};0.0\\n")\n')
a = '    echo "BIOMECÂNICA (ensaio): humanos 6, com junta fora da LEI 0 | tornozelo -3…12°" > "$M/censo_v5g_$1_campao.txt"; return 0; }'
assert s.count(a) == 1, ("biomec", s.count(a))
s = s.replace(a, '    if [ "$1" = sola_depois ] && [ "$C" = feliz ]; then echo "BIOMECÂNICA (ensaio): humanos 6, com junta fora da LEI 0 | tornozelo -3…19°" > "$M/censo_v5g_$1_campao.txt"\n'
                 '    else echo "BIOMECÂNICA (ensaio): humanos 6, com junta fora da LEI 4 | tornozelo -3…45°" > "$M/censo_v5g_$1_campao.txt"; fi; return 0; }')
a = '{ [ "$dir" = patchsola ] && desfazer_sola || desfazer "$dir"; }; break; }'
n = s.count(a); assert n >= 1, ("teto", n)
s = s.replace(a, '{ if [ "$dir" = patchsola ]; then desfazer_sola; desfazer_um tz; desfazer_um digo; else desfazer "$dir"; fi; }; break; }')
# no teto o marcador da SOLA pode não existir e os outros sim: desfaz tz/digo mesmo assim
a = '      [ -e "$M/v5g_aplicado_$dir" ] && [ ! -e "$M/v5g_desfeito_$dir" ] && ! grep -qx "$nome" "$M/v5g_ficou" 2>/dev/null && '
if s.count(a): s = s.replace(a, '      [ "$dir" = patchsola ] && { desfazer_um tz; desfazer_um digo; }; [ -e "$M/v5g_aplicado_$dir" ] && [ ! -e "$M/v5g_desfeito_$dir" ] && ! grep -qx "$nome" "$M/v5g_ficou" 2>/dev/null && ')
open(p, "w", encoding="utf-8").write(s); print("vaga_sola.sh ajustada")
