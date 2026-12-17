# Item 17 — árvore dentro do prédio (lote 02/12/2026)

**Pedido (Eduardo):** "Tem a porra de arvore dentro desse prédio, tira essa arvore cara."
**Aprovado:** APAGAR a árvore (lei tirar = apagar) e procurar no mapa inteiro outras árvores dentro de prédios/casas.

## O que vi no material
`imagens/item17_arvore_predio.png`: prédio de 8 andares (ocre, painéis cinza-azulados, sacadas) ao lado da mata, rotatória no
minimapa. Folhas aparecem atravessando a fachada do 3º ao 5º andar; à esquerda, a mata encosta no prédio.

## Causa (onde procurei e o que achei)
Procurei na cena do DISCO (`Assets/PipaVerse/Cenas/ReeloCity.unity`, lida por `cena_disco.py`: 44.667 objetos, 701 prefab
instances) e nos dados das árvores desenhadas por instância:
1. **Árvores da cena com nome** (Arvore_*, Palmeira_*, Arvore_Rua_*, Arvore_bosque_*…, 1.335 raízes) × caixa (BoxCollider) dos 82
   prédios grandes e × caixa das malhas de 1.072 casas/prédios (`.glb`/`.asset`): **nenhuma ligada tem o tronco dentro**.
2. **Floresta (`FlorestaReelo`, 70.242 árvores em `Cenario/ReeloCity/Floresta/arvores.bytes`)**: **28 árvores dentro do prédio
   `ReeloCityBairros/Bairro_Centro/PrediosNovos/LP_residencial_a_beira-mar`** (x −226,6, z 233,3; caixa 14,8 × 24,5 × 18,6 m —
   8 andares; rotatória (−205, 188) a 50 m). **É o prédio da foto.**
   - Por quê: a floresta foi gerada em 07/10 por `tools/ue/rs/floresta_tropical.cs` "só fora da cidade" (retângulo x > −222). O prédio
     foi posto depois (O12, novembro) em x −234…−219, fora desse retângulo, em cima da mata. O gerador não conhecia prédios.
   - As árvores também ganham colisor de tronco no Play (FlorestaReelo) — então havia troncos invisíveis dentro do prédio.
   - Nenhuma outra árvore da floresta entra em prédio ou casa no mapa inteiro.
3. **6 árvores DESLIGADAS com o tronco dentro de casas** (casas T07 postas por cima de árvores de rua antigas, que foram desligadas em
   vez de apagadas): `Arvore_Rua_Lateral_Oeste_035` (casa CasaNova_T07_0072), `Arvore_Rua_Vila_Laje_038` (T07_0531),
   `Arvore_Rua_Vila_Laje_039` (T07_0529), `Arvore_Rua_Vila_Laje_041` (T07_0029), `Arvore_Rua_Vila_Norte_002` (T07_0539),
   `Arvore_Rua_Vila_Norte_007` (T07_0552). **Todas já estão na lista do item 02** (`02_obstaculos_invisiveis/apagar_lista.tsv`,
   objetos desligados com colisor). Quem apaga é o 02 (combinado no COMBINADO.md) — não dupliquei o trabalho na cena.

## O que fiz
- **Apaguei as 28 árvores** do `arvores.bytes` (70.242 → 70.214), com trava `travas/arvores.bytes` e cópia antes. Critério: tronco
  dentro da caixa do prédio (19) OU copa entrando ≥ 1,0 m nos dois eixos horizontais (9 emergentes/dossel de 12–25 m de copa).
  Ficam 3 árvores cuja PONTA da caixa da copa encosta < 1 m (copa é redonda: não entra na parede). Lista exata (modelo #índice,
  posição): `floresta_x_antes.json` + saída de `apagar_floresta.py`:
  0#725, 0#726, 2#2612, 3#1774, 3#1799, 3#1846, 4#2624, 4#2625, 4#2626, 6#1752, 6#1753, 6#1801, 6#1802, 7#1725, 7#1750, 7#1798,
  8#1690, 8#1717, 8#1745, 9#3983, 9#4055, 9#4056, 9#4121, 9#4122, 10#4021, 10#4075, 11#2046, 11#2047.
- **Gerador corrigido** (`tools/ue/rs/floresta_tropical.cs`, função `Poe`): antes de pôr cada árvore, calcula a caixa da COPA
  (malha × matriz) e não põe se ela cruza a caixa de qualquer prédio/casa (BoxCollider dos LP_*, renderizadores de CasaNova_/Casa_/
  Predio_/PF_Shop_/Torre_T). Os sorteios continuam na mesma ordem (o resto da mata não muda se for regerada). A floresta NÃO passa
  pelo gerador de setores (PlantasCelula é só das plantas da praça/Vila; o arvores.bytes é lido direto pela FlorestaReelo no núcleo),
  então não há derivado a regerar.
- Cena ReeloCity: apaguei as 13 árvores de calçada do Centro (seção abaixo); as 6 desligadas dentro de casas são do item 02.

## Arquivos (para o commit)
- ALTERADO `PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Floresta/arvores.bytes` (md5 3505938… → 093e9f1…)
- ALTERADO `tools/ue/rs/floresta_tropical.cs`
- CRIADO `tools/ue/rs/i17_foto_predio.cs` (foto do editor, não muda a cena)
- CRIADOS em `tools/pedidos_2026-12-02/17_arvore_predio/`: `RELATORIO.md`, `cena_disco.py` (cópia do O12G), `dentro.py`, `copa.py`,
  `floresta_x.py`, `casas_x.py`, `casas_malha.py`, `apagar_floresta.py`, `conferir_arvore_predio.py`, `floresta_x_antes.json`,
  `floresta_x_predios.json`, `arvores_x_predios.json`, `copas_x_predios.json`, `troncos_dentro.json`, `troncos_dentro_casas.json`,
  `antes/arvores_2026-12-02.bytes`, `antes/floresta_tropical_2026-12-02.cs`
- NÃO commitar: `cena_hoje.pkl` (23 MB, regerável)
- FOTOS (se tiradas): `production/qa/evidence/pedidos_2026-12-02/item17_arvore_predio/*.png`

## Conferência contra regressão
`python tools/pedidos_2026-12-02/17_arvore_predio/conferir_arvore_predio.py` — relê a cena do disco e o arvores.bytes e REPROVA
(sai com 1) se alguma árvore da floresta voltar a ter tronco dentro de prédio ou copa entrando ≥ 1 m. Hoje: **OK** (3 só encostam a
ponta da copa). O gerador corrigido impede que uma nova geração da floresta recrie o defeito.

## Árvores de calçada do Centro com a copa dentro do prédio — APAGADAS (18:05)
13 árvores LIGADAS cuja copa entrava ≥ 1 m nos dois eixos horizontais em prédio ligado (copa.py, cena do disco); nenhuma estava na
lista do item 02. Aplicador `tools/ue/rs/i17_apagar_calcada.cs` com `.trava_unity` + `travas/ReeloCity.unity`, fora do Play:
simular = "achados 13, apagados 0"; aplicar = "achados 13, apagados 13, cena salva: True" (Undo.DestroyObjectImmediate).
Apagadas (Bairro_Centro/…): Arvore_432 (LP_73), Arvore_397 (LP_T31_B356), Arvore_416 (Q11_098), Arvore_354 (Q11_021),
Arvore_230, Arvore_231.001 e Arvore_278 (LP_T31_B116), Arvore_303 (LP_T31_257), Arvore_083 (LP_T31_B156), Arvore_257 (LP_T31_B49),
Palmeira_314 (Q21_047), Palmeira_458 (LP_T31_B262), Arvore_442 (LP_72). Cópia da cena antes: `antes/ReeloCity_2026-12-02_antes_i17.unity` (não commitar, 150 MB).
São GameObjects da cena, não PlantasCelula. **Derivados:** Gerado/Cidade (núcleo + Setores) precisa da regeração única do coordenador.
Depois: 0 `error CS` no Editor.log, ProjectSettings sem mudança.

## Conferência final (saída de `python conferir_arvore_predio.py`, exit=0)
```
OK: nenhuma árvore nomeada ligada com copa >= 1 m dentro de prédio (14 encostam < 1 m ou estão desligadas)
OK: nenhuma árvore da floresta dentro de prédio (3 só encostam a ponta da copa, < 1 m)
```

## Fotos do editor (fora do Play) — `production/qa/evidence/pedidos_2026-12-02/item17_arvore_predio/`
`depois_rua_rotatoria.png` (mesmo ângulo da foto dele: fachada limpa, mata só ao lado), `depois_de_cima.png` (telhado e pegada sem
árvore), `centro_Arvore_432_LP_73.png`, `centro_Arvore_354_Q11_021.png`, `centro_Arvore_230_231_278_T31_B116.png` (calçadas sem
folha na fachada). Olhei as 5: nenhuma folha atravessa parede.

## Arquivos extras desta etapa
- ALTERADO `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (13 árvores apagadas)
- CRIADOS `tools/ue/rs/i17_apagar_calcada.cs`, `17_arvore_predio/apagar_calcada.txt`, fotos acima
- `conferir_arvore_predio.py` ampliado (agora também reprova árvore nomeada da cena)

## Commit
Não commitei: `REGRAS_AGENTES.md` deste lote proíbe commit pelo agente (o coordenador commita pela lista de arquivos acima).

## Status: APLICADO

## Resumo para o coordenador (≤ 12 linhas)
1. A árvore da foto era da FlorestaReelo: o prédio LP_residencial_a_beira-mar (x −226) ficou fora do retângulo da cidade, dentro da mata.
2. Apagadas 28 árvores da floresta do `arvores.bytes` (70.242 → 70.214); lista modelo#índice no relatório.
3. Gerador `tools/ue/rs/floresta_tropical.cs` corrigido: não põe árvore cuja copa cruza prédio/casa.
4. Apagadas da ReeloCity 13 árvores de calçada do Centro com a copa ≥ 1 m dentro de prédio (cena salva 18:05, simular → aplicar).
5. As 6 árvores desligadas dentro de casas T07 são do item 02 (já na lista dele).
6. Conferência `17_arvore_predio/conferir_arvore_predio.py`: OK, exit 0 (floresta e cena).
7. 5 fotos do editor em production/qa/evidence/pedidos_2026-12-02/item17_arvore_predio/ (sem folha na fachada).
8. Falta só: regerar os derivados Gerado/Cidade (regeração única) e o commit pela lista de arquivos.
9. Travas soltas; 0 error CS; ProjectSettings sem mudança.
