#!/bin/bash
# 26/11/2026: depois de animais, peso e corrida: (1) Play do banco medindo o NPC SENTADO; (2) censo do andar seguindo quem anda (jbs).
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; cd "$T" || exit 1
ocupado() {
  [ -d .trava_unity ] && return 0
  [ -n "$(tasklist | grep -i '^Unity.exe')" ] && return 0
  n=$(powershell -NoProfile -Command "(Get-CimInstance Win32_Process | Where-Object { \$_.Name -eq 'bash.exe' -and (\$_.CommandLine -match 'peso_play.sh|play12_com_peso|depois_do_banco|vaga_clipes|corrida_depois|jbw2_tudo|jbs_tudo') -and \$_.CommandLine -notmatch 'banco_e_andar_depois' } | Measure-Object).Count")
  [ "${n//[^0-9]/}" != "0" ]
}
libera() { for i in 1 2 3 4 5 6 7 8; do
  powershell -NoProfile -Command "Get-CimInstance Win32_Process | Where-Object { (\$_.Name -eq 'dotnet.exe' -and \$_.CommandLine -match 'VBCSCompiler') -or \$_.Name -eq 'Unity.ILPP.Runner.exe' -or (\$_.Name -eq 'Unity.exe' -and \$_.CommandLine -match 'AssetImportWorker') } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1
  L=$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)"); L=${L//[^0-9]/}; [ "$L" -ge 20 ] && return 0; sleep 20; done; return 1; }
sleep 120
while ocupado; do [ -e .PARAR_MEMORIA ] && { echo PARAR_MEMORIA; exit 0; }; sleep 15; done
libera || { echo "menos de 20 GB — paro"; exit 0; }
cd "$W"; bash sentar/vaga_clipes.sh sentarh10 > medidas/sentarh10_saida.txt 2>&1; echo "BANCO saida=$? $(date +%H:%M)"
grep -a "sentarh10" medidas/sentar.log | tail -n 30 | cut -c1-230
python -I -X utf8 - medidas/reg_sentarh10_banco.csv <<'EOF'
import csv,sys,statistics as st
try: r=list(csv.DictReader(open(sys.argv[1],encoding='utf-8',errors='replace'),delimiter=';'))
except Exception as e: print('sem registro', e); sys.exit()
por={}
for x in r:
    if 'sentado' not in x['clipe'] or not x['pe_malha_y']: continue
    por.setdefault(x['nome'],[]).append(((float(x['pe_malha_y'])-float(x['raiz_y']))*1000, x['coxaE_graus']))
for n,v in por.items():
    a=sorted(p for p,_ in v); print(f"{n}: {len(a)} quadros sentado | malha do pé acima do chão (raiz): mín {a[0]:.1f} mediana {st.median(a):.1f} máx {a[-1]:.1f} mm | coxa {v[-1][1]}")
print('clipes no registro:', sorted(set(x['clipe'] for x in r)))
EOF
cd "$T"; while ocupado; do sleep 10; done; libera || { echo "menos de 20 GB — sem censo do andar"; exit 0; }
cd "$W"; bash jbs_tudo.sh > medidas/jbs2_saida.txt 2>&1; echo "CENSO ANDAR saida=$? $(date +%H:%M)"
grep -a "\[jbs\]" medidas/jb.log | tail -n 30 | cut -c1-300
git -C "D:/Pipa Verse/Pipa-Verse" status --short PipaVerse-Unity63/ProjectSettings | head -3
