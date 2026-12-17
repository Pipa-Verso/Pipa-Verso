# T23: chute de bico + pisão no chão levados ao Unity (22/11/2026)

## Pedido
"Pisão aprovado, leva os dois pro Unity." Com um morador deitado à frente, os golpes de chute alternam chute de bico → pisão → chute de bico…
As duas animações aprovadas **não foram alteradas**: os JSON em `Resources/` são idênticos byte a byte aos aprovados (conferido com `cmp`).

## O que mudou
Cópias de antes ficam em `tools/pedidos_2026-11-19/t23_chao_unity/antes/`.

- **`Resources/pose_kb_chute_chao.json`** e **`Resources/pose_kb_pisao_chao.json`**: copiados de `aguardando_aprovacao/`, no mesmo formato das outras `pose_kb_*`.
- **`Golpes.cs`**
  - Novo `PISAO_CHAO` e `NoChao()`.
  - **Alternância:** com alguém deitado à frente, sai chute → pisão → chute… nos dois botões, como no T21. A sequência recomeça no chute quando o deitado é outro ou depois de 2,5 s sem golpe no chão.
  - O golpe guardado durante outro golpe (fila) sai como foi escolhido, e só se o morador ainda estiver deitado.
  - **Correção:** a sequência de chutes contra quem está de pé (`CHUTES_PE`) não inclui mais o chute no chão. Antes, com o clipe existindo, o 4º clique em alguém de pé daria o chute no chão.
  - **Passo pela malha:** detalhes abaixo.
- **`GTA4/Luta/TabelaAcoesLuta.cs`:** resultado novo `PisaoNoChao`.
  - **Decisão:** mesmo dano (20) e mesma reação do `ChuteNoChao`. O morador continua deitado e o tempo no chão é renovado.
  - Empurrão de 0,05, contra 0,2 no chute, porque o pisão vai de cima para baixo.
- **`Mundo/CorpoLuta.cs`**
  - `EhChute` passa a incluir o pisão.
  - Novo `PassoNoChao`: um mapa de alturas de 1 cm feito da **superfície** (triângulos) da malha de quem está deitado, só no corredor que o pé alcança. O pé avança em passos de 2 cm e depois de 2,5 mm até o último passo em que nenhum vértice do sapato fica abaixo do topo do corpo, com margem de 3 mm.
  - `Contato` mede o tamanho do corpo deitado pelo comprimento quadril→pescoço. Antes caía para 0,55.
- **`PoseCalculadaGenies.cs`:** novo `MalhaPeNoQuadro`, a malha do sapato direito no quadro do clipe, com a mesma escala e a mesma sola de calçado que o jogo usa. Fica em cache.

### Por que o passo pela malha
Com a mira fixa do T21 (11 cm do meio do tronco), medi no Play:
- **Chute de bico:** a ponta do sapato entrava **46–67 mm** no corpo (rodadas r2–r4).
- **Pisão:** com a mira fixa, a sola entrava **~20 mm**, porque o tronco deste morador tem 21 cm de altura e o alvo do Blender tinha 18 cm.

Isso viola a LEI de objetos sólidos. Agora o passo do jogador é calculado pela malha real de cada morador e a animação aprovada fica intacta.

## Prova no Play
O Play foi por setores, com o save de teste. A rodada final é a **r13**, e a r12 serve de comparação. O morador foi o "Adolescente no topo da escadaria", deitado no chão de pedra. A prova derruba o morador com 3 socos e encadeia:
- 1º clique;
- 2º e 3º guardados durante o golpe (fila);
- 4º depois do fim.

| | r13 (margem 3 mm) | r12 (margem −1 mm) |
|---|---|---|
| Sequência | **chute → pisão → chute → pisão** | igual |
| Pé × corpo (malha × superfície), chute 1 / chute 3 | **0,7 / 1,1 mm**, 0 mm dentro | 2,7 mm / **3,5 mm dentro** |
| Pé × corpo, pisão 2 / pisão 4 | **9,3 / 9,3 mm**, 0 mm dentro | 2,0 / 0,7 mm, 0 mm dentro |
| Sola do pé de apoio × chão | 1,2–1,4 mm | 1,0–1,3 mm |
| Reação | vida 70→37 no 1º chute; continua deitado (`reacao_cair`, Caido) até o fim | igual |
| Exceções | **0** | 0 |

- **Medidas por quadro:** `tools/pedidos_2026-11-19/t23_chao_unity/medidas/r13_log.txt` e `r12_log.txt`.
- **Fotos:** `production/qa/evidence/pedidos_2026-11-19/t23/r13_*.png` e `r12_*.png` (derrubado, armar e impacto de cada golpe, guarda).
- **Erros no log da rodada:** 7 avisos "Casa_G*_Pedras_semMolduras: mesh must have at least one non-degenerate triangle". Vêm de colisores de casas e não têm relação com a luta.

## Pendências (honestas)
1. **Pisão a 9,3 mm na r13**, acima do limite de 8 mm. A margem de 3 mm resolveu os 3,5 mm de penetração do chute na r12, mas afastou demais o pisão. O ajuste é uma margem só para o pisão, entre 1 e 1,5 mm, ou amostrar os meios-quadros. Não testei porque soltei a trava a pedido do coordenador (7 agentes esperando).
2. **Custo:** o passo pela malha leva **25–37 ms no editor**, uma vez por golpe no chão. Isso dá um pequeno engasgo; dá para reduzir guardando o mapa enquanto o morador fica parado no chão.
3. **Morador deitado afunda no chão:** o vértice mais baixo fica **−49 mm** perto do pescoço (pose final do `reacao_cair` do T21). Não é deste pedido, mas fere a LEI de objetos sólidos e precisa de correção própria.
4. **Fotos:** a câmera do jogo deixa a briga na parte de baixo do quadro e o impacto aparece pequeno. Não fiz close sem câmera temporária (LEI).
5. **Falha de processo minha:** em 3 momentos gravei `.cs` em Assets com o Play aberto (as rodadas deixavam o Play ligado). O Unity não recompilou durante o Play, e a cada vez parei o Play e compilei com 0 erros. A `rodada.sh` agora sai do Play sozinha no fim.

## Outros
- O Unity foi reiniciado uma vez pelo protocolo (8,6 GB fora do Play).
- O Blender do T22 (`APROVAR_2026-11-22_pisao_chao`) foi fechado pela janela.
- O save do Eduardo foi devolvido: `cmp` OK e md5 **5e2f9d401ff689a8586e90df1911060b**.
- As travas de código e do Unity foram soltas.
- **Ferramentas:** `tools/ue/rs/t23_chao_diag.cs`, `t23_graph.cs`, `t23_tipos.cs`, `tools/pedidos_2026-11-19/t23_chao_unity/rodada.sh` e `devolver_save.sh`.

## 23/11 12:20 — RODADA_FINAL, rodada r15 (CorpoLuta2.patch aplicado; compilou com 0 erros) — **FALHA**
- Aplicado `novo/CorpoLuta2.patch` em `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CorpoLuta.cs`; cópia de antes: `tools/pedidos_2026-11-19/t23_chao_unity/antes/CorpoLuta_2026-11-23_antes_patch2.cs`.
- Sequência chute → pisão → chute → pisão, exceções 0.
- **Chute de bico: menor folga pé×corpo 18,3 mm (golpe 1) e 16,2 mm (golpe 3)** — meta ≤ 8 mm: FALHA (antes 23–25). A folga prevista pela própria malha já é 13,0 mm (margem 3 mm): o passo para cedo; o quadro amostrado no jogo (q9,9/q10,5) não pega o quadro exato do contato.
- **Pisão: 9,0 mm (golpes 2 e 4)** — meta ≤ 8 mm: FALHA por 1 mm (folga prevista 5,8 mm; margem 1,2 mm).
- Dentro do corpo: 0,0 mm em todos — PASSA. Deitado × chão: 0,0 mm — PASSA. Sola de apoio × chão 1,1–1,3 mm — PASSA.
- Custo por golpe: 15,9–18,7 ms medindo o mapa, 3,2–5,7 ms com o mapa guardado — PASSA (meta ≤ 40; antes 80–140).
- Nenhuma correção extra nesta rodada (não havia correção pequena e óbvia para a folga do chute).
- Medidas: `tools/pedidos_2026-11-19/t23_chao_unity/medidas/r15_log.txt`. Fotos: `production/qa/evidence/pedidos_2026-11-19/t23/r15_*.png`.
- **Decisão do coordenador (12:52): o patch 2 FICA aplicado** (melhorou: chute 23–25 → 18/16 mm, custo 80–140 → ≤ 19 ms, 0 mm dentro, deitado 0 mm).
- **O que falta:** (1) chute de bico a 16–18 mm, a meta é ≤ 8 mm: a folga prevista já sai 13 mm com margem 3 mm, então o passo para cedo (provavelmente pelo passo fino de 2,5 mm parando no 1º quadro do contato ou pela faixa de baixo da lateral do tronco), e o jogo amostra o quadro entre q9,9 e q10,5 (falta amostrar o quadro exato do contato); (2) pisão a 9,0 mm, falta 1 mm: baixar a margem do pisão de 1,2 mm para cerca de 0,2 mm ou amostrar os meios-quadros.

## 23/11 13:37–13:40 — RODADA_FINAL, novo3 aplicado, rodada r16 — **PASSA nas folgas / FALHA no custo do 1º golpe**
- `novo3/aplicar.py` fez 7 edições: `CorpoLuta.cs` e `tools/ue/rs/t23_chao_diag.cs`. Cópias de antes: `tools/pedidos_2026-11-19/t23_chao_unity/novo3/antes/CorpoLuta_2026-11-23.cs` e `novo3/antes/t23_chao_diag_2026-11-23.cs`. Compila com 0 erros.
- Morador: Adolescente no topo da escadaria. Sequência chute → pisão → chute → pisão, exceções 0.
- **Chute de bico: 4,3 mm e 5,4 mm. Pisão: 2,5 mm e 2,5 mm** (meta 1–8 mm) — **PASSA**. O passo parou por `malha_exata`.
- Pé dentro do corpo: 0,0 mm. Morador deitado × chão: 0,0 mm. Sola de apoio × chão: 1,0–1,3 mm — **PASSA**.
- **Custo por golpe — FALHA:** com o mapa já guardado ficou em 12,3–28,9 ms. Mas o 1º golpe em cada morador deitado custou 33,0–53,3 ms, e no pisão (47,9 e 53,3 ms) estourou a meta de ≤ 40 ms.
- Erros no log: os mesmos 7 avisos de colisor `Casa_G*_Pedras_semMolduras`, sem relação com a luta.
- Medidas: `tools/pedidos_2026-11-19/t23_chao_unity/medidas/r16_log.txt`. Fotos: `production/qa/evidence/pedidos_2026-11-19/t23/r16_*.png`.
