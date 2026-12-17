# Tarefa 3: instruções da loja no meio da tela (18/11/2026)

**Pedido:** "Esse negócio grandão aqui está estranho... tinha que aparecer do lado aqui... não assim, trancando a tela."

## Causa
O cartão "Primeira vez aqui? É assim que se compra" (`InstrucaoLoja`) ficava ancorado no alto do meio da tela. Tinha 600 px de largura (na referência 1280x720) e cerca de 330 px de altura, com 5 passos longos de 25 a 45 palavras cada. Ele cobria o personagem, o vendedor e a loja. O cartão já não segurava cliques, mas tapava a visão.

## Skills de design (LEI)
- **design:design-critique** sobre os quadros. Problemas encontrados:
  - posição no miolo da tela;
  - texto demais para uma dica;
  - números brancos na bolinha laranja (2,0:1);
  - sobretítulo laranja claro no papel (2,0:1).

  Recomendação: dica de canto na coluna da esquerda, abaixo do Réelo Coin, que é onde ele aponta no vídeo.
- **design:ux-copy:** cada passo ficou com 10 palavras ou menos e foram tirados os nomes de abas. As abas mudam com as tarefas 4 e 5, então a dica não cita nenhuma.

## O que mudou
- **Posição e tamanho:**
  - a dica fica no canto de cima à esquerda, logo abaixo do Réelo Coin (16 px da borda, 112 px do topo);
  - tem 300 px de largura, 180 a 205 px de altura e ocupa 6% da tela;
  - fica fora do miolo da tela (0 px²) e nenhum gráfico dela segura clique.
- **Visual Pipaverso:**
  - papel creme, cantos de 18 e sombra sólida de 4;
  - sobretítulo em laranja escuro #b0540a (4,9:1);
  - passos em tinta (14,3:1), números em tinta na bolinha laranja (7,2:1) e rodapé em #646074 (5,8:1).
- **Tempo e entrada:** o texto "some sozinho em 18 s" virou uma barrinha laranja no pé da dica. Ela aparece com um fade de 0,25 s.
- **Sem bater em outros elementos:**
  - o nome da área (bairro/rua) aparece no mesmo canto quando o jogador entra. Enquanto ele está na tela, a dica desce para baixo dele e depois volta;
  - se um balão de fala passar por cima (por exemplo o "Oi, tudo bem?" da vendedora), a dica some e o tempo dela para, como já faz a DicaControle;
  - durante diálogo, pausa ou cena ela continua escondida, como antes.
- **Textos novos (pt-BR):**
  - Pipas: 4 passos. Wear, Barbearia, Bikes e Skate: 3 passos cada.
  - Na barbearia o sobretítulo é "Como funciona · é de graça".
  - No teclado o rodapé diz "H mostra esta dica de novo". No controle e no toque não há rodapé.
- **Lojas:** a mudança vale para todas as que usam o painel: Reelo Pipas, Reelo Wear, Barbearia da Quebrada, Reelo Bikes e Reelo Skate.

## Arquivos
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/InstrucaoLoja.cs`: posição, tamanho, fade, barrinha, desvio do nome da área e do balão, contraste.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/ConfigInstrucaoLoja.cs`: padrões novos, campos `margemEsquerda` e `segundosFade`, textos curtos.
- `PipaVerse-Unity63/Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset`: regravado com os padrões novos por `t3_config.cs`. Tempo, vezes e tecla H não mudaram.
- Cópias de antes: `tools/pedidos_2026-11-18/t3_instrucoes_loja/antes/`.
- Scripts de prova: `tools/ue/rs/t3_prova.cs`, `t3_prova_roupas.cs`, `t3_previa.cs`, `t3_config.cs`, `t3_compilar.cs`, `t3_intro.cs`, `t3_estado.cs`.
- `JogoInstrucaoLoja.cs` não foi alterado: quando a dica aparece e a contagem por save continuam iguais.
- Nada do catálogo ou das categorias foi tocado (tarefas 4 e 5). As edições de .cs foram feitas sob `.trava_codigo`.

## Prova no Play
Fotos em `production/qa/evidence/pedidos_2026-11-18/t3/`:
- `t3_<loja>_1600x900.png` e `t3_<loja>_1280x720.png` para pipas, roupas, barbearia, bicicletaria e skate;
- `t3_pipas_1600x900_com_nome_da_area.png`: o nome da área aparece e a dica fica logo abaixo, sem sobreposição;
- `zoom_*.png`: zoom de 3x para conferir contraste, sombra e bordas;
- `previa/`: prévia fora do Play, com teclado, controle e toque.

Medidas em `tools/pedidos_2026-11-18/t3_instrucoes_loja/prova_resumo.txt`, nas 10 fotos:
- 0 px² no miolo da tela;
- 0 gráficos que seguram clique;
- 0 textos cortados ou fora do papel;
- 0 elementos do HUD por baixo da dica.

Compilou com 0 erros. O Play foi feito com `SemGravar`. O save do Eduardo foi devolvido e conferido: o md5 é 5e2f9d401ff689a8586e90df1911060b e o `cmp` deu igual.

## O que sobrou
- Em uma rodada o jogo regravou o save antes de o `SemGravar` ser ligado. O original foi devolvido na hora e conferido. Nas rodadas seguintes o `SemGravar` foi ligado logo ao entrar no Play.
- Durante as fotos, a intro foi marcada como concluída só em memória. O save dele está no Cap. 1 com a intro em falso, e sem isso a dica não aparece.
- Fora do escopo: o editor tem diferenças antigas em `ProjectSettings` (de 14/10 a 16/11), que não são desta tarefa.
