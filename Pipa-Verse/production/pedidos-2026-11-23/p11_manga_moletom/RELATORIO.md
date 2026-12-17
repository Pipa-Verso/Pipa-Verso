# P11 — manga do moletom rec7sgn6 (axila) — retomada de 25/11/2026: 3 iterações medidas, NÃO convergiu

**Estado: nada pronto para aprovar. Nenhuma forma nova foi aplicada no Blender. Nada foi ao Unity.**
Parado pela regra do coordenador ("3 iterações medidas sem convergir: pare e traga a tabela com a causa").

## O que mudou nesta retomada (e vale para quem continuar)
1. **A régua da pele estava errada, e agora é exata.** A pele "levada pelos ossos da roupa" (método do P07 e meu, antes) errava 3,4–5 mm
   de mediana e até 15–38 mm na axila. Causa: a forma "menino" (`FormaCorpo.cs`) é aplicada em tempo de execução à pele, à roupa e às juntas.
   `tools/pedidos_2026-11-23/p11_manga_moletom/p11_menino.py` reproduz essa conta fora do Unity. Com ela, o ajuste dos ossos no .obj da
   roupa fecha em 0,00–0,01 mm em todos os quadros, e a pele prevista bate com a **pele real gravada** (quadro NAT5_PIOR, do P07 V2) em
   0,01 mm — e dá exatamente o mesmo conjunto de vértices dentro (16 na peça, 13 na axila/manga).
   Consequência: a "não convergência" da madrugada (roupa × pele piorando) era em boa parte erro da régua.
2. **Linha de base verdadeira (original, régua exata).** O original já entra na PELE na axila, não só no tronco da peça:

   | quadro | manga × tronco (régua P07) | roupa × pele na axila/manga | roupa × pele, peça inteira |
   |---|---|---|---|
   | repouso (forma menino) | 0 | 0 | 4 |
   | R_parado (pipa parado) | 3 v, 13,3 mm | 0 | 5 |
   | BASE (empinando) | 3 v, 12,9 mm | 2 | 7 |
   | BASE2 (empinando) | 11 v, 34,1 mm | 26 (até ~20 mm) | 30 |
   | PUX (puxando) | 3 v, 13,3 mm | 0 | 5 |
   | PUX2 (puxando) | 5 v, 17,3 mm | 0 | 2 |
   | V25 (puxando) | 0 | 0 | 3 |
   | NAT5 (jogo normal) | 3 v, 13,8 mm | 2 | 7 |
   | NAT5_PIOR (pior quadro, pele real) | 6 v, 22,6 mm | 13 (até ~17 mm) | 16 |

   Fora da axila a peça inteira conta também gola/barra/punho, onde a pele usa ossos que a peça não tem (pernas, mãos, cabeça): lá a régua NÃO é exata.
3. **Quadros medidos: só os que existem gravados** (pipa parado, empinando, puxando a linha, jogo normal). **Andar, idle e sentado não têm
   .obj gravado** — não foram medidos. Pele × pele não foi medida por mim (a pele não muda; o P07 mediu 0,0 mm).

## As 3 iterações (resolvedor `p11_duas.py`: as duas restrições juntas, forma + pesos da pele; malha com os loops)
Soma dos 8 quadros de jogo. "Régua dura" = só os vértices da própria costura ficam de fora.

| iteração | o que muda | manga × tronco, régua P07 (antes: 34 v, até 34,1 mm) | manga × tronco, régua dura | roupa × pele na axila/manga (antes: 43 v) | malha no repouso (triângulos da faixa, área nova/original) | silhueta |
|---|---|---|---|---|---|---|
| 1 | pesos = pele no ponto mais perto; correções alisadas e 8 voltas finais sem alisar | 5 v (BASE2 3 v 6,8 mm; PUX2 2 v 6,1 mm; 0 nos outros 6) | 27 v, até 8,0 mm | 12 v, **0 novos** (todos já eram do original, fora da faixa: ombro direito com o braço erguido, punho, cotovelo) | **amassada**: 188 triângulos fora de 0,6–1,6, 31 faces viradas | não medida |
| 2 | campo por ajuste suave com alvo acumulado | não chegou à tabela: divergiu (interrompida na volta 30) | 16–28 v | 17–30 v, até 36 mm | **pior**: 0,02–13,5×, 242 fora; deslocamento crescendo até 75 mm | — |
| 3 | pesos = transição braço/tronco (pele do braço e pele do tronco, misturadas pela distância); sempre alisado | 6 v em 6 quadros (1 v cada, 1,6–2,3 mm); 0 em BASE2 e V25 | 31 v, até 7,2 mm | 14 v, 2 novos (BASE2 26→10; pior quadro 13→4; 0 nos outros) | **amassada**: 0,01–12,5×, 168 fora, 31 faces viradas | repouso 7,8 mm; nas poses 14–41 mm (frente/trás) |

Retratos da iteração 3: só os pesos novos, sem mexer na forma (volta 0) — manga × tronco régua P07 2–3 v (1,4–7,9 mm) em 6 quadros, mas
BASE2 33 v / 21,7 mm e pior quadro 22 v / 14,7 mm; roupa × pele BASE2 26→51. Na volta 5: régua P07 0 v em 5 quadros, BASE2 21 v / 11,5 mm,
pior quadro 8 v / 8,8 mm; malha já com 94 triângulos fora (0,18–3,26×).

## Causa de não fechar
- **As restrições são atingíveis; a malha é que não aguenta o jeito como cheguei lá.** Nas iterações 1 e 3 as duas medidas ficam perto de zero,
  mas a correção se concentra em ~190 vértices com deslocamentos de 25–55 mm e amassa a faixa (área 0,01–12×, faces viradas).
- Motivo provável (não provado): a correção de cada vértice é calculada na pose e levada ao repouso pela inversa da transformação dele naquele
  quadro. No fundo da cava os pesos misturam braço e tronco, essa transformação fica quase achatada e a inversa multiplica a correção.
  Próximo passo que eu tentaria: passo limitado (≤ 2 mm por volta, sem inversa) e campo suave por ajuste, medindo a área a cada volta.
- **Pesos são a alavanca principal** (como o coordenador previu): sem eles a roupa entrava na pele ao subir a manga; com eles a pele sai.
  Mas só pesos não basta (BASE2 e o pior quadro pioram).
- O que sobra na pele mesmo com a faixa resolvida é do original e fica FORA da axila: frente/topo do ombro direito com o braço erguido
  (10 v, 4–14 mm), punho esquerdo (3 v) e dobra do cotovelo (1 v). Zerar "a peça inteira" exige mexer no ombro, que o pedido mandava manter.
- A medida (3) de área **nas poses** e a linha "repouso" das tabelas dos .log têm defeito meu ainda não explicado (acusa 0,70–1,52× em
  triângulos subdivididos sem mexer em nada); os números de malha acima vêm da conta do próprio resolvedor (mesma topologia antes × depois), que é confiável.
- Polígonos: os +572 vértices (+1.060 triângulos) continuam sem prova de que são necessários; não testei sem os loops.

## O que existe em disco
- `Avatar/APROVAR_manga_moletom_2026-11-25.blend` — **inalterado desde 02:34** (commit `7ebde2f12`): original + cópia só com os loops; forma e pesos do original.
- Scripts em `tools/pedidos_2026-11-23/p11_manga_moletom/`: novos `p11_menino.py` (forma menino exata) e `p11_duas.py` (resolvedor);
  `p11_medir.py` agora usa a régua exata; `p11_forma.py`/`p11_varrer.py` são da abordagem antiga (régua antiga da pele, não usar).
  `p11_gerar_unity.py` e `P11_ImportarMangaMoletom.cs` continuam nunca executados. Logs das 3 iterações em `medidas/duas_it*.log` (ficam só em disco: `.log` e `medidas/` estão fora do git).

## O que NÃO foi feito
- Forma/pesos aplicados no Blender, capturas antes × depois, .bat de reabrir, medida em andar/idle/sentado, a camiseta 9e0747.
- Unity: nenhum arquivo em `PipaVerse-Unity63/Assets` criado ou alterado (os dois .asset do moletom seguem com data de 13/10); trava nunca tomada; Blender não foi reaberto nesta retomada.

## Commits (locais, sem push)
- `02c814256` relatório e scripts da 1ª parada; `7ebde2f12` o .blend parado e 4 capturas (exigência do controle de qualidade); `afa75a241` hashes; e o commit desta retomada (relatório e scripts).

---

# 2ª rodada de 3 iterações (25/11, ~04:15–04:35) — passos pequenos no repouso: NÃO fechou; melhor estado sem amassar = iteração 5

Método (ordem do coordenador): pesos pela transição braço/tronco; correção levada ao repouso SEM inversa; ≤ 2 mm por volta, passo e campo
alisados; a cada volta área (0,6–1,6) e faces viradas conferidas — volta que amassa é desfeita e o passo cai à metade. Régua exata (forma menino).
Medida de área consertada: comparação triângulo a triângulo na MESMA topologia (a busca do "pai" pelo UV errava: as duas mangas dividem o UV).

| iteração | malha | manga × tronco (régua P07), 8 quadros | roupa × pele na axila/manga | repouso: área / fora de 0,6–1,6 / viradas | silhueta no repouso | mexeu |
|---|---|---|---|---|---|---|
| 4 com loops | +572 v | 0 em 6; BASE2 10 v 11,4 mm; pior quadro 2 v 5,4 mm | BASE2 26→36; pior quadro 13→11 | 0,65–2,61 / 31 / 0 | 10,4 mm | 274 v, ≤ 17,5 mm |
| 4 sem loops | original | 0 em 7; BASE2 3 v 10,8 mm | 0 em 6; BASE2 26→19; pior quadro 13→6 | 0,78–1,68 / 3 / 0 | 7,1 mm | 288 v, ≤ 12,7 mm |
| **5 sem loops, folga 1 mm** | original | **0 em 7; BASE2 3 v 13,0 mm** | **0 em 6; BASE2 26→20; pior quadro 13→6** | **0,87–1,48 / 0 / 0** | **2,8 mm** | 198 v, ≤ 8,1 mm |
| 6 sem loops, faixa livre larga | original | 0 em 7; BASE2 3 v 10,1 mm | igual à 5 | 0,83–1,50 / 0 / 0 | 9,9 mm | 462 v, ≤ 13,2 mm |

- **Loops (+572 vértices): ficam FORA.** Sem eles converge melhor e a malha fica mais limpa.
- **O que sobra NA AXILA (critério): só no quadro BASE2.** Manga: v1893, v1894, v1972 (3 v). Pele: frente da cava esquerda v1514, v1516/v1992;
  fundo da cava v1984, v1985/v2041, v1986 (9–16 mm); e 3 novos na frente da cava direita v1342/v1395/v1398 (11 mm; listagem da iteração 4 sem loops,
  as iterações 5 e 6 dão as mesmas contagens). Nos outros 7 quadros gravados a axila está em 0 nas duas medidas.
- **Fora da axila, à parte (não mexi; é do original):** ombro direito com o braço erguido v1399, v1406–v1408, v1410, v1418–v1421, v1423 (10 v, 3–12 mm);
  punho esquerdo v1781, v1787, v1790 (3 v, ~10 mm); cotovelo esquerdo v1884, v1885, v1888 (3 v, 7–15 mm — são 3, não 1 como eu tinha dito).
- **Causa de travar:** os vértices do fundo da cava estão 9–16 mm DENTRO da dobra fechada (braço contra tronco) em BASE2. A correção que uso
  para a pele empurra para a superfície de pele mais perto — que, dentro da dobra, pode ser a do outro lado; eles não saem (12 v parados por 100 voltas,
  com passo aceito de até 2 mm: não é mais o limite de área). Falta dar a esses vértices uma direção de saída certa (para fora da dobra: mais folga da
  pele no repouso, como o original, que deixa a costura 33 mm abaixo da axila), ou pesos que os mantenham no meio do vão.
- **AVISO — silhueta NAS POSES: 23–39 mm (frente/trás) em 6 dos 8 quadros**, com a malha em repouso quase igual (2,8 mm). Vem dos pesos novos: a barriga
  da manga recebe uma parte de peso do tronco e fica para trás do braço. É o mesmo tipo de mudança visível que reprovou o AxilaRoupa no Play (38–59 mm).
  O critério desta rodada só limitava a silhueta no repouso; não dou isso por bom sem o coordenador decidir.

## Clipes andar / idle / sentado (acréscimo ao critério) — AINDA NÃO MEDIDOS
- Clipes reais dos NPCs: `Resources/AnimacoesJogadorGenies/andar.anim`, `idle.anim`, `idle_peso.anim`, `sentado.anim` (humanoides; `sentado_conversando` não existe lá).
- Não reproduzo o retarget humanoide fora do Unity; escrevi `tools/ue/rs/p11_quadros.cs` (grava as matrizes dos ossos de todos os quadros, sem câmera/foto),
  compilado a seco com 0 erros (`p11_compilar.py`, `compilacao_p11_quadros.txt`).
- **Vaga P11_QUADROS de 04:24: limpa, mas NÃO gravou** (251 s; save devolvido cmp_ok 5e2f9d40…; Unity fechado; trava solta; linha apagada; 0 asset tocado).
  O script exigia o nome exato da malha da pele e não achou corpo no setor da Vila — erro meu. 2ª versão: escolhe o corpo pelos OSSOS e, se falhar,
  devolve a lista do que existe. Compilada a seco (0 erros). Linha reposta na fila em 2º lugar ("P11_QUADROS (2ª vez …)"); roteiro: `vaga_P11_QUADROS.sh`.

## Estado
Nada aplicado no Blender (`.blend` de 02:34 intacto), nada em Assets. Parado pela regra das 3 iterações.

---

# 3ª rodada de 3 iterações (25/11, ~04:35–04:58) — FORMA primeiro, pesos originais, silhueta nas poses no critério: NÃO fechou

Regra nova (coordenador): faixa estreita (barriga da manga + lateral do tronco sob a cava), sem loops, pesos originais; a manga sai na direção da
pele do BRAÇO e o tronco da peça na direção da pele do TRONCO; folga da pele 2 mm; passos ≤ 2 mm; área 0,6–1,6 e 0 face virada conferidos a cada volta.

| iteração | o que muda | manga × tronco (régua P07), 8 quadros | roupa × pele na axila/manga | repouso: área / viradas / silhueta | silhueta NAS POSES (pior vista) | mexeu |
|---|---|---|---|---|---|---|
| 7 | só forma, teto 10 mm por vértice | 0 em 4; R_parado 2 v 5,7; BASE2 6 v 18,8; PUX2 2 v 10,0; pior quadro 3 v 11,8 mm | sem ganho (BASE2 26→26; pior quadro 13→11; PUX 0→2) | 0,84–1,49 / 0 / 8,9 mm | **12,6–19,0 mm em 5 quadros**; ≤ 10 em BASE2, NAT5 | 161 v, ≤ 10,0 mm |
| 8 | só forma, sem teto | 0 em 4; R_parado 2 v 5,9; BASE2 6 v 17,3; PUX2 2 v 10,8; pior quadro 2 v 11,6 mm | sem ganho | 0,78–1,50 / 0 / 9,2 mm | **13,6–21,2 mm em 6 quadros** | 161 v, ≤ 11,5 mm |
| 9 | forma + pesos ≤ 15% por vértice, faixa livre larga | 0 em 5; BASE2 6 v 15,5; PUX2 2 v 12,2; pior quadro 2 v 11,7 mm | BASE2 26→27; pior quadro 13→12; BASE/NAT5 2→0 | 0,72–1,50 / 0 / 10,6 mm | **18,4–24,4 mm em 7 quadros** | 353 v, ≤ 12,5 mm; 316 pesos |

As três param no mesmo ponto: o resolvedor chega ao teto de área (1,50) com 11–13 mm de deslocamento e não avança mais.

## Resposta franca: com esta topologia e este critério a peça NÃO admite solução
1. **O critério se contradiz nesta peça.** O que entra no tronco é a barriga da manga, que é parte do contorno que se vê. Tirar 13–34 mm de
   sobreposição muda o contorno na mesma ordem: com só 10 mm de forma a silhueta nas poses já vai a 12,6–19,0 mm (iteração 7), e com os pesos
   vai a 23–39 mm (iteração 5). "0 vértice dentro" e "silhueta ≤ 10 mm em todas as poses" não cabem juntos; a conta é: manga cede ≤ 10 mm +
   lateral do tronco cede ≤ 10 mm = 20 mm, contra 13–17 mm em 6 quadros (caberia por pouco) e 22,6 mm (pior quadro) e 34,1 mm (BASE2), que não cabem.
2. **A malha não tem pano para andar mais que ~12 mm numa faixa estreita** sem esticar acima de 1,5× (provado nas iterações 7–9), e alargar a
   faixa leva a mudança para onde se vê.
3. **Roupa × pele na dobra (BASE2, 26 v; pior quadro, 13 v) é do original** e a forma, sozinha, não a tira: nesses quadros o braço fecha contra o
   tronco e a costura da cava fica dentro da dobra. Só pesos tiram (iteração 5: 26→20, 13→6), ao preço da silhueta.
4. **O que seria preciso mudar (não comecei nada disso):**
   - ou o critério: aceitar silhueta nas poses de até ~25–40 mm só na face de baixo da manga/axila (a solução da iteração 5 — pesos — já dá 0 manga × tronco
     em 7 de 8 quadros com malha limpa e 2,8 mm no repouso);
   - ou a peça: outro corte — cava mais alta e manga mais estreita junto ao ombro (é uma peça visivelmente diferente, para o Eduardo aprovar como modelo novo),
     com retopologia da axila (anéis de arestas em volta da cava, que hoje é uma malha de triângulos sem anéis);
   - ou a pose: BASE2 e o pior quadro são os quadros em que o braço esquerdo fecha mais contra o tronco; abrir esse braço na animação (como o P07 fez
     na puxada) reduz a sobreposição na origem — isso é do P07/P04_PELE_BRACO, não desta peça;
   - ou esconder: a pele sob o moletom já é escondida pelo `escondeBase` da peça; estender a máscara à dobra da axila tira o que aparece de pele, mas
     não zera a medida da lei.
5. **Menor sobra alcançada sem amassar:** iteração 5 (pesos pela transição braço/tronco + 8 mm de forma): manga × tronco 0 em 7 quadros (BASE2 3 v, 13,0 mm);
   roupa × pele na axila 0 em 7 quadros (BASE2: 9 v na dobra + 3 novos na cava direita); área 0,87–1,48; 0 face virada; silhueta 2,8 mm no repouso —
   **reprovada pelo critério novo** (silhueta nas poses 23–39 mm).
   Dentro do critério novo completo (silhueta ≤ 10 mm também nas poses) **nenhuma** das 9 iterações passa; a que menos muda é a 7 (≤ 10 mm de forma),
   e mesmo ela dá 12,6–19,0 mm de silhueta em 5 quadros e deixa 2–6 vértices da manga em 4 quadros.

## Clipes andar / idle / idle_peso / sentado
Continuam NÃO medidos: a linha "P11_QUADROS (2ª vez …)" está na fila (2ª posição às 04:58); o script corrigido está compilado a seco. Quando eu for chamado,
rodo `vaga_P11_QUADROS.sh` (≤ 5 min) e meço o original nesses clipes com a régua exata.

## Estado
Nada aplicado no Blender (`.blend` de 02:34 intacto), nada em Assets. Parado pela regra das 3 iterações.

---

# POSE (25/11, ~05:00–05:25) — vaga P11_QUADROS2 gravou; braço aberto resolve os quadros de pipa; andar/idle/sentado são outro problema

## Vaga P11_QUADROS2 (04:59, 174 s)
Gravou de fato `medidas/p11_ossos_unity.txt` (6,26 MB): corpo AvatarJogador, menino, base recmdZ4c4ENEO817, vestindo o moletom; 78 ossos por quadro;
**andar 36, idle 76, idle_peso 76, sentado 51, pipa_parado 76, puxar_linha 76 quadros** (`sentado_conversando` não existe em Resources/AnimacoesJogadorGenies).
0 "error CS"; save devolvido `cmp_ok` 5e2f9d40…; Unity fechado; trava solta; linha apagada; nenhum asset/cena alterado.
**Prova fora do Unity:** as malhas assadas no quadro do meio de cada clipe batem com a minha conta em 0,003 mm de mediana (máx 0,005 mm), pele e moletom.
Os clipes são amostrados crus (`SampleAnimation`), sem as camadas de código. idle, idle_peso, pipa_parado e puxar_linha saíram com ossos IDÊNTICOS quadro a quadro
(o P07 já tinha visto que os clipes de pipa têm as curvas do idle).

## (1) Moletom ORIGINAL nos 8 quadros do P07, abrindo o braço esquerdo no ombro (eixo frente do peito) — `p11_pose.py abrir`
Cada célula: manga × tronco (v, mm) / roupa × pele na axila (v).

| quadro | +0° | +4° | +9° | +14° | +20° | zera manga × tronco com | zera a pele na axila com |
|---|---|---|---|---|---|---|---|
| R_parado | 3 v 13,3 / 0 | 3 v 6,1 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +9° | +0° |
| BASE | 3 v 12,9 / 2 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +4° | +4° |
| BASE2 | 11 v 34,1 / 17 | 7 v 25,5 / 13 | 3 v 15,3 / 4 | 3 v 7,8 / 2 | 0 / 0 | +20° | +20° |
| PUX | 3 v 13,3 / 0 | 2 v 6,0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +9° | +0° |
| PUX2 | 5 v 17,3 / 0 | 3 v 13,3 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +9° | +0° |
| V25 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +0° | +0° |
| NAT5 | 3 v 13,8 / 2 | 3 v 6,4 / 0 | 0 / 0 | 0 / 0 | 0 / 0 | +9° | +4° |
| NAT5_PIOR | 6 v 22,6 / 8 | 3 v 14,1 / 4 | 2 v 8,4 / 0 | 0 / 0 | 0 / 0 | +14° | +9° |

- **Com +14° (o dos clipes de NPC) a peça original, sem mexer em nada, fica em 0/0 em 7 dos 8 quadros.** Sobra só BASE2: 3 v, 7,8 mm e 2 v na pele.
- **Com +4° (a pose de perto) NÃO basta:** sobram 2–3 v (6,0–14,1 mm) em 5 quadros e BASE2 fica com 7 v, 25,5 mm. Para zerar só com o braço: +9° em 5 quadros,
  +14° no pior quadro, +20° em BASE2 (6 graus a mais que os +14°).
- Os vértices fora da axila (ombro direito erguido, punho, cotovelo) não mudam com o braço esquerdo: 9 em BASE2, 3 no pior quadro.

## (2) Forma leve (≤ 5 mm, pesos originais) sobre os quadros com +14° — `P11_ABRIR=14 … p11_duas.py`, `medidas/pose14_forma5.log`
| | manga × tronco, 8 quadros | roupa × pele na axila, 8 quadros | repouso: área / fora / viradas / silhueta | silhueta nas poses | mexeu |
|---|---|---|---|---|---|
| +14° e forma ≤ 5 mm | **0 v em todos** | **0 v em todos** | 0,87–1,29 / 0 / 0 / 5,0 mm | ≤ 5,0 mm em 7 quadros; **V25 13,3 mm (trás)** | 161 v, ≤ 5,0 mm |

**Fecha o resto** nos 8 quadros de pipa, com malha limpa. Falta um ponto: no quadro V25 a silhueta deu 13,3 mm (acima dos 10) com só 5 mm de forma — não investiguei.
Isso é só cálculo: nada foi aplicado no Blender, e vale se os 8 quadros estiverem MESMO com +14° (na pose de perto, com +4°, a forma de 5 mm não cobre 6–14 mm).

## (3) Moletom ORIGINAL em andar / idle / idle_peso / sentado (todos os quadros, clipe cru) — `p11_pose.py clipes`
| clipe | quadros | manga × tronco: quadros com vértice dentro | pior | roupa × pele na axila/manga: quadros | pior | ângulo úmero × tronco |
|---|---|---|---|---|---|---|
| andar | 36 | **36** | 86 v, 89,8 mm | **36** | 121 v, ~46 mm | 7–21° |
| idle = idle_peso | 76 | **76** | 40 v, 61,0 mm | **76** | 39 v, ~37 mm | 25–31° esq., 32–37° dir. |
| sentado | 51 | **51** | 188 v, 96,7 mm | **51** | 73 v, ~39 mm | 24–27° |

- **Entra em 100% dos quadros dos três, dos dois lados** — e não é a costura da axila: quem entra é a manga do meio do braço para baixo
  (ArmTwist3 e ForeArmTwist1–3, até o punho no sentado), que afunda no tronco largo do moletom quando o braço fica caído rente ao corpo
  (no andar o úmero chega a 7° do tronco; nos quadros de pipa do P07 ele fica a 28–37°).
- Na pele: ombros/axila (Shoulder 20–30 v), manga nos braços e, no sentado, antebraços e a barra sobre as coxas (os da coxa/quadril ficam fora da zona onde a régua é exata).
- Ou seja: a correção do braço ao empinar não toca esses clipes. Neles a sobreposição é 3 a 7 vezes maior que a dos quadros de pipa (61–97 mm contra 13–34 mm);
  forma leve não cobre isso. Seria abrir os braços nesses clipes (quanto: não medi) ou outra peça.

## Estado
Nada aplicado no Blender (`.blend` de 02:34 intacto), nada em Assets. Parado como pedido: tabela entregue.

---

# Complemento da POSE (25/11, ~05:20–05:50) — melhor iteração nos clipes, V25 explicado, graus para andar/idle/sentado

Tudo fora do Unity e do Blender, régua exata. Script `p11_pose2.py`; saídas em `tools/pedidos_2026-11-23/p11_manga_moletom/medidas/pose2/`.
**Correção de um erro meu:** as variantes exportadas do Blender têm os vértices em outra ordem que o asset; a 1ª conferência por máscara ("axila 0 nos 8 quadros")
foi feita sem reordenar. Refiz com a ordem certa (`carregar`, pelo índice de origem): o resultado se confirma (abaixo).

## V25 — por que a silhueta deu 13,3 mm com só 5 mm de forma (`medidas/pose2/v25.txt`)
- Nenhum vértice anda mais que **5,31 mm** na pose (repouso: 5,00 mm); 47 vértices com mais de 1 mm.
- Vista de trás: Hausdorff do contorno **13,3 mm**, mas a **borda de fora muda só 2,2 mm**; 95% dos pontos do contorno não mudam (0,0 mm).
- A diferença vem de um **vão interno de 2 pixels** (≈ 2 mm²) que se abre entre a manga e o tronco (furos internos 0 → 2 px): a régua trata o furo novo como
  contorno, e o ponto de contorno antigo mais perto dele fica a 13,3 mm. Não é o contorno que andou.
- Com a borda de fora (furos tapados) a silhueta nos 8 quadros com +14° fica em **≤ 5,1 mm em todas as 6 vistas**. (O "16,1 mm / 8–10 px" que apareceu numa 1ª rodada
  desta conferência era da ordem errada dos vértices: descartado.)
- Reconferido nos 8 quadros com +14° e forma ≤ 5 mm: manga × tronco 0 v em todos; pele na axila 0 em todos; lista à parte 9 (BASE2) e 3 (pior quadro).

## Original × iteração 5 × forma ≤ 5 mm em andar / idle / sentado (TODOS os quadros; idle_peso = idle, ossos idênticos)
Cada célula: pior quadro do clipe. As variantes entram em 100% dos quadros, como o original.

| clipe (quadros) | variante | manga × tronco | pele na axila/manga | área dos triângulos mexidos (onde o original não amassa) | fora de 0,6–1,6 / viradas (pior quadro) | silhueta máx (vista) | quadros com silhueta > 10 mm |
|---|---|---|---|---|---|---|---|
| andar (36) | original | 86 v, 93,7 mm | 121 v | — | — | — | — |
| | iteração 5 (pesos + 8 mm) | 84 v, 79,9 mm | 136 v | 0,37–2,41 | 26 / 2 | 22,8 mm (de baixo; de cima 22,6) | 36 de 36 |
| | forma ≤ 5 mm | 86 v, 93,5 mm | 121 v | 0,87–1,33 | 0 / 0 | 6,4 mm (de baixo/de cima; frente 5,1; trás 5,8) | 0 |
| idle (76) | original | 40 v, 61,0 mm | 39 v | — | — | — | — |
| | iteração 5 | 36 v, 42,1 mm | 56 v | 0,28–2,20 | 22 / 4 | 12,1 mm (de baixo/de cima) | 63 de 76 |
| | forma ≤ 5 mm | 40 v, 60,1 mm | 40 v | 0,86–1,41 | 0 / 0 | 6,1 mm (de baixo/de cima) | 0 |
| sentado (51) | original | 188 v, 98,5 mm | 73 v | — | — | — | — |
| | iteração 5 | 185 v, 94,5 mm | 91 v | 0,09–2,18 | 29 / 3 | 17,5 mm (de baixo/de cima) | 51 de 51 |
| | forma ≤ 5 mm | 188 v, 98,5 mm | 73 v | 0,88–1,19 | 0 / 0 | 6,1 mm (de baixo/de cima) | 0 |

- **Nenhuma das duas resolve esses clipes.** A forma ≤ 5 mm não muda nada neles (nem melhora nem piora; malha limpa, silhueta ≤ 6,4 mm).
  A iteração 5 **piora**: mais pele dentro (121→136, 39→56, 73→91), triângulos amassados/esticados (até 0,09× e 2,41×), faces viradas e silhueta > 10 mm em quase todos os quadros.
- (A profundidade do andar/sentado saiu 93,7/98,5 mm aqui e 89,8/96,7 mm na tabela anterior: mesma contagem de vértices, diferença só na forma de tomar a profundidade do pior quadro.)

## Quantos graus abrindo OS DOIS braços no ombro zeram o original (todos os quadros; `medidas/pose2/graus_*.txt`)
| clipe | +0° | +10° | +20° | +30° | +40° | +50° | zera com |
|---|---|---|---|---|---|---|---|
| andar: manga × tronco | 36/36, 86 v 93,7 mm | 36/36, 65 v 81,4 | 36/36, 36 v 56,1 | 36/36, 9 v 29,9 | 2/36, 1 v 7,9 | 0 | **+50°** |
| andar: pele na axila | 36/36, 121 v | 36/36, 80 v | 36/36, 34 v | 36/36, 12 v | 2/36, 2 v | 0 | +50° |
| idle: manga × tronco | 76/76, 40 v 61,0 mm | 76/76, 18 v 43,5 | 76/76, 7 v 28,8 | 2/76, 1 v 12,8 | 0 | 0 | **+40°** |
| idle: pele na axila | 76/76, 39 v | 76/76, 22 v | 76/76, 10 v | 0 | 0 | 0 | +30° |
| sentado: manga × tronco | 51/51, 188 v 98,5 mm | 51/51, 130 v 64,8 | 51/51, 68 v 34,9 | 51/51, 3 v 19,8 | 0 | 0 | **+40°** |
| sentado: pele na axila | 51/51, 73 v | 51/51, 72 v | 51/51, 16 v | 51/51, 2 v | 0 | 0 | +40° |

**Biomecânica (medido com a mesma conta de `tools/animacao/biomecanica.py`: ombro_abd = asin do úmero no eixo "para fora" do peito; ombro_flex = atan2 frente/para baixo):**
| clipe | ombro_abd hoje | ombro_abd na abertura que zera | ombro_flex hoje → aberto | dentro dos limites (abd −30…180, flex −55…180) |
|---|---|---|---|---|
| andar | 4…13° | 52…61° (+50°) | −18…15° → −32…29° | sim |
| idle | 10…14° | 48…53° (+40°) | −17…−4° → −26…−6° | sim |
| sentado | 5…18° | 45…58° (+40°) | −6…3° → −8…5° | sim |

- **Cabe na junta, mas não é pose natural:** andar, ficar parado ou sentar com os braços a 45–61° do corpo é braço aberto de espantalho (o natural é 5–20°).
  Abrir até onde ainda parece natural (~+10°, abd 13–28°) deixa 18–130 vértices e 43–81 mm dentro.
- Conclusão para esses clipes: nem a pose (dentro do natural), nem a forma leve, nem os pesos fecham. O que entra é a manga larga do meio do braço ao punho contra o tronco largo
  do moletom com o braço caído — é do corte da peça (manga e tronco folgados), não da axila.

## Estado
Nada aplicado no Blender (`.blend` de 02:34 intacto), nada em Assets, nada no Unity além das duas vagas de gravação de ossos.

---

# RECORTE do moletom (25/11, ~05:30–06:20) — 3 versões medidas, NENHUMA passa; achado: o CORPO sem roupa já encosta em andar/idle/sentado

Arquivo próprio: `Avatar/APROVAR_moletom_recorte_2026-11-25.blend` (3,3 MB; original intacto + `Moletom_RECORTE` = versão 3 + pele + 3 poses lado a lado).
**Não está pronto para o Eduardo aprovar.** Reabrir: `tools/pedidos_2026-11-23/p11_manga_moletom/ABRIR_RECORTE.bat`. Blender fechado. Nada em Assets/Unity.
Scripts: `p11_recorte.py` (corpo / criar / medir / resumo). Medidas: `medidas/recorte/` (v1, v2, v3: `*_resumo.txt`; corpo: `corpo_coberto.txt`, `corpo_graus.txt`).
Capturas (28, janela do Blender): `production/qa/evidence/pedidos_2026-11-23/p11_moletom_recorte/`.

## (3) Limite do CORPO, sem roupa — é isto que decide andar/idle/sentado
Menor vão entre a pele do braço coberta pela manga (meio do braço ao punho) e a pele do corpo coberta pelo moletom:

| grupo | quadros | menor vão | quadros com vão < 4 mm (não cabem 2 panos a 2 mm) |
|---|---|---|---|
| pipa (pose do jogador, +0°) | 8 | 24,2 mm | 0 |
| pipa +14° (NPCs) | 8 | 43,1 mm | 0 |
| andar | 36 | **0,1 mm** | **36 de 36** |
| idle (= idle_peso) | 76 | **0,0 mm** | **76 de 76** |
| sentado | 51 | **0,0 mm** | **51 de 51** |

Em andar, idle e sentado **a pele do braço encosta na pele do corpo em todos os quadros** (no braço a ~8 cm do ombro; no sentado, no antebraço). Ali a folga possível é 0:
nenhuma peça com manga, de corte nenhum, fica com "0 vértice da manga dentro do tronco" nesses clipes. Abrindo os dois braços no ombro o vão aparece:

| clipe | +5° | +10° | +15° | +20° | +25° | +30° |
|---|---|---|---|---|---|---|
| andar | 0,0 mm | 0,0 | 0,1 | 4,6 | 11,1 | 17,3 |
| idle | 3,2 mm | 9,6 | 15,6 | 19,7 | 24,3 | 29,9 |
| sentado | 0,2 mm | 0,6 | 3,3 | 9,7 | 15,7 | 21,5 |

Para caberem dois panos a 2 mm da pele: idle +10°, andar +20°, sentado +20°. A 6–8 mm: idle +20°, andar +30°, sentado +30°. (O moletom original precisava de +40°, +50°, +40°.)

## O recorte (mesma malha, sem os +572 vértices, mesmos UVs; 872 vértices mexem, até 43 mm, mediana 11 mm)
Manga mais estreita do meio do braço ao punho, barriga da manga mais alta, lateral do tronco mais justa da cava até antes da barra; capuz, gola, bolso, barra, punho e a
costura da cava ficam. Repouso (forma menino): área 0,63–1,29, **0 triângulo fora, 0 face virada**. Folga à pele na faixa: mediana 28 mm → 15 mm (mín 5,5).
**Não cheguei aos 6–10 mm pedidos:** a manga ficou a 11–21 mm e a lateral a 27–37 mm, porque apertar mais comprime o pano abaixo de 0,6× na cava (a malha é a mesma).

| versão | pesos | pipa +0° (jogador) | pipa +4° | pipa +14° | idle +20° | andar +30° | sentado +30° | pele na manga/axila/lateral | malha nas poses | silhueta (máx; a peça muda de propósito) |
|---|---|---|---|---|---|---|---|---|---|---|
| original | — | 7 quadros, 11 v 34,1 mm | 6 q, 7 v 25,5 | 1 q, 3 v 7,8 | 76 q, 7 v 28,8 | 36 q, 9 v 29,9 | 51 q, 3 v 19,8 | 3–17 v | — | — |
| 1 | transição braço/tronco em tudo que mexeu | 1 q, 4 v 13,9 | 1 q, 1 v 10,4 | **0** | não medido | não medido | não medido | piora (27→33 v) | 0,04–5,80; até 57 fora; até 11 viradas | até 130 mm |
| 2 | só a manga (pele do braço), por deslocamento | 1 q, 4 v 18,9 | 1 q, 4 v 16,5 | **0** | **0** | 11 q, 1 v 13,0 | **0** | piora (17→30; 10→20; 12→24) | 0,34–2,90; 12–23 fora; 0 viradas | 29–130 mm |
| **3** | só a manga, só onde o recorte atua, sem a mão | 1 q, 4 v 18,9 | 1 q, 4 v 16,6 | **0 em 8** | **0 em 76** | 10 q de 36, 1 v 13,0 | **0 em 51** | quase igual ao original (17→23; 3→4; 10→11; 12→15; 12→10) | 0,33–1,92; 7–19 fora; **0 viradas** | frente/trás 29–79 mm; lado 14–23 mm |

Nos clipes crus (braços caídos) as três versões entram em 100% dos quadros, como o original, pelo limite do corpo: andar 86 v 93,7 mm → 64 v 75,6 mm; idle 40 v 61,0 → 14 v 38,4;
sentado 188 v 98,5 → 136 v 65,6.

## Por que a versão 3 não passa (menor sobra alcançada)
- **Manga × tronco:** 0 em pipa +14°, idle +20° e sentado +30°. Sobram: andar +30° (10 de 36 quadros, 1 v, 13,0 mm), pipa +4° e pipa +0° (1 quadro cada — BASE2 —, 4 v, 16,6–18,9 mm).
- **Roupa × pele NÃO zera em nenhum grupo:** sobram 4–23 v na manga/axila/lateral (em boa parte os do original no ombro e na frente da cava) e, com menos de 2 mm de folga, mais 3–6 v.
- **Barra sobre as coxas no SENTADO: 199 → 201 vértices dentro da pele** (e 67–85 em idle/andar): a barra do moletom desce abaixo do quadril e as coxas a atravessam quando o
  corpo senta. O recorte não mexe na barra (era para manter); é outro limite desta peça com esse clipe.
- **Malha nas poses:** 7–19 triângulos fora de 0,6–1,6 (0,33–1,92) onde o original não amassa; 0 face virada.
- **Olhando as capturas:** no repouso a peça continua com cara de moletom (manga mais fina, lateral acinturada sob o braço). Na pose parado há um **dente/bico na axila**
  (`parado_zoom_axila_recorte.png`), onde a costura mantida encontra a lateral recuada — feio, não mostro para aprovar assim. No sentado as coxas atravessam a barra nas duas peças.
  Das 28 capturas olhei 6 (repouso de frente das duas peças, axila do recorte em repouso e parado, parado e sentado de frente lado a lado); as outras 22 foram gravadas e não olhadas.
- **Silhueta:** os números de frente/trás (29–130 mm) estão inflados pela régua usada aqui (borda de fora com vãos tapados: quando o braço encosta no quadril o vão fecha e é
  contado inteiro). Valem como teto, não como medida fina; de lado a mudança é de 14–23 mm.

## Resposta franca
1. Em **andar, idle e sentado** o problema de origem é a **pose**: o braço do corpo (sem roupa) encosta no tronco em todos os quadros. Nenhum corte resolve sem abrir os braços
   nesses clipes: no mínimo +10° (idle) e +20° (andar, sentado). Isso é dos clipes do corpo (mesma frente do P12/braço do jogador), não desta peça.
   (Corrige o que eu disse antes: não é só "o corte"; o corte largo agrava — +40–50° em vez de +10–20° —, mas a origem é o braço encostado.)
2. Com os braços abertos até esse limite, o recorte zera a manga no idle e no sentado e quase zera no andar; o original precisaria de +40–50°. O ganho do recorte é real, mas
   **não fecha o critério inteiro** (pele, malha nas poses, dente na axila, pose do jogador).
3. Para fechar seria preciso o que esta malha não dá: **retopologia da cava e da lateral** (tirar pano de verdade, com anéis de arestas, em vez de comprimir os mesmos triângulos),
   **pesos refeitos com o esqueleto do corpo** na axila e, para o sentado, **encurtar a barra ou dar a ela peso das coxas**. Não comecei nada disso.

## Não feito
Moletom do jogador (ReeloWear_Moletom_M1) e camiseta 9e0747: não começados.
