---
name: roteiro-reels
description: "Método de roteiro para episódios da série Pipaverso (Reels/Shorts 9:16, 1:30–2:00, cenas de 8 s para o Flow, votação CORTA/APARA). Gancho em 3 s, escalada mas/portanto, uma virada grande, cliffhanger de decisão. Usar antes de escrever ou refazer qualquer roteiro em design/episodios/."
argument-hint: "[número do episódio]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Bash, Agent
---

# Roteiro de Reels — Pipaverso

Fonte do método: pesquisa de 01/12/2026 (microdramas ReelShort/DramaBox, Kapwing, Filmustage, StudioBinder, Invideo,
Opus, Parker & Stone "but/therefore", Hitchcock "bomba sob a mesa", Mosseri 2025). Detalhes e URLs: `metodo.md` nesta pasta.

## O que o Eduardo pediu (01/12/2026)

Os roteiros estavam genéricos e sem curiosidade. **A história de cada episódio não muda; muda COMO ela se desenvolve**:
a ordem das revelações, o gancho, a escalada, a virada e o corte final.

## Esqueleto obrigatório de um episódio (≈ 11–14 cenas de 8 s)

| Tempo | Bloco | O que tem que acontecer |
|---|---|---|
| 0–3 s | **GANCHO** | Imagem ou frase que um estranho entende congelada no 3º s e que gera uma pergunta. Nada de plano de cenário, título ou contexto. |
| 3–16 s | **ABERTURA da votação** (C1/C2 ou A1/A2) | A escolha do público aparece já em ação (in medias res), e a consequência abre o laço do episódio. |
| 16–60 s | **ESCALADA** | Cada cena liga à anterior por **MAS** ou **PORTANTO**, nunca "e então". A cada cena, algo muda (informação, obstáculo, preço). |
| 60–90 s | **VIRADA** | Uma só virada grande por episódio: a prova muda, o preço sobe ou o ponto de vista inverte. Plantada antes. |
| últimos 8–16 s | **CLIFFHANGER DE DECISÃO** | Corta UMA batida antes da escolha; a votação CORTA/APARA é a escolha do personagem, dentro da cena. Cria um problema novo. |

## Ferramentas (usar pelo menos 4 por episódio, nomeadas na Conferência)

1. **Flash-forward:** cena 0 de 2–3 s com o pior/maior momento do episódio + cartela "X HORAS ANTES" (ou "NAQUELE DIA").
   Conta como parte da primeira cena; o momento real volta mais tarde, agora com sentido novo.
2. **Bomba de Hitchcock (ironia dramática):** o público vê o perigo (a linha com fita vermelha, a mensagem, o relógio)
   e o personagem não; a cena seguinte é conversa normal por cima da bomba.
3. **Laço aberto:** pergunta feita e não respondida; só fechar um laço quando outro já estiver aberto. Pelo menos um
   laço passa para o próximo episódio.
4. **Relógio:** prazo visível (relógio, contagem, "final às 17h", sol se pondo).
5. **Plantar e pagar:** objeto mostrado 1 s cedo, que decide o fim (e faz rever).
6. **Texto na tela ≠ fala:** a legenda contradiz o que o personagem diz.
7. **Quebra de padrão a cada 3–5 s:** troca de escala de plano, câmera lenta, congelado, som destoante — dentro do prompt
   ("dois momentos", "a câmera corta para close").
8. **Rima de loop:** o último plano rima com o primeiro (mesmo enquadramento/som), para rever.

## A Voz (Matheus adulto narrando)

- Diz o que a imagem NÃO mostra: o custo, o futuro, a contradição. Nunca descreve o que se vê.
- Prenúncio: "Foi a última vez que…", "Eu achei que tinha ganhado."
- No máximo uma frase por cena; silêncio no gancho e no cliffhanger quando a imagem basta.

## Proibido (roteiro genérico)

1. Abrir com plano aberto de cenário, "Vocês escolheram…" falado antes de qualquer ação, ou contexto antes do conflito.
2. Cenas ligadas por "e então"; cena que não muda nada (pergunta: "o que está diferente no fim desta cena?").
3. Duas viradas grandes seguidas; subtrama dentro do episódio.
4. Fala ou Voz que repete a imagem; personagem anunciando o que sente.
5. Cliffhanger que só adia o problema antigo, ou que se resolve na tela.
6. "Comenta aí o que achou" solto: a votação é a decisão do personagem.
7. Objeto plantado que nunca paga, ou pagamento sem plantio.
8. Mais de 2–3 personagens com ação por cena (os demais são torcida/fundo).
9. Gancho que promete o que o episódio não entrega.

## Regras do Flow (lei do Eduardo — memória feedback-prompts-flow-cenas)

- Descrever só o que É: nada de não/sem/nunca/nenhum/ninguém/nada/jamais fora das falas entre aspas.
- Cada prompt se explica sozinho: nunca "cena anterior", "igual à cena X", "de novo".
- Personagens pelo que se vê (copiar a descrição da lista "Personagens" do episódio, idêntica).
- Objetos com estado inicial e a mão que os move; uma ação principal + no máximo 3 passos "Em ordem".
- Ninguém olha para a câmera (salvo pedido); olhos grandes e abertos; animação 3D; 8 segundos; 9:16.
- Cenário que volta é descrito igual (copiar o bloco "Estilo" do cenário).
- Crianças usam lata ou carretel pequeno; carretel de adulto é grande, em forma de roda.
- Prompt até ~250 palavras.

## Formato do arquivo (não mudar)

Cabeçalho com intro + Personagens + Mapa (`| Cena | Tempo | Parte | O que acontece |`) e seções ABERTURA CORTA,
ABERTURA APARA, MEIO, FINAL. Cada cena:

```
## Cena <id> — <título> (<tempo>)

(bloco de código com Personagens / Cena / Som / Estilo)

**A Voz (gravar à parte):** ...
**Na edição:** ...
```

No fim, `## Conferência` com: votação de entrada e de saída (idênticas às da história), as ferramentas usadas (com a
cena), e o que é criação nova para ele validar.

## Processo

1. Ler o episódio atual (a história) e o anterior/seguinte (as votações). Listar os fatos que NÃO podem mudar.
2. Escrever a "espinha" em 1 linha por cena com MAS/PORTANTO, marcando gancho, virada e cliffhanger.
3. Escrever os prompts (agente `roteirista-reels`).
4. Revisar com o agente `revisor-retencao` (nota por cena; reprova cena que não muda nada).
5. Checar negativas: `grep` das palavras proibidas fora das aspas nos blocos de código.
6. Commitar (lei: commit ao terminar, sem push).
