# lista dos arquivos de Assets/PipaVerse mudados desde a última build completa (1.1.19, 92f8260cc) + cópia de trabalho; só os que existem
cd "D:/Pipa Verse/Pipa-Verse"
{ git diff --name-only 92f8260cc HEAD -- PipaVerse-Unity63/Assets/PipaVerse; git diff --name-only HEAD -- PipaVerse-Unity63/Assets/PipaVerse; git ls-files --others --exclude-standard PipaVerse-Unity63/Assets/PipaVerse; } \
 | grep -v '\.meta$' | grep -v '/Gerado/' | sort -u | while read -r f; do [ -f "$f" ] && echo "${f#PipaVerse-Unity63/Assets/PipaVerse/}"; done > tools/pedidos_2026-12-12/compilar/lista_md5_1212.txt
wc -l < tools/pedidos_2026-12-12/compilar/lista_md5_1212.txt
