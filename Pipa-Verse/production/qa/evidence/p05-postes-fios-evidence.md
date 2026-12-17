# Evidência — P05 fios × postes (23/11/2026)

**Tipo:** Visual / Integração (rede elétrica da cidade). Bug: `production/qa/bugs/BUG-0003.md`.

## Medido (automático, nas cenas de setor que o jogo carrega, depois das 2 gerações de 23/11 16:09 e 16:57)
| Rede | Pontas de cabo | > 5 cm da fixação | Pior |
|---|---|---|---|
| RE (nova) | 4.962 | **0** | 0,047 m |
| Laje Nova antiga | 78 | **0** | 0,010 m |
| Vila antiga | 196 | **0** | 0,001 m |

- Cabos colados (a menos de 0,6 m) num poste em que não estão presos: **0**. Antes eram 46.
- Postes desligados que ainda seguravam cabo ligado: **0**. Antes eram 8 postes com 17 cabos no ar.
- Fonte: `tools/pedidos_2026-11-23/p05_postes_fios/censo_final.json` (`censo_depois.py`).

## Play por setores (sem gravar; save do Eduardo devolvido, md5 5e2f9d40…, `cmp` igual)
- **Fotos:** 88 em `production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/` (`depois_*` = 1ª passada; `depois2_*` = 2ª passada, de baixo e na altura do jogador).
- **Registro:** `tools/pedidos_2026-11-23/p05_postes_fios/medidas/depois*_fotos_log.txt`.
  - Os postes foram achados no Play a ≤ 0,01 m da posição planejada.
  - Havia 15 a 60 cabos da rede carregados a até 30 m de cada poste.
- **Fotos principais:**
  - `depois2_religado_Poste_27_baixo.png` e `depois2_religado_Poste_27_jogador.png` (poste com caixa, como na foto do Eduardo);
  - `depois2_religado_PosteEnergia_LN_020_baixo.png`;
  - `depois2_caixa_Poste_09_baixo.png`;
  - `depois_o12g_Poste_RE_0480_jogador.png`;
  - `depois_centro_Poste_031_jogador.png`;
  - `depois_asfalto_Poste_rua_004_jogador.png`.

## Assinatura
| Quem | O quê | Data | OK |
|---|---|---|---|
| Eduardo | fotos de perto e na altura do jogador | | [ ] |
| Coordenador | relatório e números | | [ ] |
