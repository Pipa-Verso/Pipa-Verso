#!/bin/bash
# 11/11/2026 (agente 3-perseguicao) — instala a perseguição da pipa e dos cães numa pegada só da trava. Rodar SÓ com ordem do coordenador:
#   bash "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/instalar.sh"
# Condicional: trava livre (senão sai sem fazer nada) → pega e solta no fim (trap); Unity com play=False e compilando=False.
# Só arquivos NOVOS (nenhum arquivo existente do Assets é alterado): Scripts/Perseguicao/*.cs (6) + Resources/perseguicao_pipa.json.
# Espera compilar e confere "error CS" no Editor.log; se quebrou, apaga o que copiou e espera recompilar (desfaz sozinho).
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; R="$T/perseguicao"; U="$R/unity"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
TRAVA="$T/.trava_unity"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
CS="AjustesPerseguicao.cs JogoPerseguicao.cs CorredorPipa.cs CaoAtras.cs PerseguicaoPipas.cs CaesAtrasDoJogador.cs"
if ! mkdir "$TRAVA" 2>/dev/null; then echo "TRAVA OCUPADA ($(cat "$TRAVA/dono.txt" 2>/dev/null)) — nada feito"; exit 1; fi
echo "3-perseguicao: instalar (6 .cs novos + perseguicao_pipa.json) $(date '+%F %T')" > "$TRAVA/dono.txt"
soltar() { rm -f "$TRAVA/dono.txt"; rmdir "$TRAVA" 2>/dev/null; }
trap soltar EXIT
cd "$T" || exit 1
E=$(bash rs.sh so_play.cs 50); echo "$E" | grep -q "play=False compilando=False" || { echo "Unity em Play/compilando ($E) — nada copiado"; exit 2; }
# ninguém criou arquivos com os mesmos nomes nem outra classe com os mesmos nomes
for f in $CS; do
  if [ -f "$A/Scripts/Perseguicao/$f" ] && ! cmp -s "$A/Scripts/Perseguicao/$f" "$U/Scripts/Perseguicao/$f"; then echo "JÁ EXISTE diferente no Assets: Scripts/Perseguicao/$f — fazer merge, nada copiado"; exit 3; fi
done
for c in "class AjustesPerseguicao" "class CorredorPipa" "class CaoAtras" "class PerseguicaoPipas" "class CaesAtrasDoJogador" "PipaDoJogador =>" "MundoLivrePerseguicao"; do
  if grep -rl --include=*.cs "$c" "$A/Scripts" | grep -v "/Perseguicao/" | grep -q .; then echo "outro arquivo do Assets já tem '$c' — conflito, nada copiado"; exit 4; fi
done
# os arquivos do Jogo que o parcial usa ainda têm os campos (pipa, jogador, hud, gps, missao, pedalar, skate, tela, emPrologo, estado, dialogo, pipaCaida, AplicarPipaEquipada)
grep -q "bool pipaCaida" "$A/Scripts/JogoEquipamento.cs" && grep -q "void AplicarPipaEquipada" "$A/Scripts/JogoEquipamento.cs" && grep -q "bool emPrologo" "$A/Scripts/JogoPrologo.cs" \
  && grep -q "kiteMesh" "$A/Scripts/Pipa.cs" && grep -q "praca_" "$A/Scripts/Demo/Missao.cs" && grep -q "string estadoAtual" "$A/Scripts/Animais/AnimaisCidade.cs" \
  || { echo "algum campo usado pela perseguição mudou de nome (JogoEquipamento/JogoPrologo/Pipa/Missao/AnimaisCidade) — compilar de novo com compilar.py; nada copiado"; exit 5; }
N0=$(wc -l < "$LOG")
mkdir -p "$A/Scripts/Perseguicao"
for f in $CS; do cp "$U/Scripts/Perseguicao/$f" "$A/Scripts/Perseguicao/$f"; done
cp "$U/Resources/perseguicao_pipa.json" "$A/Resources/perseguicao_pipa.json"
echo "copiado: $CS + Resources/perseguicao_pipa.json"
bash rs.sh refresh.cs 120 >/dev/null 2>&1 || true
for i in $(seq 1 75); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && [ $i -gt 2 ] && break; sleep 4; done
ERR=$(tail -n +"$N0" "$LOG" | grep "error CS" | sort -u)
if [ -n "$ERR" ]; then
  echo "ERRO DE COMPILAÇÃO — desfazendo:"; echo "$ERR" | head -20
  rm -f "$A/Scripts/Perseguicao/"*.cs "$A/Scripts/Perseguicao/"*.cs.meta "$A/Resources/perseguicao_pipa.json" "$A/Resources/perseguicao_pipa.json.meta"
  rmdir "$A/Scripts/Perseguicao" 2>/dev/null; rm -f "$A/Scripts/Perseguicao.meta"
  bash rs.sh refresh.cs 120 >/dev/null 2>&1 || true
  for i in $(seq 1 75); do r=$(bash rs.sh estado.cs 50 2>&1); [[ "$r" == *"compilando=False"* ]] && [ $i -gt 2 ] && break; sleep 4; done
  exit 6
fi
mkdir -p "$R/instalado/Scripts/Perseguicao" "$R/instalado/Resources"
cp "$A/Scripts/Perseguicao/"*.cs "$R/instalado/Scripts/Perseguicao/"; cp "$A/Resources/perseguicao_pipa.json" "$R/instalado/Resources/"
echo "compilou: 0 error CS — instalado. Teste em Play (com a trava, save copiado): bash rs.sh teste_perseguicao_play.cs 60 ; depois cat tools/perseguicao/teste_play.txt"
