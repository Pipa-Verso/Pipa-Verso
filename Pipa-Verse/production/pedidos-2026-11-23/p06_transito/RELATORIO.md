# P06 — Trânsito (23/11/2026) — RELATÓRIO FINAL

Pedido (5ª vez): engarrafamento enorme perto da Arena e carros entrando um no outro. Regra do Eduardo: **no máximo 6 carros no
campo de visão**, trânsito fluido, nada de carro surgindo à toa, carros sólidos.

**Resultado:** cumprido e medido no Play, em 4 tomadas e 3 lugares, 125 s a 10 Hz em cada uma, com a câmera girando 6°/s e virando
180° a cada 20 s (o pior caso). Em todas:
- carros na vista ≤ **6**;
- penetração entre colisores **0,000 m**;
- nenhum carro parado na vista por mais de **5,6 s**.

## Causa (medida no Play "antes", código de 23/11 sem mexer)

| antes | vista máx | amostras > 6 | carro dentro de carro (amostras) | penetração máx | folga mín | parado máx na vista |
|---|---|---|---|---|---|---|
| Arena (520,−160) | **19** | 407 de 1049 | 697 | **1,14 m** (Kia × Kia) | −2,75 m | 22,6 s |
| Centro (350,390) | 6 | 0 de 1072 | 691 | **1,45 m** (Picape × Furgão) | −2,54 m | 15,6 s |
| Rotatória 126 (530,165) | **15** | 286 de 1061 | 532 | 1,12 m | −2,84 m | 18,8 s |

1. **Carros demais.** Eram 200 carros, e o `Reciclar` levava **60** para o anel de 130–280 m À FRENTE do jogador.
   - O commit `5f4a2ff8a` (10/11) tinha voltado 200/60 também na build otimizada do PC forte, que antes tinha 60/25.
   - As correções de 10/10, 11/10 e 15/10 mexeram só nas regras (cruzamento, fila, ciclos), nunca na quantidade. Por isso não
     seguraram.
2. **O bolo perto da Arena é fila de semáforo.** O motivo medido de cada carro parado há mais de 5 s:
   - `Regra` (vermelho) no semáforo 39 (570,−60) em 688 amostras e no semáforo 1 (610,−130) em 233+184;
   - `Caixa` (cruzamento cheio) em (550,−100);
   - o semáforo 10 (370,−120).

   O verde era de **20 s**, então a outra mão esperava 27 s. Com 60 carros por perto, a fila ia longe.
3. **Carro dentro de carro (a foto).** A trava carro × carro (`Bate`, `PiorContato`, "colados") só valia dentro do quadro da câmera
   e a ≤ 120 m. Fora disso, um passava por dentro do outro ("regra original", de 11/10). Ao virar a câmera, o jogador via os dois
   sobrepostos: 532–697 amostras por lugar, até 1,45 m de penetração.
4. **Carro surgindo.** Os carros reapareciam só fora do quadro e sempre à frente do jogador. O `EstacionadosPerto` (O12C, 12/11)
   punha o modelo do estacionado a 150 m sem olhar a câmera.

## O que mudou

| arquivo | md5 agora | cópia antes (md5) |
|---|---|---|
| `Scripts/Trafego/TrafegoCidade.cs` | da126250bcd15ef4ab62cfa021634fe9 | `antes/TrafegoCidade_2026-11-23.cs` (53d2694e…) |
| `Scripts/Trafego/OrcamentoVistaCarros.cs` (**novo**, 1 MonoBehaviour) | 3e302454df04886bc2e927fcce6c8c23 | — |
| `Scripts/GTA4/Transito/RegrasTransito.cs` | 4b8250d0577d1ea03ed413e08b1acaeb | `antes/RegrasTransito_2026-11-23.cs` (fc0486e0…) |
| `Scripts/Mundo/EstacionadosPerto.cs` | ae68558ddbe5c5148fe559b0e26b361f | `antes/EstacionadosPerto_2026-11-23.cs` (56271a57…) |

As cópias "antes" estão em `tools/pedidos_2026-11-23/p06_transito/antes/`. O `TrafegoCidade.cs` é gerado pelo `patch_p06.py`:
17 trocas pontuais, que param se uma âncora mudar.

- **Densidade** (`TrafegoCidade`):
  - PC forte: 200 → **28** carros na cidade e 60 → **14** perto.
  - PC fraco: 90/30 → 20/10.
  - Perfil mínimo: 30/12 → 12/8.
- **Orçamento de vista** (`OrcamentoVistaCarros`, `LateUpdate` 29500, roda depois de a câmera se mexer e antes de desenhar):
  - Conta todos os carros na vista pela caixa real dos Renderers: trânsito, estacionados com modelo e carro_* das cenas.
  - Quem já está na vista nunca some.
  - Quem entra só é admitido se houver vaga (máx. 6), se não acabou de surgir ali e se não estiver dentro de outro carro. Senão é
    escondido antes de ser desenhado e volta num trecho livre fora da vista.
- **Carros sólidos em todo lugar:** a trava carro × carro vale dentro e fora da vista, com folga de segurança de +0,15 m de cada
  lado e +0,30 m na frente e atrás de cada carro.
- **Sem fila parada:**
  - Semáforo: verde de 20 → **9 s** e todos-vermelhos de 2 → 1,5 s. A espera máxima no vermelho cai de 27 s para 15 s.
  - **X = 20 s:** fora da vista, carro parado há 20 s ou mais sai, por qualquer motivo, e volta num trecho livre (antes eram 25 s sem
    espera legítima, ou 90 s de qualquer jeito).
- `EstacionadosPerto.LugaresAtuais` (1 linha): o orçamento conta a cada quadro o estacionado que acabou de ganhar modelo.

## Provas no Play (por setores, save de teste, save do Eduardo devolvido: `cmp` ok, md5 5e2f9d401ff689a8586e90df1911060b)

| final (v3) | vista máx | amostras > 6 | penetração máx | folga mín | parado máx na vista | parados > 10 s na vista | quadro médio |
|---|---|---|---|---|---|---|---|
| **Arena, enquadramento do vídeo** (430,−115 → semáforo 10) | **5** | 0 de 1124 | **0,000 m** | 0,36 m | **4,2 s** | 0 | 27,9 ms |
| Arena, ponto antigo (520,−160) | **6** | 0 de 1100 | 0,000 m | 0,41 m | 2,8 s | 0 | 30,4 ms |
| Centro (350,390) | 2 | 0 de 1086 | 0,000 m | 0,92 m | 2,0 s | 0 | 37,0 ms |
| Rotatória 126 (530,165) | 5 | 0 de 1061 | 0,000 m | 1,09 m | 5,6 s | 0 | 33,6 ms |

Antes, na Arena, o quadro médio era 35,9 ms; agora é 27,9 ms.

Iterações (todas guardadas em `tools/pedidos_2026-11-23/p06_transito/`):
- **v1:** Arena com vista 7 em 4 amostras. A caixa do orçamento ficava em volta de `Motorista.pos`, e o modelo é deslocado
  (`diag_vista.txt`). Na mesma rodada, carro parado até 22,5 s na vista, no vermelho de 27 s.
- **v2:** ponto antigo da Arena com vista 7 em 2 amostras. Um estacionado recém-posto não entrava na lista, que era refeita a cada
  1 s. Também houve contato de 1,8 cm entre o Chevette_19 e o Sedan94_27, porque a caixa lógica fica um pouco fora do colisor.
- **v3:** todas as medidas passam.

Arquivos de cada rodada: `resumo_antes.txt`, `resumo_depois_v1.txt`, `resumo_final_v2.txt`, `resumo_final_v3.txt` e os CSV a 10 Hz
(`medida_*.csv`).

**Fotos como o jogador vê** (câmera do jogo atrás do avatar, a 10, 60 e 110 s de cada tomada), em
`production/qa/evidence/pedidos_2026-11-23/p06_transito/`:
- `antes_arena_*`, `antes_centro_*`, `antes_rot126_*`: código antigo. O ponto da Arena caiu no bosque e o cartão "Clique para
  jogar" tapava o centro.
- `final_arena_*` (avenida da Arena, perto da estátua, 1–2 carros andando), `final_centro_*`, `final_rot126_*` e `final_arenaL_*`
  (o ponto antigo, dentro do bosque: vale só pelos números).
- `v1/`, `v2/`: as iterações.

## Skills usadas
- **engineering:debug:** reproduzir antes de consertar. O Play "antes" mediu a causa (motivo de cada parado e penetrações) em vez de
  supor; depois o diagnóstico `p06_diag.cs` achou por que a v1 contava 7.
- **bug-report:** `production/qa/bugs/BUG-P06-2026-11-23.md` (S2, P1, regressão do `5f4a2ff8a`).
- **3d-games:** frustum culling e colisores simples. O orçamento usa o frustum da câmera do jogo; a trava usa caixas 2D (SAT) com
  folga, e não as malhas.
- **perf-profile:** sem orçamento de quadro definido no `project.yaml`, então o orçamento fica NOT ASSESSED. Medi o quadro médio no
  Play: Arena 35,9 → 27,9 ms, Centro 40,0 → 37,0 ms, rot126 39,8 → 33,6 ms. O trânsito passa de 200 para 28 objetos simulados.
- **team-qa:** `team.size individual`, `review_mode solo`, então só o qa-tester ativo. Evidência executada nos 4 pontos.
  Veredito pelos critérios do pedido: **APROVADO** (vista ≤ 6, penetração 0, parado na vista ≤ 20 s). Não há bug S1/S2 aberto
  além do BUG-P06, que esta correção resolve.

## Ferramentas
Em `tools/pedidos_2026-11-23/p06_transito/`:
- `rodada.sh`: Play por setores com save de teste e devolução conferida.
- `p06_medir.cs`: mede a 10 Hz pelos Renderers e colisores reais.
- `p06_diag.cs` (em `tools/ue/rs/`): compara a contagem do medidor com a do orçamento.
- `patch_p06.py`, `staging/`.

## Observações
- Antes do primeiro Play, fechei 104 cenas de setor que outra sessão deixou abertas no editor. Todas estavam salvas, e com elas o
  Play carregaria uma grande parte da cidade.
- Sem commit, sem build e sem ProjectSettings. A trava foi solta e o P06 saiu da fila.

## 24/11 — regressão final preparada (fora do Unity, ainda não rodada)
- `tools/pedidos_2026-11-23/p06_transito/regressao.sh [rotulo]`: Arena (enquadramento do vídeo), 125 s a 10 Hz, ≤ 10 min (aborta aos 9,5).
  Critérios: vista ≤ 6, penetração 0,000 m, parado na vista ≤ 6 s.
  - Guarda: sai do Play com menos de 6,5 GB livres ou com `.PARAR_MEMORIA`, conferindo a cada 5 s.
  - Retomada: pula a medida se `resumo_<rotulo>.txt` já existir.
  - O save é devolvido no começo e no fim. O QualitySettings só é conferido (a rodada não mexe nele).
  - Grava o CSV a cada 1 s e faz commit por caminho, sem push.
- `p06_medir_regr.cs`: o medidor de 23/11 com gravação incremental.
- `p06_leve.cs`: streaming no nível 0 e multidão desligada. O trânsito e os estacionados ficam ligados, porque são o que se mede.
- Os 4 scripts do jogo estão iguais ao commit `256fe4ab1`. `p06_medir_regr.cs` e `p06_leve.cs` compilam a seco com 0 erro contra
  o disco de 24/11.

## 24/11 — item 9 do Eduardo ("física única"): parte do trânsito
- **Como os carros acham o chão hoje:** por raio próprio.
  - `TrafegoCidade.Posicionar` (`TrafegoCidade.cs:2070`) chama `ChaoReal` (`:2052–2057`) uma vez por eixo (2 raios por carro e
    por passo): um `RaycastNonAlloc` de 1,6 m que parte 0,8 m acima do ponto da faixa, com a máscara `Tri.MascaraCenario`.
  - Entre os pisos (normal.y ≥ 0,6, sem corpo rígido) ele fica com o MAIS PERTO da altura da faixa.
  - A altura da `rede_trafego` (medida uma vez em `AlturaChao`, `:471`) só serve de partida. A suspensão é o `alturaRoda` (`:1089`);
    o `VeiculoRodas` só gira e esterça, não procura chão.
- **Patch reversível `aplicar_chao.py`:** o `ChaoReal` passa a usar `ChaoMundo.Mascara`, a mesma máscara de chão do mundo, e soma
  em `ChaoMundo.Raios`.
  - Mantém a regra "piso mais perto da faixa", os 2 raios por carro, o `alturaRoda` e as rodas.
  - Não usa o `ChaoMundo.Medir`, porque ele devolve o colisor MAIS ALTO: pegaria topo de mureta ou tabuleiro de viaduto (1,57 m no
    ar em 08/10).
  - Tem `--ensaio` e `--desfazer`; desfazer devolve o arquivo idêntico (`cmp`).
  - Compila a seco sem erro novo: os únicos erros são os 3 que já aparecem sem o patch (cópia compilada ao lado da dll).
  - **Aplicar na minha vez**, com a trava: aplicar, compilar com 0 erros e então rodar a regressão.
- **Regressão (`regressao.sh` / `p06_medir_regr.cs`):** passa a medir, para cada roda dos carros na vista, a base da roda
  (centro − raio) × o chão real (`ChaoMundo.Medir`, sem o próprio carro). Critérios: |folga| ≤ 1 cm, 0 flutuando, 0 enterrada,
  além de vista ≤ 6, penetração 0 e parado ≤ 6 s. Compila a seco com 0 erros.
