# -*- coding: utf-8 -*-
"""P07 (25/11): pele do braço dentro do tronco na ENTRADA da puxada. Causa (medida): Rival.cs:325 toca o clipe "puxar_linha" do
Animator enquanto a criança puxa a pipa do fio; longe/fora da tela (EmpinarComoJogador.Perto() falso) e nos 0,25 s em que a pose
calculada cresce por cima dele (EmpinarComoJogador.cs:188, ENTRADA) o que se vê é esse clipe: ombro esquerdo abd 16–17°,
flex −20°, cotovelo 41–43° → pele do braço (v1705/v1719, LeftArmTwist1 0,69–0,75) 8–11,6 mm dentro do tronco (voltas GLOBAIS
no .obj gravado: +0,96…+1,01). A simulação no .obj (pele_abrir_obj.py) zera com o braço +4° mais aberto; o clipe "pipa_parado"
(o mesmo debaixo de quem empina: abd 27–28°, +11°) deu 0 em 232 quadros de base, entradas incluídas.
Correção: puxando do fio, o clipe por baixo é "pipa_parado" (a pose por cima já é a de EMPINAR com as puxadas desde 24/11).
Reversível: python aplicar8.py --desfazer. SÓ com a trava, fora do Play. Cópia datada em antes/."""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs"; AQ = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M"); SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
V = 'if (!model.Ocupado && model.Animacao != "puxar_linha") model.Tocar("puxar_linha");   // 24/11: o clipe de puxar (o de recolher punha a manga dentro do tronco)'
N = 'if (!model.Ocupado && model.Animacao != "pipa_parado") model.Tocar("pipa_parado");   // 25/11 (P07): o clipe de empinar por baixo; o "puxar_linha" (braço esq. abd 16°) punha a pele do braço 11 mm dentro do tronco na entrada da pose'
raw = open(S, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig")
de, para = (N, V) if DESF else (V, N)
if t.count(de) != 1: print("NADA GRAVADO: âncora", t.count(de)); sys.exit(1)
t = t.replace(de, para)
if not SECO:
    os.makedirs(A, exist_ok=True); shutil.copy2(S, os.path.join(A, f"Rival_antes_{'desfazer8' if DESF else 'aplicar8'}_{C}.cs"))
    open(S, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
print(("[seco] " if SECO else "") + ("desfeito" if DESF else "aplicado"))
