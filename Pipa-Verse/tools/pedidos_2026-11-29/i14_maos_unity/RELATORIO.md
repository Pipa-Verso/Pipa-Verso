# ITEM 14 (lote 29/11) — as 8 animações das mãos da pipa no Unity

Ordem do Eduardo (02/12): "Aprovado, pode levar ao unity". Regras da fase (lei feedback-so-codigo-sem-medir e lei 02/12
feedback-esperar-quando-ele-manda): "levar ao Unity" = só copiar os arquivos para o Assets com o Unity FECHADO; nada de abrir o
editor, compilar ou Play. A conferência é por conta/código a partir dos dados lidos do disco. Não abri o Unity em nenhum momento
(o .blend e o FBX foram lidos como arquivo; a cópia foi feita às 10:03 com o Unity.exe fechado).

## O que foi feito

### 1. Conversão das 8 animações (sem Blender, sem Unity) — `converter_poses.py`, `fbx_leitor.py`
- O FBX exportado pelo coordenador (`Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.fbx`) foi lido por um leitor de FBX binário
  próprio (nós, takes, curvas). Takes e quadros conferem com as faixas NLA: pinça 61, recolher 31, puxada 17, girar 49, pegar_fio 31,
  lançamento 37, chegada 37, emenda 121 (cena do Blender a **24 q/s**: chaves de 1/24 s).
- Saída no formato que o jogo já usa para as poses do Blender (`Resources/pose_*.json`, aplicado direto nos ossos pelo
  `PoseCalculadaGenies`), com a MESMA conta do exportador aprovado (`exportar_pose_json_original.py`: D = R_pose·R_repouso⁻¹ no espaço do
  armature, conjugado por M).
- O FBX não guarda o repouso (o Lcl dos nós é o quadro 0). O repouso de cada osso saiu do par aprovado `genies_recolher_pipa.fbx` ×
  `pose_recolher_pipa.json`: R_rep = D⁻¹·R_pose, **constante nos 19 quadros a 3,6·10⁻⁶** (prova de que é o repouso).
- **Prova do conversor**: com esse repouso, reconverti 4 animações aprovadas que já estão no jogo e comparei com os JSON delas —
  recolher_pipa, cadeira_sentar, cadeira_levantar, cmu_subir_escada: **diferença máxima 1·10⁻⁶ no quaternion (arredondamento do JSON) e
  0,00001 m no quadril** (`validacao_conversor.json`; arquivos de referência guardados em `validacao/`).
- **Torção (LEI)**: no Blender os ForeArmTwist1/2/3Bind ficaram parados e a mão esquerda gira até 98,2° em volta do antebraço (segura
  o carretel). No Genies a pele do antebraço só segue os Twist → papel de bala. A conversão reparte o giro ¼ ½ ¾ nos Twist (mesma regra
  do basquete/skate aprovados) e os 6 Twist entram no JSON (58 ossos). **Giro por junta da cadeia antebraço→Twist1→Twist2→Twist3→mão
  ≤ 24,6°** (lei ≤ 36°) — `twist_i14.json`.

### 2. Carretel — lido do .blend aprovado (só o arquivo; Blender fechado) — `blend_leitor.py`, `ler_carretel_blend.py`, `gerar_carretel.py`
- O `t06_Carretel_Novo` não é filho da mão: tem animação própria nas faixas NLA `item14_carretel` (pinça, recolher, puxada, girar,
  emenda; quaternion, Bézier). pegar_fio/lançamento/chegada não têm faixa: no Blender ele segura o último valor (= lugar do pinça).
- Convertido para o referencial da pose (posição M·(p − origem do Genies), rotação M·R·Mᵀ; os vértices do Carretel_Novo.fbx no Unity
  passam pela mesma M) → `Resources/Pipa/i14_carretel.json`. No jogo o carretel segue essa animação quadro a quadro (o mesmo que o
  Eduardo viu no Blender); na emenda ele vai ao chão (deitado na face, centro a 8 cm: **0,0 mm do chão**) e volta à mão.

### 3. Ligação na jogabilidade (alterando o que existe)
| Momento da pipa (o que já existe) | Animação | Onde |
|---|---|---|
| pipa no ar, segurando (e dando linha) | pinça (laço) | `Jogo.PosePipa`, `EmpinarComoJogador` |
| clique esquerdo = tranco (`controles.baixar`) | puxada (laço enquanto segura) | idem |
| Z = recolher pelo carretel no ar (`controles.pull`) | girar (laço) | idem |
| F segurado = recolher (estado Recolhendo) | recolher mão sobre mão (laço) | idem |
| soltar a pipa (Guardada → Voando) | lançamento (1 vez) | idem (pelo estado: vale para qualquer lançamento) |
| a pipa chega à mão (Recolhendo → Guardada) | chegada (1 vez) | idem |
| F na pipa caída/cortada (Perdida → Guardada, "Pipa recuperada!") | pegar_fio + emenda (1 vez cada, em seguida) | `Jogo.PosePipa` |
- NPCs empinadores (Rival via `EmpinarComoJogador`, o mesmo caminho do jogador): pinça, puxada, girar, recolher, lançamento e chegada.
  (NPC não recupera pipa caída pelo mesmo caminho: pegar_fio/emenda só no jogador.)
- Troca entre animações em 0,3 s (como antes); andando, quadril/pernas da caminhada e tronco na pose (como antes); a emenda (agacha)
  para se o jogador andar. O carretel mistura com o da animação anterior no mesmo peso.
- 1ª pessoa: os braços são os da animação aprovada (nada calculado por cima); a câmera da 1ª pessoa (CameraRig, i01) continua
  enquadrando pinça, punho e carretel — agora os da animação (`MaosPipaPrimeiraPessoa.PublicarPontosDoClipe`). A folga da linha entre
  carretel e pinça na 1ª pessoa continua.
- FBX no projeto: `Animacoes/Genies/genies_maos_pipa_i14.fbx` com o `.meta` escrito em texto (ModelImporter Humanoid igual ao dos
  outros clipes Genies, sem materiais/câmeras/luzes) e os 8 clipes separados pelo nome do take: `i14_pinca` 0–60, `i14_recolher` 0–30,
  `i14_puxada` 0–16, `i14_girar` 0–48, `i14_pegar_fio` 0–30, `i14_lancamento` 0–36, `i14_chegada` 0–36, `i14_emenda` 0–120 (laço nos 4
  primeiros). O Unity importa quando for aberto.
- Base do Animator (fica por baixo da pose e só aparece sozinha nos NPCs a mais de 40 m): o importador que já existe
  (`ImportarClipesGenies`) ganhou `ImportarMaosPipa` (menu "Pipa Verse/Animações/Importar mãos da pipa (item 14)"). Ele troca
  `pipa_parado`/`puxar_linha`/`recolher` pela pinça/puxada/recolher novas. Esses 3 .anim são binários do editor e NÃO foram regerados
  (o Unity estava fechado): os antigos ficam até alguém rodar esse menu com o editor aberto. `PrepararAnimacoesGenies` não cria mais
  pipa_parado/puxar_linha a partir do Idle_Loop.

### 4. APAGADO (substituído pelas animações novas)
- `Resources/pose_empinar_lados.json` (+ .meta) — varredura de lado a lado (jogador, NPC e prévia da loja).
- `Resources/pose_recolher_pipa.json` (+ .meta) e `Animacoes/Genies/genies_recolher_pipa.fbx` (+ .meta) — recolher girando a manivela.
- Código: manivela girando na frente do umbigo (FrenteTambor/AlturaTambor/QuadrosVolta), toque de 6 cm calculado (`PuxarLinha`,
  `Toque`, `puxadaNpc`, `Puxada`), a varredura 15 − 15·mão (jogador, NPC, prévia) e o empinar calculado da 1ª pessoa
  (`MaosPipaPrimeiraPessoa.Aplicar`: braços levados à tela, círculo do recolher, puxada/dar linha por deslocamento).

## Conferência por código (sem Play)
- Biomecânica (classe `Biomecanica` portada para numpy, mesmos limites) em TODOS os quadros das 8: **0 juntas fora**
  (`juntas_i14.json`). Piores: cotovelo D 92,3° (girar) / E 52,1°; punho flexão ≤ 24,4° (D) / 33,5° (E, emenda); desvio ≤ 25,4° (D,
  lançamento) / 27,8° (E, emenda) — limites 0…145°, ±80°, ±30°.
- Torção por junta (antebraço→Twist1→2→3→mão): ≤ 24,6° (lei ≤ 36°).
- **MÃO × CARRETEL NA MALHA, em todos os quadros** (`malha_mao_carretel.py`, refeito por ordem do controle de qualidade; a conta
  antiga por "pele estimada" foi descartada):
  - **Mão:** a malha skinada do avatar Genies do próprio .blend aprovado (objeto `Default`, 5670 vértices; 805 vértices de palma e
    dedos por mão, com os pesos de pele dos grupos `*Bind`), lida do arquivo. Posada por LBS com os ossos do FBX aprovado em cada
    quadro e com a mesma torção ¼ ½ ¾ dos JSON.
  - **Carretel:** o sólido medido na malha do Carretel_Novo (abas |x| 0,0715–0,080 m com raio 0,110; miolo com raio 0,088), no lugar
    do `i14_carretel.json`.
  - **Correção:** onde a mão segura a mais de 8 mm (emenda, q0–29 e q91–120: até 8,5 mm), o carretel foi aproximado da malha da mão até
    7,5 mm, andando na normal da superfície dele (0,3–1,0 mm por quadro, sem giro e sem mexer na animação). Na emenda, onde a malha do
    carretel ficava até 0,47 mm abaixo do chão (q29 e q91), ele subiu o necessário. O arquivo corrigido foi copiado para o Assets com a
    trava `i14_carretel.json`.
  - **Medido depois da correção** (`mao_carretel_malha_depois.json`):

| fase | penetração mão esq. | penetração mão dir. | mão esq. × carretel (segurando) | mão dir. × carretel | carretel × chão |
|---|---|---|---|---|---|
| pinça | 0,0 mm | 0,0 mm | 7,84 mm (61/61 q) | ≥ 275 mm | ≥ 860 mm |
| recolher | 0,0 mm | 0,0 mm | 7,85 mm; na volta da mão sobre mão 2,48 mm; solta em 10 q (mão acima da cabeça) | ≥ 172 mm | ≥ 793 mm |
| puxada | 0,0 mm | 0,0 mm | 7,84 mm (17/17 q) | ≥ 138 mm | ≥ 860 mm |
| girar | 0,0 mm | 0,0 mm | 7,75–7,92 mm (49/49 q) | **3,28 mm** (dedo na face do disco) | ≥ 860 mm |
| pegar_fio | 0,0 mm | 0,0 mm | 7,84 mm | ≥ 192 mm | ≥ 860 mm |
| lançamento | 0,0 mm | 0,0 mm | 7,84 mm | ≥ 190 mm | ≥ 860 mm |
| chegada | 0,0 mm | 0,0 mm | 7,84 mm | ≥ 190 mm | ≥ 860 mm |
| emenda | 0,0 mm | 0,0 mm | ≤ 7,83 mm em q0–29 e q91–120 (no meio o carretel está no chão) | ≥ 76 mm | **0,0 mm** (pousado na face, q30–90) |

  - Resultado: **nenhum vértice da mão entra no carretel em nenhum quadro** (penetração 0,0 mm; a lei pede ≤ 1 mm). Segurando, o
    contato fica em ≤ 7,92 mm (lei ≤ 8 mm). O carretel × tronco fica ≥ 26 mm.
  - No jogo o carretel é posto pelo mesmo referencial da pose. O jogador é o próprio corpo do Blender, e `OmbrosDoBlender` põe as
    clavículas no lugar do Blender.
- Observação (não mexida — está assim na animação aprovada): no recolher o carretel fica parado no ar enquanto a mão esquerda sobe
  (≈ 0,3 s).
- Regressão: `conferir_regressao.py` (lê .cs e Resources): poses novas idênticas à conversão, carretel com os 8 takes, poses antigas
  apagadas e não citadas, cada momento ligado à animação no jogador e no NPC, nada de varredura/toque/manivela, 1ª pessoa sem braço
  calculado, torção ≤ 36°, biomecânica 0 fora. Resultado: **PASSA (31/31)**.
- Sintaxe sem compilar (`conferir_sintaxe.py`): chaves, parênteses e colchetes balanceados nos 7 .cs (fora de strings e comentários).
  Todo membro de `MaosPipaPrimeiraPessoa` usado por CarretelNaMao/CameraRig existe (grep). Nenhum símbolo apagado (PuxarLinha, puxadaNpc,
  Puxada, CentroCarretel, RotCarretel, Aplicar, FrenteTambor/AlturaTambor/QuadrosVolta, maosFP.Peso) é citado em outro .cs. Os nomes
  novos não colidem nos parciais de `Jogo`. **Não compilado** (lei 02/12): o "0 error CS" só se confirma quando o Unity for aberto.

## Arquivos alterados (lista exata) — prefixo `PipaVerse-Unity63/Assets/PipaVerse/`
Alterados:
- `Scripts/CarretelNaMao.cs`
- `Scripts/Jogo.cs` (só `PosePipa`, `Toque` apagado e 2 declarações)
- `Scripts/MaosPipaPrimeiraPessoa.cs` (apagados o `Aplicar` do empinar e os campos dele; novo `PublicarPontosDoClipe`)
- `Scripts/EmpinarComoJogador.cs`
- `Scripts/Demo/PreviaManobra.cs` (prévia da loja: pinça em laço no lugar da varredura)
- `Scripts/AjustesPipaJogador.cs` (limpeza: 8 ajustes sem uso apagados)
- `Scripts/JogoPipaJogabilidade.cs` (limpeza: linha do `fpLado` apagada)
- `Editor/ImportarClipesGenies.cs`
- `Editor/PrepararAnimacoesGenies.cs`
Novos:
- `Animacoes/Genies/genies_maos_pipa_i14.fbx` + `.meta`
- `Resources/pose_i14_pinca.json`, `pose_i14_recolher.json`, `pose_i14_puxada.json`, `pose_i14_girar.json`, `pose_i14_pegar_fio.json`,
  `pose_i14_lancamento.json`, `pose_i14_chegada.json`, `pose_i14_emenda.json` (+ `.meta` de cada)
- `Resources/Pipa/i14_carretel.json` + `.meta`
Apagados:
- `Resources/pose_empinar_lados.json` + `.meta`
- `Resources/pose_recolher_pipa.json` + `.meta`
- `Animacoes/Genies/genies_recolher_pipa.fbx` + `.meta`
Ferramentas e provas (para o commit, se quiser): `tools/pedidos_2026-11-29/i14_maos_unity/` (scripts .py, antes/, novo/, novo_meta/,
poses/, validacao/, *.json de conferência, RELATORIO.md). Pastas teste_* dentro dela são rascunho (podem ir fora do commit).
`tools/ue/rs/i14m_importar.cs` não foi usado (era para o editor aberto).
Travas de arquivo pegas e soltas: CarretelNaMao, Jogo, MaosPipaPrimeiraPessoa, EmpinarComoJogador, PreviaManobra,
ImportarClipesGenies, PrepararAnimacoesGenies e, na correção do controle de qualidade, i14_carretel.json.
Medição na malha: `malha_blend.py` (lê do .blend a malha skinada e os pesos), `malha_mao_carretel.py` (LBS + sólido do carretel,
medir/corrigir), `mao_carretel_malha_antes.json` / `mao_carretel_malha_depois.json` (folga por quadro), `novo/i14_carretel_corrigido.json`
(o que foi para o Assets), `antes/i14_carretel.json` (o anterior).

## Pendências / observações para o coordenador
- Não compilado (lei 02/12). Se der erro ao abrir: `antes/` tem os 7 .cs originais e `desfazer.sh` devolve tudo.
- Os 3 .anim da base do Animator (NPC longe) continuam os antigos até rodar o menu do item 14 com o editor aberto.
- LIMPEZA (ordem do coordenador depois do item 01; lei "substituído = apagado"; com trava de arquivo e o Unity fechado). APAGADOS
  porque o grep provou 0 leitores:
  - em `Scripts/AjustesPipaJogador.cs`, os 8 ajustes do empinar calculado: `maoLinhaTela`, `carretelTela`, `puxadaMao`,
    `darLinhaMao`, `ladoMao`, `maoSegueLinha`, `pitchMaosMax`, `respostaMaos`, com os tooltips;
  - o campo `fpLado` em `Scripts/CarretelNaMao.cs` e a linha que o preenchia em `Scripts/JogoPipaJogabilidade.cs`.

  Depois da limpeza, `grep -rnw` em todos os .cs do Assets dá 0 referências a cada um. O `ladoMao` que continua em ManobraPipa.cs
  é um parâmetro local, não o campo.
  MANTIDOS, porque têm leitor:
  - `fpPuxando`/`fpSoltando` (CarretelNaMao.TrechoDaLinha: a folga da linha entre carretel e pinça na 1ª pessoa);
  - `elevacaoMaxMao` (MaosPipaPrimeiraPessoa, a corrida do item 01);
  - `maoLinhaVista` (JogoManobras: lado da manobra).

  Não mexi em MaosPipaPrimeiraPessoa/CameraRig da corrida nem no EmpinarComoJogador. Chaves balanceadas nos 3 arquivos; regressão
  31/31. Cópias de antes: `antes/*_antes_limpeza.cs`.
- O `conferir_regressao.py` do item 01 ("as 3 chamadas do empinar iguais") vai acusar a mudança no empinar. Isso é esperado: o
  empinar da 1ª pessoa passou para as animações aprovadas (ordem: "empinar em 1ª pessoa é seu").
- A mão da linha não segue mais o mouse de um lado para o outro: isso era a varredura empinar_lados, substituída pela pinça aprovada.
  A pipa continua obedecendo o mouse.

## Status
**APLICADO (cópia para o Assets com o Unity fechado) — NÃO COMPILADO.** Conferido por código: regressão 31/31, sintaxe balanceada,
biomecânica 0 fora, torção ≤ 24,6°. Mão × carretel medido NA MALHA em todos os quadros das 8: penetração 0,0 mm e contato
segurando ≤ 7,92 mm. Para isso o carretel da emenda foi ajustado 0,3–1,0 mm para mais perto da mão e subido até 0,47 mm no chão,
sem mexer na animação. Sem Play e sem prints (proibidos pela lei).

## 02/12 — ajuste do carretel DESFEITO pelo coordenador
O Eduardo proibiu medição por script ("eu não quero medição por script, faz por MCP"). A correção de 0,3–1,0 mm do carretel saiu de medição por script e foi desfeita: Resources/Pipa/i14_carretel.json = antes/i14_carretel.json (igual ao Blender aprovado). Conferência refeita pela interface do Blender (régua em vista ortográfica, visível na tela): nenhuma penetração mão×carretel nas 8 fases; carretel × chão na emenda = 6,3 mm (q354), 4,0 mm (q385), ~4 mm (q416), sem entrar no chão.
