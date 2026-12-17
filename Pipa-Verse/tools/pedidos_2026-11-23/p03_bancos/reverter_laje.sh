#!/bin/bash
# P03 (25/11/2026): desfaz o conserto da laje do pavilhão. Devolve as malhas da cópia de antes ($1, padrão antes/frestas_laje_2026-11-25)
# e confere o md5 de cada arquivo com o md5_antes.txt. Rodar com o editor FECHADO (ou parado: depois Assets › Refresh).
AQ="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p03_bancos"; U="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
A="${1:-$AQ/antes/frestas_laje_2026-11-25}"
[ -f "$A/md5_antes.txt" ] || { echo "sem cópia de antes em $A"; exit 1; }
cp -p "$A"/Preenchimento_frestas_t18.asset* "$U/Environment/Shops/Shared/MalhasCortadas/"
cp -p "$A"/873dc4b21f01d4446b9d96d82b70fcb0_4300000.asset* "$U/Otimizado/ColisaoO12A/"
cp -p "$A"/afa7614b0f8153746be30a22b90080fb_4300000_col.asset* "$U/Gerado/ColisorSo/"
cp -p "$A"/PisosCelula/* "$U/Gerado/PisosCelula/"
ruins=0
while read -r h f; do f="${f#./}"
  case "$f" in
    PisosCelula/*) d="$U/Gerado/PisosCelula/${f#PisosCelula/}";;
    Preenchimento_frestas_t18*) d="$U/Environment/Shops/Shared/MalhasCortadas/$f";;
    873dc4b21f01d4446b9d96d82b70fcb0*) d="$U/Otimizado/ColisaoO12A/$f";;
    afa7614b0f8153746be30a22b90080fb*) d="$U/Gerado/ColisorSo/$f";;
    *) continue;;
  esac
  [ "$(md5sum "$d" | cut -d' ' -f1)" = "$h" ] || { echo "md5 diferente: $d"; ruins=$((ruins+1)); }
done < "$A/md5_antes.txt"
echo "$(date '+%d/%m %T') revertido de $A: $(wc -l < "$A/md5_antes.txt") arquivos, $ruins com md5 diferente"
[ $ruins -eq 0 ]
