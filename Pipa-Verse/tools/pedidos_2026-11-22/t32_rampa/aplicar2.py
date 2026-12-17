# T32 rodada 2 (23/11): entrada da rampa já no pé (rampa à frente), rodas empurradas para fora da malha (facetas), bike sem pulo
# automático de meio-fio no pé da rampa, comentário do AplicarGuidao no lugar. Edições pontuais; cópia datada antes.
import shutil, sys, datetime
R = "D:/Pipa Verse/Pipa-Verse"; S = R + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"; T = R + "/tools/pedidos_2026-11-22/t32_rampa/"
hora = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
def troca(txt, a, b, nome):
    n = txt.count(a)
    if n != 1: sys.exit(f"ÂNCORA {nome}: {n}")
    return txt.replace(a, b)
for n in ("Skate.cs", "Pedalar.cs", "RampaSuperficie.cs"): shutil.copy2(S + n, T + "antes/" + n.replace(".cs", f"_{hora}_r2.cs"))
# ---- RampaSuperficie.cs (arquivo do T32)
f = S + "RampaSuperficie.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "        public const float ENTRA_NY = 0.9f, SAI_NY = 0.95f;\n",
 "        public const float ENTRA_NY = 0.9f, SAI_NY = 0.9995f;\n"
 "        /// <summary>Já no pé da rampa (chão a mais de ~3,6°) entra se há rampa de verdade (&gt; ~26°) logo à frente: a parte baixa da\n"
 "        /// curva também vai colada (a leitura vertical antiga deixava as rodas 2–14 cm fora da malha ali).</summary>\n"
 "        public const float ENTRA_PE_NY = 0.998f;\n", "r1")
s = troca(s, "        /// <summary>\n        /// Assenta um veículo de dois eixos",
 '''        /// <summary>Há chão mais inclinado que ny (normal.y abaixo) na vertical de algum ponto até 'alcance' m à frente (a cada 0,25 m)?</summary>
        public static bool RampaAFrente(Vector3 p, Vector3 dir, float alcance, float ny)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 1e-6f) return false; dir.Normalize();
            for (float x = 0.25f; x <= alcance + 1e-4f; x += 0.25f)
                if (ChaoVertical(p + dir * x, out _, out var n) && n.y < ny) return true;
            return false;
        }

        /// <summary>Empurra o centro de uma roda (raio r) para fora da malha: leque de raios no plano da roda (frente f, cima up);
        /// o mais curto que r manda sair o que falta. Numa rampa de facetas a roda toca duas faces na quina e não entra em nenhuma.</summary>
        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)
        {
            for (int it = 0; it < 4; it++)
            {
                float pior = 0f; Vector3 dp = Vector3.zero;
                for (int k = -12; k <= 12; k++)
                {
                    float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;
                    int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }
                }
                if (pior <= 0.0003f) break;
                c -= dp * (pior + 0.0005f);
            }
        }

        /// <summary>
        /// Assenta um veículo de dois eixos''', "r2")
s = troca(s, "                var cb = pb + nb * r; var cf = pf + nf * r;\n",
 "                var cb = pb + nb * r; var cf = pf + nf * r;\n                Afastar(ref cb, f, up, r); Afastar(ref cf, f, up, r);                                // nenhuma roda dentro da malha\n", "r3")
open(f, "w", encoding="utf-8").write(s)
# ---- Skate.cs
f = S + "Skate.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "            if (chao && !soCapsula && rodasNoChao >= 2 && normal.y < RampaSuperficie.ENTRA_NY && anim != Anim.Pop && anim != Anim.Ar && anim != Anim.Manual\n",
 "            if (chao && !soCapsula && rodasNoChao >= 2 && anim != Anim.Pop && anim != Anim.Ar && anim != Anim.Manual && Mathf.Abs(v) > 0.05f\n"
 "                && (normal.y < RampaSuperficie.ENTRA_NY || (normal.y < RampaSuperficie.ENTRA_PE_NY && RampaSuperficie.RampaAFrente(transform.position, Tri.Frente(yaw) * Mathf.Sign(v), 1.2f, RampaSuperficie.ENTRA_NY)))\n", "s1")
open(f, "w", encoding="utf-8").write(s)
# ---- Pedalar.cs
f = S + "Pedalar.cs"; s = open(f, encoding="utf-8").read()
s = troca(s, "            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0) || n0.y >= RampaSuperficie.ENTRA_NY) return false;\n",
 "            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0) || n0.y >= RampaSuperficie.ENTRA_PE_NY) return false;\n"
 "            if (n0.y >= RampaSuperficie.ENTRA_NY && !RampaSuperficie.RampaAFrente(p0, Tri.Frente(yaw) * Mathf.Sign(v), 1.5f, RampaSuperficie.ENTRA_NY)) return false;   // pé da rampa\n", "p1")
s = troca(s, "            var f = Tri.Frente(yaw); var p0 = transform.position;\n            if (!Bicicleta.ChaoY(p0, out float yAqui)) return 0f;\n",
 "            var f = Tri.Frente(yaw); var p0 = transform.position;\n            if (!Bicicleta.ChaoY(p0, out float yAqui)) return 0f;\n"
 "            if (RampaSuperficie.RampaAFrente(p0, f, 2.5f, 0.97f)) return 0f;                // T32 23/11: rampa à frente não é meio-fio (pulava no pé do quarter e passava por cima)\n", "p2")
s = troca(s, "        /// <summary>03/11/2026: guidão visível = posição do guidão × ângulo pela velocidade (aj.guidaoVisualMax → Min).</summary>\n        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)\n",
 "        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)\n", "p3")
s = troca(s, "        void AplicarGuidao()", "        /// <summary>03/11/2026: guidão visível = posição do guidão × ângulo pela velocidade (aj.guidaoVisualMax → Min).</summary>\n        void AplicarGuidao()", "p4")
open(f, "w", encoding="utf-8").write(s)
shutil.copy2(f.replace("Pedalar.cs", "RampaSuperficie.cs"), T + "novo/RampaSuperficie.cs")
print("ok", hora)
