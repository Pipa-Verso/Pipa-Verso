# T10: guarda-roupa e espelho num menu só (18/11/2026)

**Pedido do Eduardo:** "tudo em um só menu… primeiro ele vai no espelho e altera as características físicas, e depois, quando ele for no guarda-roupa de novo, só vai abrir para ele trocar de roupa… é só na primeira vez que ele escolhe as características físicas."

**Fala do vídeo** (`fala.txt`): "quando vai no espelho só abre o menu, não tem que escolher se vai escolher a roupa primeiro ou o visual, tem que abrir tudo em um só menu."

Material do vídeo nesta pasta: `quadros/` (1 por segundo), `folha.jpg` e `fala.txt`.

## Causa
- No quarto do Prólogo, o espelho fica na porta do guarda-roupa.
- Desde 10/11, os dois pontos de E viravam um só, que abria a pergunta "Guarda-roupa e espelho — 1 Escolher a roupa / 2 Montar o visual". É o cartão que aparece no vídeo.
- O espelho também podia ser reaberto para mudar o físico quantas vezes o jogador quisesse.

## O que mudou
**Prólogo (quarto da criança):**
- Continua um ponto de E só, no mesmo lugar, mas sem a pergunta.
- **1ª vez:** o E diz "olhar no espelho" e abre o **menu único "O espelho"** com as abas Corpo, Pele, Cabelo, Rosto e Roupas.
  - O botão "Era eu mesmo" marca o físico como escolhido, junto com a roupa.
  - "Voltar (Esc)" desfaz tudo e não marca nada.
- **Depois:** o E diz "trocar de roupa" e abre **direto "O guarda-roupa"**, só com a aba Roupas, toda vez.
- O espelho não abre mais o físico. O reflexo continua.
- O roteiro ficou coerente: a legenda tem 3 passos em vez de 4.
  1. "Olhe no espelho e monte o seu visual e a sua roupa (E)"
  2. Caderno
  3. Porta
- O objetivo da tela virou "Lembre quem você era: o espelho do guarda-roupa e o caderno".
- A voz de fora e a porta continuam pedindo físico/roupa + caderno, em qualquer ordem.

**Save:**
- Campo novo `EstadoDemo.fisicoEscolhido`. É marcado ao confirmar o menu único e zerado no jogo novo (`Resetar`).
- Saves antigos, sem o campo: `MigrarFisico` considera o físico já escolhido se o save tem avatar ou já concluiu o Prólogo. Isso é calculado só na memória e o save não é regravado por causa disso.
- O save do Eduardo cai nesse caso: físico escolhido, então o guarda-roupa abre só as roupas.

**Casa do jogador (`Interior_casa`):**
- O código passa a ter também um ponto só: "trocar de roupa", que abre só as roupas.
- O ponto "mudar o visual no espelho" e o campo `espelhoDaCasaMudaVisual` foram removidos.

**Visual:** não criei nenhuma tela nova. É a mesma criação no padrão Pipaverso (`Pv`): creme, amarelo na aba ativa, botões laranja e roxo. O menu único mostra as 5 abas na fileira que já existia, sem cortar nada (ver fotos).

**Teste da build `-teste-guarda-roupa`:** ajustei junto. O `build13.sh` continua lendo "RESULTADO"/"FALHA" do mesmo jeito.
- Os 5 casos agora são:
  1. 1ª vez no guarda-roupa: menu único
  2. 1ª vez no espelho: menu único, e confirma
  3. 2ª ida ao guarda-roupa: só roupas, e confirma
  4. 3ª ida: só roupas
  5. Espelho depois da 1ª vez: só roupas
- Abrir a pergunta "roupa ou visual" passou a contar como FALHA.
- Os casos do caderno (C1–C4) ficaram iguais.

## Arquivos alterados (cópias de antes em `tools/pedidos_2026-11-18b/t10_guarda_roupa/antes/`)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoPrologo.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoGuardaRoupa.cs`
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/CriacaoGenies.cs`: `MostrarEtapa(..., completa)` e `EtapaCompleta`. O Aleatório sorteia tudo no menu único.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/EstadoDemo.cs`: `fisicoEscolhido` e `MigrarFisico`.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/TesteGuardaRoupa.cs`: casos novos. As mudanças não commitadas do item 9, de 11/11, foram mantidas.
- Ferramentas:
  - `tools/pedidos_2026-11-18b/t10_guarda_roupa/aplicar.py`: as edições pontuais.
  - `tools/pedidos_2026-11-18b/t10_guarda_roupa/extrair_video.py`
  - `tools/ue/rs/t10_migracao.cs`, `t10_casa.cs`, `t10_casa_pecas.cs` e `t10_compilar.cs`

## Prova (Play no editor, 18/11 16:49–16:55, compilação com 0 erros)
Fotos e logs ficam em `production/qa/evidence/pedidos_2026-11-18b/t10_guarda_roupa/`. A folha-resumo é `folha_quarto.jpg`.

| Caso | Resultado |
|---|---|
| C2: perto do móvel, 1ª vez | E pega "olhar no espelho"; legenda "Olhe no espelho e monte o seu visual e a sua roupa (E)" |
| A: E no guarda-roupa, 1ª vez | OK, MENU ÚNICO (aba Corpo; abas Corpo/Pele/Cabelo/Rosto/Roupas), sem pergunta |
| 0: E no espelho, 1ª vez, confirma | OK, MENU ÚNICO; depois fisicoEscolhido = True |
| 1: 2ª ida ao guarda-roupa | OK, SÓ ROUPAS ("O guarda-roupa", aba Roupas), sem pergunta |
| 2: 3ª ida | OK, SÓ ROUPAS |
| 3: 2ª ida ao espelho | OK, SÓ ROUPAS (o físico não abre mais) |
| C4: perto do móvel depois | E pega "trocar de roupa" |
| Caderno C1/C3 | OK, o E continua pegando o caderno |

**RESULTADO: PASSOU (5 de 5). CADERNO: PASSOU (4 de 4).** Detalhes em `teste_guarda_roupa.txt`.

**Migração dos saves** (`migracao_save.txt`):

| Save | fisicoEscolhido | O guarda-roupa abre |
|---|---|---|
| Do Eduardo (cópia, sem o campo) | True | só roupas |
| Antigo, sem avatar e sem Prólogo | False | menu único |
| Antigo, com Prólogo concluído e sem avatar | True | só roupas |
| Novo | False | menu único |

`Resetar` volta o campo para False.

**Save:**
- Durante o Play o editor rodou com "sem gravar" e um save de teste ("Teste T10").
- Devolvi o original ao terminar. `jogador.json` confere com `cmp` e o md5 é **5e2f9d401ff689a8586e90df1911060b**. O `.bak` também está igual.

ProjectSettings: não mexi. Os M que aparecem são de antes da minha trava. O `QualitySettings` foi gravado às 16:08, durante a b13/T13.

## O que sobrou
- **A casa do jogador não tem guarda-roupa nem espelho hoje.** No Play da cidade (save de teste → Continuar → casa → quarto), o `Interior_casa` só tem cama, janela, porta e a pipa da parede (41 peças). O log já dizia "[GuardaRoupa] guarda-roupa não encontrado no Interior_casa", e não é desta mudança. O código da casa está pronto (um ponto, só roupas), mas não pôde ser visto em Play por falta do móvel. Pôr o guarda-roupa com espelho na casa é trabalho de modelo: Blender primeiro e aprovação do Eduardo.
- Não testei na build `PipaVerse.exe`, porque a b13 foi gerada antes. O `-teste-guarda-roupa` da próxima build já cobre o caso.
