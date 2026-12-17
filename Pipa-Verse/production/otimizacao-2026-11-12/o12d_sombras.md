# O12D — Sombras e reflexo nos perfis Baixa e Mínimo (12/11/2026)

Base: `auditoria_texturas_materiais_sombras.md` §3 e §5 (ganhos 1, 2, 3 e 8). Só código; a cena `ReeloCity.unity` não foi tocada,
nem `PipaVerse_URP.asset`/`QualitySettings.asset` em disco (conferido com `cmp` depois do Play). Sem build.

**Estado: aplicado no código e medido no Play. As mudanças visíveis (sobretudo à noite) esperam a aprovação do Eduardo.**
A força da sombra e o contraste NÃO foram mudados: só há uma proposta em fotos (no fim).

## O que mudou (nomes conferidos no código)

O nível é o `q` de `Jogo.Qualidade(q)` (0 Baixa, 1 Média, 2 Alta) → `Mundo.PerfilGrafico.AplicarUrp(q)` → `Mundo.OrcamentoVideo.AplicarUrp`
(Mínimo = placa ≤ 1 GB ou RAM ≤ 6 GB; o Mínimo sempre cai no nível 0). "Leve" abaixo = nível 0 ou Mínimo.

| # | o quê | Baixa | Mínimo | Média/Alta |
|---|---|---|---|---|
| 1 | Sombra das luzes de poste (`CicloDiaNoite.SombrasPostesMax`, era `SOMBRAS_PERTO = 4` fixo) | 0 | 0 | 4 (igual a antes) |
| 1 | Atlas de sombra das luzes adicionais (`additionalLightsShadowmapResolution`, nunca era mexido) | 1024 | 512 | 4096 do asset |
| 2 | Filtro da sombra suave (`m_SoftShadowQuality` do asset; é interno no URP 17, posto por reflexão) | Baixa | Baixa | Alta do asset |
| 3 | Objetos pequenos (< 1,5 m de diagonal) sem projetar sombra | sim | sim | Média sim (como antes), Alta não |
| 3 | LOD ≥ 1 sem projetar sombra (o LOD0 continua) | sim | sim | não |
| 4 | HDR e GPU Resident Drawer | desligados | desligados (já eram) | do asset |

Detalhes:
- **Postes sem sombra e a sala de dentro**: a sombra existia só nas lâmpadas cuja luz alcança uma sala `Interior_*` (para não vazar pelo
  teto). Sem sombra, essa lâmpada não acende enquanto a **câmera está dentro da caixa de uma sala** (+0,5 m); da rua, ela acende normal.
- **Objetos pequenos/LOD**: antes `SombrasPequenas` só agia debaixo de `ReeloCityBairros` e uma vez só. Agora varre todas as cenas
  carregadas na troca de nível e cada cena que entra depois (`SceneManager.sceneLoaded`: a ReeloCity e as cenas de setor Perto_/Medio_/Longe_
  do streaming), uma vez por cena, em fatias de 3 ms (nada por quadro). Não mexe em quem tem Animator/Rigidbody acima (gente, bichos,
  veículos, jogador). Ao subir de nível, devolve exatamente quem ela desligou.
- **Média/Alta voltam ao asset**: os valores originais são guardados na 1ª aplicação; no editor são devolvidos ao sair do Play
  (`Application.quitting`), para o asset do projeto não ficar com valores de teste (o código antigo do Mínimo nunca devolvia HDR/GRD — foi
  assim que, no meu 1º Play, o asset da memória do editor ficou com HDR/GRD desligados; corrigi e conferi: depois de parar o Play o asset
  da memória está com atlas 4096 / soft Alta / HDR / GRD ligado, sem "dirty").
- `-hdr-on` / `-grd-on` continuam religando na build para medir A/B.

## Arquivos alterados

- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/PerfilGrafico.cs` — `SombrasLeves(urp, q)`, `Devolver()`, `ATLAS_LUZES_BAIXA/MINIMO`, `SoftAtual()`.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs` — `SombrasPostesMax`, `CameraNumaSala()`.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoDemo.cs` — `SombrasPequenas(pequenos, lods)` + varredura por cena (`VarrerSombras`), contadores `SombrasTiradasPequenos/Lod`, `SombrasCenasVarridas`.
- Cópias de antes: `tools/agentes_2026-11-12/o12d_antes/` (os 4 .cs, `QualitySettings.asset`, `PipaVerse_URP.asset`). Versão nova também em `o12d_novo/`.
- Scripts de teste: `tools/ue/rs/o12d_*.cs` (medir, achar, pronto, alta, grd_on, corrige_orig, estado_asset, conf, cont, refresh).
- Compilação: `compilar.py` → errors 0; editor compilou e rodou.

## Medição no Play (editor, save de teste, mesmo lugar e mesma hora)

Lugar: jogador em (6; 52) olhando (14; 62), câmera a 7 m — ao lado da casa (sala `Interior_` em 13,9; 52,8) com 5 lâmpadas "perto de sala"
num raio de 45 m (o pior caso da noite). Dia = 12h, noite = 22h. Média de 3 s depois de 5 s parado. UnityStats do editor.
O editor anda a ~8–10 fps nesta máquina (outras coisas abertas), então o **tempo de quadro do editor é ruidoso**; os números de sombra são o que vale.

### Baixa (placa de 2 GB — este PC)

| | shadowCasters | batches | tris | renderers projetando sombra (cidade) | dentro da dist. de sombra (35 m) | luzes com sombra | quadro médio / p95 |
|---|---|---|---|---|---|---|---|
| dia ANTES | 553 | 1.958 | 4,41 M | 62.081 | 603 | 0 | 130,6 / 189,0 ms |
| dia DEPOIS (tudo) | 622 | 3.884 | 4,43 M | 35.549 | 434 | 0 | 113,5 / 160,9 ms |
| dia DEPOIS, GRD religado (só sombras) | **484** (−12%) | 1.898 | 4,31 M | 35.474 (−43%) | 403 (−33%) | 0 | 116,5 / 169,8 ms |
| noite ANTES | 1.271 | 2.676 | 7,37 M | 62.077 | 602 | **4** | 115,6 / 163,9 ms |
| noite DEPOIS (tudo) | 631 | 3.885 | 4,27 M | 35.587 | 461 | **0** | 125,9 / 208,4 ms |
| noite DEPOIS, GRD religado (só sombras) | **445** (−65%) | 1.917 | 4,15 M (−44%) | 35.479 | 406 | 0 | 126,1 / 168,5 ms |

### Mínimo (forçado: placa 512 MB / RAM 4 GB emuladas)

| | shadowCasters | batches | tris | dentro da dist. de sombra (25 m) | luzes com sombra | quadro médio / p95 |
|---|---|---|---|---|---|---|
| dia ANTES | 439 | 3.863 | 4,40 M | 320 | 0 | 117,4 / 159,4 ms |
| dia DEPOIS | **379** (−14%) | 3.592 (−7%) | 4,09 M | 205 (−36%) | 0 | 111,0 / 144,1 ms |
| noite ANTES | 1.384 | 4.669 | 7,53 M | 323 | **4** | 137,7 / 230,9 ms |
| noite DEPOIS | **504** (−64%) | 3.702 (−21%) | 4,16 M (−45%) | 235 | **0** | 108,5 / 157,3 ms (−21% / −32%) |

A regra nova tirou a sombra de **13.792 objetos pequenos + 30.094 renderizadores de LOD ≥ 1** (2 cenas varridas: Quarto/núcleo e ReeloCity).
Na Média (conferido): 22.334 pequenos, 0 LOD. Na Alta: 0 e 0 — volta a 79.294 projetando, atlas 4096, soft Alta, HDR e GRD ligados.

**Atenção (decisão do coordenador/Eduardo):** desligar o GPU Resident Drawer na Baixa **dobra os batches no editor** (1.900 → 3.900),
porque o GRD juntava os desenhos instanciados. O tempo de quadro no editor não mudou de forma clara (o editor está preso em ~110 ms por
outras coisas). Foi pedido e está feito, mas precisa ser medido na build do PC de 2 GB com e sem `-grd-on` antes de ficar: se a CPU
piorar lá, basta tirar o GRD da regra leve (uma linha em `PerfilGrafico.SombrasLeves`) e manter só o HDR.

## Fotos (antes × depois) — `tools/agentes_2026-11-12/o12d/fotos/`

- `comp_baixa_dia.png`, `comp_baixa_noite.png`, `comp_minimo_dia.png`, `comp_minimo_noite.png` (em cima ANTES, embaixo DEPOIS) e os
  originais `antes_*` / `depois_*` (+ `.txt` com os números de cada foto).
- **Dia**: praticamente igual (diferença média 2–4 de 255; somem sombras de coisas miúdas e o filtro da borda fica um pouco mais duro).
- **Noite: muda o visual** (diferença média 10–13): antes as 4 lâmpadas perto da sala desenhavam as faixas de sombra do poste/grade no
  chão e a parede lateral da casa ficava escura; depois a luz cai sem sombra — o chão fica todo claro e a parede da casa recebe a luz
  laranja do poste. **Precisa do "aprovado" do Eduardo.** Se ele não gostar, alternativa barata: 1 sombra só (a lâmpada mais perto) na Baixa e 0 no Mínimo.

## Proposta para o Eduardo aprovar (NÃO aplicada): sombra menos forte

Fotos no mesmo lugar, 12h, perfil Baixa: `proposta_f100_c12.png` (como está: força 1,0, contraste +12), `proposta_f080_c12.png`
(força 0,8), `proposta_f100_c04.png` (contraste +4), `proposta_f080_c04.png` (os dois) e `proposta_grade.png` (as 4 juntas:
em cima atual | força 0,8; embaixo contraste +4 | os dois).
- Força 0,8 clareia a sombra de forma visível (diferença média 1,8); contraste +4 quase não muda na Baixa (0,35) — no perfil Baixa
  o volume de pós aplica pouco; o efeito do contraste deve aparecer mais na Média/Alta.
- Se ele aprovar: `CicloDiaNoite.cs:275` teto de `shadowStrength` de dia 1,0 → 0,8; `PosProcessamento.asset` contraste +12 → +4
  (e o `cor.contrast.Override(12f)` do `JogoDemo.GarantirVolume`).

## Save e editor

- Save do Eduardo devolvido: `jogador.json` md5 `5e2f9d401ff689a8586e90df1911060b` (conferido com `cmp`; cópia em `tools/agentes_2026-11-12/o12d/save_eduardo/`).
  Obs.: quando peguei a trava, o save no lugar já era o de teste (`7a9c10…`), deixado por outra sessão; devolvi o dele.
- `QualitySettings.asset` e `PipaVerse_URP.asset` em disco iguais aos de antes; Play parado; trava solta.

## Falta

1. Aprovação do Eduardo para a noite sem sombra de poste (e para a proposta força 0,8 / contraste +4).
2. Medir na build (`-pc-fraco` e `-vram 512 -ram 4096`) com e sem `-grd-on`: decidir se o GRD fica desligado na Baixa.
3. Na build otimizada, conferir que `Jogo.SombrasCenasVarridas` sobe com as cenas de setor (aqui no editor não há setores Addressables;
   ainda não há linha no Player.log — dá para pôr no `desempenho.txt` do DiagnosticoDesempenho se o coordenador quiser).

## 13/11/2026 — aprovação do Eduardo (via coordenador, 08:35)

- **Aprovado**: a noite sem sombra de poste fica como está (Baixa/Mínimo) e a força da sombra de dia passa a **0,8**.
- **Contraste**: NÃO muda — fica **+12** (o +4 não foi pedido).
- Mudança preparada FORA do Assets (ainda não aplicada; espero a trava do coordenador):
  - cópia de antes: `tools/agentes_2026-11-12/o12d_antes/CicloDiaNoite_2026-11-13.cs` (md5 do Assets agora `bc277556be536655ce18eca2c16a9382`,
    já com as mudanças do t32/t33 — sol/lua fixos e dia 30 min/noite 5 min — e as minhas do o12d);
  - nova: `tools/agentes_2026-11-12/o12d_novo/2026-11-13/CicloDiaNoite.cs` — `public const float SOMBRA_DIA = 0.8f;` e, no `Aplicar`,
    `sol.shadowStrength = Mathf.Lerp(0.4f, SOMBRA_DIA, 1f - Noite)` (era `Mathf.Lerp(0.4f, 1f, 1f - Noite)`; a noite continua 0,4;
    o `ClimaHorario` segue multiplicando por cima nas nuvens). Vale para todos os perfis (é visual, não de desempenho).
  - compilação com a cópia no lugar: errors 0.
- Para aplicar (com a trava, fora do Play): conferir que o md5 do Assets ainda é `bc2775…` (senão refazer as 2 linhas sobre o arquivo do
  momento), copiar, `compilar.py` errors 0, Refresh do editor, Play por setores com o save do Eduardo copiado/devolvido (`cmp` 5e2f9d40…),
  1 foto de confirmação ao meio-dia no lugar das fotos (6;52 → 14;62) com `tools/ue/rs/o12d_medir.cs` (`…;12;confirma_0p8;-;-;-`, sem forçar a força).

### Aplicado em 13/11/2026 ~11:40 (trava passada pelo coordenador)

- md5 do Assets conferido (`bc2775…`) → `CicloDiaNoite.cs` copiado de `o12d_novo/2026-11-13/` → `compilar.py` errors 0 → Refresh: o editor
  compilou (`CicloDiaNoite.SOMBRA_DIA = 0,8` lido no editor).
- Play por setores ("[Cidade] Play pelo núcleo gerado (cidade em pedaços)", 1085 cenas), save de teste + sem_gravar, perfil real desta
  máquina (Baixa), 35 s de espera depois de teleportar, menu "Bem-vindo de volta" fechado no script antes da foto.
- **Foto de confirmação**: `tools/agentes_2026-11-12/o12d/fotos/confirma_0p8.png` (+ `.txt`) — 12h10, mesmo lugar (6;52 → 14;62).
  Força da sombra do sol lida = **0,80** (sem forçar), contraste do pós sem mudança (+12). O sol está em outra direção que nas fotos de
  12/11 porque o t32 fixou o sol no céu; não é desta mudança.
- Medido no mesmo quadro (com setores): quadro 36,3 ms médio / 46,2 p95; shadowCasters 659; batches 4.155; luzes de poste com sombra 0;
  atlas 1024, soft Baixa, HDR e GRD desligados. A regra de sombra varreu **26 cenas** (núcleo + setores que chegaram por streaming) e
  tirou a sombra de 655 objetos pequenos + 1.979 LOD ≥ 1 — confirma que agora pega as cenas de setor.
- Play parado; asset URP na memória de volta (atlas 4096, soft Alta, HDR, GRD; não sujo); `PipaVerse_URP.asset` e `QualitySettings.asset`
  em disco iguais aos de antes; `ReeloCity.unity` não gravada por mim (está alterada desde 10:45, antes de eu pegar a trava — de outra
  sessão). Save do Eduardo devolvido: md5 `5e2f9d401ff689a8586e90df1911060b` (cmp ok; cópia em `o12d/save_eduardo_13-11/`). Trava solta.
