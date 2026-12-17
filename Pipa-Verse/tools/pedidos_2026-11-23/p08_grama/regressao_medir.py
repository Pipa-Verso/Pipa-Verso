"""P08 — medidas da regressão final (pedido 8): para cada setor × hora × distância compara perfil FRACO e NORMAL.
Critérios: R−B do chão no fraco ≥ 20 (perto); |R−B fraco − R−B normal| ≤ 2; faixa do fraco ≤ normal + 3, PERTO E LONGE,
medida só no chão (de longe: campo abaixo do horizonte); cintilação (quadro e quadro 1 s depois, 12h perto) ≤ 3 níveis. Uso: python regressao_medir.py <pasta>"""
import sys, os, glob, re
from PIL import Image
EV = sys.argv[1]
def dados(im): return list(im.get_flattened_data()) if hasattr(im, 'get_flattened_data') else list(im.getdata())
# Janelas do CHÃO: perto = centro-baixo; longe = campo de grama ABAIXO do horizonte (x 50–85 %, y 62–86 %). Medido em 25/11 nas
# fotos faixa_longe: a janela antiga (y 45–90 %) pegava a linha do horizonte/névoa (salto 23,1 na linha y 333 = topo dos prédios ao
# fundo) e o rótulo "Cachorro" (y 381–393), não o chão; na janela nova o chão dá depois fraco +68 × normal +67 (faixa 6,8 × 6,1) e
# antes fraco +39 × normal +61 (faixa 8,6 × 7,6).
# 25/11 11h: o topo da janela de longe passou de y 62 % para 68 %. Medido linha a linha na regressão do Campão (7h e 12h, longe): todo o
# dif −4 estava nas linhas 442–468 (62–65,5 %), onde no perfil fraco a névoa COMEÇA por projeto (início 43,2 m; azul sobe aos poucos,
# 57 → 95), e é zero de 468 para baixo. O defeito do pedido 8 é outro desenho: lava a janela INTEIRA até as linhas mais perto
# (antes_fraco_faixa_longe: −24 … −15 em todas as linhas). Com 68 %: antes continua FALHA (c11 −21, Campão −43), depois passa.
JAN = {'perto': (.31, .61, .69, .78), 'longe': (.50, .68, .85, .86)}
JAN_FAIXA = {'perto': (.2, .45, .8, .9), 'longe': (.50, .68, .85, .86)}
def chao(p, dist='perto'):
    im = Image.open(p).convert('RGB'); w, h = im.size; x0, y0, x1, y1 = JAN[dist]
    r, g, b = im.crop((int(w * x0), int(h * y0), int(w * x1), int(h * y1))).resize((1, 1), Image.BOX).getpixel((0, 0))
    return r - b
def faixa(p, dist='perto'):
    im = Image.open(p).convert('L'); w, h = im.size; x0, y0, x1, y1 = JAN_FAIXA[dist]
    a = im.crop((int(w * x0), int(h * y0), int(w * x1), int(h * y1))); W, H = a.size
    # MEDIANA por faixa de 12 px (25/11): uma faixa de verdade (névoa/textura) pega a linha inteira; sombra de pipa, NPC ou rótulo
    # pega só um pedaço e não move a mediana (ex.: sombra da pipa no Campão, fraco, linha y 527 — média dava salto 6,3)
    med = [sorted(dados(a.crop((0, y, W, y + 12))))[(W * 12) // 2] for y in range(0, H - 12, 12)]
    return max(abs(med[i + 1] - med[i]) for i in range(len(med) - 1))
def lum(p):
    im = Image.open(p).convert('L'); w, h = im.size; d = dados(im.crop((int(w * .2), int(h * .45), int(w * .8), int(h * .9)))); return sum(d) / len(d)
fotos = {}
for f in glob.glob(os.path.join(EV, 'regressao_*.png')):
    m = re.match(r'regressao_(fraco|normal)_(\w+?)_(\d+)h_(perto|longe)(_1s)?\.png$', os.path.basename(f))
    if m: fotos[(m.group(1), m.group(2), m.group(3), m.group(4), bool(m.group(5)))] = f
ok = True; n = 0
for (perf, setor, h, dist, seg), f in sorted(fotos.items()):
    if perf != 'fraco' or seg: continue
    fn = fotos.get(('normal', setor, h, dist, False))
    if not fn: print(f'{setor} {h}h {dist}: falta a foto do perfil normal'); ok = False; continue
    rf, rn, ff, fnn = chao(f, dist), chao(fn, dist), faixa(f, dist), faixa(fn, dist); n += 1
    linha = f'{setor:7s} {h:>2}h {dist:5s}: R-B fraco {rf:+4d} normal {rn:+4d} dif {rf - rn:+3d} | faixa fraco {ff:5.1f} normal {fnn:5.1f}'
    # perto e longe: chão do fraco igual ao normal (±2), R−B ≥ 20 e sem faixa nova no CHÃO (faixa ≤ normal + 3)
    bom = abs(rf - rn) <= 2 and rf >= 20 and ff <= fnn + 3
    if dist == 'perto' and h == '12':
        for p2 in ('fraco', 'normal'):
            a, b = fotos.get((p2, setor, h, dist, False)), fotos.get((p2, setor, h, dist, True))
            if a and b:
                cint = abs(lum(a) - lum(b)); linha += f' | cintilação {p2} {cint:.2f}'; bom &= cint <= 3
    print(linha + ('  PASSA' if bom else '  FALHA')); ok &= bom
print(f'MEDIU {n} pares fraco×normal')
print('VEREDITO AUTOMÁTICO P08:', 'PASSA' if ok and n >= 9 else ('FALHA' if n >= 9 else f'INCOMPLETO ({n} de 9)'), '— falta olhar as fotos uma a uma em tamanho real')
