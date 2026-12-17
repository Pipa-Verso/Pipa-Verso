# -*- coding: utf-8 -*-
"""P07 (25/11): pele do braço esquerdo dentro do tronco no clipe PURO de empinar (o que se vê longe e nos 0,25 s em que a pose
calculada entra: EmpinarComoJogador.cs:188). pipa_parado.anim e puxar_linha.anim têm o MESMO braço (curvas idênticas; também iguais
às do idle): "Left Arm Down-Up" ≈ −0,49 → ombro esq. abd 16–17° medido no Play → pele v1705/v1719 até 11,6 mm dentro do tronco.
A simulação no .obj (pele_abrir_obj.py) zera com +4°; aqui +5° (margem), só no músculo "Left Arm Down-Up" desses 2 clipes, em
todas as chaves (deslocamento constante; tangentes ficam). Limite do músculo no Humanoid padrão: −60°…+100° (valor −1…+1), então
no lado negativo +5° = +5/60 no valor. Fica dentro da Biomecanica (abd 21–22°). Não mexe no idle (não é pedido do P07).
Reversível: python aplicar8b.py --desfazer (volta a cópia de antes/). SÓ com a trava, fora do Play; depois reimportar os .anim."""
import os, sys, re, shutil, datetime, glob
D = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/"
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv; GRAUS = next((float(a.split("=")[1]) for a in sys.argv if a.startswith("--graus=")), 5.0)
if not DESF and "NOMES_8B" not in os.environ and os.path.exists(os.path.join(AQ, "NAO_APLICAR_8B")): print("aplicar8b SUSPENSO pelo coordenador (25/11 02:5x): nada gravado"); sys.exit(0)
for nome in os.environ.get("NOMES_8B", "pipa_parado,puxar_linha").split(","):
    f = D + nome + ".anim"
    if DESF:
        cs = sorted(glob.glob(os.path.join(A, f"{nome}_antes_aplicar8b_*.anim")))
        if not cs: print(f"{nome}: sem cópia de antes: nada feito"); continue
        if not SECO: shutil.copy2(cs[-1], f)
        print(("[seco] " if SECO else "") + f"{nome}: devolvido de {os.path.basename(cs[-1])}"); continue
    t = open(f, encoding="utf-8", newline="").read()
    blocos = t.split("  - serializedVersion: 2\n    curve:")
    n = 0; antesV = depoisV = None
    for k, b in enumerate(blocos):
        if not re.search(r"\n    attribute: Left Arm Down-Up\r?\n", b): continue
        if "path: \n" not in b.replace("\r", "") and "path: \r\n" not in b: pass
        def novo(m):
            v = float(m.group(2)); g = v * 60.0 if v < 0 else v * 100.0; g += GRAUS
            nv = g / 60.0 if g < 0 else g / 100.0; return f"{m.group(1)}{nv:.7g}"
        vals = [float(x) for x in re.findall(r"\n        value: (\S+)", b)]
        cab, corpo = b.split("m_Curve:", 1)[0], b.split("m_Curve:", 1)[1]
        curva, resto = corpo.split("m_PreInfinity", 1)
        curva2 = re.sub(r"(\n        value: )(\S+)", novo, curva)
        blocos[k] = cab + "m_Curve:" + curva2 + "m_PreInfinity" + resto; n += 1
        antesV = vals; depoisV = [float(x) for x in re.findall(r"\n        value: (\S+)", curva2)]
    if n == 0: print(f"{nome}: músculo não achado: NADA GRAVADO"); sys.exit(1)
    t2 = "  - serializedVersion: 2\n    curve:".join(blocos)
    if not SECO:
        os.makedirs(A, exist_ok=True); shutil.copy2(f, os.path.join(A, f"{nome}_antes_aplicar8b_{C}.anim"))
        open(f, "w", encoding="utf-8", newline="").write(t2)
    print(("[seco] " if SECO else "") + f"{nome}: {n} curva(s) Left Arm Down-Up {['%.3f' % x for x in antesV]} -> {['%.3f' % x for x in depoisV]} (+{GRAUS:.0f}°)")
