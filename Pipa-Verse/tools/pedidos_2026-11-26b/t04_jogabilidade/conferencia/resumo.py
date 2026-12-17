import json, sys
d=json.load(open(sys.argv[1],encoding='utf-8'))
print(d['carretel'], 'folga', d['folga'])
for c in d['casos']:
    if 'erro' in c: print(c['caso'], c['erro'][-500:]); continue
    print(f"{c['caso']:24s} cam{c['pitch_cam']:5.1f} cot {c['cotoveloD']:5.1f}/{c['cotoveloE']:5.1f} alc {c['alcanceD']}/{c['alcanceE']} punhoD {c['punhoD']:5.1f}/{c['punho_latD']:5.1f} punhoE {c['punhoE']:5.1f}/{c['punho_latE']:5.1f} torAcr {c['torcao_acrescidaD']:5.1f}/{c['torcao_acrescidaE']:5.1f} torClip {c['torcao_clipeD']}/{c['torcao_clipeE']} carE {c['maoE_carretel_dentro']}/{c['maoE_carretel_mm']} carD {c['bracoD_carretel_dentro']}/{c['bracoD_carretel_mm']} anteE {c['anteE_carretel_dentro']} tronco {c['tronco_dentroD']}/{c['tronco_dentroE']} folgaMin {c.get('folga_min_mm')}/{c.get('contato_na_folga_min_mm')} fora {c['fora_bracos']}")
