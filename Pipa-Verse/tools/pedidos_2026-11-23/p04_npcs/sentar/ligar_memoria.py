# 26/11/2026 (P04 SENTAR): regras de memória do coordenador (05:45) no vaga_clipes.sh — VBCSCompiler ocioso encerrado antes de abrir o editor;
# AssetImportWorker encerrados depois da compilação e antes do play_on; >= 20 GB livres conferidos logo antes do Play (senão não entra).
import io

f = "sentar/vaga_clipes.sh"
s = io.open(f, encoding="utf-8", newline="").read()
a = 'abrir || exit 6\n'
b = ('taskkill //F //IM VBCSCompiler.exe >/dev/null 2>&1; log "VBCSCompiler encerrado (se havia)"\n'
     'abrir || exit 6\n')
if b not in s:
    k = a if s.count(a) == 1 else a.replace("\n", "\r\n")
    assert s.count(k) == 1, s.count(k)
    s = s.replace(k, b)
a = 'T0=$SECONDS; bash rodada9.sh "$TAG"; rc=$?;'
b = ('powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \\"Name=\'Unity.exe\'\\" | Where-Object { \\$_.CommandLine -match \'AssetImportWorker\' } | ForEach-Object { Stop-Process -Id \\$_.ProcessId -Force }" >/dev/null 2>&1; sleep 3\n'
     'LV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d \'\\r\' | tr \',\' \'.\'); log "AssetImportWorker encerrados; livre $LV GB antes do Play"\n'
     '[ "$(awk -v l="$LV" \'BEGIN{print (l >= 20) ? 1 : 0}\')" = 1 ] || { log "livre $LV GB < 20 — NÃO entro em Play"; exit 8; }\n'
     + a)
if 'AssetImportWorker encerrados' not in s:
    assert s.count(a) == 1, s.count(a)
    s = s.replace(a, b)
io.open(f, "w", encoding="utf-8", newline="").write(s)
print("memória ligada na vaga")
