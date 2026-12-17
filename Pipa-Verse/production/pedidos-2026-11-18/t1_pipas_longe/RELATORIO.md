# T1: pipas carregando do outro lado da cidade (18/11/2026)

## Causa
As cerca de 120 pipas da molecada (Praça do Vento, Pracinha da Vila, Arena, Laje Nova e soltos) ficavam no mundo **a cidade inteira**.
- O corpo da pipa já saía longe (`MalhaSobDemanda`, desde a b10).
- Já a **linha** era desenhada a qualquer distância. Ela tem largura mínima de 1,2 px na tela, então vira o leque de linhas do vídeo.
- Medido no Centro (qualidade Média): **73 linhas visíveis, a até 656 m**, vindas da turma da Arena e da Laje Nova.
- As pipas enroscadas nos fios também ficavam desenhadas longe.

## O que mudou
- **`Scripts/Pipa.cs`**: novo `Descarregar(bool)` e `Descarregada`.
  - Ao descarregar, o corpo volta para o disco (`PipasModelos.Devolver`) e o objeto da pipa fica inativo: linha, rabiola e cauda saem do desenho.
  - Ao recarregar, tudo volta na mesma pose.
  - A pipa do jogador nunca passa por isso. A física e a jogabilidade da pipa ficaram como estavam (área da T2).
- **`Scripts/Demo/Missao.cs`** (`CuidarDescarga`, `DistanciaVista`, constantes `*_PIPAS`):
  - A distância vai da câmera (ou do jogador, a menor das duas) até a **linha** da criança, da mão à pipa.
  - O raio é **medido pelo cenário**: o anel médio do streaming (110/150/170 m em Baixa/Média/Alta) + 30 m de folga, ou seja **140/180/200 m**.
  - A pipa só sai 30 m depois disso (histerese). Descarregada, não tem física, IA nem combate.
  - **Sem pipocar**: a linha nasce invisível na borda e engrossa até a largura normal nos 40 m seguintes. O corpo aparece a 140 m ou mais, com cerca de 6 px.
  - Nunca é descarregada a criança que está em corte, é vítima, corre atrás da pipa, ou está com a linha engatada, embolada ou cruzada.
  - A distância é medida a cada 8 passos, escalonada entre as crianças.
  - O interruptor de medição é `Missao.DescarregarLonge`, ligado por padrão.
- **`Scripts/PipasEnroscadas.cs`**: a pendurada a mais de 190 m sai do mundo e volta a 160 m.

As cópias de antes estão em `tools/pedidos_2026-11-18/t1_pipas_longe/antes/`. Compilou com 0 erros.

## Prova no Play
O Play foi feito por setores, na qualidade Média, depois de todas as pipas da cidade subirem (simulando uma sessão longa).
- Log: `tools/pedidos_2026-11-18/t1_pipas_longe/prova_final.log`
- Rodada também em Baixa: `prova_baixa.log`, com raio de 140 m e o mesmo resultado.

| Ponto | Pipas carregadas | Linhas ativas | Linhas visíveis (mais longe) | Triângulos da tela | Quadro (editor) | PV.Missao.Pipas |
|---|---|---|---|---|---|---|
| Vila antes | 120 | 118 | 10 (124 m); pipa carregada a 889 m | 8,97 M | 36,2 ms | 0,94 ms |
| Vila depois | **30** | **27** | 10 (123 m); a mais longe a 154 m | 9,23 M | 36,0 ms | 0,99 ms |
| Centro antes | 120 | 118 | **73 (656 m)** | 4,68 M | 43,8 ms | 1,73 ms |
| Centro depois | **1** | **0** | **0** | 4,74 M | **38,1 ms** | **0,27 ms** |
| Praça antes | 120 | 117 | 20 (152 m); pipa carregada a 953 m | 2,66 M | 39,7 ms | 1,30 ms |
| Praça depois | **31** | **29** | 23 (154 m); a mais longe a 190 m | 2,69 M | 40,5 ms | 1,50 ms |

- **Enroscadas** carregadas longe: de 5 para 0.
- **Triângulos da tela** quase não mudam onde a turma está perto, porque o que pesa ali são os corpos das pipas perto (cerca de 60 mil triângulos cada pipa-modelo, veja abaixo).
- **Os ms do editor oscilam**, e na Vila e na Praça a diferença fica dentro do ruído. O ganho claro aparece onde há turma longe à vista (Centro: −5,7 ms no quadro e −1,5 ms nas pipas).

### Fotos
Todas em `production/qa/evidence/pedidos_2026-11-18/`.
- **Céu para o outro lado:**
  - `t1_Centro_ceu_outro_lado_antes_final.png` mostra o leque de linhas da Arena no horizonte; o `..._depois_final.png` está limpo.
  - Comparações ampliadas: `t1_*_ceu_outro_lado_zoom_antes_depois.png` (Centro, Vila, Praça).
- **Perto da turma:** `t1_Vila_turma_perto_{antes,depois}_final.png` e `t1_PracaDoVento_turma_perto_{antes,depois}_final.png`. As pipas continuam lá, com linha e rabiola.
- **Save do Eduardo:** devolvido depois de cada Play, conferido com `cmp`, md5 5e2f9d40… O ProjectSettings não foi gravado pelos Plays.

## O que sobrou
- **Corpos perto pesados:** os corpos das pipas-modelo perto do jogador são pesados. Na Vila, 2,1 M de triângulos para cerca de 35 pipas (`renderizadores visíveis 311`). Vale um LOD mais simples das 49 pipas-modelo para quem está a mais de ~40 m. Não fiz porque é modelo (Blender + aprovação dele).
- **As crianças continuam existindo em todos os bairros:** só a pipa delas sai. O corpo da criança já é montado e desmontado pela distância (NpcsGenies e streaming).
- **Fotos descartadas:** as das rodadas que deram errado (câmera dentro de prédio ou cartão "Clique para jogar" na frente) estão em `tools/pedidos_2026-11-18/t1_pipas_longe/descartadas/`.
