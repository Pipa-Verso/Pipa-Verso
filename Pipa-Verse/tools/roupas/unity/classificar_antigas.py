# 31/10/2026 — classificação Masculino/Feminino/Unissex das peças ANTIGAS (ordem do Eduardo: abas Masculino e Feminino na loja
# e no guarda-roupa, "tanto para as que criamos agora quanto para as que já existiam antes").
# Regras: Dress, Skirt, croppeds e peças claramente femininas -> Feminino; FacialHair e peças claramente masculinas (polo,
# camisa social, calça social, sunga) -> Masculino; boné, óculos, tênis e o que serve aos dois -> Unissex (aparece nas duas).
# Conferido pelo nome E pelo ícone de cada peça (folha de ícones montada dos Texture2D em AvatarProprio/Icones).
# Entrada: Resources/AvatarProprio/Catalogo.asset (lido do disco). Saída: publico_antigas.json (lido por ue/rs/publico_antigas.cs)
# e publico_antigas.md (relatório).
import re, json, os
from collections import Counter

T = "D:/Pipa Verse/Pipa-Verse/"
CAT = T + "PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset"
SAI = T + "tools/roupas/unity/"

FEM_NOMES = {   # nome -> motivo
    'vibe sweater': 'suéter cropped de mangas bufantes listradas em tons pastel',
    'lavender zigzag sweater': 'suéter cropped lilás',
    'chill crop top': 'cropped',
    'edgy corset': 'corpete',
    'kawaii shirt': 'blusa kawaii com laço',
    'green tie top': 'cropped de amarrar',
    'lilac crop top': 'cropped',
    'vibrant top': 'top cropped',
    'white crop hoodie': 'moletom cropped',
    'chic flare pants': 'calça flare feminina',
    'blue flare jeans': 'jeans flare feminino',
    'striped lounge pants': 'calça pijama listrada rosa',
    'retro picnic shorts': 'short xadrez com babado de renda',
    'lace trim shorts': 'short com barra de renda',
    'sunny boots': 'bota alta amarela',
    'black platform boots': 'bota plataforma',
    'glossy bow': 'laço de cabelo/brinco de laço',
    'strawberry charm': 'brinco de pingente de morango',
}
MASC_NOMES = {
    'light gray polo': 'camisa polo masculina',
    'white buttoned polo': 'camisa polo masculina',
    'beige buttoned polo': 'camisa polo masculina',
    'olive plaid shirt': 'camisa xadrez masculina',
    'brown dress pants': 'calça social masculina',
    'black dress pants': 'calça social masculina',
    'barbed swim shorts': 'bermuda de praia masculina',
}


def publico_catalogo(nome, cat, tipo):
    if tipo == '3' or cat == 'FacialHair': return 'Masculino', 'barba'
    if tipo == '2': return 'Unissex', 'cabelo (a aba Masculino/Feminino separa só as roupas; cabelo serve aos dois)'
    if cat in ('Dress', 'Skirt'): return 'Feminino', {'Dress': 'vestido', 'Skirt': 'saia'}[cat]
    if nome in FEM_NOMES: return 'Feminino', FEM_NOMES[nome]
    if nome in MASC_NOMES: return 'Masculino', MASC_NOMES[nome]
    if cat in ('Hat', 'Glasses', 'Mask'): return 'Unissex', {'Hat': 'boné/chapéu/fone', 'Glasses': 'óculos', 'Mask': 'capacete/máscara'}[cat]
    if cat == 'Shoes': return 'Unissex', 'calçado que serve aos dois'
    if cat == 'Earrings': return 'Unissex', 'brinco/piercing neutro'
    return 'Unissex', 'serve aos dois'


# roupas antigas da Reelo Wear (RoupasGenies na cena; ids/nomes lidos de Cenas/ReeloCity.unity) — mesma regra de EstadoDemo.PublicoRoupaLoja
LOJA = [
    ('roupa_shirt_2_ad', 'Blusa gola alta', 'cima'), ('roupa_shirt_1_ad', 'Blusa listrada preta', 'cima'),
    ('roupa_hoodie_3_aw', 'Corta-vento PXL', 'cima'), ('roupa_shirt_1_es', 'Cropped arco-íris', 'cima'),
    ('roupa_shirt_3_ad', 'Cropped coração', 'cima'), ('roupa_hoodie_2_aw', 'Jaqueta azul-gelo', 'cima'),
    ('roupa_hoodie_1_aw', 'Moletom amarelo com colete', 'cima'), ('roupa_hoodie_4_aw', 'Moletom azul e laranja', 'cima'),
    ('roupa_hoodie_5_aw', 'Moletom de florzinha', 'cima'), ('roupa_hoodie_6_aw', 'Parca utilitária', 'cima'),
    ('roupa_shirt_2_es', 'Suéter gola V', 'cima'), ('roupa_hoodie_1_es', 'Suéter listrado', 'cima'),
    ('roupa_pants_2_aw', 'Calça azul com meião', 'baixo'), ('roupa_pants_1_ad', 'Calça cargo P&B', 'baixo'),
    ('roupa_pants_2_ad', 'Calça de couro', 'baixo'), ('roupa_pants_1_aw', 'Calça grafite neon', 'baixo'),
    ('roupa_skirt_1_ad', 'Saia de pregas', 'baixo'), ('roupa_skirt_1_es', 'Saia jeans', 'baixo'),
    ('roupa_shorts_1_es', 'Short arco-íris', 'baixo'), ('roupa_dress_2_es', 'Chemise amarela', 'inteira'),
    ('roupa_dress_3_es', 'Vestido florido', 'inteira'), ('roupa_dress_2_ad', 'Vestido preto e branco', 'inteira'),
    ('roupa_dress_1_es', 'Vestido tie-dye', 'inteira'), ('roupa_dress_1_ad', 'Vestido verde-água', 'inteira'),
]
LOJA_FEM = {'roupa_shirt_1_es': 'cropped', 'roupa_shirt_3_ad': 'cropped', 'roupa_hoodie_5_aw': 'moletom de florzinha',
            'roupa_skirt_1_ad': 'saia', 'roupa_skirt_1_es': 'saia', 'roupa_shorts_1_es': 'short arco-íris'}
BONES_BAGS = [('bone_iranam', 'Boné aba reta preto', 'bone'), ('bone_ny', 'Boné NY', 'bone'), ('bone_snapback', 'Boné bege', 'bone'),
              ('chapeu_bucket', 'Chapéu bucket', 'bone'), ('mochila_azul_laranja', 'Mochila azul e laranja', 'bag'),
              ('mochila_montblank', 'Mochila preta', 'bag'), ('mochila_converse', 'Mochila vermelha', 'bag'),
              ('mochila_kawaii', 'Mochila coelhinho', 'bag'), ('mochila_liderpapel', 'Mochila rosa', 'bag'),
              ('mochila_bat', 'Bolsa morceguinho', 'bag')]

t = open(CAT, encoding='utf-8').read()
ents = re.findall(r"  - id: (.*)\n    nome: (.*)\n    tipo: (\d+)\n    categoria: (.*)\n    caminho: .*\n    icone: .*\n    noCatalogo: (\d)", t)
TIPOS = {'0': 'Base', '2': 'Cabelo', '3': 'Barba', '6': 'Roupa'}
cat_out = []
for id_, nome, tipo, cat, noCat in ents:
    if tipo == '0': continue                       # corpo base (não é peça de vestir)
    if id_.startswith('ReeloWear/'): continue      # coleções novas: preenchidas pelos importadores
    p, motivo = publico_catalogo(nome, cat, tipo)
    cat_out.append(dict(id=id_, nome=nome, tipo=TIPOS.get(tipo, tipo), categoria=cat, noCatalogo=noCat == '1', publico=p, motivo=motivo))
loja_out = []
for id_, nome, parte in LOJA:
    p = 'Feminino' if parte == 'inteira' or id_ in LOJA_FEM else 'Unissex'
    loja_out.append(dict(id=id_, nome=nome, tipo='roupa (RoupasGenies)', categoria=parte, publico=p,
                         motivo='vestido' if parte == 'inteira' else LOJA_FEM.get(id_, 'serve aos dois')))
for id_, nome, tipo in BONES_BAGS:
    loja_out.append(dict(id=id_, nome=nome, tipo=tipo, categoria=tipo, publico='Unissex', motivo='boné/bag servem aos dois'))

json.dump(dict(catalogo=cat_out, loja=loja_out), open(SAI + 'publico_antigas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
c = Counter((x['tipo'], x['publico']) for x in cat_out)
print('catálogo:', len(cat_out), dict(c))
print('loja:', len(loja_out), dict(Counter(x['publico'] for x in loja_out)))
L = ['# Classificação das peças antigas (31/10/2026)', '', 'Catálogo do avatar (guarda-roupa / criação):', '',
     '| Categoria | Peça | Público | Motivo |', '|---|---|---|---|']
ordem = {'Roupa': 0, 'Barba': 1, 'Cabelo': 2}
for x in sorted(cat_out, key=lambda x: (ordem.get(x['tipo'], 9), x['categoria'], x['nome'].lower())):
    L.append(f"| {x['categoria']} | {x['nome']} | {x['publico']} | {x['motivo']} |")
L += ['', 'Roupas, bonés e bags antigos da Reelo Wear:', '', '| Tipo | Peça | Público | Motivo |', '|---|---|---|---|']
for x in loja_out: L.append(f"| {x['categoria']} | {x['nome']} | {x['publico']} | {x['motivo']} |")
open(SAI + 'publico_antigas.md', 'w', encoding='utf-8').write('\n'.join(L) + '\n')
