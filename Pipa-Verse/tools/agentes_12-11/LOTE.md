# LOTE DO COORDENADOR (12/11 fim de tarde) — substitui fila e método anterior
O coordenador SEGURA a .trava_unity (dono "COORDENADOR f7 LOTE"). NINGUÉM pega a trava nem chama rs.sh/Refresh por conta própria.
Etapa 1 — CÓDIGO (todos juntos, quando o coordenador mandar): aplique SÓ os seus patches de .cs/.json/.shader em Assets
  (trava de ARQUIVO em travas/<arquivo>, relendo o disco, patch pontual que falha se o trecho não bater). NÃO compile, NÃO
  rode Refresh/estado.cs/rs.sh, NÃO entre em Play. Ao terminar escreva em LOTE_status.txt: "tNN CODIGO OK <arquivos>" e pare.
Etapa 2 — o coordenador compila uma vez e devolve erros ao dono.
Etapa 3 — CENA/editor (um por vez, chamado pelo coordenador): roda seu script de editor (SaveScene) e responde.
Etapa 4 — PLAY ÚNICO: o coordenador carrega a cidade e chama cada um para rodar tNN_prova.cs e conferir.
Parem os seus laços de fila (kill) — a fila_trava.txt foi encerrada.
