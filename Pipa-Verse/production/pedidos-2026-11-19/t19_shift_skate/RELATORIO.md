# T19: Shift no skate (19/11/2026)

**Pedido:** "quando estou de skate, mesmo se apertar shift ou soltar, ele não acelera e nem diminui, sempre a mesma velocidade."

## Causa
- A otimização **não** causou isto. `Skate.cs` não mudou desde `ec0e29d3b` (03–04/11).
- A causa é a mudança de **20/10/2026**, quando o W passou a remar também (pedido "não consigo andar de skate").
  - Desde então, W e Shift faziam a mesma coisa, com o mesmo ritmo e o mesmo teto de 8 m/s.
  - Quem anda com W segurado (o caso do Eduardo) não ganhava nada ao apertar o Shift.
- A tecla chegava ao skate normalmente: `Entrada.run` vai para `skate.correr`, em `Jogo.cs:408`.
- Medido no Play com o comportamento antigo (W, depois W+Shift, depois W): 7,7, 7,8 e 7,8 m/s. O Shift não fazia diferença nenhuma.

## O que mudou: só `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Skate.cs`
As mudanças são edições pontuais, feitas com `tools/.trava_codigo`. A cópia de antes está em `tools/pedidos_2026-11-19/t19_shift_skate/antes/Skate_2026-11-19.cs`.

Com o **Shift seguro**:
- **A remada fica mais frequente.** As animações de entrar, remar e sair da remada tocam 1,4× mais rápido. O ciclo cai de cerca de 1,4 s para cerca de 1,0 s.
- **O teto sobe 50%:** de 8 para 12 m/s.
- **A aceleração é suave:**
  - Abaixo de 8 m/s, cada empurrão rende 1,5×.
  - Acima de 8 m/s, cada empurrão rende só 0,3×, o que dá cerca de 1 m/s por remada.
  - Resultado: de 8 a 12 m/s em cerca de 5 s.
- **Soltando o Shift:**
  - O ritmo da remada volta ao normal.
  - Acima de 8 m/s, o skate perde 0,8 m/s² além do atrito: de 12 a 8 m/s em cerca de 3 s.
  - Isso só vale no plano e na subida; ladeira abaixo não muda nada.
- **Entrada e saída do efeito:** levam 0,5 s.
- **Ajustes no Inspector:** ficam no cabeçalho "Shift = remada forte (19/11/2026)", com os campos `shiftRitmo`, `shiftForca`, `shiftTeto`, `shiftDesacel`, `shiftTransicao` e `shiftAcimaDoNormal`.
- **Para T17 (câmera) e T20 (som):** criei a propriedade pública `Skate.RemadaForte`, que vai de 0 a 1.
- **Biomecânica:** as poses da remada são as mesmas, só tocam mais rápido. Nenhuma junta muda de ângulo.

## Prova no Play
O teste foi feito na cidade por setores (Continuar sem gravar, mundo livre), numa reta plana da avenida, com teclas de verdade (Input System).

| | só W | W + Shift | soltou o Shift (W seguro) |
|---|---|---|---|
| antes | 7,7 m/s | 7,8 m/s (igual) | 7,8 m/s |
| agora | 7,7 m/s | sobe aos poucos: 8,6 → 9,4 → 10,1 → 10,6 → 11,5 → 11,7 m/s | desce aos poucos: 11,7 → 10,8 → 9,4 → 8,2 → 7,9 m/s |
| ciclo da remada | cerca de 1,4 s | cerca de 1,0 s (agora) | cerca de 1,4 s |

- **Sem teleporte:** o maior passo num quadro foi 1,21 m, a 12 m/s com quadro de 0,10 s (v·dt = 1,2 m).
- **Gráfico:** `production/qa/evidence/pedidos_2026-11-19/t19_grafico_velocidade.png`.
- **Tabela segundo a segundo:** `tools/pedidos_2026-11-19/t19_shift_skate/medidas/tabela_velocidade.md`.
- **Dados brutos (a cada 0,1 s):** `medidas/antigoR_vel.csv` e `medidas/novoR_vel.csv`.
- **Fotos da remada**, em `production/qa/evidence/pedidos_2026-11-19/`:
  - agora: `t19_novoR_A*` (só W), `t19_novoR_B*` (Shift) e `t19_novoR_C*` (soltou o Shift);
  - antes: `t19_antigoR_*`.
- **Save do Eduardo:** o md5 continua 5e2f9d401ff689a8586e90df1911060b, conferido com `cmp`.
- O ProjectSettings não foi alterado.

## Ferramentas
- `tools/ue/rs/t19_teste_shift.cs` acha a reta, sobe no skate, segura as teclas, mede e tira as fotos.
- `tools/pedidos_2026-11-19/t19_shift_skate/rodada.sh` compila, entra no Play e roda os testes.

## O que sobrou
- O teto com Shift (12 m/s, cerca de 43 km/h) é rápido para um skate de verdade. Se ele achar demais, basta baixar `shiftTeto` para 1,4 (11,2 m/s).
- Não fiz commit nem build.
