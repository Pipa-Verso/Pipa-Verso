# FECHAMENTO do pedido 6 (trânsito) — FECHADO (25/11/2026)

**Pedido do Eduardo:** no máximo 6 carros no campo de visão; carros sólidos, nenhum dentro de outro.
**Correção:** commit `256fe4ab1` (23/11), com 28 carros, orçamento de vista de 6 e trava carro × carro em todo lugar. Nenhum script do
trânsito mudou depois dele. Prova de 23/11: `RELATORIO.md`, 4 tomadas × 125 s, vista máx. 5–6 e penetração 0.

## Prova de hoje (regressão na Arena, 25/11 10:48–10:58, Play por setores)
- 2.312 amostras em 300 s (179,9 s + 120,0 s), a ~7,7 Hz porque o editor estava a 41–68 ms por quadro.
- Editor recém-aberto, com 11,9 GB livres.
- O Editor.log disse "derivados em dia… a cidade virá em pedaços".
- A conferência passou em 6 s: setor 8_−3, trânsito ativo.
- O save do Eduardo voltou idêntico (md5 5e2f…). O QualitySettings foi restaurado e o Unity ficou fechado.

| critério do pedido | medida | resultado |
|---|---|---|
| no máximo 6 carros na vista | máx. **6**; 0 amostras acima de 6 | **PROVADO** |
| nenhum carro dentro de outro (colisor × colisor) | penetração máx. **0,000 m**; folga mín. 0,42 m | **PROVADO** |
| nenhum carro dentro de outro (malha × casca) | 7 pares próximos medidos, **0** vértices dentro | **PROVADO** |
| nenhum carro atravessando jogador, NPC ou poste | **0** amostras | **PROVADO** |

**Arquivos:**
- Log: `tools/pedidos_2026-11-23/p06_transito/regressao_regr_log.txt`
- Resumo: `tools/pedidos_2026-11-23/p06_transito/resumo_regr.txt`
- CSV por amostra: `tools/pedidos_2026-11-23/p06_transito/medida_regr_arenaA.csv` e `medida_regr_arenaB.csv`
- Commit: `9263c8834`

**Fotos** (`production/qa/evidence/pedidos_2026-11-23/p06_transito/`, abertas em tamanho real):
- `regr_perto_carro1.png`: van preta (Furgao92_04) parada na Rua do João-de-barro, inteira e com as 4 rodas apoiadas no asfalto.
  - Não há outro carro encostado nem nada dentro dela.
  - Ela está em cima da faixa de pedestres.
  - Um poste fica entre a câmera e a van, na frente dela, sem tocá-la.
- `regr_perto_carro2.png`: Fusca amarelo (Fusca_03) visto do alto, inteiro, dentro da faixa e sem outro carro encostado.
- `regr_cruzamento_semaforo10.png`: cruzamento do semáforo 10, na Arena, com 1 carro, semáforos à vista e nenhuma fila ou bolo.
- Também há: `regr_arenaB_10s/60s/110s.png` (avenida da Arena, de 1 a 3 carros e um caminhão andando) e `regr_arenaA_*.png`.
  - As fotos `regr_arenaA_*.png` são da Vila: uma missão ativa levou o jogador para lá.
  - Em todas aparece o balão de diálogo dessa missão.

## Observado, fora do pedido, não corrigido
- **Rodas traseiras esquerdas montadas mais altas em 3 modelos** (lido no `.glb`):
  - CaminhaoBau: +1,3 cm;
  - Furgao92: +1,2 cm;
  - Hatch95: +0,86 cm.

  Com a carroceria nivelada, essa roda fica no ar; o pior caso medido foi 1,4 cm. A correção está pronta e **não foi aplicada**:
  `tools/pedidos_2026-11-23/p06_transito/aplicar_rodas.py`, reversível, com ensaio a seco (commit `af20b9322`). O `aplicar_chao.py`
  também não foi aplicado.
- **Parada de 9,2 s na vista = vermelho do semáforo 10** (370,−120). Foi fila legítima, não defeito.
