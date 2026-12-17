# Item 15 — postes dentro da pista de skate (lote 02/12/2026)

**Pedido (Eduardo):** "Esses postes na pista nem deveriam existir."
**Foto:** `imagens/item15_postes_pista.png` — pista de skate no gramado ao lado do muro escuro (Vila), dois postes altos com refletor
dentro da pista, circulados em verde.

## Causa (onde procurei e o que achei)
- Cena `Assets/PipaVerse/Cenas/ReeloCity.unity`: as 3 pistas `Lojas_Rodas/PF_pista_skate_laje` (−74; 231), `_vila` (72; −92) e
  `_centro` (419; 377) são instâncias do MESMO modelo `Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx`.
- Lendo o FBX (`fbx_ler.py`) e o próprio editor (`tools/ue/rs/t15_ver_pista.cs`): o FBX tem um filho só para os postes,
  `SM_Postes_PISTA_SkateReelo` (fileID 5170680909294860032, malha própria de 3248 vértices, só o material `Poste`, caixa 33,6 × 23,6 × 7 m
  = os postes nas bordas da pista). Nas 3 instâncias ele tinha um **MeshCollider** acrescentado na cena (o colisor dos postes).
- Eram postes de LUZ do modelo da pista, não postes da rede elétrica: nenhum script da rede (`tools/energia`, `tools/pedidos_2026-11-29/i08_postes_fio`,
  `Assets/PipaVerse/Scripts`) cita `SM_Postes`/`PISTA_SkateReelo` (o único acerto é `tools/energia/cidade/cena_prefabs.json`, que só lista
  o nome do FBX `SM_Pista_PISTA_SkateReelo` como prefab da cena). Nenhum fio/poste da rede está dentro da área das pistas (`q_rede.py`:
  só `Vila_Rua/Poste_49` e `Bairro_Centro/Poste_043`, que são postes de rua FORA da pista, não mexidos).

## O que fiz
1. Combinei no `COMBINADO.md` com o item 16 (mesma pista): rodei DEPOIS do t16 salvar; não toquei SM_Pix nem semChapa.
2. Cópias datadas antes de mexer (16:55, já com o t16 salvo): `antes/ReeloCity_fonte_2026-12-02.unity`, `antes/ReeloCity_nucleo_2026-12-02.unity`,
   `antes/geracao_2026-12-02.json`.
3. Com a trava do Unity (16:55–17:00), editor já aberto, SEM Play:
   - `t15_apagar` (seco → aplicar): APAGOU o objeto `SM_Postes_PISTA_SkateReelo` (com o MeshCollider dele) das 3 instâncias,
     na fonte `Cenas/ReeloCity.unity` e no núcleo `Gerado/Cidade/ReeloCity.unity` → "apagados=3 restam=0 salvo=True" nas duas.
   - `t15_limpar` (seco → aplicar): tirou as sobras — a entrada vazia que ficou no LODGroup de cada `PF_pista_skate_*` (3 LODs) e o override
     antigo `m_StaticEditorFlags` gravado para o objeto apagado. Salvo nas duas cenas.
   - Marca `Gerado/Cidade/geracao.json` acertada (setores estavam em dia antes): `EmDia=True`.
   - `ProjectSettings.asset` / `VersionControlSettings.asset` regravados pelo editor (ícones iPhone) → `git checkout --` (não são meus).
4. Nada de FBX, material, Blender, build ou Play.

## obstaculos_pipa.bytes — NÃO precisa regerar (prova pelo código)
`tools/ue/rs/pipa_obstaculos_gerar.cs`:
- linha 13–14: `var cidade = GameObject.Find("ReeloCityBairros"); ... var c = cidade.transform;` — só lê dentro de `ReeloCityBairros`;
- linhas 24–33: `Postes(c.Find("RedeEletrica/RE_Postes"), null); ... Postes(c, "Poste_Rua_");` — todos os grupos são filhos de `ReeloCityBairros`,
  e `Postes()` (linhas 105–113) percorre só os filhos diretos da raiz dada, filtrando por prefixo de nome.
- Os postes apagados estavam em `Lojas_Rodas/PF_pista_skate_*/SM_Pista_PISTA_SkateReelo/SM_Postes_...` — outra raiz da cena (`Lojas_Rodas`),
  nome que não começa com nenhum prefixo da lista. Logo nunca entraram no `obstaculos_pipa.bytes`.

## Rede elétrica (lei fios-sempre-aéreos)
Os postes apagados eram de luz (só refletor, sem cruzeta nem fio) e não faziam parte da rede: nenhum cabo terminava neles (ver Causa).
Nenhum poste de energia ficou sem fio por causa deste item.

## Conferência contra regressão
`python tools/pedidos_2026-12-02/15_postes_pista/conferir_postes_pista.py` → lê as duas cenas do disco e REPROVA se em qualquer instância
do FBX o filho `SM_Postes_PISTA_SkateReelo` não estiver em `m_RemovedGameObjects`, ou se sobrar componente ligado a ele.
- Antes (cenas originais): REPROVADO (18). Depois: **APROVADO** (3 instâncias × fonte e núcleo, 0 objetos/colisores do poste).
- Disco: `Poste.mat` (guid 3bee76…) referências na cena = 0; LODGroup das pistas sem renderer nulo (os 9 nulos que aparecem na cena são de
  outros objetos e já estavam lá antes, conferido na cópia `antes/`); `SM_Metal_..._semChapa` continua referenciado (6); SM_Pix continua
  apagado (item 16); Editor.log com 0 `error CS`.

## Arquivos (para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (também tem a mudança do item 16)
- `PipaVerse-Unity63/Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity` e `Gerado/Cidade/geracao.json` (gitignored: `/PipaVerse-Unity63/Assets/PipaVerse/Gerado/`)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção do item 15)
Criados:
- `tools/ue/rs/t15_ver_pista.cs`, `tools/ue/rs/t15_apagar_seco.cs`, `tools/ue/rs/t15_apagar_aplicar.cs`, `tools/ue/rs/t15_limpar_seco.cs`, `tools/ue/rs/t15_limpar_aplicar.cs`
- `tools/pedidos_2026-12-02/15_postes_pista/`: `RELATORIO.md`, `t15_apagar.cs`, `t15_limpar.cs`, `conferir_postes_pista.py`, `ler_cena.py`,
  `q3.py`, `q_rede.py`, `fbx_ler.py`, `saida_aplicar.txt`, `saida_limpar.txt`
- `tools/pedidos_2026-12-02/15_postes_pista/antes/` (3 cópias, 160 MB — NÃO commitar; ficam para desfazer)
Apagados: nenhum arquivo (só o objeto da cena).

Prints: não tirei (sem Play; a prova é a leitura do editor + disco acima). Quem testa no Play é o Eduardo: as 3 pistas sem os postes.
O FBX continua com o filho dos postes (não mexi no modelo); se um dia a pista for posta de novo na cena, apagar o `SM_Postes_PISTA_SkateReelo`
— a conferência acima reprova se uma instância nova vier com ele.

**Status: APLICADO**

## Resumo para o coordenador
- Item 15 APLICADO. Os postes eram o filho `SM_Postes_PISTA_SkateReelo` (material Poste + MeshCollider) do FBX da pista, igual nas 3 pistas.
- Apagado nas 3 instâncias (laje, vila, centro) na fonte `Cenas/ReeloCity.unity` e no núcleo `Gerado/Cidade/ReeloCity.unity`, com o colisor.
- Limpeza: entradas nulas do LODGroup e override órfão removidos; geracao.json EmDia=True.
- Trava do Unity 16:55–17:00, sem Play, editor já aberto (não fechei); 0 error CS; ProjectSettings regravadas → git checkout.
- obstaculos_pipa.bytes não muda (gerador só lê ReeloCityBairros, linhas 13–33); rede elétrica não muda (postes de luz sem fio).
- Item 16 intacto (SM_Pix continua apagado, semChapa referenciado).
- Conferência: `15_postes_pista/conferir_postes_pista.py` → APROVADO (antes REPROVADO 18).
- Commit: `Cenas/ReeloCity.unity`, COMBINADO.md, `tools/ue/rs/t15_*.cs`, pasta `15_postes_pista/` sem `antes/`.
- Aviso: o t16_apagar.cs do item 16 tinha `\d` em string C# comum (CS1009) — anotado no COMBINADO.
