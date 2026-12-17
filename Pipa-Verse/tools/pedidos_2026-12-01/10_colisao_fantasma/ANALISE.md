# Item 10: colisão fantasma. ANÁLISE (fase só de leitura, 01/12/2026, agente L10)

Nada foi corrigido. Não abri o Unity nem o Blender e não usei a trava. Li só arquivos do disco (cenas YAML, malhas `.asset`,
scripts, git) e escrevi apenas nesta pasta. Os números abaixo saem dos scripts de `scripts/`, e cada um pode ser rodado de novo.

## 1. O pedido e o vídeo

Eduardo (verbatim): "C:\Users\Usuário\Desktop\Colisão fantasma.mp4" Ta cheio de colisão no mapa, colisões invisiveis que não
deveriam existir, já falei pra voce parar de fazer as coisas de qualquer jeito, tu foi mexer nos colisores e adicionou um monte de
colisor invisivel em varios pontos do mapa, porra cara para de fazer essas coisas, faz direito as correções, presta atenção no que tu
ta fazendo.

O vídeo tem 48,4 s, 1920×1080, 60 fps, gravado em 01/12 às 15:42, logo depois da build b20 (Succeeded às 14:55). Não tem fala:
o `fala.txt` (faster_whisper small) saiu vazio. Extraí 97 quadros em `quadros/` (2 por segundo), montei folhas em `folhas/` e
janelas de 6 quadros por segundo em `janelas/`. A medida do movimento da cena (`movimento.txt`) mostra quando ele para.

- **Lugar:** é sempre a mesma rotatória grande, a de **centro (180, 188)**, entre Laje Nova, Arena e a Av. Oeste. Três provas:
  - a etiqueta do HUD alterna entre "Arena Reelo" e "Laje Nova". Pelo `ZonasCidade.Em`, o ponto (180, 188) fica fora das duas
    caixas e a 233 m e 236 m dos centros delas, quase empatado, por isso a etiqueta troca;
  - a ilha tem 3 postes (q41). Na cena são os Poste_RE_0300, 0776 e 0775, a 3,8, 3,8 e 8,5 m do centro;
  - a outra rotatória da Arena, (180, 70), tem 1 poste só.
- **O que acontece:** ele anda de skate em volta da ilha e para seco no asfalto aberto, sem nada visível na frente. A câmera depois
  dá o giro brusco de quem bateu.
  - **8,0 s** (`janelas/j1.jpg`): vem remando no anel e trava de lado. Fica parado de 8,5 a 9,9 s (movimento ≈ 0).
  - **24,6 s** (`janelas/j2.jpg`): para junto da ilha e a câmera vira 180° em 25,0 s.
  - Giros bruscos parecidos em 19,5 s, 32,2 s, 33,1 s, 36,7 s e 41,4 s.

## 2. Onde procurei

- **Cena fonte** `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (30/11 14:19). Indexei em fluxo com
  `scripts/indice.py` → `fonte.pkl`: 51.027 GameObjects, 22.218 colisores. Mapa de guids em `guids.pkl` (41.855 assets).
- **O que o jogo compilado carrega** (cópia `D:/Pipa Verse/PipaVerse-Web`, refeita pela b20 de hoje):
  - o núcleo `Assets/PipaVerse/Cenas/ReeloCity.unity` (01/12 12:26, 3.417 colisores);
  - as cenas de setor `Assets/WebGerado/Setores/Cenas/Perto_3_3/3_4/4_3/4_4` (as 4 células de 50 m da rotatória);
  - índices em `web_nucleo.pkl` e `web_perto_*.pkl`.
- **Geradores de setor:**
  - `PipaVerse-Unity63/Assets/PipaVerse/Editor/Cidade/CidadeSetoresCenas.cs`, usado no Play do editor;
  - `tools/web/WebSetoresCenas.cs`, idêntico à cópia `PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs`, é o que a
    **build** usa: `WebOtimizar.cs` linhas 522–583 chamam `WebSetoresCenas.Dividir`.
- **Colisão × visual de todos os pisos com colisão em malha separada** (34 objetos): `scripts/fantasma2.py` mede, triângulo por
  triângulo, a colisão que não tem superfície visual a até 4 cm e quanto ela sobe acima do chão visível. O chão visível são
  3,2 milhões de faces de chão desenhadas.
- **Histórico:**
  - git dos `.asset` de colisão (`Otimizado/ColisaoO12A`, `ColisaoO12J`, `Cenario/Colisao_T14`);
  - `tools/pedidos_2026-11-26/t09_t10_rua`, `tools/pedidos_2026-11-29/i05…i08`, `i07b_calcadas/PROVA.txt` (i07b/i07c);
  - `tools/agentes_2026-11-12/o12l/` e `production/otimizacao-2026-11-12/o12l_sobras.md`;
  - commits f1b5d5045/3ad76da06 (bug1d), 256fe4ab1 (carros), 99cd0597e (obstáculos da pipa).
- **Descartados, com a medida:**
  - **carros estacionados apagados (i05b):** 0 objetos "carro_" na fonte, no núcleo da build e nos setores;
  - **carros escondidos pelo `OrcamentoVistaCarros`:** usam `SetActive(false)`, que leva o colisor junto;
  - **postes RE perto da rotatória:** nos setores da build, todos com MeshRenderer ligado;
  - **`ObstaculosPipa`:** só lê dados, não cria colisor;
  - **canteiros centrais:** um 1º "achado" era erro de borda de célula do meu script. Corrigi o script e eles deram 0.

## 3. Causas encontradas

### Causa A (a do vídeo): o gerador de setores da BUILD transforma colisor de objeto DESLIGADO em parede invisível ligada

- **O defeito.** `tools/web/WebSetoresCenas.cs:1223` `Separar()` cria um objeto novo `<nome>_colisor` no núcleo para cada colisor da
  subárvore e nunca olha se o original está desligado. O GameObject novo nasce **ligado**. Resultado: o visual da árvore ou do
  poste continua desligado (invisível) e o colisor dele fica valendo no meio da rua.
- **Já tinha sido achado e consertado, mas só de um lado.** O O12L achou exatamente isso em 15/11
  (`o12l_sobras.md` §1: "parede invisível no núcleo", 134 casos). A correção, uma linha, entrou só no gerador do projeto
  (`CidadeSetoresCenas.cs:1270-1273`, commit 8c8f431d0):
  `if (!col.gameObject.activeInHierarchy || !col.enabled) continue;`
  O gêmeo da build `WebSetoresCenas.cs` **nunca recebeu** essa linha. Também não recebeu a T14 de 18/11.
  `diff` dos dois geradores: só nomes, pastas, a área de teste, o o12l e a T14.
- **Por que ninguém viu.** No Play do editor (gerador corrigido) a parede não existe. Ela só aparece no jogo compilado, e as
  provas das correções eram feitas no Play do editor.
- **O que existe hoje no núcleo da b20** (`scripts/fantasmas_build.py` → `fantasmas_build.tsv` e `fantasmas_build_medidos.tsv`):
  - 913 colisores ligados em objetos `_colisor`;
  - **123 vêm de objeto DESLIGADO na fonte**: 68 cápsulas de árvore e 55 MeshColliders;
  - 779 têm origem ligada e estão certos;
  - 11 (marquises dos elevadores, dentro de prefab) não deu para casar pela posição.
- **Na rotatória do vídeo, (180, 188),** as paredes invisíveis são:

  | Colisor fantasma (núcleo da build) | Posição | Distância do centro | Chão embaixo |
  |---|---|---|---|
  | Arvore_Rua_Lateral_Oeste_010_colisor (cápsula r 0,38 m × 4,45 m) | (173,7; 171,0) | 18,1 m, **no anel** | asfalto |
  | Arvore_Rua_Lateral_Oeste_013_colisor | (161,3; 193,0) | 19,4 m, **no anel** | asfalto |
  | Arvore_Rua_Lateral_Oeste_011_colisor | (161,3; 171,0) | 25,3 m, entrada oeste | asfalto |
  | Arvore_Rua_Lateral_Oeste_014_colisor | (173,7; 215,0) | 27,7 m, entrada norte | asfalto |
  | Arvore_Rua_Vila_Norte_008 / 009_colisor | (184; 136,8) / (184; 149,2) | 51 / 39 m, perna sul | asfalto |
  | Arvore_Rua_Lateral_Oeste_012_colisor | (173,7; 193,0) | 8,0 m, na ilha | grama da ilha |
  | Poste_Rua_Lateral_Oeste_006_colisor (malha do poste, 8,9 m) | (172,6; 190,0) | 7,7 m, na ilha | grama da ilha |

  Na fonte, todos eles estão com `m_IsActive: 0`: são as árvores e os postes da antiga "Rua Lateral Oeste", desligados quando a
  malha viária R1 passou por cima. Na build, o `_colisor` deles está `m_IsActive: 1` e `m_Enabled: 1`. Dois troncos invisíveis
  ficam no meio do anel, por onde ele anda no vídeo. As paradas de 8,0 s e 24,6 s batem com esse anel. Não tenho a posição exata
  do jogador no vídeo, então a ligação com cada tronco é provável, não medida.

- **No mapa inteiro, as 123 paredes invisíveis da build** (lista completa com x/z em `fantasmas_build_medidos.tsv`):
  - **42 troncos de árvore em cima do ASFALTO**:
    - Av. Oeste x 161–174, z 171–479 (28 árvores Arvore_Rua_Lateral_Oeste, metade na pista);
    - Praça do Vento z 135,1, x 655–904 (16 Arvore_rua, todas na pista);
    - Centro x 532,8, z 223–505 (Arvore_Rua_Centro_*);
    - Vila Norte z 149 (Arvore_Rua_Vila_Norte_000/004/008/009).
    Os outros troncos ficam na calçada.
  - **16 postes antigos invisíveis** (malha de 8,9 m): Poste_Rua_Lateral_Oeste_006…013, Poste_Rua_Centro_*, Poste_Rua_Vila_*,
    Bairro_Praca/Poste_rua_006/008/009.
  - **8 RUAS ANTIGAS inteiras** (MeshCollider de `Malhas/Ruas_ligacao.asset`): Rua_Arena_Praca, Rua_Centro_Arena,
    Rua_Centro_Parque, Rua_Centro_Parque_N, Rua_Centro_Praca, Rua_Laje_Centro, Rua_Parque_Praca, Rua_Vila_Laje.
    São pisos velhos embaixo do asfalto novo. Onde ficam acima dele, viram degrau invisível de 13 a 25 cm:
    - Rua_Laje_Centro em x 171–175, z 224–238, na saída norte desta mesma rotatória;
    - Rua_Centro_Arena em x 331–345, z 177–182;
    - Rua_Centro_Praca em x 526–535, z 223–237;
    - Rua_Parque_Praca em x 829–843, z 279–293, com 25 cm;
    - Rua_Arena_Praca em x 542–547, z 53–56.
  - **Vila:**
    - toldos antigos da casa G131/G124: estrutura e lona até 2,7 m, em x −41…−33 e 38…41, z 55–57;
    - Casa_C4_Pedras: degrau de 17 cm em x −47…−41, z 72;
    - Objeto_65/67_Liso: chapas de 2,2 m em x 10–29, z 56.
  - **Centro:** marquises desligadas das 12 torres, toldos de 4 prédios, Banco.005 do Terraço 06 e Palmeira_rua_045 do Parque.

### Causa B: colisão de piso VELHA depois de mexer só na malha visual (O12 + T09 + i07b + i07c)

Os pisos da malha viária colidem com uma malha **separada**, a "colisão simplificada" da O12 (`Otimizado/ColisaoO12A|J`). Quem
recortou o visual não regerou essa malha. Quando a sala de setores é gerada, o `RecortarPisos` só refaz o colisor se ele usa a
**mesma** malha do visual (`CidadeSetoresCenas.cs:550`), e a MalhaViaria fica sempre no núcleo. Por isso a colisão velha vai inteira
para o jogo, tanto no editor quanto na build.

| Objeto | Visual hoje | Colisão hoje | Fantasma (colisão sem visual) | Acima do chão visível |
|---|---|---|---|---|
| MalhaViaria/**Preenchimento_frestas** — colisão `ColisaoO12A/873dc4b2…_4300000.asset` (última mudança 25/11) | **7.277 tri** (era 133.991 em 25/11; T09 26/11, i07b 30/11 → 64.995, i07c 01/12 → 7.277) | **80.187 tri** | 73.913 tri (3.886 m²) | **11.036 tri, 482 m²; 8.755 com mais de 5 cm, 6.640 com mais de 10 cm, até 0,87 m** |
| MalhaViaria/**Calcadas** — `ColisaoO12J/3e7fff5e…` (i07c só ACRESCENTOU) | 158.420 | 233.096 | 16.090 tri (topos e guias que o i07 e o i07b tiraram do visual) | 15 tri; 6 com 23 cm (paredes de guia na grama, Arena sul x 436–466 z −98…−82) e (608; 340) com 13 cm |
| Bairro_Parque/**Calcada_externa** — `Colisao_T14/Calcada_externa_colisao.asset` | **0 tri** (esvaziada pelo i07b: "a colisão deles fica") | 2.068 | 2.068 (colisor ÓRFÃO) | 2 tri com até 3 cm (coincide com a peça nova) |
| **Chao_grama_cidade** — `ColisaoO12A/4f331792…` | 245.936 | 196.820 | 7 tri, mal decimados | 7 tri com até **2,5 m**: morro invisível na praia, x −240…−236 z 228–244 e x −224…−220 z 248–255 |
| Bairro_LajeNova/**Chao_Nivel_Baixo** — `ColisaoO12J/84f8ab50…` | 10.711 | 5.148 | 4 tri | laje invisível de 33 m² a 1,15 m acima da rua de baixo, x −97…−83 z 269–275 (conferir no Play) |

Onde ficam os 482 m² do Preenchimento (quadrados de 20 m em `agrupar.txt`, trechos em `trechos_preenchimento.txt`):
- **Praça do Vento/Parque** (x 640–920, z −80…120): 13–30 cm acima da calçada e do intertravado;
- **Centro** (x 280–340, z 280–300);
- **as 4 rampas que o T09 tirou do visual em 26/11** continuam na colisão, de 1,16 × 4,69 m, subindo até 0,146 m (14,6 cm), no anel das
  rotatórias (180, 559) e (562, 559). Conferido: o visual tem 0 triângulo em (175,1; 569,6) e a colisão tem 88 triângulos ali;
- mais 12 triângulos de 13 cm na (562, −130).

Na rotatória do vídeo, (180, 188), a Causa B não tem nada acima do chão: os 64 triângulos velhos do Preenchimento em (199; 166) ficam
rentes à calçada nova. Lá a culpa é da Causa A.

## 4. O que corrigir (alterar o que já existe; nada de sistema novo; o substituído é apagado)

1. **Gerador da build:**
   - `tools/web/WebSetoresCenas.cs`, em `Separar()` (linha 1229, antes de `var t = col.transform;`): colocar a MESMA linha do
     projeto, `if (!col.gameObject.activeInHierarchy || !col.enabled) continue;`, com o comentário o12l;
   - copiar o arquivo para `PipaVerse-Web/Assets/WebOtimizar/Editor/WebSetoresCenas.cs`;
   - levar junto a T14 de 18/11 que também falta (o bloco "SÓ o nó da sala fica").
   - Para não divergir de novo: o `CidadeSetoresCenas` foi PORTADO deste arquivo (cabeçalho o12f). Proponho, para ele decidir, que a
     build passe a chamar o gerador do projeto e que o gêmeo seja apagado (lei "substituído = apagado"). O mínimo obrigatório é a
     linha.
   - Isso some com as 123 paredes na próxima divisão (o `WebOtimizar.Windows` refaz os setores em toda build).
2. **Origem desligada na cena fonte:** as árvores e os postes da Rua Lateral Oeste, da Vila Norte, do Centro e da Praça, as 8
   `Rua_*` antigas e os toldos `ANTIGA_*` estão só DESLIGADOS, mas já foram substituídos. Pela lei "tirar = apagar", o certo é apagar
   esses GameObjects da `ReeloCity.unity` (a lista é a `fantasmas_build.tsv`). **Só com a ordem dele**, porque é outro arquivo e outro
   risco. Fora desta lista ficam:
   - as marquises das torres (lei "torres ficam como estão"), que o passo 1 já resolve;
   - tudo que for `Casa_G131_*` usado pelo prólogo, que precisa ser conferido antes.
3. **Regerar as colisões velhas a partir da malha visual ATUAL**, mantendo guid/fileID para a cena não mudar (o mesmo método que o
   i07c usou: "a colisão da dona recebe os mesmos triângulos"):
   - `ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset` = triângulos do `Preenchimento_frestas_t18.asset` de hoje
     (7.277). Saem os 73.913 fantasmas, as 4 rampas do T09 e os degraus de até 0,87 m;
   - `ColisaoO12J/3e7fff5e48bd43d4d8df215aca29ca7f_8588303597469763606.asset` = triângulos do `Calcadas_t18.asset` de hoje;
   - `ColisaoO12A/4f331792061ffa040a624cd82244d489_5215323628744088916.asset` (grama): refazer pelo menos as 2 regiões da praia pela
     malha visual (ou a malha inteira, se a decimação for refeita sem subir acima do visual);
   - `ColisaoO12J/84f8ab50844a2754dba80bb6e24a5161_-7063370625008922178.asset` (Chao_Nivel_Baixo): refazer pelo visual;
   - **Calcada_externa** e as 9 `Calcada_saida_*` do Parque estão com o visual esvaziado (0 triângulo) pelo i07b: apagar o objeto
     inteiro, junto com o `Colisao_T14/Calcada_externa_colisao.asset` (colisor órfão).
4. **Setores:**
   - no editor, regerar os setores do projeto (Gerado/Cidade/Setores, que são de 26/11);
   - na build, o `WebOtimizar.Windows` já refaz;
   - os `ColisorSo` da cópia (`WebGerado/ColisorSo`) são refeitos na divisão a partir das malhas do item 3.

## 5. Como provar e como garantir que nunca volta

- **Prova pela conta (sem Unity), rodando de novo os scripts desta pasta:**
  - `fantasmas_build.py` sobre o núcleo novo da build → **0** `_colisor` com origem desligada (hoje 123);
  - `fantasma2.py` → **0** triângulo de colisão de piso mais de 2 cm acima do chão visível (hoje 11.036 no Preenchimento, 15 na
    Calcadas, 7 na grama, 4 na Laje Nova);
  - `perto.py 180 559` e `perto.py 562 559` → 0 (as rampas do T09).
- **Prova no jogo:** no Play por setor (trava, fora do horário dele):
  - andar de skate e a pé pelos pontos da tabela da Causa A;
  - fazer a volta completa no anel da (180, 188), passando em (173,7; 171) e (161,3; 193);
  - passar pela Av. Oeste x 173,7 z 259–479;
  - na Praça do Vento, passar em z 135 x 655–904;
  - atravessar as rotatórias (180, 559) e (562, 559) pelo lado norte;
  - nenhuma parada nem rebote (contador `Skate.Rebotes` = 0) fora de objeto visível.
  E repetir o mesmo trecho na **build**, porque o defeito A só existe lá.
- **Contra regressão (lei):**
  - **A.** Pôr no `build20.sh` (e nos próximos) a conferência automática do núcleo de `PipaVerse-Web`: nenhum `_colisor` cujo
    original esteja desligado; se houver, "BUILD FALHOU". É o `fantasmas_build.py`, que já roda em ~1 min, com pouca memória.
  - **B.** Regra para todo aplicador que mexe em malha visual de piso: se o MeshCollider do objeto usa OUTRA malha
    (`ColisaoO12*`, `Colisao_T14`), regerar essa malha no mesmo aplicador e conferir colisão × visual. Os aplicadores do T09, do
    i07b e do i07c não fizeram isso: o i07b escreveu "Nenhuma colisão compartilhada foi tocada" e "a colisão deles fica". Pôr o
    `fantasma2.py` como conferência obrigatória dos aplicadores de piso.

## 6. Riscos e o que mais o conserto toca

- **Item 1:**
  - o núcleo da build perde ~123 colisores, de objetos que ninguém vê;
  - quem sonda a cidade longe (TrafegoCidade, PovoarCidade, ChaoAlcancavel) não deveria contar com tronco invisível;
  - o trânsito pode passar a usar a faixa onde antes "batia" no nada (melhora).
- **Item 3:**
  - a colisão do Preenchimento fica igual ao desenho: onde o remendo era o ÚNICO chão, o i07c já pôs piso de verdade na Calcadas e
    no Asfalto (conferência dele: buraco 0);
  - mesmo assim, conferir buraco com o script do item 03 (buracos no chão) depois de regerar, porque esse item mexe nas mesmas
    malhas;
  - na grama, refazer pela malha visual pode aumentar o número de triângulos: medir o tamanho;
  - fazer cópia datada antes (lei "não piorar o que ficou bom").
- **Item 2 (apagar da fonte):** toca a `ReeloCity.unity`, que é grande. Precisa de trava, Unity fechado ou script de editor fora do
  Play. Conferir que nenhum script procura esses nomes (`Rua_*`, `Casa_G131_*`).
- **Coordenar** com os itens 02 (postes duplicados), 03 (buracos no chão) e 08 (fiação): mexem em postes e pisos dos mesmos
  lugares.
- **Lei "só o que ele mandou":** os itens 1 e 3 são exatamente "colisor invisível". O item 2 (apagar objetos desligados) e a
  unificação dos geradores ficam para ele decidir.

## 7. Arquivos desta pasta

- **Vídeo:** `quadros/`, `folhas/`, `janelas/j0,j1,j2.jpg`, `movimento.txt`, `fala.txt` (vazio).
- **Índices:** `fonte.pkl`, `web_nucleo.pkl`, `web_perto_*.pkl`, `guids.pkl`, `guids_web.pkl`.
- **Causa A:** `fantasmas_build.tsv` (123 colisores) e `fantasmas_build_medidos.tsv` (o que cada um bloqueia e o chão embaixo).
- **Causa B:** `fantasma2.txt`, `agrupar.txt`, `trechos_*.txt`, `fantasma2.pkl`.
- **Scripts:** `scripts/` (indice, base, malha, geo, fantasma2, agrupar, perto, detalhe, fantasmas_build, medir_build, regiao,
  anel_go, cols_lista, unicos).
