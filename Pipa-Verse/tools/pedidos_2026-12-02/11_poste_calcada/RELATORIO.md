# Item 11 (lote 02/12/2026): poste no meio da calçada e postes sem fio

## Status: APLICADO, com 0 postes de energia sem fio

A cena foi aplicada em 4 fases no dia 02/12, sempre com a trava do Unity e fora do Play:

| Fase | Hora | Motivo |
|---|---|---|
| A | 18:08 | correção principal |
| B | 18:16 | pendências apontadas pelo CQ |
| C | 18:23 | Centro |
| D | 18:31 | Centro |

O teste em Play fica com o Eduardo.

## O pedido
Eduardo: "os poste tem um no meio da calçada, e tbm tao sem os fios"

## O que a foto mostra
Foto: `imagens/item11_poste_calcada.png`.
- **Lugar:** Praça, na rua ao norte da quadra de basquete (`Bairro_Praca/Quadra_basquete`, em (881, 98)). O minimapa tem o norte à esquerda, então o jogador vai para o leste.
- **Lado da quadra (sul):**
  - o poste perto do jogador está no meio da calçada de tijolinho, com o braço virado para a praça;
  - os postes mais à frente estão na beira;
  - nenhum desses postes tem fio.
- **Lado norte:** a rede RE tem fio.

## Causa (lida da cena no disco: `ler_cena.py` → `cena11.pkl`)
**As duas fileiras da calçada sul.** As duas são do modelo `LIB_Poste_rua`:
- `Poste_rua_002…010`, a 0,8 m da guia;
- `Poste_rua_031…039`, a **3,86 m da guia**. O poste da foto é o `Poste_rua_038`, em (866,7; 124,54).

**É o poste de energia da Vila.** O modelo tem cruzeta + luminária, a mesma caixa de 9 m × 3,7 m dos outros desta família:

| Malha | Arquivo |
|---|---|
| `PosteGLB_Simples` / `PosteGLB_ComCaixa` | `10_Mobiliario.asset`, `Vila_Rua.asset` |
| `LIB_Poste_rua` | `Contorno_urbano.asset`, `Cidade_borda.asset` |
| `Postes` | `Postes.asset` |

**Fora da Vila nenhum tinha fio.** A rede RE de 19/10 foi feita ao lado desses postes, sem ligá-los. São 151 postes:

| Bairro | Postes |
|---|---|
| Praça | 53 |
| Arena | 36 (depois de o item 13 apagar os 33 da calçada interna) |
| Parque | 32 |
| Centro | 30 |

## O que foi feito
Os planos foram feitos pela conta: `plano11.py`, `plano11b.py`, `plano11c.py` e `plano11d.py`. Cada um gera `plano11*.txt` e `plano11*_unity.txt`.

**Regra dos vãos.** É a mesma do T12, do I08c e do item 02 do lote 01/12:
- nunca por dentro da rua, nunca em diagonal;
- atravessa a rua só em ângulo reto (≥ 60°);
- mesmo nível ou rampa ≤ 12 %;
- telecom a ≥ 4,5 m;
- não passa em prédio nem a menos de 0,6 m de outro poste;
- comprimento entre 3 e 40 m.

**Aplicador.** `item11_aplicar.cs` usa `item11_fase.txt` para escolher a fase: vazio = A, ou `b`, `c`, `d`.
- **Modo medir:** antes de aplicar, confere cada cabo contra os **colisores reais** e mede o chão real embaixo dele. O que ele recusou voltou para o plano como `RECUSADOS_*` ou `BATEU_UNITY`, por exemplo o Elevador_T6 (torre, que não se mexe) e o Predio_050.
- **Linhas do plano:** `R` refaz o vão de um poste que foi movido; `D` tira um vão que deixou de passar na regra.
- **Resultado:** todas as fases aplicadas com **0 problemas** no medir.

### Resultado

**1. Do meio da calçada para a beira: 122 postes.** Ficaram a 0,8 m da guia, com o braço da luminária virado para a rua, como os outros. Só mudou o Transform; nenhum poste foi apagado.

| Fase | Postes |
|---|---|
| A | 105: Praça 33 (com os 9 da rua da foto, `Poste_rua_031…039`), Arena 35 (fileira externa do anel, que estava a 5,5 m), Parque 26 (4,1 m), Centro 11 |
| B | `Centro/Poste_043` (estava a 8,2 m, encostado no Predio_93) e `Praca/Poste_rua_044` (estava a 1,6 m; corrido 4,5 m ao longo da beira para ficar a ≥ 5 m do Poste_praca_029) |
| C | `Centro/Poste_033` e `Poste_046` |
| D | 13 do Centro, nas calçadas largas das quadras (6,9 a 11 m da guia): `Poste_029`, `030`, `031`, `032`, `034`, `036`, `038`, `039`, `041`, `044`, `045`, `070`, `071` |

**2. Fios: 152 vãos I11 na cena.** São 304 malhas em `Cenario/RedeEletrica/I11/`. Cada vão tem 1 cabo BT e 2 de telecom (`RE_Fiacao/Fios_RE_I11_<A>_<B>`).
- No PosteGLB, o BT sai do topo da cruzeta (achado pela malha, como o `cruzeta.py`). Os cabos de telecom saem do fuste, a 6,2 m e 5,9 m.
- **Fase A:** 150 vãos.
- **Fase B:**
  - Poste_043 → RE_0470 (12,2 m);
  - Poste_rua_030.001 → RE_0732 (20,8 m, contornando o Predio_050);
  - Poste_rua_044 → Poste_rua_045 refeito.
- **Fase C:** 3 vãos refeitos.
- **Fase D:**
  - 13 vãos refeitos;
  - 2 vãos saíram: 044–RE_0471 (telecom a 2,31 m do que está embaixo) e 039–RE_0856 (bate no Elevador_T6);
  - entraram no lugar deles 039–RE_0466 (7,0 m) e 044–RE_0472 (23,7 m).

**3. Poste de energia novo: 1.** `Poste_RE_0916`, no Parque, em (930,1; 241,0). É uma cópia do Poste_RE de calçada com luminária e faz a ponte 028.001–0916–010.001.

**4. `Resources/obstaculos_pipa.bytes` regerado** depois de cada fase, com a trava de arquivo `travas/obstaculos_pipa`. Final: 1189 postes e 3992 fios.

### Postes de energia sem fio: 0
O `conferir11.py` confere os 151 postes do modelo fora da Vila na cena gravada. Todos têm pelo menos um `Fios_RE_I11_*`.

### Do mesmo modelo, longe da guia e que ficam (não são calçada da rua; todos com fio)
Conferi com a malha de calçada (`malha.json`) e as pegadas dos prédios, e por print de cima:
- **Centro `Poste_027` e `Poste_042`:** tem prédio entre o poste e a guia mais perto. Eles ficam na calçada da quadra, do outro lado do prédio.
- **Arena `Poste_34` (4,5 m da guia):** entre ele e a guia não é só calçada; tem canteiro ou grama.
- **Parque `Poste_rua_001.001`, `011.001`, `021.001`, `027.001`, `028.001`, `033.001` (6,0 m da guia):** ficam no gramado do Parque, entre os prédios. Print: `lote0212_11c_parque_fileira_fica.png`.

## Arquivos (para o commit)
**Alterados**
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`. O md5 foi 2ebeb933… → b28717a2… (A). Entre a fase A e a B outros itens também gravaram a cena. Depois: 2068d46d… → a7901e82… (B) → 9ba7e1b0… (C) → **478da06a…** (D).
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/obstaculos_pipa.bytes`

**Criados**
- `PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/I11/`: 304 `.asset` + 304 `.meta`, mais `I11.meta`.
- `tools/pedidos_2026-12-02/11_poste_calcada/`:
  - relatório: `RELATORIO.md`;
  - planos: `plano11.py` / `.txt` / `.json` / `_unity.txt`, `plano11b.py` / `.txt` / `_unity.txt`, `plano11c.py` / `.txt` / `_unity.txt`, `plano11d.py` / `.txt` / `_unity.txt`;
  - aplicador: `item11_aplicar.cs`, `item11_modo.txt`;
  - registros: `item11_medir.txt`, `item11_aplicar.txt`, `item11_medir_b.txt`, `item11_aplicar_b.txt`, `item11_medir_c.txt`, `item11_aplicar_c.txt`, `item11_medir_d.txt`, `item11_aplicar_d.txt`;
  - prints e conferência: `item11_foto.cs`, `conferir11.py`;
  - leitura da cena: `ler_cena.py`, `base02.py`;
  - auxiliares de análise: `achar_quadra.py`, `area_quadra.py`, `modelos.py`, `malhas_praca.py`, `census_tipos.py`, `guia.py`, `diag.py`, `diag2.py`, `diag3.py`, `diag4.py`, `diag5.py`.
- `tools/pedidos_2026-12-02/COMBINADO.md`: seção do item 11.
- `production/qa/evidence/`:
  - `lote0212_11_praca_rua_da_foto.png`, `lote0212_11_praca_de_cima.png`, `lote0212_11_arena_fileira_externa.png`;
  - `lote0212_11b_centro_poste_043.png`, `lote0212_11b_parque_poste_rua_030.png`, `lote0212_11b_praca_poste_rua_044.png`;
  - `lote0212_11c_centro_poste_033.png`, `lote0212_11c_centro_poste_046.png`, `lote0212_11c_parque_fileira_fica.png`, `lote0212_11c_centro_poste_039_fica.png` (este de antes da fase D, com a câmera dentro do prédio; dá para descartar);
  - `lote0212_11d_centro_avenida_z406.png`, `lote0212_11d_centro_poste_039_de_cima.png`.

**Não commitar**
- `antes/`: cópias da cena de antes de cada fase (152 MB cada), `obstaculos_pipa_antes_item11.bytes`, `item11_aplicar_faseA.cs`.
- `cena11*.pkl`, `ram_livre_gb.txt`.

## Conferência contra regressão
`python conferir11.py` lê a cena do disco e sai 1 se:
- algum poste movido nas fases A–D sair da beira planejada (mais de 0,3 m);
- algum vão I11 do plano sumir;
- o `Poste_RE_0916` sumir;
- **algum dos 151 postes de energia do modelo fora da Vila ficar sem fio.**

Resultado final: **292 linhas, 151 postes conferidos, 0 falhas**.

Também conferido:
- Editor.log com 0 `error CS`;
- `ProjectSettings.asset`: o editor regravou sozinho (ícones de plataforma), não é deste item; voltei com `git checkout --`;
- trava do Unity solta.

## Prints do editor (fora do Play)
- **Rua da foto:** os postes do lado da quadra estão na beira e com fio.
- **Fase B, os 3 pontos:** Poste_043 na beira com fio; Poste_rua_030.001 com fio; Poste_rua_044 na beira com fio.
- **Avenida do Centro (z ≈ 406):** as duas fileiras estão na beira e com fio.

## Desfazer
- **Cena:** copiar `antes/ReeloCity_antes_item11_2ebeb933….unity` de volta (antes da fase A; as cópias das fases B, C e D também estão em `antes/`).
- **Malhas:** apagar `Cenario/RedeEletrica/I11/`.
- **Obstáculos:** copiar `antes/obstaculos_pipa_antes_item11.bytes` de volta.

## Resumo para o coordenador
- APLICADO em 4 fases, com a trava, sem Play. A cena final está com md5 478da06a.
- O poste da foto é o `Praca/Poste_rua_038`, de uma fileira a 3,86 m da guia. Essa fileira foi para a beira e ficou com fio.
- O modelo PosteGLB/LIB_Poste_rua é o poste de energia da Vila, e fora da Vila nenhum tinha fio. No mapa todo:
  - **122 postes** foram do meio da calçada para a beira (0,8 m da guia, braço para a rua);
  - **152 vãos** I11 (malhas em `Cenario/RedeEletrica/I11/`);
  - **1 poste de energia novo** (`Poste_RE_0916`).
- **Postes de energia sem fio: 0** dos 151.
  - Pendências do CQ resolvidas: Poste_043 foi para a beira e ligou no RE_0470; Poste_rua_030.001 ligou no RE_0732 contornando o Predio_050; Poste_rua_044 foi para a beira a ≥ 5 m do Poste_praca_029, com o vão refeito.
- Medir no Unity com colisores reais: 0 problemas em todas as fases. `conferir11.py`: 0 falhas.
- `obstaculos_pipa.bytes` regerado (1189 postes, 3992 fios). Os setores ficam para o coordenador regerar no fim.
