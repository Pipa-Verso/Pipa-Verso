#!/bin/bash
# P09 (26/11 05:50): o Play 11 parou SEM MEDIR (memória: 11,85 GB < 12 logo antes do play_on, com o editor recém-compilado).
# Nada aplicado foi medido → tudo sai: fecha o editor, devolve (na ordem inversa) O/DA, O/B, O/A, teto, T/A2, T/A, G2, C;
# confere o Cachorro.cs aprovado (fd8ff924), QualitySettings, solta as travas. Sem abrir o editor (compila no próximo).
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play11"; LOG="$W/medidas/play11.log"
P() { (cd "$W"; python -I "$@") | tee -a "$LOG"; }
fechar_editor
log "devolver (Play 11 parado sem medir): $(ls "$E" | tr '\n' ' ')"
feito ODA && P aplicar_o.py --desfazer DA; feito OB && P aplicar_o.py --desfazer B; feito OA && P aplicar_o.py --desfazer A
feito TETO && P aplicar_teto.py --fica36
feito TA2 && P aplicar_t.py --desfazer A2; feito TA && P aplicar_t.py --desfazer A
feito G2 && P aplicar_g2.py --desfazer
feito C && desfaz_C
for f in "$E"/*.ok; do mv "$f" "${f%.ok}.devolvido"; done
log "Cachorro.cs $(md5f "$REPO/$A/Scripts/Demo/Cachorro.cs" | cut -c1-8) (aprovado fd8ff924); git status dos meus: $(cd "$REPO"; git status --short -- $A/Scripts/Mundo/ApoioNoChao.cs $A/Scripts/Animais/GalinhasMundo.cs $A/Scripts/Animais/BichoMata.cs $A/Scripts/Mundo/PovoarArena/CaoDoDono.cs $A/Scripts/Diarias/GatoMissao.cs $A/Scripts/Perseguicao/CaoAtras.cs | tr '\n' ' ')"
# 26/11: nunca solta com falha de desfazer — se algum arquivo meu ainda difere do HEAD, a trava FICA e avisa
sujo=$(cd "$REPO"; git status --short -- $A/Scripts/Mundo/ApoioNoChao.cs $A/Scripts/Animais/GalinhasMundo.cs $A/Scripts/Animais/BichoMata.cs $A/Scripts/Mundo/PovoarArena/CaoDoDono.cs $A/Scripts/Diarias/GatoMissao.cs $A/Scripts/Perseguicao/CaoAtras.cs $A/Scripts/Animais/AnimaisCidade.cs $A/Scripts/Demo/Cachorro.cs | wc -l)
[ "$sujo" = 0 ] || { log "ALERTA: $sujo arquivo(s) meus não voltaram ao HEAD — a trava FICA com o P09; avise o coordenador"; exit 3; }
qs; rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo" 2>/dev/null; log "travas soltas; QualitySettings $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado"
