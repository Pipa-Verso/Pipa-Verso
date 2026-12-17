# Correções dos 10 itens (autorizadas pelo Eduardo 06/12 ~21:30) — regras para todos os agentes

Lista aprovada: tools/pedidos_2026-12-06/tarefas_2005/CHECKLIST.md. Causas detalhadas: resultado_pipa_jogador.md,
resultado_npc.md, resultado_visual.md (mesma pasta). Decisões: corte só acima de 30 m de LINHA (jogador e NPCs);
recolher a 3 m/s.

- Português do Brasil em tudo.
- NÃO grave nada em PipaVerse-Unity63/Assets. NÃO abra o Unity, NÃO rode build, NÃO abra o .exe (o coordenador faz).
  Trabalhe numa cópia: copie os arquivos que vai mudar para tools/pedidos_2026-12-06/correcoes_2005/<sua_pasta>/ mantendo o
  caminho relativo a Assets (ex.: <sua_pasta>/Assets/PipaVerse/Scripts/Jogo.cs) e edite lá. Guarde também o original em
  <sua_pasta>/antes/. O coordenador aplica tudo de uma vez com a trava e compila.
- Edite SÓ os arquivos que são da sua parte (lista no seu pedido). Se precisar de outro arquivo, diga no relatório; não edite.
- Um MonoBehaviour por arquivo (nome do arquivo = nome da classe). Arquivo novo: crie também o .meta? NÃO — deixe o Unity criar.
- Código tem que compilar no Unity 6000.3 (C# 9). Revise com cuidado: namespaces, usings, nomes reais das APIs do projeto
  (leia as classes que você usa). Nada de API inventada.
- Valores ajustáveis em config (json em Resources ou campos dos Ajustes* que já existem), não números soltos.
- Toda correção traz linha de log de prova no jogo compilado (prefixo entre colchetes, pouca frequência) e o que fotografar.
- LEI DO EDUARDO (CLAUDE.md): nenhuma junta fora da biomecânica; nada entra em nada.
- No fim escreva <sua_pasta>/RELATORIO.md: arquivos mudados (diff resumido), por que cada mudança, logs de prova, roteiro de
  fotos para o .exe (formato: `foto <nome> <x> - <z> <olharX> <olharY> <olharZ> <dist> <altura>` como em
  tools/pedidos_2026-12-06/compilar/roteiro_c6.txt) e o que precisa rodar no editor (se precisar), como script .cs de
  tools/ue/rs/ (relay: bash tools/rs.sh <nome.cs>) — escreva o script mas NÃO rode.
