#!/bin/bash
# 20/10/2026: aplica as cutscenes de introdução provisórias (vídeos do Flow) — pega a trava, confere fora do Play,
# copia vídeos + scripts, Refresh, espera compilar, confere error CS, solta a trava. Desfaz se quebrar.
T="D:/Pipa Verse/Pipa-Verse/tools"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
V="D:/Pipa Verse/Cut Scene"
I="$T/historia/cutscene/intro"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T"
until mkdir "$T/.trava_unity" 2>/dev/null; do sleep 20; done
echo "cutscenes de introdução (sessão das cutscenes)" > "$T/.trava_unity/dono.txt"
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; }
r=$(bash rs.sh so_play.cs 50); echo "antes: $r"
if [[ "$r" != *"play=False compilando=False"* ]]; then echo "Unity ocupado/em Play: nada copiado"; soltar; exit 1; fi
for f in JogoPrologo.cs JogoCapitulo2.cs JogoCapitulo2Desafio.cs; do
  cmp -s "$I/antes/$f" "$A/Scripts/$f" || { echo "OUTRO AGENTE MUDOU $f depois da minha cópia: nada copiado"; soltar; exit 3; }
done
linhas=$(wc -l < "$LOG")
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "entrou em Play: nada copiado"; soltar; exit 1; }
cp "$V/Take 1 A Vila e o vento.mp4"    "$A/Resources/Cutscenes/Intro_P3_1.mp4"
cp "$V/Take 2 O Digo esperando.mp4"    "$A/Resources/Cutscenes/Intro_P3_2.mp4"
cp "$V/Take 1 Manhã na Vila.mp4"       "$A/Resources/Cutscenes/Intro_21a_1.mp4"
cp "$V/Take 2 As varetas da Bia.mp4"   "$A/Resources/Cutscenes/Intro_21a_2.mp4"
cp "$V/Take 1 A Bia na rua.mp4"        "$A/Resources/Cutscenes/Intro_21b_1.mp4"
cp "$V/Take 2 Barulho no quintal.mp4"  "$A/Resources/Cutscenes/Intro_21b_2.mp4"
cp "$V/Take 1 A turma descendo.mp4"    "$A/Resources/Cutscenes/Intro_25_1.mp4"
cp "$V/Take 2 A pipa nova.mp4"         "$A/Resources/Cutscenes/Intro_25_2.mp4"
cp "$I/Scripts/JogoCutscenesIntro.cs" "$I/Scripts/JogoPrologo.cs" "$I/Scripts/JogoCapitulo2.cs" "$I/Scripts/JogoCapitulo2Desafio.cs" "$A/Scripts/"
echo "conferir: $(bash rs.sh cut_intro_conferir.cs 280)"
for i in $(seq 1 40); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 6; done
echo "depois: $r"
sleep 5; for i in $(seq 1 40); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 6; done
c=$(bash rs.sh cut_intro_compilou.cs 50); echo "compilação: $c"
erros=$(tail -n +"$linhas" "$LOG" | grep "error CS" | sort -u)
if [[ "$c" != *"falhou=False"* ]]; then
  echo "ERROS DE COMPILAÇÃO — desfazendo:"; echo "$erros"
  cp "$I/antes/JogoPrologo.cs" "$I/antes/JogoCapitulo2.cs" "$I/antes/JogoCapitulo2Desafio.cs" "$A/Scripts/"
  rm -f "$A/Scripts/JogoCutscenesIntro.cs" "$A/Scripts/JogoCutscenesIntro.cs.meta"
  bash rs.sh estado.cs 120 >/dev/null
  for i in $(seq 1 40); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 6; done
  echo "desfeito: $r"; soltar; exit 2
fi
echo "compilou sem erro (erros intermediários do log, se houver, eram de antes do arquivo novo entrar)"
soltar; echo "trava solta"
