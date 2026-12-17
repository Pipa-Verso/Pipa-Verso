# T30: skate andando sozinho (22/11/2026)

**Pedido:** "Tô em cima do skate parado e ele tá andando sozinho sem comando nenhum, ele devia ficar parado."

## Causa
- **Não** veio das mudanças de 19/11 (T19 Shift e T17). O código culpado é de 03–04/11 (commit `ec0e29d3b`), no `Skate.Update`, no bloco "movimento no chão".
- A cada quadro, o corpo ia para `centro + normal × AlturaShape + frente × v·dt`.
  - O `centro` vinha da média dos 4 pontos onde as rodas tocam o chão (`Skateboard.NoChao`).
  - Só que o centro das 4 rodas fica **8 mm à frente** da origem do skate (`CentroRodas` = (−0,6; 8,0) mm, medido no Play).
  - Então, a cada quadro, o corpo andava 8 mm para frente, mesmo com v = 0.
  - Em chão inclinado, somava ainda AlturaShape·sen(inclinação) para o lado da descida.
- Por isso o S não adiantava: o freio zera a velocidade v, mas esse deslize não passa pela velocidade.
- Ao descer do skate a física do skate desliga, e por isso ele parava.

## Correção (edição pontual, com `tools/.trava_codigo`)
- Arquivo: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`, no `Update`, no ramo `else if (chao)` do movimento.
- O plano das rodas agora dá **só a altura**: o centro é o ponto do plano embaixo do corpo, ao longo da normal. O avanço vem só de v·dt.
- São 6 linhas.
- Não mexi em constantes, no Shift (T19), na câmera (T17) nem nas teclas (T28).
- A cópia de antes está em `tools/pedidos_2026-11-22/t30_skate_sozinho/antes/Skate_2026-11-22.cs`.

## Prova no Play
O teste rodou na cidade por setores, com "Continuar sem gravar" e mundo livre, usando teclas de verdade pelo Input System. Ferramenta: `tools/ue/rs/t30_teste_parado.cs`, chamada por `tools/pedidos_2026-11-22/t30_skate_sozinho/rodada.sh`.

| Medida | Antes | Depois |
|---|---|---|
| Em cima do skate, sem tecla, 20 s, reta plana (0,00°) | **andou 2.903 mm** (≈0,15 m/s, com v = 0) | **0,0 mm** |
| Idem, rua com 1,2° de caimento | o teste falhou (o jogador não ficou no skate) | **0,0 mm** (nem na vertical) |
| S até parar, vindo de cerca de 8 m/s | parou em 1,7 s, mas depois **andou 724 mm** com S seguro | parou em 1,4 s (plano) e 1,7 s (inclinado); depois **0,0 mm** |
| W + Shift por 13 s | máxima de 12,00 m/s | máxima de **12,00 m/s** (plano) e 11,71 m/s (inclinado, com curva) |
| Velocidade real × v do skate, a cerca de 8 m/s | real 8,10 com v 7,93 (o deslize somava) | igual |

- **Fotos:** em `production/qa/evidence/pedidos_2026-11-22/t30_skate_sozinho/`.
  - Depois: `depois_plano_P_inicio.png`, `depois_plano_P_20s.png` (mesmo lugar após 20 s), `depois_*_F_freado.png` e `depois_*_S_shift.png`.
  - Antes: os mesmos nomes com `antes_`.
- **Dados:** `tools/pedidos_2026-11-22/t30_skate_sozinho/medidas/` (`*_log.txt` e `*_csv.csv`, a cada 0,5 s).
- **Save do Eduardo:** md5 5e2f9d401ff689a8586e90df1911060b, conferido com `cmp`. Não fiz commit nem build.

### Prova de parar sozinho (23/11, 05:52, rodada `depois4`, na vez da fila)
Feita na reta plana, com o código atual (a minha correção mais as mudanças dos outros agentes no Skate.cs).

| Fase | Resultado |
|---|---|
| Em cima do skate, sem tecla, 20 s | 0,0 mm |
| W por 4 s, depois solta (sem tecla) | **parou de vez (v = 0) 24,4 s depois de soltar**, a 7,9 m/s, depois de 82 m; parado, andou **0,0 mm** nos 20 s seguintes |
| S seguro, vindo de 6,6 m/s | parou em 1,84 s (6,4 m) e ficou em 0,0 mm |
| W + Shift | máxima de 11,50 m/s nesta rodada; a rota desviou e o skate bateu no fim. Na rodada de 22/11 a máxima foi 12,00 m/s |

- Dados: `medidas/depois4_plano_log.txt` e `medidas/depois4_plano_csv.csv`.
- A rodada `depois3` não vale: o jogador não ficou em cima do skate (ativo = 0 em todos os quadros) e só andou a pé.

## O que sobrou
1. A rolagem até parar leva cerca de 24 s e 82 m saindo de 8 m/s. A física é a de antes: atrito de rolamento 0,01 mais o ar. Se ele achar longo demais, o ajuste é `ATRITO_ROLAR`: 0,02, valor de asfalto, faz parar em cerca de metade da distância. Não mudei sem pedido.
2. A trava do Unity ficou 1 h 15 min parada no meu nome, de 04:31 às 05:46. O laço antigo (`pegar_vez.sh`) continuou rodando mesmo depois do TaskStop e pegou a trava sozinho. Ao ver isso, usei a trava na hora e soltei às 05:54. O laço foi apagado.
2. **ProjectSettings:** o `git status` mostra 5 arquivos modificados (`ProjectSettings.asset`, `QualitySettings.asset`, `NavMeshAreas.asset`, `TimelineSettings.asset`, `VersionControlSettings.asset`). Eu não os editei; o editor regrava ao entrar no Play (ver [[editor-salva-projectsettings]]). O coordenador deve conferir antes do commit.
3. O teste "inclinado" bateu em algo a cerca de 11 m/s, a 180 m do início, e o jogador caiu. Foi uma batida normal, não é deste pedido.
