#!/bin/bash
# P11 (25/11/2026) — vaga P11_QUADROS no Unity: SÓ grava as matrizes dos ossos de todos os quadros de andar/idle/idle_peso/sentado
# (e os de pipa, para conferência) num corpo de menino, com tools/ue/rs/p11_quadros.cs. Nenhum asset alterado, nenhuma cena salva,
# sem câmera e sem foto. Mesmo procedimento da vaga do P07 (vaga_P07_PELE_V2.sh): trava, abrir o Unity, 0 "error CS", Play pela
# cena aberta com a cidade por setores e sem gravar, save copiado antes e devolvido idêntico, QualitySettings conferido, Unity
# fechado, linha da fila apagada, trava solta. Teto de relógio: 9 min (sai do Play e fecha de qualquer jeito).
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p11_manga_moletom"; R="$T/ue/rs"; M="$W/medidas"; cd "$T" || exit 1
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_EDUARDO=5e2f9d401ff689a8586e90df1911060b
res() { grep -o '"result":"[^"]*"\|"error":"[^"]*"' | sed 's/\\r\\n/\n/g' | head -4; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1).ToString([cultureinfo]::InvariantCulture)" | tr -d '\r'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P11_QUADROS" || { echo "P11_QUADROS não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
[ "$(md5sum "$SAVE" | cut -c1-32)" = "$MD5_EDUARDO" ] || { echo "save não é o do Eduardo ($(md5sum "$SAVE" | cut -c1-32)): não entro"; exit 1; }
mkdir .trava_unity || exit 1; echo "P11 — QUADROS2 — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
INICIO=$(date +%s); TETO=$((INICIO + 360)); resta() { echo $((TETO - $(date +%s))); }
mkdir -p "$W/save"; cp -p "$SAVE" "$W/save/jogador_antes.json"; echo "save antes: $(md5sum "$SAVE" | cut -c1-32); livre $(livre) GB"
rm -f "$M/p11_ossos_unity.txt"
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
sleep 5
for i in $(seq 1 40); do [ "$(resta)" -lt 200 ] && break; bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
echo "compilação: $(bash rs.sh p07_compilar.cs 30 | res)"; echo "error CS no Editor.log desta sessão: $(grep -a -c 'error CS' "$LOCALAPPDATA/Unity/Editor/Editor.log")"
OK=0
if bash rs.sh so_play.cs 20 2>&1 | grep -q 'play='; then
  l=$(livre); echo "livre antes do Play: $l GB"
  if awk -v l="$l" 'BEGIN{exit !(l+0 > 6.5)}' && [ ! -e .PARAR_MEMORIA ]; then
    bash rs.sh sem_gravar.cs 30 | res; bash rs.sh play_on.cs 30 | res
    for i in $(seq 1 30); do [ "$(resta)" -lt 110 ] && break; bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
    for i in $(seq 1 30); do [ "$(resta)" -lt 90 ] && break; bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
    sleep 8; bash rs.sh continuar_sem_gravar.cs 40 | res; sleep 10; bash rs.sh db_modo_livre.cs 30 | res; sleep 4
    for i in $(seq 1 12); do
      [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo"; break; }
      [ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA: saio"; break; }
      o=$(bash rs.sh p11_quadros.cs 90 | res); echo "p11_quadros: $o"
      if echo "$o" | grep -q "P11_QUADROS ok"; then
        # conferência no disco ANTES de sair do Play: quadros e ossos por clipe
        python -c "
import re,collections
q=collections.Counter(); b=collections.Counter(); cur=None
for l in open(r'$M/p11_ossos_unity.txt',encoding='utf-8'):
    if l.startswith('Q '): cur=l.split()[1]; q[cur]+=1
    elif l.startswith('B ') and cur: b[cur]+=1
    elif l.startswith(('CORPO','MALHA')): print(l[:200].strip())
for c in q: print('CONFERE', c, 'quadros', q[c], 'ossos por quadro', b[c]//q[c])
print('CONFERE_OK' if all(q.get(c,0)>1 for c in ('andar','idle','idle_peso','sentado')) else 'CONFERE_FALTA')"
        OK=1; break
      fi
      sleep 8
    done
    bash rs.sh parar_play.cs 30 | res
    for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  else echo "memória livre insuficiente ou PARAR_MEMORIA: não entro em Play"; fi
else echo "o editor não respondeu: não entro em Play"; fi
sleep 3; cp -p "$W/save/jogador_antes.json" "$SAVE"; cmp "$SAVE" "$W/save/jogador_antes.json" && echo "save devolvido: cmp_ok $(md5sum "$SAVE" | cut -c1-32)"
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || { git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "QualitySettings devolvido"; }
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id" | tr -d '\r'); [ -n "$U" ] && taskkill //PID $U //T //F > /dev/null 2>&1
sleep 3; powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { 'Unity AINDA aberto' } else { 'Unity fechado' }"
echo "Assets tocados por esta vaga (git status dos caminhos do moletom/Editor): $(git status --short PipaVerse-Unity63/Assets/Editor 2>/dev/null | wc -l) em Assets/Editor"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null && echo "trava solta"
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P11_QUADROS')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "fila agora: $(head -1 .fila_unity.txt | cut -c1-60)"
echo "tempo: $(( $(date +%s) - INICIO )) s; gravou: $OK; arquivo: $(ls -la "$M/p11_ossos_unity.txt" 2>/dev/null | awk '{print $5}') bytes"
