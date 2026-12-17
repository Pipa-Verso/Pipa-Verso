# P01 23/11/2026 (5ª parte, medida no Play): o baixo do shape nunca dentro do cenário em quadro nenhum.
# Medido: passando do topo da funbox a 6–7 m/s o skate sai 5 cm no ar e o shape (ainda inclinado 18° da subida) entrava 29–41 mm
# no topo por 1 quadro; no vert do quarter, 23 mm na quina do deck. Depois de pôr o shape (Colocar), sonda o baixo dele (com o kick
# do nose/tail) e sobe jogador + shape o que entrou (até 8 cm — mais que isso é parede/degrau, que tem a regra própria).
# Ensaio: python aplicar_shape.py <pasta_com_Skate> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
F = os.path.join(S, "Skate.cs")
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + H + "_shape.cs"))
trocas = [(
'''            if (descendo && Mathf.Abs(v) < 0.05f && chao) { Soltar(); return; }
            dtAnim = dt; Colocar();
            if (medirContatos) MedirContatos();                                                   // 03/11/2026: FolgaRodas / ShapeDentroDe''',
'''            if (descendo && Mathf.Abs(v) < 0.05f && chao) { Soltar(); return; }
            dtAnim = dt; Colocar();
            if (anim != Anim.Pop && anim != Anim.Ar) TirarShapeDeDentro();                        // P01 23/11: nada entra em nada
            if (medirContatos) MedirContatos();                                                   // 03/11/2026: FolgaRodas / ShapeDentroDe'''), (
'''                naRampa = false;                                                              // de volta ao chão (e sem rampa logo à frente): física de sempre
            dtAnim = dt; Colocar();
            if (medirContatos) MedirContatos();
        }''',
'''                naRampa = false;                                                              // de volta ao chão (e sem rampa logo à frente): física de sempre
            dtAnim = dt; Colocar();
            TirarShapeDeDentro();                                                             // P01 23/11: nada entra em nada
            if (medirContatos) MedirContatos();
        }

        static readonly RaycastHit[] hitsShape = new RaycastHit[8];
        /// <summary>P01 23/11/2026 (LEI: objetos são sólidos, nada entra em nada): sonda o baixo do shape já posto (3 cm acima do plano
        /// das rodas; nose e tail com o kick de 20° a partir de 5 cm além dos eixos) em 3 × 17 pontos e, se algo do cenário está
        /// acima dele (até 8 cm), sobe o jogador e o shape o que entrou. Cobre a quina do topo da funbox, o pouso e o vert.</summary>
        void TirarShapeDeDentro()
        {
            if (board == null) return;
            var bt = board.transform; var base0 = bt.position - bt.up * board.AlturaOrigem; float meioE = board.EntreEixos * 0.5f, pior = 0f;
            for (int ix = -1; ix <= 1; ix++)
                for (int k = -8; k <= 8; k++)
                {
                    float z = board.CentroRodas.z + k * (meioE + 0.2f) / 8f, alem = Mathf.Max(0f, Mathf.Abs(z - board.CentroRodas.z) - meioE - 0.05f);
                    var q = base0 + bt.right * (ix * 0.08f) + bt.forward * z + bt.up * (0.03f + alem * 0.364f);
                    int m = Physics.RaycastNonAlloc(q + bt.up * 0.25f, -bt.up, hitsShape, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++)
                    {
                        var h = hitsShape[i]; if (h.distance <= 0f || h.collider == null) continue;
                        if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                        pior = Mathf.Max(pior, 0.25f - h.distance);
                    }
                }
            if (pior <= 0.0005f || pior > 0.08f) return;
            var d = Vector3.up * (pior + 0.001f); MoverJogador(transform.position + d); bt.position += d;
        }'''), (
'''                    MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return;''',
'''                    MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); TirarShapeDeDentro(); return;   // P01: nada entra na quina do deck''')]
for velho, novo in trocas:
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
    n = t.count(velho)
    if n != 1: sys.exit(f"ERRO: trecho aparece {n}x: {velho[:90]!r}")
    t = t.replace(velho, novo)
open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Skate.cs (shape)")
