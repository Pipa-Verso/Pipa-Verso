#!/bin/bash
# 25/11/2026 (JOGADOR-BIO, ordem do coordenador 21:10): NPC com "andar_jogador" atrás da chave Personagem.NpcAndarNovo (desligada por padrão).
# Tudo encadeado para não segurar a trava parado: espera a trava (a cada 20 s) -> aplica o patch com o editor FECHADO -> abre e prova a compilação
# (erro: desfaz) -> UM Play (antes × agora, sola, deslize, 2 fotos) -> fecha o editor, devolve QualitySettings -> solta a trava.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; S="$D/Assets/PipaVerse/Scripts"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbm] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
# 25/11 23:57: o medidor não compilou e a vez foi jogada fora. Agora os scripts de medida são compilados A SECO antes de pegar a trava.
PYTHONIOENCODING=utf-8 python -I -X utf8 "$W/jb_seco_rs.py" ue/rs/jb_npcs.cs ue/rs/jb_chave.cs ue/rs/jb_tp.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "medidor não compila a seco (medidas/jb_seco_rs.txt) — nem pego a trava"; exit 3; }
peguei=0; for i in $(seq 1 "${JBM_TENTATIVAS:-80}"); do
  if mkdir .trava_unity 2>/dev/null; then echo "ANDAR_NPCS — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt; peguei=1; break; fi; sleep 20; done
[ $peguei = 1 ] || { log "não consegui a trava em $((${JBM_TENTATIVAS:-80} * 20)) s — nada feito"; exit 2; }
log "TRAVA MINHA"
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(tasklist | grep -i '^Unity.exe')" ] && { log "há um Unity aberto com a trava livre — não gravo em Assets; nada feito"; soltar; exit 5; }
git -C "D:/Pipa Verse/Pipa-Verse" diff --quiet -- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/PersonagemMovel.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/EmpinarComoJogador.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Morador.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/NavegacaoNpc.cs || { log "um dos 4 arquivos tem alteração de outro agente sem commit — nada feito"; soltar; exit 7; }
python -I "$W/jbn/aplicar_natural.py" --ligar 2>&1 | tail -1 | tee -a "$M/jb.log"
grep -q "NpcAndarNovo = true" "$S/Personagem.cs" || { log "patch não aplicado"; soltar; exit 6; }
grep -q "graph.IsPlaying()) graph.Play();" "$S/Personagem.cs" || { cp "$S/Personagem.cs" "$W/antes/Personagem_$(date +%Y-%m-%d_%H%M)_antes_grafo.cs"; python "$W/sentar/aplicar_personagem.py" "$S/Personagem.cs" 2>&1 | tail -1 | tee -a "$M/jb.log"; grep -q "graph.IsPlaying()) graph.Play();" "$S/Personagem.cs" && log "grafo dos NPCs volta a tocar: aplicado" || log "ramo do grafo NAO aplicado"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
ERR=$(grep -a "error CS" "$ELOG" | sort -u | head -3)
ok=1; [ -n "$ERR" ] && ok=0; grep -aq "NpcAndarNovo" "$D/Library/ScriptAssemblies/Assembly-CSharp.dll" || ok=0
okm=1
for n in jb_npcs:"t 5 0" jb_chave:0 jb_tp:onde; do f=${n%%:*}; a=${n#*:}; sed "s#@ARG@#$a#g" "ue/rs/$f.cs" > "ue/rs/jbtmp_$f.cs"; r=$(timeout 100 bash rs.sh "jbtmp_$f.cs" 60 2>&1); echo "$r" | grep -q "fora do Play" || { okm=0; log "MEDIDOR $f não compila no editor: $(echo "$r" | tr '
' ' ' | cut -c1-400)"; }; done
[ $ok = 1 ] && [ $okm = 0 ] && { log "o JOGO compilou; só o medidor falhou — NÃO desfaço o patch: fecho o editor e mantenho a trava para consertar o medidor"; bash "$W/jb_play.sh" fechar > /dev/null 2>&1; exit 12; }
if [ $ok = 0 ]; then log "COMPILAÇÃO NÃO PROVADA (${ERR:0:400}) — desfaço o patch"; bash "$W/jb_play.sh" fechar > /dev/null 2>&1; python "$W/jbn/aplicar_andar_ligado.py" --desfazer | tee -a "$M/jb.log"; soltar; exit 9; fi
log "compilou 0 erros (dll mais nova que Personagem.cs; 3 scripts de medida compilam)"
JBN_SEG=26 JBN_FOTO="${JBM_FOTO:-Moço com o cachorro}" JBN_LUGARES="${JBM_LUGAR:-L}|752 1.2 38|Moço com o cachorro|Senhor com o cachorro|Morador da cidade|Empinador" bash "$W/jbn_play.sh" > /dev/null 2>&1
bash "$W/jb_play.sh" fechar > /dev/null 2>&1
[ -z "$(tasklist | grep -i '^Unity.exe')" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); chave no arquivo: $(grep -o 'public static bool NpcAndarNovo = [a-z]*' "$S/Personagem.cs")"
