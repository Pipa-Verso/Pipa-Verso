# Pipa de 2 varetas x pipa de 3 varetas — identificação (agente 1A, 11/11/2026)

Onde procurei: `Scripts/PipaRealista.cs`, `Scripts/PipasModelos.cs`, `Scripts/Pipa.cs`, `Resources/PipaRealista`,
`Resources/PipasModelos/catalogo.json`, `tools/historia/cap2/pipa/gerar_pipa.py` (+ `APROVADO_2026-10-17/`),
`tools/historia/cap2/pipa/modelos_ref/extrair.py` e `modelos_ref/forma/*.json` (contagem de varetas de cada uma),
memórias pipa-verse-pipa-realista / pipas-modelos-ref / pipa-jogabilidade-30-10 / empinadores-lotados.

## 2 varetas (a primeira, a "simples") — SAI
- **PipaRealista "classica_fina"** (a aprovada em 17/10, `Pipa_LOD0/1/2`), padrão de `PipaRealista.Construir` e do construtor
  `new Pipa(vento, cor)` (`Pipa.cs:133` → `ConstruirMalha(sailColor)` → `PipaRealista.Construir(modelo: null)` = "classica_fina",
  `PipaRealista.cs:263`).
  Prova: `gerar_pipa.py:2` "vareta vertical reta + vareta horizontal arqueada"; `gerar_pipa.py:37` classica = tipo "losango";
  `gerar_pipa.py:78` `N_CAMADAS = 2`.
- Mesma armação: PipaRealista **"classica_grossa"**, **"comprida_fina/grossa"** (`gerar_pipa.py:38`, tipo "losango").
- Pipas-modelo das referências com a mesma armação losango (vertical + 1 travessa, 2 varetas, `forma/*.json` → 2 varetas):
  `Losango_chevron`, `Losango_quatro`, `Losango_listrado`, `Losango_arco_iris`, `Losango_degrade` (`extrair.py:69,70,77,79,92`).
  Para os NPCs elas também ficam de fora (`excluirNpc` em `Resources/PipasModelos/npc_distribuicao.json`). Se a loja deve ou
  não continuar vendendo essas 5 é decisão do Eduardo / do agente 1B.

## 3 varetas — PREDOMINANTES
- **16 pipas-modelo "pentagono"** (pipa quadrada brasileira, vertical + 2 travessas de bambu; `forma/*.json` → 3 varetas bambu):
  `extrair.py:7` ("pipa quadrada brasileira"), `extrair.py:248-252` (armação: vertical passando 12 % acima + `cruz` em cima e embaixo).
  - Seda (r2/r3, `extrair.py:48,50`): Raia_estrela_laranja, Raia_raios_rosa, Raia_faixas_azul, Raia_chevron, Raia_cruz_azul, Raia_estrela_roxa.
  - Plástico com rabiola de sacola preta (r6, `extrair.py:61-64`): Plastico_rosa_preto, _azul, _amarelo_preto, _verde_preto, _rosa,
    _amarelo, _laranja, _preto_laranja, _azul_escuro, _azul_laranja.
- **PipaRealista "raia_fina" / "raia_grossa"** (formato da missão 2.2, aprovado 17/10, já no Unity: `Resources/PipaRealista/Pipa_raia_*`):
  hexágono, vertical + 2 diagonais arqueadas (`gerar_pipa.py:35,39`, `N_CAMADAS = 3` em `gerar_pipa.py:74`). É a única de 3 varetas
  **tingível** (`PipaRealista.Seda/Tingir`): usada onde a cor é do roteiro (5 crianças do Cap. 2) e como reserva.

## Personalizadas (outros formatos) — RARAS nos NPCs
As outras 28 pipas-modelo: deltas (Leao, Cachorro, Tubarao, Aguia, Sorriso, Sereia, Tigre, Cobra, Delta_*, Peixe_delta), arcos
(Arco_*, Cupula_roxa, Losango_cauda — armação "arco", 3 varetas de fibra), pássaros/andorinhas, borboletas, Libelula, Peixe_redondo, Patang.

## Conferência do 1B (11/11/2026) — CONFIRMADO
- Conferi por conta própria (`gerar_pipa.py:34-78` FORMATOS/VARETAS_P/N_CAMADAS; `modelos_ref/forma/*.json` contados por script:
  16 "pentagono" com 3 varetas bambu; 5 "losango" com 2). Mesma conclusão.
- Medido no Unity (`tools/ue/rs/p3v_medir.cs`, Corpo de PipaRealista.Construir): classica_fina caixa y −0,460..0,560, borda na pegada
  x = 0,4282, fundo z = −0,0816, LOD0 89 640 tri; raia_fina y −0,460..0,593, borda x = 0,4206, fundo z = −0,0853, LOD0 132 372 tri.
- Troca feita pelo 1B: a pipa padrão (`PipaRealista.PADRAO = "raia_fina"`) e toda clássica/comprida vira raia da mesma vareta e
  cor (`PipaRealista.Normalizar`). As 5 pipas-modelo Losango_* (2 varetas, mas "personalizadas" das referências) continuam à venda
  na loja como skin — decisão a confirmar com o Eduardo.
- ATUALIZADO 11/11 ~13h (ordem do Eduardo): os 5 Losango_* de 2 varetas SAÍRAM da loja e foram apagados; o planador continua com a de 2 varetas, intocado.

## Atualização 11/11 ~15h (ordem do Eduardo)
"as pipas que eu tava falando são as que têm uns 70% dela de seda, aí o resto é aberto mostrando a vareta na vertical e a linha que
sustenta a armação [...] essa da imagem [raia hexagonal] também sai fora". Fica SÓ a quadrada brasileira = armação "pentagono"
(`extrair.py:248-252`: vertical passa 12 % da largura acima da vela, a linha vai dos cantos de cima até a ponta da vertical =
triângulo aberto no topo): 6 Raia_* (seda) + 10 Plastico_*. A PipaRealista "raia" hexagonal sai dos NPCs.
- ATUALIZADO 11/11 ~16h (Eduardo): a de 3 varetas que fica é SÓ a QUADRADA brasileira ("70 % seda, o resto aberto mostrando a vareta
  vertical e a linha"): Raia_*/Plastico_* das referências + a quadrada tingível nova (PipaRealista "quadrada_*"). A raia hexagonal sai.
