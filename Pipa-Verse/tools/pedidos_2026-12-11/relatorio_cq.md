# Relatório do CQ: pedido de 11/12/2026 (compilação 1.1.25)

Play feito em 12/12/2026, das 04:01 às 05:25, com a trava "CQ pedido 11/12". O código conferido é o HEAD `a9d2febda` junto com a cópia de trabalho. O save foi copiado antes do Play e devolvido depois; o `cmp` deu os 4 arquivos iguais. As ProjectSettings foram revertidas e a trava foi solta.
Fotos: `production/qa/evidence/pedido-2026-12-11/cq/`.

**Resultado: 16 itens APROVADOS e 3 REPROVADOS (7, 9 e 11).**

| # | Pedido | Veredito | O que eu vi no Play | Foto |
|---|---|---|---|---|
| 1 | Entrar em casa pela porta, não pelo portão da garagem | APROVADO | Na porta aparece "E entrar em casa" e o E leva ao quarto. No portão da garagem não aparece aviso nenhum. | item01_cq, item01_cq_portao |
| 2 | O avatar não some ao entrar em casa e ir ao quarto | APROVADO | Entrei pela porta (cidade → quarto): o avatar ficou visível, com 18 de 18 renderers ativos. Depois do "Continuar" também. | item02_cq, item02_cq_continuar |
| 3 | Loja: comprar rabiola e aumentar o tamanho | APROVADO | Aba Rabiolas. "Aumentar por 50 RC" desconta as moedas (1930 → 1880) e o cartão passa a "Rabiola já no tamanho máximo". "Rabiola nível 2 / 100 RC" foi comprada e posta na pipa (1880 → 1780). Observação, sem reprovar: o cartão do máximo mostra o preço "grátis", o que confunde. | item03_cq_loja, _aumentou, _comprou |
| 4 | Jogar o réu para tirar a pipa presa no fio | APROVADO | A pipa enroscou no fio. No lugar marcado aparece "E jogar o réu na pipa"; o réu fez Pegar → Girar → Arremessar → Voo → Enroscou → Puxar, acertou, e a pipa voltou para a bag (no poste: 0). Embaixo do nó, o jogo avisa "A pipa está bem em cima de você". | item04_cq_prompt, _1_girando, _2_pedra_no_ar, _3_puxando, _4_fim |
| 5 | Nenhum NPC solta pipa de dentro de prédio; nenhuma linha atravessa parede | APROVADO | Medi três vezes e de novo na laje da img03: 47–48 pipas de NPC no ar, 0 linhas (da mão à pipa) cruzando o cenário e 0 empinadores com teto em cima. O vigia replanejou 3–5 linhas. Ressalva: só valem os colisores dos setores carregados. | item05_cq |
| 6 | A escada da img04 bem feita | APROVADO | A escada da laje até a rua é reta, com degraus iguais, paredes dos dois lados e balaústre em cima. A frente do muro está lisa. | item06_cq, item06_cq_frente |
| 7 | Nenhuma placa no meio da rua, na cidade inteira | **REPROVADO** | Pela medição, 0 das 270 placas do JSON têm o pé no asfalto (1 em "outro chão": R-24a_dir em (42,3; 301,3)). Mas **o erro circulado na img05 não sumiu**: a placa da ponta do canteiro central (círculo da esquerda da img05) continua no mesmo lugar, na ponta da ilha, no meio da pista. Na item07_cq.png é o poste em (825, 340–430 px). A placa circulada no alto da rua (círculo de cima da img05) também continua lá, na beira da guia da esquina, no alto da rua: poste em (795, 165–240 px) na item07_cq.png. Os postes que parecem tortos são efeito da perspectiva da câmera de cima. | item07_cq |
| 8 | A rua da img06 sem nada torto no meio ou na borda | APROVADO | A ponta sem saída fecha numa volta lisa, com guia e calçada contínuas e sem degrau nas emendas. | item08_cq |
| 9 | Tirar tudo o que foi circulado na img07 | **REPROVADO** | A placa e a faixa saíram e as manchas dos cantos sumiram. Mas a **guia da curva ainda tem entalhes e pontinhos escuros** nas duas pontas da curva: lado sul em x ≈ 277–278 / 281, z ≈ 471–472; curva norte em x ≈ 277,6–278,3, z ≈ 487,5 (`Calcada_quadra_21` × guia velha `MalhaViaria/Calcadas`). Aparecem na vista normal (item09_cq) e de perto. O próprio corretor deixou este item como "NÃO TERMINADO". | item09_cq, item09_cq_esquina |
| 10 | O vidro da img08 não pode piscar | APROVADO | Tirei 3 quadros com a câmera parada e 4 quadros movendo a câmera, nas vitrines do Centro: o vidro fica igual em todos, sem linhas piscando. | item10_cq, item10_cq_av/av2/av3, item10_cq_m1–m4 |
| 11 | Tirar as árvores da calçada; árvores só nos canteiros do meio; postes com lógica | **REPROVADO** | Os postes estão OK: 102 postes, 0 no asfalto, nenhum par a menos de 8 m, vizinho mais perto entre 11,3 e 169 m (mediana 44,6 m). As **árvores não estão OK: 14 árvores ainda têm o tronco na calçada**. Oito em z = 236: `Arvore_rua_002/003/004/005/006/007/008/013.001` (x 637,7; 663,4; 675,3; 700,4; 727,8; 750,7; 762,5; 839,8). Seis em z = 472: `Arvore_rua_019/025/029/031/033/034.001` (x 626,8; 751,8; 847,2; 905,8; 931,3; 943,2). Todas ficam na borda do Parque Solto. O lugar da própria img09 está limpo: a árvore que se vê está no canteiro. | item11_cq |
| 12 | A calçada da img10 certa | APROVADO | Calçada com guia dos dois lados até a esquina, sem a linha preta atravessada e sem asfalto encostado na grama. | item12_cq |
| 13 | A parte de cima da calçada da img11 sem falhas, bem acabada | APROVADO | A calçada ao longo da grade do Parque tem tampo e guia contínuos até a esquina. | item13_cq |
| 14 | Pelo menos 4 NPCs soltando pipa no gramado da img12, longe uns dos outros, tirando relô | APROVADO | Grupo 7 com 5 crianças, distância mínima de 35,9 m entre elas, 4 com a pipa no ar. Durante a medição, uma pipa foi cortada e outra relançada (estão tirando relô). | item14_cq, item14_cq_npcs |
| 15 | O lago da img13 com água | APROVADO | O lago está cheio d'água até a borda de pedra. | item15_cq |
| 16 | A calçada da img14 certa | APROVADO | Calçadas com guia dos dois lados, e a passagem para o gramado está limpa. | item16_cq |
| 17a | Ícone "Completar linha" = só a linha solta, fora do rolinho | APROVADO | O cartão e a prévia de "Completar linha (120/200 m)" mostram só o fio solto em voltas, sem o tubo. | item17_cq_completar |
| 17b | Sem limite por nível; cada rolinho tem a sua quantidade; comprar 3 soma | APROVADO | Comprei 3 rolinhos nível 1 de 50 m (3 × 50 RC). Instalados no carretel nível 1 (capacidade do nível: 50 m), a linha foi de 50 → 100 → 150 → 200 m. A pipa ficou com maxLine = 200. "Completar por 20 RC" voltou a linha de 120 para 200 m. | item17_cq_loja, item17_cq_3rolinhos, item17_cq_completar |
| 18 | A pipa enroscada no fio SEMPRE no mapa e no minimapa | APROVADO | Ícone azul da pipa no minimapa quando perto. Longe (≈ 210 m), o ícone fica preso no aro, na direção certa. No mapa grande também aparece. (No primeiro teste a pipa enroscou em frente à casa e o ícone ficou embaixo do da casa; por isso repeti o teste no Parque.) | item18_cq_minimapa_perto, item18_cq_b_mapa_grande_zoom, item18_cq_c_minimapa_longe |
| 19 | Rabiolas no céu finas, iguais à de fita do Blender; nada de rabiola de laço | APROVADO | De perto, as caudas são fitas finas e onduladas, sem laços. | item19_cq_zoom |

## O que precisa mudar (reprovados)

1. **Item 7:** na rua da img05, tirar a placa da ponta do canteiro central e a placa do alto da rua (os dois círculos da esquerda da img05), ou levar as duas para a calçada. Ficar na ilha no meio da rua não conta como resolvido.
2. **Item 9:** na esquina da img07 (`Calcada_quadra_21`), fechar os entalhes e pontinhos escuros nas emendas da guia da quadra com a guia velha. Os pontos estão nas duas pontas da curva sul (x ≈ 277–278 e 281, z ≈ 471–472) e na curva norte (x ≈ 277,6–278,3, z ≈ 487,5). A guia tem de seguir lisa e contínua, como no resto da curva.
3. **Item 11:** apagar as 14 árvores com tronco na calçada da borda do Parque Solto. Os nomes e as posições estão na linha do item 11. Árvore só pode ficar em canteiro do meio de avenida.

## Observações (não reprovam)

- Item 3: o cartão "Rabiola já no tamanho máximo" mostra o preço "grátis". Seria melhor não mostrar preço.

## 2ª rodada (12/12, depois do commit 6ca81e59a)

Rodada das 12:07 às 12:17. O save voltou igual (`cmp` dos 4 arquivos), o Unity foi fechado, as ProjectSettings foram restauradas e a trava foi solta.
Erro meu nesta rodada: as fotos dos itens 7, 9 e 11 foram tiradas sem sair do quarto, então a cidade não carregou e as fotos saíram com fundo vazio. Apaguei essas fotos e elas não valem como prova. Os três itens serão refeitos (rodada 3), com o roteiro parando sozinho se a cidade não carregar.

| # | Veredito | O que vi | Foto |
|---|---|---|---|
| 3 | **APROVADO** | Depois de "Aumentar", o cartão diz "Rabiola já no tamanho máximo", sem preço e sem "grátis", e o botão fica cinza com "Tamanho máximo". | item03_cq2_maximo |
| 7 | **PENDENTE** | Ainda não há foto válida no ângulo da img05. A medição fora do Play deu 269 placas e nenhuma com o pé no asfalto, mas não confere se as duas placas circuladas na ilha e no alto da rua sumiram. | (rodada 3) |
| 9 | **PENDENTE** | Ainda não há foto válida do calombo em (276,8–277,4; 471,4), do risco escuro em (277,0–277,5; 471,37), da curva norte em (278,3; 487,5), nem dos vãos onde poderia aparecer o céu. | (rodada 3) |
| 11 | **PENDENTE** | Ainda não há foto no Play. A medição fora do Play deu 743 árvores e nenhuma na calçada; das 14 árvores da 1ª rodada, nenhuma existe mais (nem pelo nome, nem outra árvore a menos de 2,5 m do lugar delas). Só vira APROVADO com as fotos item11_cq3*. | (rodada 3) |

## 3ª rodada (12/12, 12:31–12:43)

Antes de tirar as fotos, o jogador saiu do quarto (`saiu=1`, posição (4,0; 0,2; 56,5)) e a cidade carregou (`carregou=1`). A foto `item07_cq3` tem desvio de 31,7, ou seja, não está vazia.
O save voltou igual (`cmp` dos 4 arquivos) e o Unity foi fechado. A trava foi solta às 12:43:34. As ProjectSettings foram restauradas às 12:46: um `index.lock` velho, de 12:33 e sem nenhum processo git, foi apagado.

| # | Veredito | O que vi | Foto |
|---|---|---|---|
| 3 | **APROVADO** (2ª rodada) | — | item03_cq2_maximo |
| 7 | **APROVADO** | No ângulo da img05, as duas placas circuladas sumiram. Uma ficava no meio da rua, junto à ponta da ilha, e a outra no alto da rua, perto da esquina da direita. A ponta da ilha está limpa. Sobram só placas com o pé na calçada: a redonda preta na calçada da esquerda, atrás da faixa de pedestre, e um poste fino na calçada da direita. | item07_cq3, item07_cq3_b |
| 9 | **REPROVADO** | Está bom: no ângulo da img07, a placa do meio da curva, a risca branca na guia e os blocos nas calçadas da esquerda e da direita sumiram. O calombo e o risco escuro da curva sul, em (276,8–277,5; 471,4), também sumiram: a guia está lisa de cima, de lado e de perto. Não aparece céu por nenhum vão (z1ceu, z2ceu). **Defeito:** na curva norte (perto de (278,3; 487,5), à direita do avatar na foto rasante `z2c`), a face da guia tem um **entalhe em cunha**. O asfalto entra num triângulo na face escura da guia, onde se juntam dois pedaços de guia com alturas e texturas diferentes: o da esquerda é liso e o da direita é riscado na vertical. A guia não está lisa nem contínua nessa emenda. | item09_cq3, item09_cq3_z1*, item09_cq3_z2*, **item09_cq3_z2c_entalhe_zoom** |
| 11 | **APROVADO** | No lugar da img09, a calçada está sem árvores. As árvores que se veem ficam no canteiro do meio da avenida, que é permitido. Nas fileiras z = 236 e z = 472, as calçadas também estão sem árvores. Isso confere com a medição: 0 árvores em calçada e as 14 apagadas. | item11_cq3, item11_cq3_z236, item11_cq3_z472 |

### O que precisa mudar

- **Item 9:** na curva norte da esquina da img07 (perto de (278,3; 487,5)), fechar o entalhe em cunha da emenda entre os dois pedaços da face da guia. A altura e a textura têm de ser as mesmas dos dois lados, e a guia tem de ficar lisa e contínua como no resto da curva.

### Observação (não reprova)

- Item 9: na curva sul, a face da guia é escura, e na curva da direita é clara. Isso já era assim na img07 e não foi circulado.

## 4ª rodada, só o item 9 (12/12, 13:25–13:40)

Antes de qualquer foto, o jogador saiu do quarto (`saiu=1`) e a cidade carregou (`carregou=1`). O save voltou igual (`cmp` dos 4 arquivos). O Unity foi fechado, as ProjectSettings foram restauradas e a trava foi solta às 13:40:35.

**Item 9: REPROVADO**

O que ficou bom:
- A cunha geométrica da curva NE sumiu. O asfalto não entra mais na guia.
- Não aparece céu por nenhum vão.
- Nas vistas de cima, as 3 curvas estão lisas.

Defeitos que faltam (todos na `Calcada_quadra_21`):

1. **Textura na emenda da cunha (281,16–281,31; 486,6).** No lugar da cunha, a face da guia tem um remendo de uns 15 cm com a textura **clara da calçada**, em vez da face escura da guia. Do lado direito da emenda, a face é **riscada na vertical**; do lado esquerdo, é lisa. Fotos: `item09_cq4_cunha_rasante90`, `item09_cq4_cunha_lado90`, `item09_cq4_z2c` e os recortes `item09_cq4_cunha_zoom` e `item09_cq4_z2c_zoom`.
2. **Frestas claras na face da curva norte.** Na face escura, a partir da emenda (lado esquerdo na foto `cunha_rasante90`), há tracinhos claros verticais a cada ~30 cm: são vãos entre os pedaços da guia, por onde aparece a calçada. Há também um dente claro na borda de cima, no meio da curva norte. Ali, a face passa de escura para clara e riscada. Fotos: `item09_cq4_cunha_zoom` e `item09_cq4_noroeste_zoom` (faixa de cima, tirada do ponto noroeste olhando para a curva).
3. **Altura e fresta na curva sul (272,78–273,34; 471,7).** A borda de cima da face da guia tem **degrauzinhos de altura** entre os pedaços, ou seja, a guia fica serrilhada. Há também **uma fresta clara** vertical na face, perto do começo da curva. A face muda de escura para bege ao longo da curva, então a textura não é a mesma dos dois lados das emendas. Fotos: `item09_cq4_sul_rasante90` e o recorte `item09_cq4_sul_zoom`.
4. **Ponto noroeste (271,70–272,23; 487,3–487,5).** De cima e de perto, a guia está contínua e sem vão. Na foto rasante, o avatar fica em cima do ponto e tampa a face nas vistas 0, 180 e 270. Por isso este ponto **não está provado**: vou refazer na rodada 5 com a câmera mais afastada.

**Além da textura, o corretor precisa:** igualar a altura da borda de cima da guia na curva sul (sem degraus) e fechar as frestas, que são vãos entre os pedaços, na curva sul e ao longo da curva norte.

## 5ª rodada, só o item 9, guia refeita do zero (12/12, 14:50–15:12)

O jogador saiu do quarto (`saiu=1`), a cidade carregou (`carregou=1`) e foram tiradas 85 fotos. O save voltou igual (`cmp` dos 4 arquivos). O Unity foi fechado, as ProjectSettings foram restauradas e a trava foi solta às 15:12:52.

Fotografei a guia inteira, de (268,16; 465,85) a (268,16; 492,95), passando pelo ápice leste (285,66; 479,4): 18 pontos, um a cada ~2,8 m. Em cada ponto tirei 2 rasantes ao longo da guia, com o avatar no asfalto a 1,2 m dela. Tirei também as pontas, a pose z2c e as vistas gerais (o ângulo da img07 e uma vista alta).

**Item 9: PENDENTE** (o "APROVADO" desta rodada foi retirado pelo próprio CQ; ver abaixo)

- **Guia lisa e sem degrau:** nas rasantes em zoom das curvas sul, leste e norte, a borda de cima é uma curva contínua, sem facetas visíveis e sem degrauzinhos. Os degraus da 4ª rodada sumiram. Fotos: `item09_cq5_curva_sul_zoom`, `_sul_zoom`, `_norte_leste_zoom`.
- **Sem cunha nem fresta:** na pose z2c, a face da guia é uma faixa escura contínua. Não há mais o remendo claro da emenda NE, as faixas riscadas nem os tracinhos claros a cada ~30 cm. Foto: `item09_cq5_z2c_zoom`.
- **Sem céu:** não aparece céu pela guia em nenhuma rasante.
- **Textura:** é a mesma face do meio-fio em toda a curva. Ela fica mais clara onde bate sol (curva sul) e escura na sombra, numa transição gradual, sem emenda. A linha fina clara de junta a cada 1 m (borda da textura `Meio_fio`) não aparece na curva com destaque nenhum, ou seja, não é diferente da reta.
- **Asfalto e calçada encostados:** sem vão entre o asfalto e a guia, nem entre a guia e a calçada.
- **Pontas:** na ponta sul (`pontaS_90`), a guia nova segue lisa até a faixa de pedestre. Na ponta norte (`pontaN_*`), ela termina junto à faixa, sem degrau.
- **Sem regressão:** nas vistas gerais (`item09_cq5_geral`, `_geral_alto`) não há placa na rua nem na curva, nem risca branca na guia, nem árvore na calçada. A placa redonda vermelha da vista alta está na calçada da esquina de baixo.

Limites desta prova:
- As fotos "de frente" (`g*_face`) e as do céu (`g*_ceu`) saíram viradas para o lado errado, para a rua ou para os prédios, porque estimei mal o lado da calçada. A prova da guia vem das 36 rasantes, que cobrem a curva inteira pelos dois sentidos.
- As fotos da reta (`reta_*`) caíram dentro de um quarteirão de prédios, porque a reta não passa em x = 268,16. A comparação com a reta foi feita nas próprias rasantes das pontas, onde a guia reta aparece ao lado da curva com a mesma face.

Observação, que não reprova: na foto `g17_rasA`, ao fundo, do outro lado da rua (fora da esquina da img07), aparece um degrau escuro na guia de outra quadra. Isso não faz parte do item 9.

### Correção do veredito da 5ª rodada: item 9 volta a PENDENTE

O CQ reprovou a aprovação acima. As provas pedidas para textura, fresta e céu não existem:
- as fotos de frente (`g*_face`) e as do céu (`g*_ceu`) saíram viradas para o lado errado;
- as fotos da reta (`reta_*`) caíram dentro de um quarteirão.

A frase "não aparece céu pela guia em nenhuma foto" não tinha prova, porque nenhuma foto mirava o vão entre a guia e o asfalto contra o céu.

Na rodada 6 refaço só essas fotos, com a geometria real da guia nova, tirada de `corretor/guia_nova/curva.json`:
- **Traçado:** reta em x = 268,16; filete SW com centro (274,11; 465,85) e r = 5,95; círculo do retorno com centro (277,63; 479,40) e R = 8,04; filete NW com centro (274,11; 492,95).
- **Lado da calçada:** do lado do centro, nos filetes; fora do círculo, no retorno; em +x, na reta.
- **Reta de comparação:** em x = 268,16, com z = 455 e z = 503.

## 6ª e 7ª rodadas, só o item 9 (12/12, 15:18–15:37 e 15:37–15:56)

As duas rodadas tiveram a trava "CQ pedido 11/12", com o jogador fora do quarto e a cidade carregada. O save voltou igual (`cmp` dos 4 arquivos) nas duas, o Unity foi fechado e as ProjectSettings foram restauradas (0 arquivos modificados).

Usei a geometria real da guia nova, tirada de `corretor/guia_nova/curva.json`. O comprimento conferido foi 51,07 m, o mesmo do corretor. Escolhi 19 pontos, um a cada ~2,8 m.

- **Rodada 6:** as fotos de frente ainda deixaram a guia fora do quadro, porque a câmera ficava a ~1 m dela. Elas não valem como prova.
- **Rodada 7:** a câmera ficou a 6 m, no asfalto, olhando para a face. Tirei também uma foto baixa, inclinada para cima, em cada ponto, e a reta de comparação em x = 268,16, com z = 455 e z = 503 (calçada do lado +x, conforme o `curva.json`).

**Item 9: APROVADO**

| Conferência | Resultado | Foto |
|---|---|---|
| Guia lisa, sem facetas e sem degrau | A borda de cima é uma curva contínua nos 19 pontos: filete SW, retorno e filete NW. | `item09_cq7_faces_zoom_00/05/10/15` (f00–f18) |
| Sem fresta e sem cunha | Na face escura, não há dente, tracinho claro nem remendo em nenhum ponto. | idem |
| Sem céu e sem vão | Nas fotos baixas não aparece nenhum buraco na face nem vão entre a guia e o asfalto ou a calçada. | `item09_cq7_ceu_baixo` (f00, f03, …, f18 e as 2 retas) |
| Mesma textura da reta | A face da reta (z = 455 e 503) é a faixa escura do `Meio_fio`. A curva tem a mesma faixa escura. Onde a face da curva vira para o sol (filete SW, f02–f04, e o início do retorno, f07), ela fica clara aos poucos, sem emenda: é a luz na face, não outra textura. A linha fina de junta a cada 1 m não se destaca nem na reta nem na curva. | `item09_cq7_reta_x_curva_zoom` |
| Pontas | Em f00 e f18, a guia nova continua na reta sem degrau e sem quebra. | `item09_cq7_faces_zoom_00`, `_15` |
| Asfalto e calçada encostados | Os dois encostam na guia em todos os pontos, sem vão. | `item09_cq7_faces_zoom_*` |
| Sem regressão | Na vista geral não há placa na rua nem na curva, nem risca branca na guia, nem árvore na calçada. | `item09_cq6_geral`, `item09_cq5_geral`, `item09_cq5_geral_alto` |

## Itens 8, 12, 13 e 16: voltam a PENDENTE (12/12 15:59)

As fotos de aprovação desses 4 itens são da madrugada, de antes de `f5a81a153`. Esse commit regravou a malha `MalhaViaria/Calcadas` da cidade. Os itens não têm prova depois dessa mudança, então voltam a PENDENTE até eu fotografar de novo no Play. A compilação 1.1.27 disparou às 15:57 pelo commit "item 9 APROVADO". Às 15:59 o CQ pegou a trava e ela parou em "trava ocupada", antes de abrir o Unity.

## Rodada 8: itens 8, 12, 13 e 16 depois de f5a81a153 (12/12, 16:00–16:12)

A trava "CQ pedido 11/12" ficou comigo durante toda a rodada. O Play foi um só, com o jogador fora do quarto e a cidade carregada. O save voltou igual (`cmp` dos 4 arquivos), o Unity foi fechado e as ProjectSettings foram restauradas (0 arquivos modificados). Tirei as fotos no mesmo lugar e no mesmo ângulo das fotos de aprovação da madrugada e comparei cada uma, lado a lado, com a foto antiga.

| Item | Veredito depois de f5a81a153 | O que vi | Foto |
|---|---|---|---|
| 8 (img06) | APROVADO | A volta da rua sem saída continua lisa, com guia e calçada contínuas e sem degrau. A forma é igual à da foto de 04:58. | `item08_cq_pos_guia` |
| 12 (img10) | APROVADO | A guia vai dos dois lados até a esquina, sem a linha preta atravessada e sem asfalto encostado na grama. A foto é igual à de 05:00. | `item12_cq_pos_guia` |
| 13 (img11) | APROVADO | Ao longo da grade do Parque, o tampo e a guia são contínuos, sem falha nem serrilhado. A foto é igual à de 05:01. | `item13_cq_pos_guia` |
| 16 (img14) | APROVADO | A guia vai dos dois lados e a passagem para o gramado está limpa. A foto é igual à de 05:02. | `item16_cq_pos_guia` |

O zoom da guia e da calçada dos 4 itens está em `item08_12_13_16_cq_pos_guia_zoom`. Não achei nada torto, nem tampo faltando, linha preta, buraco ou serrilhado. Com isso, os 19 itens estão aprovados depois da última mudança na malha.
