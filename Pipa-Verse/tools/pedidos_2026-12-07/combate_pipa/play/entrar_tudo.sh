cd "D:/Pipa Verse/Pipa-Verse/tools"; P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play"
bash rs.sh sem_gravar_conf.cs 60 | grep -o '"result":"[^"]*"'; bash rs.sh play_on.cs 120 | grep -o '"result":"[^"]*"\|timed out'
for i in $(seq 1 40); do r=$(bash rs.sh sem_gravar_conf.cs 30 2>&1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "$r"
bash rs.sh "$P/entrar.cs" 120 | grep -o '"result":"[^"]*"'; sleep 15; bash rs.sh t06_sair_quarto.cs 60 | grep -o '"result":"[^"]*"'
for i in $(seq 1 30); do r=$(bash rs.sh "$P/estado.cs" 40 2>&1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "jogador=(-80" || break; sleep 8; done; echo "$r"
bash rs.sh "$P/entrar.cs" 120 | grep -o '"result":"[^"]*"'; sleep 10; bash rs.sh db_modo_livre.cs 60 | grep -o '"result":"[^"]*"'
bash rs.sh "$P/t06_prep.cs" 120 | grep -o '"result":"[^"]*"'
for i in $(seq 1 20); do r=$(bash rs.sh "$P/criancas.cs" 40 2>&1 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "perto(<150m)=[1-9]" && break; sleep 8; done; echo "$r"; echo PRONTO
