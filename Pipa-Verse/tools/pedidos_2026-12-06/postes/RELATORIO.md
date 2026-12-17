# Postes — tirar mais da metade (06/12/2026) — RELATÓRIO

Pedido do Eduardo: tirar mais da metade dos postes, **dos dois tipos**. Nos de luz, um sim e um não. Nos de energia, alternando ao
longo da linha, e o fio dos dois vãos vizinhos vira **um vão só**, esticado entre os postes que ficam. Nenhum fio solto e nenhum poste
de energia sem fio.

## Números (conferência na cena, `p06_conferir.cs`: `conferir_antes.txt` × `conferir_depois.txt`)

| | antes | depois | saíram |
|---|---|---|---|
| **Postes de luz** (objetos + ornamentais da Laje Nova) | 134 | 65 | **51,5 %** |
| · objetos (praça 36→18, Praça redonda 4→2, alameda 14→7, bosque 5→2, contorno 21→10, palco 5→2, Vila "Liso" 8→4) | 93 | 45 | |
| · ornamentais da Laje Nova (malha fundida `Postes_ornamentais`) | 41 | 20 | |
| **Postes de energia** | 1076 | 498 | **53,7 %** |
| · rede RE (`RE_Postes`) | 869 | 416 | |
| · ex-luz que viraram energia no item 11 (Praça/Arena/Parque/Centro) | 151 | 45 | |
| · Vila (`Vila_Rua/Poste_##`) | 51 | 32 | |
| · Laje Nova `PosteEnergia_LN` (fixos: 5 postes só) | 5 | 5 | |

Lei dos fios, conferida em todos os cabos:
- **Vãos novos:** 212 vãos com 768 cabos e 1536 pontas. **0** pontas a mais de 5 cm da malha do poste (a maior está a 3,8 cm).
- **Fio sem poste:** 0. Antes também era 0, contando que o pedaço solto `Fios_RE_ligacao_LajeNova` (a 1,7–2,7 m do RE_0407) não entrava na conta. Esse pedaço foi apagado.
- **Poste de energia sem fio:** 0. Antes eram 9 (Poste_49, RE_0554, 0571, 0581, 0582, 0588, 0697, 0800, 0850), e os 9 saíram.
- **Vão novo atravessando prédio ou objeto:** 0. Conferido no Unity com RaycastAll pelos colisores reais, ao longo do cabo.
- **Altura dos vãos novos:** a menor folga do cabo até o chão é de 4,76 m. O maior vão tem 75,1 m. Nenhum vão novo cruza rua na diagonal, pela regra T12 (`t12_regra.py`).
- **Pontas antigas a mais de 5 cm do poste:** caíram de 437 para 146. As que sobraram já estavam assim antes deste pedido, em vãos que não mexi (ex.: `Fios_RE_0494_0906` a 20 cm; cabos telecom do item 11 a 5,1 cm).

## Como foi feito
- **Energia** (`rede.py` + `plano.py`):
  - montei o grafo da rede com o censo da cena (`p06_censo.cs`);
  - alternei "um sim, um não" em cada linha reta da rua, inclusive através das esquinas;
  - nas esquinas, tirei postes onde dois vizinhos fazem par reto;
  - nos pares soltos, tirei quando havia outro poste da rede a menos de 45 m.
- **Vão novo:** cada vão novo é a emenda dos cabos dos dois vãos antigos. A ponta no poste que fica é a de hoje; a flecha é proporcional à de hoje. Se uma camada (MT/BT/telecom) não continuava, esse cabo não entrou (75 cabos), e cada vão novo ficou com pelo menos 1 cabo.
- **Vila:** os nomes dos vãos não dizem as pontas, então liguei cada vão aos postes pela geometria (ponta do cabo a ≤ 1,5 m do poste).
- **Ramais:** os ramais e descidas dos postes que saíram foram apagados (243 ramais e 9 descidas). Não mudei nenhum para outro poste: desde 01/12 os ramais não aparecem no jogo (`SemRamais.cs`, "só fica poste a poste"). Os 278 ramais dos postes que ficam não foram mexidos.
- **Enfeites:** rabiola ou tênis pendurado num vão que saiu foi apagado junto (16).
- **Luz:** cada fileira foi ordenada pela árvore geradora mínima e saiu um sim, um não. Onde dois postes que ficavam estavam a menos de 6 m, saiu um deles. Nenhuma fileira ficou vazia.
- **Ornamentais da Laje Nova:** recortei a malha fundida por poste visível e tirei um sim, um não. A malha nova é `Postes_ornamentais_I06.asset`.
- **Não mexi:**
  - `OF_poste` (4): são postes de quintal de 2,1 m, não são de luz;
  - os 5 `PosteEnergia_LN`;
  - os postes 0914, 0915 e 0391;
  - o Vila:Poste_26 (ligação RE↔Vila).

## Aplicadores e scripts (todos em `tools/pedidos_2026-12-06/postes/`)
| arquivo | o que faz |
|---|---|
| `p06_censo.cs` | censo da cena, só leitura: `censo_luz/energia/fios/ramais.tsv` |
| `rede.py`, `plano.py`, `plano_final.py` | plano: `plano.txt`, `plano_rede.json`, `plano_unity.json`, `plano_final.txt` |
| `p06_aplicar.cs` (`p06_modo.txt` = medir/aplicar) | **aplicador**: confere tudo (colisores, folga, pontas), faz a cópia de antes, apaga, cria os vãos novos em `Assets/PipaVerse/Cenario/RedeEletrica/I06/` e grava a cena; as recusas do modo medir realimentam o plano (`recusa_unity.txt`) |
| `p06_conferir.cs` | conferência numérica, só leitura (`conferir_antes.txt` / `conferir_depois.txt`) |
| `p06_fotos.cs`, `p06_fotos_antes_copia.cs`, `p06_fotos.txt` | fotos em modo de edição (as de antes saem da cópia da cena, aberta numa cena temporária que é apagada no fim) |
| `p06_diag*.cs` | diagnóstico, só leitura |

- Aplicado às 12:28:06 de 06/12: 1729 objetos apagados, 212 vãos novos, 0 problemas. Cena `ReeloCity.unity` md5 `aa8dafcc…` → `4fd5b6c9…`.
- Cópias de antes em `antes/`: a cena, a malha dos ornamentais e `obstaculos_pipa.bytes`. **Não vão para o commit** (são pesadas).

## Obstáculos da pipa e setores
- `obstaculos_pipa.bytes` **regerado** (`tools/ue/rs/p05_obstaculos_gerar.cs`): 567 postes, 1629 fios com 35.656 pontos, 435 KB.
- **Setores NÃO regerados.** A regeração é feita **uma vez no fim**, depois das calçadas (o plano da névoa já prevê isso):
  `bash tools/rs.sh tools/ue/rs/o12f_gerar_cidade.cs` (~20 min). Até lá o jogo compilado continua com os postes antigos.

## Fotos (modo de edição) — `production/qa/evidence/build-2026-12-06/postes_{antes,depois}_*.png`
- **energia_1 a energia_4:** vistas de cima dos 4 trechos onde mais saíram postes.
- **vao_novo_RE_0460_0462:** vista da rua do vão novo esticado.
- **luz_poste_praca / luz_poste_contorno / luz_poste_alameda:** postes de luz.
- **lajenova_ornamentais.**

**Achado:** o URP está com o GPU Resident Drawer ligado (modo 1). No editor, ele continua desenhando os objetos apagados até a cena ser reaberta. As primeiras fotos de "depois" saíram iguais às de antes por causa disso e foram descartadas. O `p06_fotos.cs` agora reabre a cena gravada antes de fotografar. Isso não afeta o jogo, que carrega a cena do zero.

## Encerramento
- Editor.log: 0 `error CS`.
- ProjectSettings: o editor regravou `ProjectSettings.asset` e `VersionControlSettings.asset` e eu voltei os dois com `git checkout --`.
- Trava solta às 12:57 → `trava_solta_1257/`.
- O Unity foi mandado fechar (`o12c_sair_se_limpo`). A sessão das calçadas pegou a trava às 12:57:21 e está usando esse mesmo editor, por isso ele não foi forçado a fechar. Quem fechar por último deve conferir de novo o `git status PipaVerse-Unity63/ProjectSettings`.
- Commit `3b10aea96` (sem push), só dos caminhos deste pedido; `antes/` (cópias pesadas) e a trava solta ficaram fora.
