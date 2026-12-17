import json, collections, glob, re, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
A = [json.loads(l) for l in open('levantamento_antes.jsonl', encoding='utf-8')]
D = [json.loads(l) for l in open('levantamento.jsonl', encoding='utf-8')]

def bairro(d):
    g = d['g'].split('/')[-2]
    x, _, z = [(a + b) / 2 for a, b in zip(d['bmin'], d['bmax'])] if 'bmin' in d else d['pos']
    if g in ('PrediosNovos', 'PrediosReais', 'Elevadores_Torres', 'Bairro_Centro'): return 'Centro'
    if g in ('LajeNova_Favela', 'LajeNova', 'Bairro_LajeNova'): return 'Laje Nova'
    if g in ('Praca', 'Bairro_Praca'): return 'Praça do Vento'
    if g == 'Bairro_Parque': return 'Parque'
    if g == 'Bairro_Arena': return 'Arena'
    if g == 'Vila_Casas': return 'Vila'
    if 575 <= x <= 990 and -140 <= z <= 180: return 'Praça do Vento'
    if 200 <= x <= 540 and 200 <= z <= 540: return 'Centro'
    if -200 <= x <= 160 and 240 <= z <= 480: return 'Laje Nova'
    if -200 <= x <= 200 and -130 <= z <= 240: return 'Vila'
    if x > 540: return 'Parque/Leste'
    return 'outro'

def gaps(L):
    r = {}
    for d in L:
        if 'i' not in d or 'Vila_Casas' in d['g']: continue
        base = d['bmin'][1]; gs = []
        for s in d['chao']:
            b = [h[0] for h in s[2] if h[0] <= base + 1.0]
            if b: gs.append(base - max(b))
        if gs: r[d['p']] = (min(gs), max(gs), d)
    return r

GA, GD = gaps(A), gaps(D)
o = []
o.append('T30 — PRÉDIOS E CASAS: orientação, base no chão, um dentro do outro, colisão (29/10/2026)')
o.append('Cena: Assets/PipaVerse/Cenas/ReeloCity.unity — salva 13:33 (correção 1) e ~14:15 (correção 2). Backups: tools/agentes_29-10/predios/antes/ (ReeloCity_antes_t30_*.unity e aberturas_instancias.bytes.antes_t30). 0 blocos --- !u!115.')
o.append('')
o.append('1) LEVANTAMENTO (tools/ue/rs/t30_levantar.cs, só leitura): 3.225 unidades')
c = collections.Counter((bairro(d), d['g'].split('/')[-2]) for d in A if 'i' in d)
for k, v in sorted(c.items()): o.append(f'   {k[0]:15s} {k[1]:20s} {v}')
o.append('')
o.append('2) ORIENTAÇÃO (de ponta-cabeça / tombado)')
o.append('   - Raiz de todas as unidades: só giro em Y (0 com X/Z fora de 0); 0 escala negativa na raiz.')
o.append('   - Geometria (t30_telhado.cs, 1.563 prédios/casas): área das faces horizontais no 1/4 de cima (telhado para cima x para baixo) e no 1/4 de baixo -> 0 com telhado embaixo; 0 com pivô no topo.')
o.append('   - Peças com escala negativa (espelhadas no próprio glb; aparecem certas nas fotos): Predio_99 (537), Predio_15 (5), Predio_111 (2), Predio_B49 (1).')
o.append('   - Fotos isoladas dos 37 PrediosNovos e de 1 casa de cada modelo (fotos/iso; folhas folha_iso_A/B e folha_rep_A/B): nenhum virado. Predio_B143 é fachada de fotogrametria com o fundo aberto (não está virado).')
o.append('   - Os que "pareciam virados" eram os prédios do Centro no ar, com a laje de baixo à mostra (item 3), e 115 janelas soltas no ar (item 5).')
o.append('')
o.append('3) BASE x CHÃO REAL — FLUTUANDO (base acima do chão nos 9 pontos da planta)   ANTES -> DEPOIS')
for p, (mn, mx, d) in sorted(GA.items(), key=lambda x: -x[1][0]):
    if mn > 0.02:
        dd = GD.get(p); dep = f'{dd[0]:.2f}..{dd[1]:.2f}' if dd else '?'
        o.append(f'   {bairro(d):12s} {p.split("/")[-1][:55]:55s} vão {mn:.2f}..{mx:.2f} m -> {dep}')
o.append('   (Arena/Muros 0,30 e Quarteirao_09/12 da Praça 0,10 são pisos/muros sobre o piso de outro objeto, não prédios: não mexidos.)')
o.append('   Vão parcial na borda do meio-fio (calçada 0,15 x asfalto 0,02), descido: Predio_72, Predio_52, Predio_B75, PrediosReais/Predio_Q20_113.')
o.append('   Enterrados de propósito (subsolo/terreno do próprio modelo, entrada no nível da calçada), mantidos: Predio_53 (1,57), 96 (1,20), 167 (1,02), B58 (0,82), 99 (0,61), 15 (0,52), B356 (0,49); favela 0,40 (fundação).')
o.append('   Laje Nova: 0 flutuando (168 casas da favela, B1–B6, Loja_Materiais, Venda_Refrescos e Quiosque apoiam nos patamares 0,25/6,25/12,25).')
o.append('')
o.append('4) UM DENTRO DO OUTRO (malha visual x malha visual, colunas de 0,5 m — t30_interpen.cs)')
for l in open('interpen_antes.txt', encoding='utf-8'):
    a = l.rstrip('\n').split('\t')
    if len(a) > 5 and a[3] != 'sobrepostas=0': o.append(f'   ANTES  {a[0][:45]} x {a[1][:45]}: {a[4]}, {a[5]}')
for l in open('interpen_depois.txt', encoding='utf-8'):
    a = l.rstrip('\n').split('\t')
    if len(a) > 5: o.append(f'   DEPOIS {a[0][:45]} x {a[1][:45]}: {a[4]}')
o.append('   Deslocamentos (menor distância livre de todos os vizinhos e sem pisar na rua; t30_mover_busca.cs/busca2.cs): 203_genipabu x+9,00; 95 (-4,24;-4,24); 83 (+3,44;-8,31); 248 z+6,50; 93 z+5,00; B116 (-3,54;+3,54); 190 (-1,85;-0,77); 117 z+0,50.')
o.append('   Casas: as sobreposições de caixa nas Quadras/T07/favela eram vãos entre geminadas, e nenhuma foi deslocada.')
o.append('')
o.append('5) JANELAS NO AR (AberturasInstanciadas, desenhadas só no Play): 115 janelas AbGLB_janela_casa sem parede a <= 0,6 m (Centro x400–421 z370–389, de um prédio antigo apagado; Praça x750–780) TIRADAS do aberturas_instancias.bytes (4.568 -> 4.453). Vasos yucca sobre o chão dos patamares: mantidos.')
o.append('')
o.append('6) COLISÃO — teste da cápsula do jogador (r 0,32, CharacterController) contra a malha VISÍVEL (t30_atravessa.cs: 16 direções x 3 pontos por unidade; ATRAVESSA = o corpo entra numa superfície visível)')

def soma(pasta):
    r = {}
    for f in glob.glob(pasta + '/*.txt'):
        h = open(f, encoding='utf-8').readline()
        g = re.search(r'grupo=(\S+)', h).group(1); n = int(re.search(r'ATRAVESSA=(\d+)', h).group(1)); u = int(re.search(r'unidades_com_falha=(\d+)', h).group(1)); s = int(re.search(r'sondas=(\d+)', h).group(1))
        a = r.get(g, [0, 0, 0]); r[g] = [a[0] + s, a[1] + n, a[2] + u]
    return r

RA, RD = soma('atravessa_antes'), soma('atravessa')
for g in sorted(set(RA) | set(RD)):
    a = RA.get(g); d = RD.get(g)
    o.append(f'   {g:52s} ANTES {a[1] if a else "-":>5} sondas ({a[2] if a else "-"} unid.)   DEPOIS {d[1] if d else "-":>4} ({d[2] if d else "-"} unid.)')
o.append('   Causas e correções:')
o.append('   - Paredes das casas da Vila (Vila_Casa1_Materiais/.001, Vila_Casa2_Materiais.007/.008, Vila_Casa3_parede_casa): o MeshCollider era de UMA face, com a normal para dentro. 2.056 colisores passaram a usar uma cópia de FACE DUPLA, com a mesma forma e nenhum vão fechado (Assets/PipaVerse/Cenario/Colisao_T30/). Feito nas Quadras e na Quadras_T07, com o OK do agente de cenário.')
o.append('   - Portas/portões de folha única, de espessura 0 (Vila_Casa1_Materiais.004/.005, Vila_Casa2_Materiais.009/.010): 1.986 viraram BoxCollider de 8 cm.')
o.append('   - Peças sólidas sem colisor: 666 ganharam MeshCollider exato de face dupla. Na favela: toldo CF_Plastico_branco, botijões e vasos (Simplygon) e material_0.002. Vidros Praca_Casa1_Glass na Praça, nas Quadras e na T07. Folhas das portas de vidro das 6 lojas Reelo Bikes/Skate (abrem sozinhas pelo PortaAutomatica, alcance 2,6 m). Placas Pix das 3 pistas. Vidros, caixas-d\'água e pedras da Vila. Caixas-d\'água no topo das 11 Torre_T*. O Object_43 do Predio_190 tinha colisor de uma face e passou a face dupla.')
o.append('   - Não receberam colisor, de propósito: fios pendurados (CF_Fio) e escadas de agarrar (EscadaMao do Parque, que são de escalar).')
o.append('   - Restam 8 sondas no Centro: Predio_B263 Object_3 (7) e Predio_93 Object_632 (1, piso). O colisor deles não tem a forma da malha visível; já tem face dupla e mesmo assim falha. O B263 vai ser TROCADO pela T31, que foi avisada. Bairro_Parque: as 421 sondas são todas nas EscadaMao (escadas de agarrar), deixadas de propósito.')
o.append('   - Elevadores das torres: 0 sondas atravessando antes e depois; o Terreo_lojas_elev não foi mexido.')
o.append('')
o.append('7) PROVA NO PLAY (29/10, 14:25–14:33 e 15:05–15:11, com a trava; save copiado, devolvido e conferido com cmp = SAVE_OK): prints em tools/agentes_21-10/APROVACAO_29-10/T30_predios (legenda.txt). Corrida contra as paredes (Jogo.DirTeste + correr, 3 s de ida e 1,5 s de volta):')
for f in sorted(glob.glob('correr_*.txt')) + sorted(glob.glob('correr1/correr_*.txt')):
    o.append('   CORRIDA no Play ' + f + ': ' + open(f, encoding='utf-8').read().replace('\n', ' | '))
open('relatorio.txt', 'w', encoding='utf-8').write('\n'.join(o) + '\n')
print('\n'.join(o))
