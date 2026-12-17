#!/bin/bash
# 11/11/2026 (agente 1B-pipas-remover): instala a pipa QUADRADA de 3 varetas no Unity e apaga a raia hexagonal.
# SÓ RODAR DEPOIS que o Eduardo APROVAR a quadrada (cenarios/pipa_realista/Pipa_Quadrada_PARA_APROVAR_2026-11-11.blend) e os
# exports existirem (bash bl.sh exportar_quadrada.py → cenarios/pipa_realista/export_quadrada). Condicional: trava livre e
# play=False; pega e solta a trava; confere 0 error CS novo; se quebrar, devolve os .cs "antes2" e recompila.
# Uso (da pasta tools):  bash pipas_3varetas/1B/instalar2.sh
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 9
B=pipas_3varetas/1B; A=../PipaVerse-Unity63/Assets/PipaVerse; S=$A/Scripts; R=$A/Resources/PipaRealista
EXP=../cenarios/pipa_realista/export_quadrada
[ -f $B/unity2/Resources/PipasModelos/catalogo.json ] || { echo "FALTA rodar depois_da_aprovacao.sh"; exit 5; }
[ -f $B/APROVADO_QUADRADA.txt ] || { echo "FALTA APROVAÇÃO: crie $B/APROVADO_QUADRADA.txt com a frase do Eduardo"; exit 4; }
for g in fina_LOD0 fina_LOD1 fina_LOD2 fina_Montagem grossa_LOD0 grossa_LOD1 grossa_LOD2 grossa_Montagem Rasgada; do
  f=$EXP/Pipa_quadrada_$g.glb; [ "$g" = Rasgada ] && f=$EXP/Pipa_quadrada_Rasgada.glb
  [ -f "$f" ] || { echo "FALTA EXPORT $f (rodar exportar_quadrada.py no Blender)"; exit 5; }
done
mkdir .trava_unity 2>/dev/null || { echo "TRAVA OCUPADA: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 2; }
echo "1B-pipas-remover (instalar2 quadrada) $(date '+%F %T')" > .trava_unity/dono.txt
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; }
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "EM PLAY/COMPILANDO"; soltar; exit 1; }
for f in $(cd $B/unity2/Scripts && find . -name "*.cs"); do
  cmp -s "$B/antes2/$f" "$S/$f" || { echo "MUDOU $f desde a cópia antes2 (merge antes)"; soltar; exit 3; }
done
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(grep -c "error CS" "$L")
# 1) assets novos (glb + texturas) e materiais
cp $EXP/Pipa_quadrada_*.glb $R/
cp $B/unity2/Resources/PipaRealista/tex/*.png $R/tex/
cp $B/unity2/Resources/PipaRealista/Impermeavel/tex/*.png $R/Impermeavel/tex/
bash rs.sh p3v_quadrada_import.cs 600 | grep -o '"result":"[^"]*"'
# 1b) as 16 quadradas das referências corrigidas + as 8 personalizadas com rabiola nova (1C, 11/11) (glb LOD0-2 + texturas + catálogo de 44) → importador das pipas-modelo
U=../cenarios/pipa_realista/modelos_ref/unity
for n in Raia_estrela_laranja Raia_raios_rosa Raia_faixas_azul Raia_chevron Raia_cruz_azul Raia_estrela_roxa Plastico_rosa_preto Plastico_azul Plastico_amarelo_preto Plastico_verde_preto Plastico_rosa Plastico_amarelo Plastico_laranja Plastico_preto_laranja Plastico_azul_escuro Plastico_azul_laranja Andorinha Andorinha_arco_iris Cobra Libelula Passaro Patang Peixe_delta Sereia; do
  for k in 0 1 2; do cp "$U/glb/${n}_LOD$k.glb" $A/PipasModelos/FonteGlb/; done
  cp "$U/tex/${n}_cor.png" "$U/tex/${n}_normal.png" $A/PipasModelos/tex/
done
cp $B/unity2/Resources/PipasModelos/catalogo.json $A/Resources/PipasModelos/catalogo.json
sed "s#@ARG@#fazer#g" ue/rs/importar_pipas_modelos.cs > ue/rs/p3v_importar_modelos.cs
bash rs.sh p3v_importar_modelos.cs 900 | grep -o '"result":"[^"]*"' | cut -c1-600
# 2) código
for f in $(cd $B/unity2/Scripts && find . -name "*.cs"); do cp "$B/unity2/Scripts/$f" "$S/$f"; done
echo "código copiado"
sleep 5
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 120); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done
n=$(grep -c "error CS" "$L"); echo "error CS novos: $((n-n0))"
if [ $n -gt $n0 ]; then
  grep "error CS" "$L" | tail -8
  for f in $(cd $B/antes2 && find . -name "*.cs"); do cp "$B/antes2/$f" "$S/$f"; done
  for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 120); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done
  echo "QUEBROU: .cs devolvidos (antes2). Assets novos ficaram (não atrapalham)."; soltar; exit 6
fi
# 3) apaga a raia hexagonal e a rasgada antiga (cópia em apagados2)
while read -r l; do [ -z "$l" ] && continue; mkdir -p "$B/apagados2/$(dirname "$l")"; cp "$A/$l" "$B/apagados2/$l"; cp "$A/$l.meta" "$B/apagados2/$l.meta"; done < $B/apagar2_lista.txt
bash rs.sh p3v_apagar2.cs 300 | grep -o '"result":"[^"]*"'
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 120); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done
n2=$(grep -c "error CS" "$L"); echo "error CS novos depois de apagar: $((n2-n0))"
grep -c "\[PipaRealista\] falta" "$L" | xargs echo "avisos [PipaRealista] falta no log (total):"
soltar
echo "PRONTO. Prova: bash rs.sh p3v_fotos.cs 160 (fotos em pipas_3varetas/1B/fotos)."
