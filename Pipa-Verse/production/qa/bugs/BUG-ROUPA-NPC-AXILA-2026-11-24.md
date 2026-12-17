# Bug Report

## Summary
**Title**: Manga da roupa dos NPCs entra no tronco da própria peça, na dobra interna da axila esquerda (até 41 mm), já só empinando
**ID**: BUG-ROUPA-NPC-AXILA-2026-11-24 (separado do P07 por decisão do coordenador, 25/11)
**Severity**: S3-Minor (não aparece na câmera; viola a lei "nenhum membro entra no corpo" pela medida)
**Priority**: P2-Fix soon
**Status**: Open — pendência para o Eduardo decidir (25/11 02:5x: fora do P07; vias no Unity esgotadas com números; remodelagem da manga no Blender parada pelo coordenador)
**Reported**: 25/11/2026
**Reporter**: P07 (medida no Play)

## Classification
- **Category**: Visual
- **System**: guarda-roupa dos NPCs (peças `WardrobeGear_*`, pesos da pele/skinning da manga)
- **Frequency**: Always. Em 100% dos quadros medidos, empinando e puxando.
- **Regression**: Unknown (não foi criado pelo P07: existe sem a puxada)

## O que é
Na peça de roupa (uma malha só, com manga e tronco), vértices da face de baixo/de dentro da manga esquerda, perto da axila, ficam atrás da superfície do tronco da MESMA peça.
- Medida: número de voltas (winding), sem a costura da axila nem os vizinhos de 1 aresta. Script `tools/ue/rs/p07_medir.cs`.
- A pele do braço (AvatarBase, v1705/v1719) NÃO faz parte deste bug: é corpo, não roupa. Fica no pedido 7 (medida P07_PELE).

## Base × puxando (Play por setores, 24/11 23:53; `tools/pedidos_2026-11-23/p07_pipas_fio/medidas/base_tabela.txt`)
| Criança × peça | Estado | Amostras | Máx. | Mediana | Quadros com vértice dentro |
|---|---|---|---|---|---|
| Vitor × camiseta `WardrobeGear_9e0747efefb53aac` (malha `_m_10_menino`, 830 v; em 17 corpos carregados) | só empinando | 284 | 34,3 mm | 20,1 mm | 284 |
| Vitor × camiseta 9e0747 | puxando do fio | 66 | 23,3 mm | 22,9 mm | 66 |
| Manu × moletom `WardrobeGear_rec7sgn6TKR4EGZHs` (malha `_m_10_menino`, 2.182 v; em 9 corpos) | só empinando | 176 | 41,2 mm | 34,1 mm | 176 |
| Manu × moletom rec7sgn6 | puxando do fio | 161 | 37,5 mm | 37,5 mm | 161 |

Outras peças das mesmas crianças, gravadas em `.obj` e medidas no mesmo teste, sem vértice dentro:
- `WardrobeGear_14e98fd6ddf3e80b`
- `WardrobeGear_757f184bf1601ab4`
- `WardrobeGear_recd02O3D7iCMMJIQ`
- `WardrobeGear_recGnAfgAlMA0Lauc`

## Vértices e pesos (linhas DIAG dos resumos)
- **Camiseta 9e0747:** v498, v509, v510, v511, v512, v519, v520, v652. Ex.: v509 = LeftArmTwist1 0,52 · LeftArmTwist2 0,32 · LeftArmTwist3 0,16 · Spine2 0,00.
- **Moletom rec7sgn6:** v1878, v1893, v1894, v1895, v1970, v1972, v1975, v1981. Ex.: v1893 = LeftArmTwist3 0,54 · LeftArmTwist2 0,31 · LeftArmTwist1 0,15.
  Em repouso (bind pose, no Play) já há 2 dentro: v1985 e v2041, 3,9 mm. Pelo disco, a `_m_10` em repouso tem 0.
- Nenhum desses vértices tem peso no tronco (Spine): a manga segue só o braço. Quando o braço desce para a frente (empinar), a face de dentro dela passa para dentro do tronco.
- Imagens: `production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/R_parado_vertices_dentro.png` e `R_toques_vertices_dentro.png` (vértices em vermelho).

## Por que não se vê
São vértices da face interna da manga, encostada no tronco, embaixo do braço. Nos zooms a ~1 m a axila parece normal:
- `BASE_Vitor_zoom_axila_Vitor.png`
- `PUX_Manu_zoom_axila_Manu_1.png`
- `R_toques_zoom_axila_Vitor_1.png`

## Correções possíveis (nenhuma aplicada; nada no Blender sem ordem do Eduardo)
1. **Pesos da manga na axila, por peça:** dar 20–40% de Spine2/LeftShoulder aos ~8 vértices da face interna de cada peça. Assim a manga acompanha o tronco ao descer.
   - Custo: ~1 h por peça (9e0747 e rec7sgn6), feito no Unity sobre a malha da peça (asset `_m_10_menino`/`_m_10`).
   - Medir base e puxada de novo. Sem custo no quadro.
2. **Empurrar pela normal na pose:** um componente que, depois da pose, empurra para fora do tronco só os vértices da lista.
   - Exige malha legível e um passo extra de skinning por criança perto: ~0,1–0,3 ms por criança visível.
   - É remendo e mexe em toda NPC.
3. **Não fazer nada:** não aparece na câmera. Fere só a medida da lei; decisão do Eduardo.

## Correção escolhida (25/11, preparada; vai ao Play na vaga P07_PELE)
- **De onde vem a malha:** a peça é asset nosso (`AvatarProprio/Malhas/WardrobeGear_*_m_10.asset`). Ao montar o avatar, `FormaCorpo.Malha` faz UMA cópia com a forma do menino/menina (`_m_10_menino`).
  Pelo disco, a origem `_m_10` em repouso tem 0 vértice dentro; a cópia de menino tem 2 (3,9 mm). Os braços mais grossos do menino ajudam a fechar a axila.
- **Ponto de correção:** o mesmo passo único e determinístico, logo depois da forma do corpo: `FormaCorpo.Malha` → `AxilaRoupa.Corrigir`. Nada por quadro, assets de origem intocados.
  Aplicador reversível: `tools/pedidos_2026-11-23/p07_pipas_fio/aplicar7.py` (`--desfazer`).
- **Opção (a), pesos:** vértice da manga a < 10 cm do tronco da peça em repouso recebe até 90% dos pesos do vértice do tronco mais perto, menos quanto mais longe. Vale para os dois lados.
- **Validação pelos .obj** (`validar_axila_obj.py`: afim por osso ajustada do repouso ao quadro gravado; erro mediano 0,9–1,0 mm, p95 3,7–5,1 mm):

  | Peça | Pesos de antes (reconstruído) | Pesos corrigidos | Vértices com peso novo | Deslocamento máx. (só na zona corrigida) |
  |---|---|---|---|---|
  | moletom rec7sgn6 | 4 dentro, 18,5 mm | **0** | 66 | 44,9 mm |
  | camiseta 9e0747 | 1 dentro, 11,9 mm | **0** | 34 | 11,9 mm |

  Com 4 cm / 0,6 não zerava. Vértice fora da zona corrigida que se mexeu: 0.
- **Critério na vaga (`vaga_P07_PELE.sh`), além da roupa 0/≤ 1 mm:**
  - **Deslocamento VISÍVEL ≤ 10 mm:** é o deslocamento do vértice corrigido que fica a > 2 cm do tronco, fora da dobra, medido em todos os quadros com os ossos do quadro, pesos de antes × novos. Vem do `AxilaRoupa.Mudancas` e do `p07_medir.DeslocVisivel`.
  - **Fotos de zoom da axila antes (BASE2/PUX2) e depois (BASE3/PUX3), a ~0,9 m em 1ª pessoa, de Vitor e Manu:**
    - LADO esquerdo e FRENTE, criança empinando;
    - "BRAÇO ALTO", tirada quando a flexão do ombro esquerdo passa de 25° e bate o maior valor visto.
    - O NPC não tem pose de braço esquerdo erguido. O mais alto é na puxada: até 37° de flexão; o braço direito, da linha, chega a 115°, mas a axila medida é a esquerda.
  - Faltou o zoom DEPOIS, ou o deslocamento passou de 10 mm: o roteiro desfaz sozinho (`aplicar7.py --desfazer`).
  - Ensaio a seco da tabela e da lista de fotos ok.

## Resultado (25/11): AxilaRoupa reprovado, régua nova confirma, critério sem saída
- **Play, vaga P07_PELE (01:06):** a AxilaRoupa zerou 3 de 4 medidas. Manu puxando ficou com 13,1 mm em 1 quadro (o antebraço na
  entrada da puxada, mesmo quadro da pele; ver RELATORIO do P07). Deslocamento "visível" pela régua antiga: 64–90 mm. Desfeito.
- **Régua nova** (`tools/pedidos_2026-11-23/p07_pipas_fio/regua_visivel.py`), fora do Unity, nos .obj gravados antes da correção:
  - no MESMO quadro, reconstrói a peça com os pesos corrigidos (afim por osso, erro mediano 0,9–1,0 mm);
  - conta só os vértices que a câmera vê: 6 vistas ortográficas (frente, trás, esquerda, direita, de baixo, de cima), face virada
    para a câmera, sem nada da peça na frente; o corpo fica dentro da peça, então a face da manga encostada no tronco sai tapada;
  - mede também a diferença de silhueta nas mesmas vistas (rasterizada a 1 mm, Hausdorff).
- **Resultado com Raio 0,10 e Força 0,9** (o que foi ao Play):

  | Quadro | Dentro antes → depois | Visível máx. | Silhueta máx. |
  |---|---|---|---|
  | Manu base | 11 → 5 | 59,0 mm | 9,4 mm |
  | Manu puxando | 5 → 0 | 38,4 mm | 52,2 mm |
  | Vitor base | 0 → 0 | 10,6 mm | 14,3 mm |
  | Vitor puxando | 0 → 0 | 11,4 mm | 9,8 mm |

  **Vale a medida, não as fotos.** O moletom anda de verdade onde se vê. As fotos BASE2 × BASE3 eram de longe e de um ângulo só.
- **Varreduras na régua nova** (`medidas/varre_regua`, `varre_afinar`, `varre_barriga`):
  - Raio 0,04–0,10, Força 0,5–0,9, com ou sem limitar à face interna (normal para o tronco): **nenhuma combinação dá 0 dentro com
    visível ≤ 10 mm.**
  - Só face interna: Manu base 11 → 9, puxando 5 → 3.
  - Afinar a manga por dentro no repouso: não muda nada. Os vértices que entram têm a normal para BAIXO no repouso, não para o tronco.
  - Subir a "barriga" da manga em direção à pele. A manga do moletom fica pendurada 40–49 mm abaixo da pele do braço no repouso, e
    são esses vértices (v1873–v1980, LeftArmTwist2/3) que entram 7–34 mm. Subindo 35 mm, puxando chega a 0, mas o visível vai a 35 mm.
  - Pesos e barriga juntos: 0 dentro nos dois quadros, mas visível 50–76 mm e silhueta 22–70 mm.
- **Por que não há saída dentro do critério:** a parte que entra é a barriga da manga, que é visível. Tirar 34 mm de manga de dentro
  do tronco desloca superfície visível na mesma ordem. "Visível ≤ 10 mm" e "0 dentro" não cabem juntos nesta peça.
- **Opções para o coordenador decidir:**
  - (a) aceitar o deslocamento visível, conferido por foto em zoom de frente, de baixo e de lado com o braço erguido;
  - (b) empurrar para fora, a cada quadro e só perto, os vértices da manga que entram (custo de CPU a medir);
  - (c) refazer a manga da peça no Blender, só com ordem do Eduardo.

## 25/11 ~02:00: recolher o TRONCO da peça debaixo da manga (ordem do coordenador), fora do Unity
- **Script:** `tools/pedidos_2026-11-23/p07_pipas_fio/tronco_roupa.py`.
  - Quadros usados: pose T do asset, parado (R_parado), empinando (BASE, BASE2) e puxando (PUX, PUX2, V25), todos dos .obj gravados.
  - Os quadros pós-AxilaRoupa (BASE3/PUX3) ficam de fora.
  - Peças de tronco com manga nos .obj gravados: só o **moletom rec7sgn6** e a **camiseta 9e0747**. As outras peças gravadas
    (14e98fd6, 757f184b, recd02O3, recF7muy, recGnAfg) não têm osso de braço.
- **Vias testadas:**
  - (a) o tronco escondido (nunca visível nas 6 vistas, em nenhum quadro de jogo) recua até a pele + 1,5 mm;
  - (b) + a barriga da manga escondida sobe até a pele do braço + 10 mm;
  - (c) + os pesos da axila só na manga escondida.
- **Moletom rec7sgn6** (`medidas/tronco_roupa_moletom.txt`). "Escondido" de verdade: só 14 vértices do tronco e 5 da manga.

  | variante | parado | empinando | puxando | visível máx. | roupa dentro da pele |
  |---|---|---|---|---|---|
  | antes | 4 v, 18,5 mm | 12 v, 36,7 mm | 6 v, 22,7 mm | 0 | 0 |
  | (a) | 4 v, 18,5 mm | 11 v, 36,7 mm | 6 v, 22,7 mm | 58,8 mm | 5 v |
  | (a)+(b) | 4 / 18,5 | 11 / 36,7 | 6 / 22,7 | 58,8 mm | 8–9 v |
  | (a)+(b)+(c) | 4 / 18,5 | 11 / 36,7 | 6 / 22,7 | 58,8 mm | 9–10 v |

  **As três vias falham:**
  - quase nada do tronco debaixo da manga fica escondido, porque a manga atravessa o tronco em vez de cobri-lo;
  - o pouco que recua não abre espaço onde a manga entra;
  - a 1,5 mm da pele no repouso, o tronco recolhido entra na pele quando posado (5–10 vértices).
- **O que falta na FORMA do moletom (ajuste de forma):**
  - Onde: a barriga da manga, embaixo do braço, entre 8 e 12 cm do ombro (repouso: x −0,20…−0,25 m, y 0,95–0,99 m; vértices
    v1873–v1980, pesos LeftArmTwist2/3; o mesmo do lado direito).
  - Hoje ela fica pendurada 40–49 mm abaixo da pele do braço.
  - Para não entrar no tronco nas poses do jogo (até 36,7 mm empinando), essa barriga precisa ficar a no máximo ~10 mm da pele do
    braço: subir ~35 mm (36,7 + 2 de folga − 4 do que o tronco da peça ainda cede).
  - A alternativa é afastar ~35 mm o painel lateral do tronco nessa faixa, o que deixa a peça mais larga de frente.
- Camiseta 9e0747: o resultado entra aqui quando a conta terminar (`medidas/tronco_roupa_camiseta.txt`).

## 25/11 ~02:30: ajuste de FORMA da manga no Unity (ordem do coordenador), validado fora do Unity: NÃO PASSA
- **Script:** `tools/pedidos_2026-11-23/p07_pipas_fio/manga_justa.py`.
  - A barriga da manga (face de baixo, |x| 0,15–0,30 m, entre o ombro e o cotovelo) sobe até ALVO mm da pele do braço.
  - A transição é suave: campo alisado por Laplace, com o núcleo preso.
  - Opção (PESOS=1): a parte que sobe recebe os pesos da pele do braço, para acompanhar o braço.
  - Mede nos 7 quadros do moletom: manga × tronco, manga × pele, razão de área dos triângulos mexidos e faces viradas.
  - Varreduras em `medidas/varre_manga/`.
- **Melhores resultados (moletom rec7sgn6):**

  | variante | manga × tronco: empinando BASE2 (pior) | demais quadros | manga × pele | área dos triângulos | faces viradas |
  |---|---|---|---|---|---|
  | ALVO 10 mm, sem pesos | 3 v, 12,4 mm (antes 12 v, 36,7 mm) | 0 | 0 → até 6 v | 0,23–4,79 | 5–15 |
  | ALVO 20 mm, sem pesos | 5 v, 16,7 mm | 0, exceto PUX2 3 v | ≤ antes | 0,07–3,00 | 3–10 |
  | ALVO 12 mm, com pesos do braço | 3 v, 12,4 mm | 0 | 3 → 3 | 0,09–5,60 | 4–9 |
  | ALVO 20 mm, com pesos do braço | 7 v, 15,1 mm | 0 | 3 → 5 | 0,22–4,04 | 0–6 |

- **Por que não passa:**
  - Só a pose T (bind) fica sem face virada. Mesmo nela, os triângulos esticam até 2,3× (o limite é 1,6).
  - Nas poses do jogo os triângulos da barriga encolhem até 0,07× e viram de lado (dobras e pontas).
  - Na pior pose de empinar, a manga ainda fica 12–17 mm dentro do tronco.
  - Subir ~35 mm de pano numa malha de baixa densidade, sem refazer as arestas, amassa a malha.
- **O que falta, exatamente:**
  - Uma manga com ≤ ~10 mm de folga embaixo do braço na faixa de 8–12 cm do ombro (hoje 40–49 mm).
  - Mais arestas nessa faixa, para a manga dobrar sem virar faces.
  - Isso é remodelar a peça, não deslocar vértices.
- **Camiseta 9e0747:** nos .obj gravados do Vitor (BASE, BASE2, PUX, PUX2, A_S2), a camiseta tem 0 vértice dentro. Os 22,9–34,3 mm
  medidos no Play não caíram nos quadros gravados (só 1 .obj por medida). Para calcular a camiseta, é preciso gravar o .obj do
  quadro pior (o `p07_medir` grava o 1º quadro). Não feito.
- **Nada disso entra na V2.** A V2 mede a roupa e relata.
