# 08/12: Play até a Praça do Vento, esperando a cidade carregar (o quarto às vezes não sai na 1ª)
cd "D:/Pipa Verse/Pipa-Verse/tools"
timeout 120 bash rs.sh entrar_play.cs 60 >/dev/null 2>&1; sleep 40
for i in 1 2 3 4 5 6 8 9; do r=$(timeout 90 bash rs.sh db_entrar_cidade.cs 60 2>&1 | grep -ao '"result":"[^"]*'); echo "$r" | grep -q "jogo=True" && break; sleep 20; done; echo "$r"
timeout 90 bash rs.sh npcs_continuar_0712.cs 60 >/dev/null 2>&1; sleep 40
for t in 1 2 3; do timeout 90 bash rs.sh t06_sair_quarto.cs 60 >/dev/null 2>&1; ok=0; for i in $(seq 1 8); do sleep 15; r=$(timeout 60 bash rs.sh tmp_onde.cs 40 2>&1 | grep -ao '"result":"[^"]*'); echo "$r" | grep -q "chão na praça (" && { ok=1; break; }; done; [ $ok = 1 ] && break; done
echo "$r" | grep -o "cenas [0-9]*\|chão na praça.*"
for i in 1 2; do timeout 90 bash rs.sh db_modo_livre.cs 60 2>&1 | grep -ao '"result":"[^"]*'; sleep 8; done
timeout 90 bash rs.sh npcs_praca_0712.cs 60 2>&1 | grep -ao '"result":"[^"]*'; sleep 25
timeout 60 bash rs.sh tmp_onde.cs 40 2>&1 | grep -ao '"result":"jogador ([^)]*)'
