#!/bin/bash
# t17 rodada15 — funções das provas (source). Toda prova começa levando o jogador à calçada conhecida da prova 8
# (816,93; 0,12; −12,89; direção 0,94/0/0,34) e esperando o chão carregar (até 12 s); a busca de lugar de cada prova só começa dali.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
Q=agentes_12-11/t17_andar/rodada15
preparar() {
  bash rs.sh db_modo_livre.cs 50 >/dev/null
  r=$(bash rs.sh fechar_dialogo.cs 50); [[ "$r" == *"aberto=True"* ]] && { echo "ABORTADO: diálogo aberto"; exit 2; }
}
ir_calcada() {
  for i in $(seq 1 13); do
    r=$(bash rs.sh t17_ir_calcada15.cs 30 | grep -o 'chao=[a-z]*.*"' | head -1); echo "  calçada: $r"
    [[ "$r" == chao=sim* ]] && { sleep 1; return 0; }
    sleep 1
  done
  echo "AVISO: o chão da calçada conhecida não carregou em 12 s — a prova segue com a busca de onde o jogador está"; return 1
}
esperar_fim() { for k in $(seq 1 $2); do grep -q "^FIM\|^ABORTADO" "$1" 2>/dev/null && break; sleep 5; done; grep -q "^FIM" "$1" 2>/dev/null; }
