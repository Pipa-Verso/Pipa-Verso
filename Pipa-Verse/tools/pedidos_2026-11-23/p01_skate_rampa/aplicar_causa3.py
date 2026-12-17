# P01 24/11/2026 20:3x — 3ª passada da causa (medida no bloco 0 da final8):
#  - funbox embalado (W+Shift, 9,9 m/s): num quadro de 1 m o skate cruzou o pé da rampa e ficou 8 cm baixo (shape 143 mm, rodas
#    158 mm dentro). O alvo estava certo (chão do fim do passo), mas o CharacterController, com um passo grande para cima contra a
#    rampa de 18°, não sobe tudo (a cápsula esbarra na rampa). Agora, depois do cc.Move, se o corpo ficou ABAIXO do plano do chão do
#    destino (no x/z em que o CC parou), sobe o que faltou (só sobe, até 30 cm). Paredes e degraus continuam com a regra própria.
# Ensaio: python aplicar_causa3.py <pasta_com_Skate> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Skate.cs")
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_causa3.cs"))
trocas = [
 ("                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; }",
  "                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; planoDestino = true; planoP = pD; planoN = nD; }"),
 ("            float extra = 0f; paredeQuadro = false;",
  "            float extra = 0f; paredeQuadro = false; planoDestino = false;"),
 ("            var flags = cc.Move(desl); flagsAnt = flags; extraAnt = extra; tContato += dt;",
  "            var flags = cc.Move(desl); flagsAnt = flags; extraAnt = extra; tContato += dt;\n"
  "            // P01 24/11 (3ª passada): o CC não sobe tudo num passo grande contra a rampa — o corpo não fica abaixo do chão do destino\n"
  "            if (planoDestino && planoN.y > 0.2f)\n"
  "            {\n"
  "                var X = transform.position; var Q = X - planoN * board.AlturaShape;\n"
  "                float yQ = planoP.y - (planoN.x * (Q.x - planoP.x) + planoN.z * (Q.z - planoP.z)) / planoN.y;\n"
  "                float falta = (yQ + planoN.y * board.AlturaShape) - X.y;\n"
  "                if (falta > 0.002f && falta < 0.3f) MoverJogador(X + Vector3.up * falta);\n"
  "            }"),
 ("        bool paredeQuadro;",
  "        bool paredeQuadro; bool planoDestino; Vector3 planoP, planoN = Vector3.up;   // P01: plano do chão do fim do passo (3ª passada)"),
]
for velho, novo in trocas:
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
    n = t.count(velho)
    if n != 1: sys.exit(f"ERRO: trecho aparece {n}x: {velho[:90]!r}")
    t = t.replace(velho, novo)
open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Skate.cs (causa3)")
