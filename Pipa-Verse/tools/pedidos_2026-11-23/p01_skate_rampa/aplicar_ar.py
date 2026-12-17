# P01 23/11/2026 (7ª parte, medida no Play):
#  - saindo do bowl com o ollie no lábio o shape era posto RETO na hora, ainda abaixo da borda do deck: entrava 91 mm na quina.
#    Agora sai com o shape no ângulo do lábio e, no ar (fora do ollie/manobra), o shape vai nivelando em ~0,3 s.
#  - batendo de frente numa escada/parede ("parede" do SubidaDegrau), o assentar no chão do fim do passo (aplicar_contato) levantava
#    o skate para o degrau e o nose entrava no espelho (103 mm). Com parede neste quadro não assenta no destino.
# Ensaio: python aplicar_ar.py <pasta_com_Skate> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Skate.cs")
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_ar.cs"))
trocas = [
 ("                if (parede) BaterParede(nParede, dt);",
  "                if (parede) BaterParede(nParede, dt);\n                paredeQuadro = parede;                                                       // P01: com parede não assenta no destino"),
 ("                if (extra <= 0f && extraAnt <= 0f && board.NoChao(alvo",
  "                if (extra <= 0f && extraAnt <= 0f && !paredeQuadro && board.NoChao(alvo"),
 ("            else { tRemada = -1f; float vy0 = vy; vy -= g * dt; tAr += dt; vyMedia = 0.5f * (vy0 + vy); }   // trapézio",
  "            else\n            {\n                tRemada = -1f; float vy0 = vy; vy -= g * dt; tAr += dt; vyMedia = 0.5f * (vy0 + vy);   // trapézio\n"
  "                // P01 23/11: no ar fora do ollie/manobra (saiu de uma borda, do lábio da rampa) o shape vai nivelando em ~0,3 s\n"
  "                if (anim != Anim.Pop && anim != Anim.Ar) { rotSolo = Quaternion.Slerp(rotSolo, Tri.Rot(yaw), Mathf.Clamp01(dt / 0.3f)); normalSolo = rotSolo * Vector3.up; }\n"
  "            }"),
 ("        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f, RAMPA_POP = 1.5f;",
  "        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f, RAMPA_POP = 1.5f;\n        bool paredeQuadro;   // P01 23/11: o SubidaDegrau achou parede (degrau alto/escada) neste quadro"),
]
for velho, novo in trocas:
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
    n = t.count(velho)
    if n != 1: sys.exit(f"ERRO: trecho aparece {n}x: {velho[:90]!r}")
    t = t.replace(velho, novo)
# paredeQuadro zera a cada quadro (antes do bloco do degrau)
velho = "            float extra = 0f;\r\n"
if t.count(velho) != 1: sys.exit("ERRO: 'float extra = 0f;' aparece %dx" % t.count(velho))
t = t.replace(velho, "            float extra = 0f; paredeQuadro = false;\r\n")
open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Skate.cs (ar)")
