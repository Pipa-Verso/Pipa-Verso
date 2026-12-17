# Item 3 — Chão com buracos, o jogador cai para fora do mapa (L03, 01/12/2026)

Fase SÓ DE LEITURA. Nada foi corrigido, o Unity não foi aberto, o Blender não foi usado. Tudo abaixo foi lido do disco
(cena `.unity`, malhas `.asset`, relatórios do pipeline) e conferido por conta em Python, numa grade de 0,5 m.

## 1. O pedido e o que o vídeo mostra

Frase do Eduardo: *"Eu falei pra você inúmeras vezes pra corrigir isso, tá cheio de lugares onde o jogador simplesmente cai no chão
e vai parar fora do mapa, o chão tá cheio de buracos pelo mapa todo, arruma isso."*

Vídeo `Chão cheio de buracos e o jogador fica caindo fora do mapa.mp4`: 16,9 s, 1920×1080, 60 fps. Quadros em `quadros/` (2 por
segundo, q_0001 = 0,0 s) e `quadros_queda/` (10 por segundo, de 8,0 a 9,6 s). Folhas de contato: `folha_1..3.jpg` e `folha_queda.jpg`.

| tempo | o que se vê |
|---|---|
| 0,0–1,0 s | jogo pausado. Ele volta ao jogo numa viela da Vila. |
| 1,5–6,0 s | ele corre pela viela entre as casas, na direção da praça com a molecada empinando. |
| 6,0–8,7 s | entra na **Pracinha da Vila**: o HUD diz "Vila / Pracinha da Vila", com uns 20 empinadores em volta (a menina de blusa amarela fica no canto direito). O piso de terra parece inteiro: **não há buraco visível**. |
| **8,8–9,0 s** | **ele cai através do piso da praça** no meio do terreiro, sem pular e sem nenhum buraco aparecendo na tela. |
| 9,0–15,0 s | ele fica preso **embaixo da praça**. Em cima dele dá para ver o **avesso escuro do piso**. Em volta estão as paredes de concreto escuro do patamar e uma faixa colorida (a base das casas vista por baixo). Ele corre sem sair dali. |
| 15,0–16,9 s | pausa ("Respira. O vento espera."). |

Só há um ponto de queda no vídeo. O piso estava visível e inteiro e não segurou o jogador. Então o defeito é de **colisão**, não da malha
que aparece na tela.

## 2. Onde ele caiu: o lugar identificado

- A Pracinha da Vila fica em `Missao.cs:294` (`PRACINHA_VILA = (-26; 6; -26)`), no **patamar da Vila a y = 6,00**. Esse patamar é o
  objeto `ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n`.
- O que ele desenha é a malha `Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset` (7.437 triângulos, de 12/11).
- O que segura o jogador é **outra malha**: `Otimizado/ColisaoO12A/d440561948432d2438445674ad79daec_4300000.asset`
  (4.461 triângulos, de 13/11).
- Pela grade, na área x −60…5, z −60…5, existe **um único buraco de colisão** no chão do patamar:
  **x −19,0…−15,0, z −25,5…−21,5, 6,25 m², a y = 6,00**. Ali o piso aparece mas a colisão do patamar não tem triângulo. O primeiro
  colisor embaixo é o gramado da cidade (`Chao_grama_cidade`, y = −0,08), **6,08 m abaixo**. É exatamente o que o vídeo mostra: o
  jogador cai do patamar até o gramado e fica preso entre as paredes do patamar, embaixo da praça.
- O buraco fica a ~9 m do ponto da praça, na beirada leste da roda de empinadores, onde ele estava correndo aos 8,8 s.
- Arquivos: `sonda.py`, `furos.py` e `ponto.py` → `furos_proj.txt` e `furos_web.txt`. O ponto (−17; −23) no projeto **e** na cópia
  b20 tem o visual a 6,00 e só a colisão do gramado a −0,08.

## 3. Causa

### 3.1 A colisão do chão foi DECIMADA na otimização O12A (13/11) e abriu buraco. O defeito está no PROJETO, não só na build.

- A otimização O12A, de 13/11 (`tools/agentes_2026-11-12/o12a`, `o12a_colisores_v5_2026-11-13_0950.cs`, commit `8c8f431d0` de 18/11),
  trocou a colisão de **40 malhas** por uma cópia **simplificada** (`simplificar.tsv`, linhas "ok"). No patamar da Vila foi assim:
  `d440561948432d2438445674ad79daec_4300000 ok 7437 → 4461 (q 0,6)`.
- O simplificador apagou a parte do piso de x −19…−15, z −25,5…−21,5. A "prova" do O12A (`teste_chao.txt`: "Vila: 2 colisores, 182
  raios, pior 0,008 m") passou porque testou só **182 raios soltos**. Nenhum deles caiu nesses 6 m².
- O visual continuou com a malha exata, então ninguém vê o buraco. Por isso **as conferências de 30/11–01/12 (i07b/i07c) não o
  pegaram**: elas medem a malha visível e o piso novo. O jogador cai pelo COLISOR.
- **Não é regressão da build b20 nem do streaming.** O mesmo buraco existe no projeto (`furos_proj.txt`) e na cópia
  `D:\Pipa Verse\PipaVerse-Web` (`furos_web.txt`). A cópia só leva a mesma malha de colisão para `WebGerado/ColisorSo`
  (`0099032707…_4300000_col.asset`, mesmos triângulos). Também conferi:
  - **WebCirurgia**: depois do bug1d (28/11) ela não decima mais colisão. `relatorio_cirurgia.txt` de 01/12 11:54 não tem nenhuma
    Colisao*.
  - **Streaming**: as cenas Perto de 01/12 12:15 cobrem a praça. O núcleo guarda o colisor do patamar e do gramado, e
    `StreamingSetores.ChaoPronto/Segurar` (linhas 452–472) segura o jogador enquanto a cena perto com colisores não chega.
  - **Malha nova das calçadas (i07b/i07c)**: na Pracinha não há calçada nem buraco ligado a ela.
- **É o mesmo erro do bug1d (28/11), só que dentro do projeto.** No bug1d, o pipeline da build decimava a malha de colisão e o
  Chao_grama abria buracos. O conserto daquele dia (`WebCirurgia.SoDesenho` + `Chao[]` com "Colisao") protegeu **só a build**. A
  decimação que o O12A fez no projeto 15 dias antes continuou lá. Por isso ele pediu "inúmeras vezes": cada conserto atacou um
  pedaço (a calçada da G131, a cópia da build) e a origem, que é **colisão de chão simplificada ou reconstruída separada do
  visual**, nunca foi tratada.

### 3.2 Quem mais está no mesmo caso (mapa inteiro)

- O12A: 40 malhas de colisão simplificadas (`simplificar.tsv`). Entre elas estão chãos grandes:
  - `4f331792…_5215323628744088916` = **Chao_grama_cidade** (491.852 → 196.740 tri, q 0,4);
  - `b213516e…_4300000` = **R1_MalhaViaria_Asfalto** (41.750 → 27.928, q 0,08);
  - `253f25f3…`, `873dc4b2…`, `b4cbaa84…`, `b96ef803…` e outros (q 0,08–0,6).
- O12J (15/11): mais 40 colisões **reconstruídas por planos** fora do Unity (`tools/agentes_2026-11-12/o12j`, `aceitas.txt`), entre
  elas Calcadas (`ColisaoO12J/3e7fff5e…`) e o Patamar_Alto da Laje Nova (`c0e8b0c7…`).
- O item 10 (colisão fantasma, `10_colisao_fantasma/censo_fonte.txt`) achou **2.352 MeshColliders com malha diferente da visual**,
  1.115 deles com o visual mais novo que a colisão. Esse é o mesmo problema visto do outro lado: lá a colisão sobra onde não há
  nada, aqui ela falta onde há chão.
- **Varredura do mapa inteiro, no projeto** (`pares.py` → `pares_mapa_proj.txt`; o resultado está na seção 6).

## 4. O que corrigir, exato (sem remendo e sem sistema novo)

Regra das leis: alterar o que já existe e apagar o que for substituído. Nada de tapar o buraco com uma caixa, nem de remendo por
região (lei feedback-ruas-sem-remendo).

1. **Desfazer a simplificação de colisão do O12A no chão.** Em cada MeshCollider cuja malha está em `Otimizado/ColisaoO12A` e cuja
   origem (`simplificadas_aplicadas.tsv`: caminho → chave_original) é chão ou piso por onde se anda, o `sharedMesh` volta a ser a
   **malha exata** de onde ele veio:
   - no patamar da Vila é o próprio `Vila_Patamares_pedra.asset#4300000`, a mesma do MeshFilter (como era antes de 13/11);
   - **cuidado:** algumas O12A já receberam triângulos depois (i07c pôs piso novo em `ColisaoO12A/b213516e…` do Asfalto e em
     `ColisaoO12J/3e7fff5e…` das Calçadas, e t18/i07b mexeram nas malhas). Nessas, a colisão certa não é a de antes de 13/11. Ela
     tem que ser **regerada da malha visual ATUAL**, na face dupla, que era a regra T14 (`Colisao_T14/FaceDupla`), e não pode ser
     decimada.
   - A O12A substituída sai do projeto (lei "substituído = apagado"): o `.asset` com `.meta`. A lista `simplificadas_aplicadas.tsv`
     vira o registro do desfeito.
   - Feito pelo aplicador já existente (`tools/ue/rs/o12j_aplicar.cs`, modo "aplicar": troca só o `sharedMesh` pela lista), com a
     trava e com o Unity aberto **só quando o Eduardo autorizar**.
2. **O mesmo para o O12J nos chãos**, reconstruídos por planos: a colisão de chão passa a ser **gerada da malha visual atual**, e
   nunca uma cópia congelada de 15/11. Paredes e prédios podem continuar com a colisão leve, desde que passem na conferência do
   item 5 abaixo.
3. **Proibir de vez a colisão de chão diferente do visual.** No projeto, a regra do bug1d (`WebCirurgia.SoDesenho`/`Chao[]`) vale
   para o O12A/O12J e para qualquer otimização futura: **malha de chão nunca é simplificada para colisão**. Isso entra como lei no
   cérebro (`.claude/cerebro/LEIS.md`) e como recusa no gerador: o `o12a_colisores` não simplifica nada que `EhChao`, que já é a
   lista dele: "chão/anda/escala (caminho: patamar)". Foi exatamente essa marca que caiu numa simplificada: *"fica: chão/anda/escala
   (caminho: patamar) → simplificada 4461"*.
4. **Toda vez que o visual de um chão mudar** (calçada, asfalto, gramado, patamar), a colisão dele é regerada no mesmo aplicador. O
   i07c já fez isso nas Calçadas e no Asfalto, e precisa virar regra fixa: um piso refeito sem a colisão refeita não passa.
5. Depois do conserto, **regerar os setores na cópia pela lei da build** (`WebOtimizar.Windows` completo, nunca `WindowsSoBuild`).
   Assim `WebGerado/ColisorSo` sai da malha exata nova.

## 5. Como provar que o mapa INTEIRO não tem furo, e que nunca volta

A prova tem que medir o **colisor**, não a malha visível. As ferramentas desta pasta já fazem isso sem Unity:

1. **`pares.py` (mapa inteiro, objeto por objeto)**: para todo objeto com visual e colisor de malhas diferentes, rasteriza a face
   de cima do visual (ny > 0,9) numa grade de 0,5 m. Depois confere se existe face de colisão para cima (ny > 0,5) na mesma altura,
   ±0,25–0,5 m: primeiro no colisor do próprio objeto, depois em **todos** os colisores da cena que cobrem o ponto. Meta depois do
   conserto: **0 m² de furo**. Hoje no projeto está na seção 6.
2. **`sonda.py` + `furos.py` (por região, todo visível × todo colisor, inclusive objetos SEM colisor)**: para cada ponto, o chão
   visível mais alto tem que ter colisão a ±0,25 m. Rodar por blocos de 100×100 m no mapa inteiro, no projeto **e** na cópia (núcleo
   + cenas Perto do bloco). Meta: 0 pontos de FURO, sem contar árvore, fio, varal, toldo e caixa d'água, que o filtro já tira.
   Hoje, na Pracinha: 25 pontos (6,25 m²) no projeto e na cópia.
3. **Na build**: comparar cópia × projeto ponto a ponto (o `grade.py` do bug1d faz isso). Nada pode faltar na cópia.
4. **No Play, só com autorização**: andar o jogador por cima do buraco (−16,5; 6,0; −23,0) e por uma lista de pontos tirada do
   `pares_mapa_proj.txt`, e guardar o print em `production/qa/evidence/`.
5. **Regressão (lei de 01/12)**: `pares.py` + `furos.py` entram como passo obrigatório **antes de toda compilação**, no
   `build20.sh` ou no que vier depois dele. Se der algum furo ≥ 1 m², a build não começa. A lista das correções fixadas ganha a
   linha "colisão de chão = malha exata/regerada do visual, 0 furo".

## 6. Resultado da varredura do mapa inteiro (projeto, `pares.py`)

`pares_mapa_proj.txt` / `.pkl` (rodada de 01/12, ~45 min, sem Unity):

- **1.138** objetos da cena com visual e colisor de **malhas diferentes**.
- **63** suspeitos no passo 1: o objeto desenha chão sem ter colisão própria embaixo.
- **31** sobram no passo 2, sem colisor nenhum da cena na altura do chão desenhado, com área ≥ 1 m². São 47,8 m² no total, mas
  **só 1 é chão de verdade**:
  - **Vila_Patamares_pedra (Pracinha da Vila): 6,2 m², x −19…−15, z −26…−22, y 6,00.** É o buraco do vídeo.
  - Os outros 30 são falso positivo da régua e **não** são chão onde se anda:
    - 26 peitoris das janelas dos prédios B3/B6 da Laje Nova, a 13,5 m e 16,5 m de altura (o colisor delas é uma caixa fina);
    - 4 peças de interior que dividem uma malha visual com o cômodo inteiro (painel perfurado, quadro negro e ventilador da loja
      de pipas e da sede).
- As outras 39 colisões simplificadas pelo O12A e as 40 reconstruídas pelo O12J (Chao_grama_cidade, Asfalto, Calçadas, Patamar_Alto
  etc.) **não mostram furo ≥ 1 m² na grade de 0,5 m**. Mesmo assim continuam sendo malha diferente do visual: o mesmo risco, e o
  item 10 mostra que elas sobram onde não deviam.

Limites desta varredura, ditos com franqueza (lei feedback-procurar-antes-de-afirmar):

- **(a)** Ela só olha objetos que **têm** colisor de malha diferente da visual. Chão desenhado por um objeto **sem colisor nenhum**
  sobre o vazio fica para o `sonda.py` + `furos.py` por blocos (item 2 da seção 5). Esse passo **não** rodei no mapa inteiro, só na
  Pracinha (x −60…5, z −60…5): ali há 1 furo, o mesmo.
- **(b)** Furo menor que 1 m² não entra na lista. A cápsula do jogador tem uns 0,3 m de raio, então a rodada da prova final tem
  que ser com passo de 0,25 m e área mínima de 0,25 m².
- **(c)** Colisor dentro de modelo `.glb` não é lido sem o Unity.

Por isso **não afirmo que o patamar é o único lugar do mapa**. É o único que o vídeo mostra e o único chão furado que esta varredura
achou. "Tá cheio de lugares" pede a rodada completa do item 2 da seção 5, por blocos, antes de dizer que não há mais nenhum.

## 7. Riscos e o que o conserto toca

- **Memória e física**: voltar à malha exata aumenta os triângulos de colisão. O patamar tem 4.461 → 7.437, pouco. No Chao_grama
  são 196.740 → 491.852 se ele entrar na lista, e a malha só de colisão da cópia já é a exata depois do bug1d. O
  `WebSetoresCenas.RecortarPisos` já corta essas colisões em pedaços de 50 m na build, então o custo fica local.
- **Item 10 (colisão fantasma)**: mexe nas mesmas famílias, colisões de malha diferente do visual. Os dois têm que ser feitos pelo
  **mesmo aplicador e na mesma passada** (a colisão regerada do visual atual resolve o que sobra e o que falta). Senão um desfaz o
  outro.
- **i07b/i07c**: as colisões das Calçadas (`ColisaoO12J/3e7fff5e…`) e do Asfalto (`ColisaoO12A/b213516e…`) receberam triângulos
  em 01/12. Ao regerar, elas saem da malha visual atual, que já tem esse piso. Não dá para voltar à de 13/11.
- **NavMesh**: é assado dos colisores (`NavMeshBairros.Assar`). Com o buraco fechado, o NavMesh da Vila pode ganhar 6 m² no
  patamar. Reassar a Vila e conferir os empinadores da Pracinha.
- **Setores da build**: precisa regerar (`WebOtimizar.Windows`) e conferir a data de hoje nas cenas `WebGerado/Setores/Cenas`.
- Sem o Unity não dá para ver colisor de prefab `.glb` (malha dentro do modelo). O `sonda.py` avisa quantos ficaram de fora
  (`avisos`). Na Pracinha da cópia são 92 avisos, todos objetos de rua e casas `.glb`, nenhum chão grande.

## Resumo para o coordenador

- **Vídeo**: aos 8,8 s o jogador cai pelo piso da **Pracinha da Vila**, no patamar a y = 6, sem nenhum buraco visível, e fica preso
  6 m abaixo, no gramado embaixo do patamar.
- **Causa**: a colisão do patamar (`Otimizado/ColisaoO12A/d4405619…_4300000.asset`) foi **simplificada pelo O12A em 13/11**
  (7.437 → 4.461 tri). O simplificador apagou 6,25 m² do piso, em x −19…−15, z −25,5…−21,5. O visual ficou exato, então ninguém via.
- **Não é da b20 nem do streaming**: o buraco é igual no projeto e na cópia. A WebCirurgia de 01/12 não decimou colisão, e o
  ChaoPronto segura o jogador.
- **É o erro do bug1d (28/11) dentro do projeto.** Lá só a build foi protegida.
- **Mapa inteiro** (`pares.py`, 1.138 objetos com visual ≠ colisor): 1 chão furado (este) e 30 falsos positivos (peitoris e
  interiores). A rodada completa por blocos (`sonda.py` + `furos.py`, passo 0,25 m) ainda falta antes de afirmar que não há mais
  nenhum.
- **Correção sem remendo**: a colisão de chão volta a ser a malha exata ou regerada do visual ATUAL. Isso vale para as 40 O12A e
  as 40 O12J de chão, pelo aplicador `o12j_aplicar.cs` (troca só o `sharedMesh`), e a O12A substituída é apagada. Entram também a
  lei e a recusa no gerador ("chão nunca é simplificado para colisão") e a colisão regerada toda vez que um piso muda. Depois,
  `WebOtimizar.Windows` completo.
- **Prova e regressão**: `pares.py` + `furos.py` dão 0 furo no projeto e na cópia, como passo obrigatório antes de toda build, mais
  o Play só com ordem.
- **Junto com o item 10** (colisão fantasma): é o mesmo aplicador e a mesma passada, senão um desfaz o outro.
