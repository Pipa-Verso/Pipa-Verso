# T32 rodada 5 (23/11): no ar reto acima do lábio (vert) o corpo/veículo vai endireitando para a vertical conforme sobe
# (no alto fica em pé, como num air de verdade) e volta ao ângulo do lábio ao descer — antes o corpo ficava deitado na
# inclinação do lábio e, na meia-volta da bike, parecia de cabeça para baixo. Edições pontuais; cópia datada antes.
import shutil, sys, datetime
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"; T = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t32_rampa/"
h = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
def troca(txt, a, b, nome):
    n = txt.count(a)
    if n != 1: sys.exit(f"ÂNCORA {nome}: {n}")
    return txt.replace(a, b)
for n in ("Skate.cs", "Pedalar.cs", "RampaSuperficie.cs"): shutil.copy2(S + n, T + "antes/" + n.replace(".cs", f"_{h}_r5.cs"))
f = S + "RampaSuperficie.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "        /// <summary>Há chão mais inclinado que ny",
 '''        /// <summary>Altura (m) acima do lábio em que o corpo já está todo em pé no vert.</summary>
        public const float VERT_EM_PE = 0.6f;
        /// <summary>Rotação no vert: frente = rumo girado giroGraus em volta da normal do lábio; o "cima" vai da normal do lábio
        /// (rente ao lábio) à vertical do mundo (a VERT_EM_PE m acima), suave. Perto do lábio nada gira (nada entra no deck).</summary>
        public static Quaternion RotVert(Vector3 rumo, Vector3 nLip, float giroGraus, float altura)
        {
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(altura / VERT_EM_PE));
            var up = Vector3.Slerp(nLip, Vector3.up, w).normalized;
            var fw = Vector3.ProjectOnPlane(Quaternion.AngleAxis(giroGraus, nLip) * rumo, up);
            if (fw.sqrMagnitude < 1e-6f) fw = Vector3.ProjectOnPlane(rumo, up);
            if (fw.sqrMagnitude < 1e-6f) fw = Vector3.Cross(up, Vector3.right);
            return Quaternion.LookRotation(fw.normalized, up);
        }

        /// <summary>Há chão mais inclinado que ny''', "r1")
open(f, "w", encoding="utf-8").write(s); shutil.copy2(f, T + "novo/RampaSuperficie.cs")
f = S + "Skate.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "                if (rH > 0f || rVy >= 0f) { MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return; }\n",
 "                if (rH > 0f || rVy >= 0f)\n                {\n"
 "                    rotSolo = RampaSuperficie.RotVert(lipT, lipN, 0f, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe\n"
 "                    MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return;\n                }\n", "s1")
open(f, "w", encoding="utf-8").write(s)
f = S + "Pedalar.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "                    rampaRot = Quaternion.LookRotation(Quaternion.AngleAxis(giroVis, lipN) * -lipT, lipN);\n",
 "                    rampaRot = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH);                   // endireita conforme sobe e gira 180° no alto\n", "p1")
open(f, "w", encoding="utf-8").write(s)
print("ok", h)
