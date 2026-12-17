#!/bin/bash
# t30foto.sh "nome;px;py;pz;tx;ty;tz|..." [pasta]
cd "D:/Pipa Verse/Pipa-Verse/tools"
P="${2:-D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/fotos}"; mkdir -p "$P"
sed "s#@ARG@#$P|$1#" ue/rs/t30_foto.cs > ue/rs/t30_foto_tmp.cs
timeout 300 bash rs.sh t30_foto_tmp.cs 280 2>&1 | grep -o '"result":"[^"]*"\|error[^,]*' | head -3
