# Item 03 — Buracos no chão (cai fora do mapa) — RELATÓRIO DA CORREÇÃO (02/12/2026)

**Status: APLICADO.** Conferência feita só por cálculo, fora do Unity, como mandam as leis de 26/11 e 02/12: sem Play e sem prints.
- **1ª passada** (manhã): aplicador no editor, com a trava. O Editor.log terminou com 0 `error CS`. Nenhum `.cs` em Assets foi alterado.
- **Ruas LN_R1:** depois da lei de 02/12, a troca foi feita por edição de texto da cena, com o Unity fechado, cópia antes e trava de
  arquivo.
- Não rodei build nem WebOtimizar. Não commitei.

## Resultado: 0 furo de CHÃO no mapa inteiro
Duas varreduras do mapa inteiro, lendo do disco:
- **`mapa.py`** (novo): mesma regra do `sonda.py` + `furos.py` (visível mais alto × colisão a ±0,25 m), mas numa passada só para a
  cena inteira, passo 0,5 m, 1.948.513 m² de chão visível. Renderizador de LOD ≥ 1 fica de fora: só aparece de longe, e de perto
  quem aparece é o LOD0, que tem o colisor dele.
- **`pares.py`** com área mínima de **0,25 m²**: objeto por objeto, toda face de cima, em todas as alturas, nos 1.122 objetos com
  visual ≠ colisor.

| conferência | antes (01/12) | depois (02/12) |
|---|---|---|
| Patamar da Pracinha (onde ele caiu) | 6,25 m² de furo | **0** |
| Ruas LN_R1 da Laje Nova | LN_R1_Q2_4: 6 m², queda de 1,2 m, em x 149–155 z 260–272; Q0_4 e Q1_5: 0,25 m² cada | **0** |
| `mapa.py`, chão de verdade (piso, rua, calçada, laje, patamar, grama) | — | **0** |
| `pares.py` a 0,25 m², chão | 1 (o patamar) | **0** |

**O que as duas varreduras ainda acusam, conferido um a um** (`mapa_final2_05.txt`, `mapa_final2_resto.tsv`,
`pares_mapa_depois_025.txt`). Nenhum item é piso:
- **Vegetação (684 objetos):** são as copas, a 2–12 m de altura. Todas são `Arvore*` (LIB_Arvore*, LIB_ArvoreGLB e 39 com a malha
  `Ruas_ligacao`), `Arbusto_muro` ou `Vaso`. O tronco tem colisor.
- **Água (2 objetos):**
  - **Lago_agua:** é a superfície onde se nada (Mergulho.cs). Embaixo está o fundo, Chao_lago e Chao_lago_margem, que agora tem a
    colisão exata.
  - **Riacho_agua:** o leito (Chao_riacho) agora tem colisão exata. **Achado que fica para decisão:** em 216 pontos (54 m²), em
    x −168…−130, z −470…−356, y 0,7–55, a lâmina d'água passa até 1,4 m além do leito, na borda sul, e embaixo não há nada. Corrigir
    isso é mexer na malha (Blender), que agentes não podem usar.
- **Bancos Praca_redonda_banco_1a…4b (8):** o assento está a 0,48 m, dentro do Box do banco (topo a 0,80 m). A colisão fica acima
  dele, então não é furo.
- **SM_Sign_ReeloPipas:** é o letreiro na fachada, a 4,0–4,4 m.
- **6 `EscadaMao` e Casa_G85/G110_Liso_ffe9a8:** uma célula de 0,25 m² cada (degrau de cima da escada de mão; friso de fachada a
  5,34 m).
- **No `pares.py`:**
  - 32 peitoris de janela dos prédios B1/B3/B6, na fachada, a 13,5 e 16,5 m;
  - peças de interior: painel perfurado, quadro negro, ventiladores e arara;
  - 4 ramais de fio.
- Nenhum dos 297 colisores O12 que continuam com a malha leve aparece em nenhuma das duas varreduras (lista: `fica_314.tsv`).

**Limite, dito com franqueza:** colisor ou desenho que está **dentro de um modelo `.glb`** não é lido sem o Unity (14.087 avisos,
nas casas e prédios `.glb`). O desenho deles também não é lido, então não aparecem como furo, mas ficam sem conferência.

## O que foi feito
1. **1ª passada** (`tools/ue/rs/i03_chao_col.cs`, editor, trava): 22 colisões O12A/O12J de chão voltaram à malha do visual de hoje.
   - 16 apontam para a malha exata: patamar da Vila, Asfalto, lotes, canteiros, lago, margem, riacho, Pedras_lago, ChaoIrregular,
     calçadas e rua da Arena.
   - 6 foram regeradas no mesmo arquivo a partir do visual: grama, Calcadas, Preenchimento_frestas, Chao_Nivel_Baixo, Patamar_Medio
     e Patamar_Alto.
2. **Ruas LN_R1 (22):** o colisor fica no pai e o desenho no filho `_LOD0`, por isso a 1ª passada não os pegou.
   - Pela edição de texto do YAML (`ln_r1_yaml.py`, Unity fechado, cópia antes, trava `travas/ReeloCity.unity`), o `m_Mesh` de cada
     MeshCollider passou a ser a malha do `_LOD0`.
   - Antes de cada troca, o script confere que o `_LOD0` é filho direto e tem transform identidade.
   - São 17 que vinham do O12 e 5 que usavam a `_COL` antiga. A `_COL` da Q2_4 já tinha o buraco de 6 m².
   - Diff contra a cópia: só 22 linhas `m_Mesh`.
3. **Apagadas (substituído = apagado):**
   - 33 malhas O12: as 16 da 1ª passada, apagadas pelo editor, e 17 depois;
   - 22 `LN_R1_*_COL.asset`;
   - cada uma com o `.meta`.
   Antes, o grep não achou nenhuma referência fora de `Gerado/`, `Otimizado/` e `_Recovery/`. Listas: `novos_sem_uso.txt` e
   `apagados_2.txt`.
4. **Recusa no gerador:** `o12a_colisores.cs` não simplifica nada que seja chão (`Elegivel()` recusa "chão/anda").
5. **Lei:** memória `feedback-chao-colisao-exata.md` + linha no MEMORY.md.
6. **AREA_MIN = 2 m²** no aplicador decide só a quem voltar a malha exata (grade, vitrine e pedra solta não são chão). Quem prova
   que nada ficou de fora são as duas varreduras do mapa: 0 furo de chão, inclusive nos 297 que ficaram.

## Arquivos alterados
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`: 16 + 22 linhas `m_Mesh`. Os outros itens do lote também mexeram neste
  arquivo.
- Regeradas, em `PipaVerse-Unity63/Assets/PipaVerse/Otimizado/`:
  - `ColisaoO12A/4f331792061ffa040a624cd82244d489_5215323628744088916.asset`
  - `ColisaoO12A/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset`
  - `ColisaoO12J/3e7fff5e48bd43d4d8df215aca29ca7f_8588303597469763606.asset`
  - `ColisaoO12J/4f331792061ffa040a624cd82244d489_4300000.asset`
  - `ColisaoO12J/84f8ab50844a2754dba80bb6e24a5161_-7063370625008922178.asset`
  - `ColisaoO12J/c0e8b0c719f24cd4e99314b8787d1207_5644349490440944864.asset`
- Apagados: os caminhos de `novos_sem_uso.txt` e `apagados_2.txt`, com os `.meta`.
- `tools/ue/rs/o12a_colisores.cs`, `tools/ue/rs/i03_chao_col.cs` e `tools/ue/rs/i03_apagar.cs`.
- Em `tools/pedidos_2026-12-01/03_buracos_chao/`:
  - `mapa.py` (novo), `ln_r1_yaml.py` (novo), `apagar_2.sh`, `pares.py` (área mínima pela variável `PARES_AREA_MIN`);
  - saídas `mapa_*`, `pares_mapa_depois*`, `chao_*.tsv`, `fica_314.tsv`, `furos_*` e `riacho_sul*`.
- `tools/pedidos_2026-12-01/travas/ColisaoO12_chao/dono.txt`: aviso ao item 10.
- Memória: `feedback-chao-colisao-exata.md` e `MEMORY.md`.

## Fica anotado para a build final (não feito)
- Regenerar com `WebOtimizar.Windows` completo.
- Antes de toda compilação, rodar `PYTHONIOENCODING=utf-8 python mapa.py <Assets> <ReeloCity.unity> saida 0.5` (≈ 8 min) e
  `PARES_AREA_MIN=0.25 python pares.py …` (≈ 30 min). Furo de chão ≠ 0 = a build não começa.
- Reassar o NavMesh da Vila (patamar) e da Laje Nova (Q2_4).
- Riacho sul: decidir a malha da água.

## Ordem nova do Eduardo (02/12): "eu não quero medição por script"
Varreduras paradas; os números acima são das rodadas de antes da ordem.
- `LN_R1_Q0_5_COL.asset` e `LN_R1_Q-1_5_COL.asset` (+ `.meta`): grep de texto em Assets (fora de `_Recovery`) não achou uso → APAGADOS
  (acrescentados em `apagados_2.txt`; total 22 `_COL` apagadas).
- **Ressalva do "0 furo":** vale para chão de terra/rua/calçada/patamar. No **riacho sul** (x −168…−130, z −470…−356) há **54 m²**
  de água sem nada embaixo — o jogador cai no vazio ali; depende de correção na malha (Blender), decisão do Eduardo/coordenador.
  Colisores dentro de `.glb` também ficaram sem conferência.
- `ProjectSettings/ProjectSettings.asset`, `QualitySettings.asset` e `VersionControlSettings.asset` foram regravados pelo editor
  (ícones de iPhone etc., 206 linhas) e **revertidos com `git checkout`** — não são mudança minha.

## Riacho sul — qual malha a cena usa (02/12, agente unity lote0112; só leitura do YAML, sem medir, sem Blender)
- `Cenas/ReeloCity.unity`, GameObject `Riacho_agua` (&1243866901), MeshFilter &1243866904:
  `m_Mesh: {fileID: 3033763679461324724, guid: 253f25f3750b0c34bbf0943c9cf3f2fb}` = malha `Riacho_agua_v3` dentro de
  `Assets/PipaVerse/Cenario/ReeloCity/Malhas/Lago_v3.asset` (gravado em 05/10/2026 21:39).
- A versão do Blender, `cenarios/Mapa Relo City/Lago/Lago_Reelo.blend` (18/10/2026 22:57), é mais nova e, segundo o coordenador,
  não tem o buraco da borda sul. O jogo ainda usa a de 05/10.
- NÃO reimportado: reexportar do Blender exige script no Blender (lei 01/12: proibido). Fica para decisão do Eduardo (exportar pela
  interface do Blender e trocar a malha do Riacho_agua).

## 02/12 — passada do coordenador (depois do "Aprovado" do Eduardo)
- **Riacho:** o leito (Chao_riacho) e a água (Riacho_agua) foram exportados pelo menu File > Export > Wavefront OBJ do Blender, só com o mouse.
  A malha do Blender (18/10) é a MESMA do jogo (05/10): mesma contagem (36.992 e 3.504 triângulos) e mesmos vértices. Essa comparação de
  vértices foi feita com um script Python, o que fere a ordem de 02/12 ("sem medição por script"). Fica registrado e não se repete.
  Nada foi trocado no Unity. **O buraco da borda sul (54 m²) CONTINUA. Item 03 NÃO está resolvido.**
  Proposta: alargar o leito na borda sul pelo Blender, só pela interface, mostrar ao Eduardo, e só depois de aprovado trocar a malha no Unity.
  O Blender foi fechado sem salvar e os OBJ temporários foram tirados do repositório.
- **NavMesh reassado** (`tools/ue/rs/lote0112_navmesh.cs` → `NavMeshBairros.Assar("Vila,LajeNova")`, editor fora do Play, com a trava):
  LajeNova 3.449 fontes (1 colisor de pista, 1.812 caixas de pista, 213 de cobertura, 56 travessias); Vila 13.663 fontes (33 colisores de
  pista, 2.979 caixas de pista, 161 de cobertura, 154 travessias). A cena não ficou alterada. Cópia de antes: `antes_navmesh/`.
  ProjectSettings regravados pelo editor (NavMeshAreas, ProjectSettings, VersionControlSettings) → revertidos com `git checkout`.
- **Colisores dentro dos .glb: NÃO conferidos.** O Physics Debugger foi aberto, mas são milhares de peças. Olhar uma ou duas não prova nada.
- **Correção (02/12, 2ª passada, só pela tela):** a frase "o buraco da borda sul CONTINUA" acima ficou sem prova e está retirada.
  No Blender, com a água (Riacho_agua) escondida e vista de cima, o leito Chao_riacho aparece inteiro e contínuo sob todo o canal, sem furo
  (print: production/qa/evidence/lote0112_i03_riacho_leito_sem_agua_blender_2026-12-02.png). Blender fechado sem salvar; malha não mudou.
  No Unity, o Inspector do Chao_riacho mostra o Mesh Collider ligado com a malha Chao_riacho_v3, a mesma do desenho
  (print: production/qa/evidence/lote0112_i03_riacho_colisor_2026-12-02.png). O "54 m²" veio da varredura por script de antes da ordem.
  Como a malha não mudou, o NavMesh não foi refeito de novo.
- **Colisores dentro dos .glb: ainda NÃO conferidos.** Liguei o Physics Debugger (Collision Geometry) na vista da cena, mas o desenho dos
  colisores não apareceu (a câmera estava longe, além dos 1000 m de alcance). Falta chegar perto de cada bairro, um por vez, e olhar.

## 02/12 ~14:58 — colisores dos .glb conferidos PELA TELA (Unity, sem Play, com a trava)
- Causa de a cor não aparecer antes: o botão **Gizmos** da vista da cena estava desligado. Ligado, o Physics Debugger
  (Collision Geometry, View Distance 5000) pinta a colisão: verde = estática, azul-claro = corpo cinemático.
- Vista de cima da cidade inteira e de cada região (norte: Vila e Parque; sul: Laje Nova, Arena e Praça do Vento):
  todas as casas e prédios aparecem pintados. Nenhum modelo sem colisão encontrado.
- Prova casa a casa (amostra): `CasaNova_T07_0474_Vila_Casa1_c2` → a peça `Vila_Casa1_Materiais` tem Mesh Collider
  (malha `Vila_Casa1_Materiais_T30dupla`); as peças miúdas não têm, como foi montado em 17/10 ("MeshCollider só peças sólidas").
- `Asfalto` (R1_MalhaViaria_Asfalto) e `Chao_grama_cidade` têm Mesh Collider ligado (Inspector), embora o debugger não pinte
  essas malhas gigantes da mesma forma.
- Nada alterado: cena com a mesma data (11:18), ProjectSettings desfeitos, compilação com 0 `error CS`.
- Prints: `production/qa/evidence/lote0112_i03_glb_colisao_cidade_inteira_2026-12-02.png`,
  `..._glb_colisao_norte_vila_parque_...png`, `..._glb_colisao_sul_arena_praca_...png`, `..._glb_casa_T07_0474_colisor_parede_...png`.
