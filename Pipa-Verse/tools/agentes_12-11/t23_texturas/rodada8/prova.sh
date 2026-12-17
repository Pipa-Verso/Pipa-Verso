#!/bin/bash
# t23 rodada8 (avaliador Fase H; Lugar() com RaycastAll — a telha não é chão — e de frente para a bancada) — prova do metal FOSCO da Oficina_Quintal_G125 (tesoura: metal_compr.mat) com o jogador NO CHÃO da
# oficina, câmera em 1ª pessoa e visada medida. Play JÁ aberto com a cidade. Nada a aplicar.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
PYTHONIOENCODING=utf-8 python agentes_12-11/t23_texturas/rodada8/gerar_prova8.py || exit 1
PYTHONIOENCODING=utf-8 python agentes_12-11/nevoa_altura/compilar.py "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t23_prova8.cs" || { echo "ABORTADO: t23_prova8.cs não compila (csc fora do Unity)"; exit 1; }
r=$(bash rs.sh t23_prova8.cs 60); res "$r"
[[ "$r" == *"ABORTADO"* ]] && exit 1
for i in $(seq 1 24); do sleep 10; grep -q "FIM\|ABORTADO" agentes_12-11/t23_texturas/prova8.txt 2>/dev/null && break; done
cat agentes_12-11/t23_texturas/prova8.txt
bash rs.sh terceira_pessoa.cs 50 > /dev/null 2>&1   # devolve a câmera em 3ª pessoa (a prova usa a 1ª)
echo "== conferência: fotos com a peça VISTA"; grep -c "VISTA OK" agentes_12-11/t23_texturas/prova8.txt; grep "TAPADA\|sem lugar" agentes_12-11/t23_texturas/prova8.txt
