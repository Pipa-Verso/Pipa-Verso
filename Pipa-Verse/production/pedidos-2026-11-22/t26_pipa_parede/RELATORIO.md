# T26 — pipa que bate na parede (22–23/11/2026)

Pedido do Eduardo: "nenhuma pipa pode bater numa parede e ficar dentro dela; se bater, ela cai no chão". Objetos são sólidos.

## Situação (23/11, 12:10)
- **Pipa batendo na parede: resolvido.** Nas 10 rodadas, nenhuma pipa ficou grudada na parede. Todas caíram e pousaram deitadas (|frente.y| = 1,00), com o corpo a 0 mm da parede. A pipa do jogador cortada contra a parede ficou com 0 mm em corpo, rabiola e linha.
- **Ainda não está em 0 mm em todos os casos.** Na última rodada (`cq10`), 7 de 48 casos (eram 13 de 49 antes da correção) ainda têm algo de 12 a 220 mm dentro. A causa medida de cada um está abaixo.

## Tempo real com o Unity em 23/11
- **10:35–10:50:** 1ª vaga. A justificativa de "falta de tempo" que escrevi nela era falsa.
- **10:51–11:16:** rodadas `cq1`–`cq3`. Reiniciei o editor às 11:10 pela memória: 12,5 GB e cerca de 100 cenas de setor carregadas fora do Play.
- **11:20–12:10:** rodadas `cq4`–`cq10`. O editor foi reiniciado às 11:34 e às 11:41 (passou de 8 GB fora do Play; a RAM livre caiu para 7,4–7,9 GB). Depois de cada reinício a RAM livre voltou a ficar entre 9,5 e 12 GB.

## Causas achadas e corrigidas (todas medidas)
1. **Pipa grudada na parede.** O `Colidir` antigo testava um raio só no centro e parava a pipa ali. Agora a pipa escorrega pela parede, cai e pousa deitada (`PipaParede.cs`).
2. **As caudas dos modelos "a metros dentro do chão" eram, na maior parte, ERRO DE MEDIDA, e o mesmo erro estava no código.**
   - O `BakeMesh(false)` já devolve o vértice sem a escala. Multiplicar por `localToWorldMatrix` aplicava a escala 2,138 de novo.
   - Medido em `tools/ue/rs/t26_bake.cs`: vértice a 5,35 m do seu osso com a conta errada, e 0,08–0,32 m com a conta certa.
   - Os pesos do `.glb` estão certos. Medi em `tools/pedidos_2026-11-22/t26_pipa_parede/pesos_glb.py`: LOD0/1/2 do Plastico_azul_laranja têm todos os vértices a no máximo 0,15 m do osso de maior peso, nenhum peso em osso fora das cadeias `c00_*` e 29 ossos por LOD. **Não há nada a corrigir no Blender.**
   - O erro estava também em `CaudaFisica.MedirLarguras`, e a largura da fita saía errada. Corrigido no jogo e no teste.
3. **Cauda dos modelos dentro do chão, da parede e do beiral (de verdade).**
   - (a) Com a pipa no chão, o vento levantava a fita até 7 m. Agora, com a pipa pousada, a cauda fica sem vento.
   - (b) Era um só chão (raio da ponta) e 2 planos de parede. Agora cada ponto é uma esfera que para em qualquer superfície e escorrega nela (`ParedeCauda.Solida`).
   - (c) A esfera que já começa encostada é ignorada pelo `SphereCast`. Agora um `Linecast` (raio zero) garante que o ponto nunca fica do outro lado.
   - (d) O raio da esfera era a espessura máxima da cadeia. Agora é a espessura de cada osso + 4 cm.
   - (e) O desvio encurtava o trecho e a pele passava do osso para dentro do obstáculo. Agora o trecho volta ao comprimento de repouso, deslizando.
   - (f) A raiz da fita fica no plano da pipa, por isso a pipa-modelo pousada fica cerca de 10 cm mais alta (0,15 m), para a raiz caber.
4. **Corpo dentro do meio-fio, do degrau ou do telhado** (82 / 652 / 656 mm).
   - O pouso media o chão com 4 raios a 60% do raio do corpo. Agora são 17 raios no disco do corpo inteiro.
   - Em telhado inclinado os raios horizontais batiam no próprio telhado e não achavam a parede. Agora são 16 raios no plano da pipa, em 3 voltas.
5. **Carro do tráfego passando por cima da pipa no chão** (293–413 mm).
   - O colisor do carro é uma caixa que começa cerca de 17 cm acima do chão, mas a lataria desenhada desce até 2 cm (`tools/ue/rs/t26_carro.cs`).
   - Agora a pipa pousada confere todo quadro a caixa desenhada dos veículos e sai pelo lado mais perto. A cada 0,25 s ela também confere se algo a invadiu ou se o chão sumiu, e nesses casos pousa de novo ou volta a cair.
6. **Linha da pipa caída** (209 / 294 / 1775 mm).
   - O raio do chão começava baixo demais. Agora começa pelo menos 1 m acima de cada ponto, a cada 0,05 s.
   - O trecho que cruza algo (escada, portão, meio-fio) sobe por cima do que está naquela coluna, em 2 voltas.
7. **Rabiola de laços.** A primeira troca (aplicar6) piorou a rabiola: tinha 0 mm e passou a ter de 6 a 85 mm. Voltei ao método antigo e medi na `cq5`: 94–128 mm na calçada. **O antigo também não dava 0.** A versão atual faz assim:
   - a rabiola usa `ParedeCauda.Solida`, com a superfície mais perto procurada em 7 direções;
   - o laço deitado se afasta da face do lado (meio-fio) o que falta para a meia-largura dele caber;
   - a rabiola fica sem vento com a pipa pousada.

   Resultado: na `cq9` todas as rabiolas na rua ficaram com 0 mm (só 1 caso com 38 mm). Na `cq10` aparecem 39–80 mm em 3 casos novos (laços pendurados encostados em parede de pedra/guarnição em laje).
8. **"Pipas que não pousam/deitam" das rodadas anteriores.**
   - Eram pipas Guardadas porque **enroscaram num fio/poste** durante a montagem do teste. A linha de 25 m do teste cruzava fios, e o enrosco é um recurso aprovado em 30/10. O teste agora desliga o enrosco (`colideObstaculos = false`).
   - Na `cq10`, 6 pipas V "não deitadas" estão **voando** a 20–35 m: o vento as levou antes de baterem na parede. Não são falha.
   - A pipa em pé da foto `t26_diag` era pipa de NPC voando.

## Medidas (Play por setores, save de teste; `tools/ue/rs/t26_teste.cs`; `tools/pedidos_2026-11-22/t26_pipa_parede/medidas/`)
O teste mede, no fim de cada caso, contra os colisores e contra a malha desenhada:
- corpo: cada vértice;
- cauda do modelo: cada vértice a partir do osso de maior peso, com os ossos validados em corrente;
- rabiola: cada laço;
- linha: cada ponto.

Um ponto fora da caixa do colisor não conta como dentro (a malha aberta da guia do meio-fio enganava o teste).

| Rodada | Casos | Com algo > 1 mm | Máximo |
|---|---|---|---|
| `final` (antes da correção do controle de qualidade) | 49 | 13 | corpo 652, cauda 1340 (medida com o erro do item 2), linha 209 |
| `cq3` | 39 | 12 | cauda 2 m (medida com o erro do item 2) |
| `cq9` | 39 | 4 | carro estacionado sem colisor 339; linha 294 (falso positivo da malha aberta, corrigido no teste depois) |
| **`cq10` (última)** | **48** | **7** | linha 220; cauda 91; rabiola 80; corpo 65 |

### O que ainda não está em 0 na `cq10` (causa medida)
1. **w2_V0, linha 220 mm.** Um ponto da linha está 22 cm abaixo do topo da calçada (`MalhaViaria/Calcadas`). **Causa não determinada.** O raio de chão por ponto (a cada 0,05 s) deveria levantá-lo. Falta medir, ponto a ponto, o que esse raio acerta.
2. **w0_M0, corpo 65 mm, cauda 91 mm.**
   - A pipa caiu numa fresta mais estreita que ela, entre a `Escada_1462` e a `Casa_C1475`.
   - O pouso exige o corpo inteiro plano e não cabe ali. Ela fica escorregando (Cortada a 1,28 m do chão após 25 s).
   - Falta pousar inclinada ou encaixada quando nenhum lugar plano cabe.
3. **Rabiola encostada em parede de pedra/guarnição em laje:**
   - w1_V45: 80 mm (contra o colisor);
   - w1_Vdesc: 45 mm;
   - w1_V-45: 53 mm (malha desenhada da guarnição da janela, sem colisor próprio).

   O laço deitado se afasta só na direção da largura dele. Na quina laje + parede, o comprimento do laço (no eixo da corrente) ainda encosta. Na guarnição só existe a malha desenhada, então não há o que a física veja.
4. **w0_Vdesc: rabiola 12 mm; w3_M45: cauda 32 mm** (malha desenhada `LOD2_medio` do prédio, 1 cm fora do colisor).
5. **Carro estacionado sem colisor** (rodada `cq9`, w3_M45: 339 mm). O carro "kiri86" em `Perto_0_1/sem_marca` **não tem colisor nenhum** (medido em `tools/ue/rs/t26_carro2.cs`). Nada que é físico (pipa, jogador, NPC) para nele. A correção é pôr colisor nos carros estacionados da cena. Isso exige gravar a cena e regerar os setores (cerca de 25 min), fora do escopo do T26.

## Arquivos alterados (no Assets, compilando com 0 erros)
- `Scripts/PipaParede.cs` (`partial class Pipa` + `ParedeCauda`):
  - escorregar pela parede e cair;
  - pouso com 17 raios + parede no plano da pipa;
  - folga da raiz da cauda;
  - `ConferirPouso` (veículo por cima, invasão, chão sumiu);
  - linha da pipa caída;
  - cauda e rabiola sem vento na pipa pousada;
  - `ParedeCauda.Solida`;
  - `CaixaDesenhada`.
- `Scripts/Pipa.cs`, com edições pontuais e a `.trava_codigo` em cada uma:
  - `Colidir` → `Varrer`, `PassoCaidaLivre`, `ApoioVisual`, `PousarEm`, `LinhaNoChao` e `ColidirSobra`;
  - `ConferirPouso` na Perdida e na Caída apoiada;
  - rabiola com `ParedeCauda.Solida`, `pousada` e afastamento lateral do laço.
- `Scripts/CaudaFisica.cs`:
  - largura, espessura e eixo da fita, e espessura por osso (com a conta de `BakeMesh` corrigida);
  - colisão sólida com comprimento de repouso;
  - fita deitada na superfície, também a raiz;
  - `pousada`, `FolgaRaiz`.
- Scripts que aplicaram tudo, em ordem: `tools/pedidos_2026-11-22/t26_pipa_parede/aplicar.py`, `aplicar2.py`, `aplicar3.py`, `aplicar4.py` … `aplicar12.py`.
- Cópias datadas de antes de cada passo: `tools/pedidos_2026-11-22/t26_pipa_parede/antes/` (`*_antes_aplicarN.cs`).
- Teste: `tools/ue/rs/t26_teste.cs`. Diagnósticos: `t26_bake.cs`, `t26_carro.cs`, `t26_carro2.cs`. Pesos: `pesos_glb.py`.

## Fotos
`production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/`, com os arquivos `t26_cq10_*` (os da última rodada):
- `_frente` / `_lado`: uma pipa de cada tipo pousada perto da parede;
- `_zoom_<caso>`: câmera de fora, no ponto que ficou dentro;
- `_jogador_*`: a pipa do jogador.

As rodadas anteriores (`final`, `diag`, `cq1`–`cq9`) ficam para comparação.

## Limpeza
- O save do Eduardo foi devolvido (cmp ok, md5 5e2f9d40…).
- O editor saiu do Play e ficou aberto.
- A trava foi solta e o T26 saiu da fila.
- Os 5 arquivos modificados no `ProjectSettings` são de antes desta tarefa: não os mexi.
- Sem commit e sem build.

## 23/11 12:16 — reprovado pelo controle de qualidade; correções preparadas, esperando a vaga do Unity
- O coordenador foi avisado em `AVISO_COORDENADOR.md`: fiquei ~95 min com o Unity (o limite era 45) e a RAM livre ficou abaixo de 8 GB às 11:08 e às 11:33.
- O T26 está em 2º na `tools/.fila_unity.txt`, depois do T23. Não peguei o Unity fora da fila.
- Preparado sem Unity, **ainda NÃO aplicado no Assets** (gravar no Assets exige a trava): `tools/pedidos_2026-11-22/t26_pipa_parede/aplicar13.py`.
  - (a) **Linha na calçada.** Se o trecho ainda corta a quina depois de subir o ponto pela coluna, o ponto vai para a quina e a linha passa por cima dela.
    - A causa provável: o ponto ficou na sarjeta e o anterior em cima da calçada, então o trecho corta a quina, e subir pela coluna da sarjeta não resolve.
    - O teste novo registra o que o raio de chão acerta nesse ponto, para confirmar a causa na próxima vaga.
  - (b) **Fresta.** Se o pouso deitado falha no mesmo lugar por 0,6 s, a pipa pousa encaixada: em pé no chão de verdade, de costas na parede mais perto e afastada das paredes do lado. Ela nunca fica escorregando no ar.
  - (c) **Rabiola na parede de pedra ou guarnição:**
    - o raio de colisão passa a ser a meia-espessura do laço medida na malha + 1 cm (eram 4 cm fixos);
    - o laço encostado não tremula;
    - o afastamento vale também pelo comprimento do laço.
  - (d) **12 e 32 mm na malha desenhada.** O teste passa a medir só o LOD0 (o que se vê de perto). O "LOD2_medio" é o proxy de longe, que o LODGroup não desenha de perto. O 12 mm da rabiola cai com o item (c).
- Teste atualizado: `tools/ue/rs/t26_teste.cs`. A cópia de antes está em `tools/pedidos_2026-11-22/t26_pipa_parede/t26_teste_antes_aplicar13.cs`.
- Na vaga:
  1. conferir a RAM (≥ 8 GB);
  2. pegar a trava, fazer as cópias datadas em `antes/` e rodar `python aplicar13.py`;
  3. compilar com 0 erros e rodar a bateria (`rodar.sh cq11`) em no máximo 45 min;
  4. fotos em zoom dos casos que estavam ruins;
  5. devolver o save, soltar a trava e tirar o T26 da fila.

## 23/11 12:19–12:50 — RODADA_FINAL: aplicar13 aplicado, bateria cq11 NÃO concluída (PENDENTE)
- `aplicar13.py` aplicado em `Scripts/PipaParede.cs` e `Scripts/Pipa.cs`. Cópias de antes: `tools/pedidos_2026-11-22/t26_pipa_parede/antes/PipaParede_2026-11-23_antes_aplicar13.cs` e `Pipa_2026-11-23_antes_aplicar13.cs`.
- Compila com 0 erros (12:20 e de novo às 12:45, depois do reinício do PC).
- 1ª tentativa: perdida no reinício do PC às ~12:32 (tela azul 0x1A).
- 2ª tentativa: a bateria `cq11` começou às ~12:47 (47 pipas lançadas). Interrompi logo em seguida porque a RAM livre estava em 7,88 GB, abaixo de 8 GB: saí do Play e fechei o editor (8,8 GB).
- **Não há resultado dos casos (a)–(d). PENDENTE.** O Unity não foi reaberto porque `tools/.PARAR_MEMORIA` existe desde 12:49.
- Conferido no disco: a 1ª tentativa (12:30, antes do reinício) gravou 15 fotos `production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/t26_cq11_*.png` (12:31–12:32: w0/w3 frente e lado, zoom w1_M0, w1_M-45, w1_V-45, w1_Vdesc, jogador). O log com as medidas dessa tentativa se perdeu no reinício.
- O `medidas/cq11_log.txt` atual é da 2ª tentativa interrompida: 38 casos, "saiu do Play", 0 com malha dentro naquele instante. **Não vale como prova**, porque as pipas ainda não tinham parado.

## 23/11 13:06–13:09 — RODADA_FINAL, bateria cq11 COMPLETA (aplicar13 no Assets, 0 erros) — **FALHA no caso (c)**
47 casos + o caso do jogador; todas as pipas pararam em 124 s. No fim, 9 casos ainda tinham malha dentro, todos na **rabiola**.
- **(a) linha na calçada:** linha dentro = **0 mm** em todos os 47 casos — **PASSA**. Os 5 casos V da parede w2 ficaram voando (não caíram), então o ponto exato da sarjeta do cq10 não se repetiu.
- **(b) fresta (w0_M0):** pousou ("Perdida") em 5,3 s, a 0,15 m do chão, com corpo e cauda a 0 mm; não ficou escorregando — **PASSA**. Nenhum caso precisou do pouso encaixado (`encaixada=False` em todos).
- **(c) rabiola na pedra/guarnição:** cauda dentro no fim de **39 mm** (w1_V45, laço 18 em FrentePedra_G78), **26 mm** (w1_V-45; **81 mm** contra a malha desenhada, laço 17 nos Vidros da Casa_G78), **42 mm** (w1_M-45, Vila_Patamares_pedra), **16 mm** (w1_Mdesc), 6 mm (w0_Vdesc), 5 mm (w1_Vdesc), 2 mm (w2_M-45), 1 mm (w0_Mdesc, w1_M45) — **FALHA**.
- **(d) malha desenhada (LOD0):** corpo da pipa a **0 mm** contra a malha desenhada em todos os casos — **PASSA**. A cauda contra a malha desenhada continua falhando (até 81 mm), dentro do item (c).
- Corpo durante a queda: picos transitórios de 35–596 mm (w1_V-45 596, w1_Vdesc 487, w1_Mdesc 393, w1_M45 226, w0_C45 144). Em todos os casos o corpo termina a 0 mm.
- Caso do jogador: pousou em 5,1 s a 0,04 m do chão, com corpo, cauda e linha a 0 mm — **PASSA**.
- Medidas: `tools/pedidos_2026-11-22/t26_pipa_parede/medidas/cq11_log.txt` e `cq11_casos.csv`.
- Fotos (13:08): `production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/t26_cq11_*.png` (w0_Cdesc, w0_Mdesc, w0_Vdesc e w1_V-45 de frente e de lado; zoom dos 8 piores; jogador_jogo, jogador_frente e jogador_lado).
- Sem nova correção nesta rodada. A rabiola precisa de colisão por laço contra a malha desenhada, não só contra o colisor.
