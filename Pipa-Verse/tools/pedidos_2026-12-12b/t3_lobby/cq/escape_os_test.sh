#!/usr/bin/env bash
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"
CQ="$T/pedidos_2026-12-12b/t3_lobby/cq"
passo() { bash "$CQ/passo.sh" "$@"; }
conta() { (cd "$CQ" && node contas_cq.js "$@"); }
B=$(conta bilhete eu2 | tail -1)
[[ ${#B} -gt 60 ]] || { echo "ABORT bilhete ausente"; exit 1; }
passo rs t3_teste_on.cs "$B"
passo rs sem_gravar.cs
passo rs play_on.cs
for i in $(seq 1 60); do sleep 1; r=$(passo rs so_play.cs | grep -o 'play=True[^"}]*' || true); [[ -n "$r" ]] && break; done
echo "PLAY $r"
passo rs fundo_on.cs
sleep 20
passo clicar "Personalização"
sleep 6
passo rs t3b_espelho.cs
passo cap r2_escapeos_before
passo rs t3_observar_escape_codex.cs
passo rs t3_esc_queue_codex.cs
sleep 2
passo rs t3b_espelho.cs
passo cap r2_escapeos_after
passo rs parar_play.cs
passo rs t3_teste_off.cs
passo rs estado.cs
