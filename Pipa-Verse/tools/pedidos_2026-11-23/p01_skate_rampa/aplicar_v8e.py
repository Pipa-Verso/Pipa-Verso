# P01 25/11/2026 01:0x — V8e (skate no vert do lábio do bowl, caso 12), depois de v8 / v8b / v8c / v8d.
#  Simulação com a geometria exata do gerador (sim_v8_bowl_skate.py; gerar_praca.py: bowl R 6,2 ×1,35 em X, transição r 2,0 + 0,10 vertical,
#  coping 0,07 × 0,06 que sai 3,5 cm para dentro): no quadro em que passa do lábio o Skate guarda lipRaiz e NÃO confere o shape; os dois
#  quadros com shape dentro (14,745 e 14,850, mesma posição s 16,622 / h −0,176) são o corpo parado no lábio (rH = 0). O baixo do shape
#  (3 cm da parede) passa por baixo do coping (3,5 cm para fora da parede) → V3 12,4 mm na amostragem do teste (medido no jogo: 6,3 mm).
#  A conferência da V8 (17 pontos, uma passada) deixa 2,3 mm no quadro e até 23 mm na janela do vert (961 posições): a quina do coping
#  cai entre amostras; com 65 pontos ainda 5,1 mm, 129 → 2,4, 161 → 1,9. Correção: varredura EXATA do baixo do shape — um BoxCast de cima
#  (0,25 m) para −up por trecho (tail com kick, meio reto, nose com kick), até 4 passadas. Simulação: 0,0 mm no quadro e 0,0 mm nas
#  961 posições da janela.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "RampaSuperficie.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "RampaSuperficie_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v8e.cs"))
nl = "\r\n" if "\r\n" in t else "\n"
VELHO = nl.join([
"            if (baixoTabua > 0f)                                                                // P01 V8: baixo do shape (skate) também fora, como no Assentar",
"            {",
"                float L2 = zFrente - zTras, sobe = 0f;",
"                for (int k = -4; k <= 12; k++)",
"                {",
"                    float z = zTras + L2 * k / 8f, alem = Mathf.Max(0f, Mathf.Max(zTras - z, z - zFrente) - 0.05f);",
"                    var q = origem + f * z + up * (baixoTabua + alem * 0.364f);",
"                    int m = Physics.RaycastNonAlloc(q + up * 0.25f, -up, hits, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }",
"                }",
"                if (sobe > 0.0005f) origem += up * (sobe + 0.0005f);",
"            }"])
NOVO = nl.join([
"            if (baixoTabua > 0f)                                                                // P01 V8e: baixo do shape varrido EXATO (BoxCast por trecho) — a quina do coping não cai entre amostras",
"            {",
"                for (int pas = 0; pas < 4; pas++)",
"                {",
"                    float sobe = 0f;",
"                    for (int s = 0; s < 3; s++)                                                     // tail (com kick), meio reto, nose (com kick)",
"                    {",
"                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;",
"                        var pa = origem + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));",
"                        var pb = origem + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));",
"                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;",
"                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);",
"                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }",
"                    }",
"                    if (sobe <= 0.0005f) break;",
"                    origem += up * (sobe + 0.0005f);",
"                }",
"            }"])
if t.count(VELHO) != 1: sys.exit(f"ERRO bloco do shape (rode antes o aplicar_v8.py): {t.count(VELHO)}x")
open(F, "w", encoding="utf-8", newline="").write(t.replace(VELHO, NOVO)); print("ok RampaSuperficie.cs (v8e)")
