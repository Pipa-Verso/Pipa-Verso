# Centro Reelo — planta técnica e entregáveis

Arquivo do mapa: `Centro_Reelo.blend` (nesta pasta). Gerador: `Pipa-Verse/tools/centro/gerar_centro_blender.py`.
Dados completos (prédios, escadas, interiores, vento, pontos de pipa, rotas): `Pipa-Verse/tools/centro/centro_dados.json`.
Plantas: `planta/planta_tecnica_construcoes.png` e `planta/planta_vento_pipa_rotas.png`. Vistas limpas: `vistas/realista/`.

Coordenadas: 1 unidade = 1 m. No Blender, X aponta para o leste, Y para o norte e Z para cima. No Unity a posição é (x, z, y).

## 1. Levantamento da demo

| Medida | Valor | Fonte |
|---|---|---|
| Andar / correr | 2,0 / 5,2 m/s | `Scripts/Jogador.cs:207` |
| Pulo / gravidade | 6,5 m/s / 22 m/s² | `Jogador.cs:207` |
| Escada (andando / correndo) | 0,6 / 1,35 m/s ao longo do lance | `Jogador.cs:211` |
| Escalar muro / laje | 0,25 a 2,4 m | `Jogador.cs:31-36` |
| Jogador (CharacterController) | altura 1,84; raio 0,32; degrau 0,2; rampa 50° | `Jogador.cs:27-28, 386-392` |
| Moradores | raio 0,36; altura ≈ 1,82; degrau 0,35 | `Morador.cs:16-18, 74-81` |
| NavMesh (bake) | raio 0,35; altura 1,8; degrau 0,45; rampa 50° | `Editor/MontarTudo.cs:173-176` |
| Linha da pipa | 50, 60 ou 70 m pelo carretel; sem teto de altura, a altura só é limitada pela linha | `Pipa.cs:32, 294-297`; `EstadoDemo.cs:107-109` |
| Vento | global, 7 m/s a 20 m, direção 20° (0 = −Z na Unity), rajadas 0,25; **não há zonas de vento no código** | `Vento.cs:9-13` |
| Lojas já existentes | Pipas do Zé, Modas Bela Vista, Barbearia do Tonho; Oficina só como ponto (sem interior) | `JogoInteriores.cs`, `reelo_city.json` |

O que não foi medido: o tempo real dentro do jogo. A travessia foi calculada com 5,2 m/s e precisa ser cronometrada no Play depois da importação.

## 2. Planta

- **Região:** 330 × 323 m, com limites X −164,8 a 164,8 e Y −161,5 a 161,2. As ruas chegam às quatro bordas para conectar os bairros vizinhos.
- **Avenida central:** norte–sul, com 4 faixas e 18 m de asfalto.
- **Bulevar:** leste–oeste, com 3 pistas e 2 canteiros de palmeiras.
- **Malha:** anel externo e 22 ruas internas, somando 29 trechos e 27 quadras. A calçada tem 3,2 m de largura e 0,15 m de altura, abaixo do degrau de 0,2 m do jogador.
- **Construções:** 120 prédios e 8 anexos com terraço. As alturas vão de 7,4 a 100 m, com mediana de 19 m.

| Faixa de altura | Prédios |
|---|---|
| até 10 m | 3 |
| 10–20 m | 76 |
| 20–40 m | 29 |
| acima de 40 m (torres) | 12 |

- **Torres-marco:** são 12, de 12 a 30 pavimentos.
  - A torre de vidro escura tem 100 m.
  - A torre bege do noroeste tem 93 m.
  - A torre do bulevar tem 80 m.
  - A torre redonda com cúpula tem 74 m.
  - As outras oito vão de 41 a 67 m.
- **Pé-direito:** o térreo tem 4,2 m. Os andares têm 3,0 m nos prédios comuns e 3,3 m nas torres.

## 3. Lista modular

| Módulo | Quantidade | Acessível? | Origem |
|---|---|---|---|
| Prédio comum (corpo, janelas, térreo comercial, toldos, sacadas, laje ou telhado) | 108 | térreo comercial é cenário; laje acessível pela escada de agarrar | gerador |
| Torre (bandas de vidro, montantes, marquise, casa de máquinas) | 12 | laje acessível pela escada de agarrar | gerador |
| Escada de agarrar | 111 | sim | malha `EscadaMao_4089` do `02_correcoes_0310.blend`, repetida a cada 7,5 m |
| Anexo com terraço + escada de laje (0,9 m; piso 0,27; espelho 0,1875; 16 por lance) | 8 (4 a 3 m, 4 a 6 m) | sim | gerador, medidas da escada de referência |
| Porta de loja / prédio, vasos | 138 / 132 | porta é cenário (exceto nos 5 interiores) | `AbGLB_*`, `PlantaGLB_*` da referência |
| Caixa d'água (Ø 0,9 + 0,1·H) | 1 por laje | não | `CaixaGLB` da referência |
| Poste 9 m (braço sobre a rua) | 72 | não | `PosteGLB_*` da referência |
| Árvores | 486 | não | `Elementos Cenario/Arvores` (palmeira, árvore de folhas, árvore de copa) |
| Interiores | 5 | sim | móveis de `Elementos Lojas` + busto de costura feito no gerador |

Interiores construídos. A frente tem porta real de 1,6 × 2,6 m e vitrines de vidro transparente.

| Interior | Onde | Conteúdo |
|---|---|---|
| Loja de pipas | fachada na avenida, quadra norte | balcão, caixa, rádio, painéis de parede, cestos, varetas, papel de seda, carretéis |
| Loja de roupas | fachada na avenida, quadra sul | araras, bustos na vitrine, espelho, provadores, expositor de chinelos, roupas dobradas, balcão |
| Lanchonete | esquina, quadrante sudoeste | balcão com banquetas, filtro de barro, quadro de cardápio, mesas |
| Oficina | rua lateral, quadrante sudeste | 2 bancadas, painéis de ferramentas, armários, engradados, quadro de avisos |
| Sede da Linha de Frente | quadrante sul, perto do núcleo | salão de treino com tatame, quadro negro, 2 salas reservadas no fundo |

As lojas da demo se chamam Pipas do Zé e Modas Bela Vista. As do Centro precisam de nome e função diferentes quando os interiores forem programados.

## 4. Travessia, vento e pontos de pipa

| Rota | Comprimento | Correndo (5,2 m/s) | Andando (2,0 m/s) |
|---|---|---|---|
| Direta norte–sul (calçada oeste da avenida) | 321 m | 62 s | 160 s |
| Direta leste–oeste (canteiro do bulevar) | 328 m | 63 s | 164 s |
| Alternativa pelas ruas do oeste | 424 m | 82 s | 212 s |
| Alternativa pelo leste | 461 m | 89 s | 231 s |

As rotas estão no Blender como curvas vermelhas na coleção `Rotas`. Elas não aparecem no render.

Os volumes de vento ficam na coleção `Vento`, em arame. Foram calculados a partir do vento global do jogo, que sopra para o sul-sudoeste.

| Tipo | Quantidade | Regra | Fator sugerido |
|---|---|---|---|
| Abrigo | 122 | esteira a sotavento de prédio com 12 m ou mais, com comprimento de 2×H (máx. 70 m); ruas que cruzam o vento entre prédios altos | 0,3 a 0,85 |
| Corredor | 10 | rua a até 35° do vento, com altura média dos vizinhos de 15 m ou mais | até 1,5 |
| Esquina | 24 | duas quinas laterais de cada torre com 40 m ou mais | 1,4 |

Há 18 pontos de soltar pipa:

- **8 nos terraços.** Têm banco e vaso.
- **10 no chão aberto.** Ficam a 8 m ou mais de qualquer prédio, fora de abrigo e sem prédio alto nos 25 m a barlavento.

Para o jogo usar esses volumes, o `Vento.cs` precisa de uma etapa nova. Ela deve multiplicar a velocidade pelo fator do volume em que a pipa está. Os volumes já estão no `centro_dados.json`, com centro, tamanho, giro e fator.

## 5. Divergências entre as imagens e a geometria

A vista de cima mandou na malha: a avenida, o bulevar duplo, o anel externo, as ruas internas e as torres. As quatro perspectivas foram usadas só para fachadas, alturas e densidade.

1. **Torres:** as perspectivas mostram as torres em posições e alturas diferentes entre si. Usei as posições da vista de cima, com uma torre de cada estilo das perspectivas: a de vidro escura, a redonda com cúpula, a bege com faixas e a de jardim no topo.
2. **Bulevar:** a vista de cima tem 3 pistas e 2 canteiros. As perspectivas mostram 2 pistas com 1 canteiro. Fiquei com a vista de cima.
3. **Linha de frente:** nas perspectivas, a primeira fileira tem sobrados amarelos de 2 a 4 andares com telhado de telha. A geometria tem prédios de 2 a 10 andares, e 45% dos de até 3 andares têm telha. Aparecem menos telhados laranja do que nas imagens.
4. **Esquinas do anel:** as esquinas são arredondadas na imagem e em ângulo reto na geometria.
5. **Fundo:** o horizonte de prédios ao fundo das perspectivas pertence aos bairros vizinhos e não foi modelado.
6. **Pátios:** as imagens mostram piscinas e jardins nos pátios. No lugar deles ficaram árvores e 10 pontos de pipa no chão.
7. **Terraços:** não aparecem nas imagens. Os 8 anexos com terraço vêm do pedido do HTML de ter terraços acessíveis.

## 6. Pendências

- Cronometrar a travessia no Play, depois da importação no Unity.
- Programar os volumes de vento no `Vento.cs`.
- Dar nome e função aos 5 interiores. Hoje eles são só arquitetura.
- Conectar as bordas aos bairros vizinhos.
