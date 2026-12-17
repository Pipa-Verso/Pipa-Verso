# Avaliação da Fase B (12/11, 22:57) — leia antes

Contexto: 36 pedidos do Eduardo (lista em tools/agentes_12-11/LOTE.md, pedido de cada um no relatorio.md da pasta tNN_*,
imagens em imagens/, falas dos vídeos em videos/<tema>/transcricao.txt). Tudo já foi APLICADO em Assets e compilado.
Entre 21:44 e 22:55 o coordenador rodou num único Play (cidade carregada) o script de prova de cada tarefa
(tools/ue/rs/tNN_prova*.cs). Log: tools/agentes_12-11/faseB/faseB.log. Resultados: arquivos prova*.txt/registro.txt/
vigia*.txt e fotos/ na pasta de cada tarefa (algumas fotos em tools/historia/cap2/missao/fotos/tNN_*.png).

SUA TAREFA (para cada tópico do seu grupo):
1. Ler o pedido do Eduardo, o resultado da prova e OLHAR as fotos (Read nas .png). Julgar com rigor: o que o Eduardo
   pediu ficou resolvido e visível? (Lei: nada de "confira quando jogar"; prova com número/foto.)
2. Veredito por tópico: PASSOU (com a evidência: arquivo + número/foto) / FALHOU (causa provável, arquivo:linha) /
   PROVA INVÁLIDA (a prova não mediu: ex. "não montou", foto preta, cenário errado).
3. FALHOU ou PROVA INVÁLIDA: preparar a correção SEM TOCAR no Unity e SEM gravar em Assets:
   - correção de código: cópia editada em tNN_*/rodada2/ + aplicar.sh (cp com edição mínima, releia o arquivo de Assets
     antes, outros mudaram) — o coordenador aplica com a trava;
   - prova corrigida: tools/ue/rs/tNN_prova2.cs (roda dentro de Play já aberto com a cidade; não entra/sai do Play, não
     grava .cs, não troca save; ARG via @ARG@ se precisar de 2 chamadas).
   - escreva em tNN_*/rodada2/ORDEM.txt os comandos exatos, na ordem (a partir de tools/: bash rs.sh ...; esperas em s).
4. Atualizar o relatorio.md do tópico com a seção "## Fase B (22:00) — veredito".
PROIBIDO: mkdir .trava_unity, rs.sh, Play, Blender, build, mexer em Assets, commitar. Só ler, analisar e preparar.
Responda em pt-BR, no fim uma tabela curta: tópico | veredito | evidência | o que falta (rodada2/ORDEM.txt sim/não).

## ADENDO 23:30 (coordenador)
- Além do ORDEM.txt, entregue `tNN_*/rodada2/prova.sh`: bash executável a partir de tools/ (cd "D:/Pipa Verse/Pipa-Verse/tools" no topo),
  com Play JÁ aberto e cidade carregada; inclui as esperas (sleep N) e as leituras (cat do resultado). Sem entrar/sair do Play.
- E `tNN_*/rodada2/aplicar.sh` (só se houver correção em Assets/cena; o coordenador roda com a trava fora do Play).
- Fase B teve o diálogo do Digo aberto o tempo todo e o jogador no lago: toda prova2 começa com db_modo_livre.cs + fechar_dialogo.cs.
