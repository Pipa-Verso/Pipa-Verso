# P01 25/11/2026 ~14:15 — S3 do skate no bowl (rodar DEPOIS do aplicar_skate_bowl.py; o --desfazer daquele devolve os dois arquivos).
#  Achado da vaga das 13:55 (p01s2_skate_bowl_xp_vel_5_lado): shape 7,8 mm NA BORDA, entrando no bowl — t=12,557 s, s −0,06, h 0,168,
#  1º quadro em modo rampa (o quadro seguinte já é voo). Sem queda: o log não tem "CAIU" nem QUEDA e termina em "fim: ok"; o "deitado" das
#  fotos é o ângulo da câmera de lado olhando o fundo do bowl (h −1,98) por cima da borda.
#  Causa: RampaSuperficie.Assentar, bloco baixoTabua (o skate na rampa passa por aqui a cada quadro, Skate.cs AtualizarRampa →
#  RampaSuperficie.Assentar(..., 0.03f)), confere o baixo do shape com 17 raios de cima; na quina convexa do lábio/coping a quina cai
#  entre os raios e o shape entra.
#  Prova offline: sim_bowl_dropin.py (geometria exata do gerador; 579 poses possíveis de entrada pelo lábio): 17 raios → 24,2 mm;
#  varredura exata (BoxCast por trecho: tail, meio, nose) → 0,3 mm.
#  Correção: o mesmo BoxCast por trecho do TirarRodasDaMalha (aplicar_skate_bowl.py) no Assentar, até 4 passadas.
import sys, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
if len(sys.argv) >= 2: S = sys.argv[1]
F = os.path.join(S, "RampaSuperficie.cs"); t = open(F, encoding="utf-8", newline="").read()
nl = "\r\n" if "\r\n" in t else "\n"
VELHO = nl.join([
"                float L2 = zFrente - zTras, sobe = 0f;",
"                // P01 23/11: também o nose e o tail (até 20 cm além dos eixos, com o kick de 20° depois de 5 cm além do eixo)",
"                for (int k = -4; k <= 12; k++)",
"                {",
"                    float z = zTras + L2 * k / 8f, alem = Mathf.Max(0f, Mathf.Max(zTras - z, z - zFrente) - 0.05f);",
"                    var q = baseP + f * z + up * (baixoTabua + alem * 0.364f);",
"                    int m = Physics.RaycastNonAlloc(q + up * 0.25f, -up, hits, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }",
"                }",
"                if (sobe > 0f) baseP += up * (sobe + 0.001f);"])
NOVO = nl.join([
"                // P01 skate/bowl (S3): baixo do shape varrido EXATO (BoxCast por trecho: tail, meio, nose) — a quina do lábio/coping não cai entre raios",
"                for (int pas = 0; pas < 4; pas++)",
"                {",
"                    float sobe = 0f;",
"                    for (int s = 0; s < 3; s++)",
"                    {",
"                        float za = s == 0 ? zTras - 0.2f : s == 1 ? zTras - 0.05f : zFrente + 0.05f, zb = s == 0 ? zTras - 0.05f : s == 1 ? zFrente + 0.05f : zFrente + 0.2f;",
"                        var pa = baseP + f * za + up * (baixoTabua + (s == 0 ? 0.15f * 0.364f : 0f));",
"                        var pb = baseP + f * zb + up * (baixoTabua + (s == 2 ? 0.15f * 0.364f : 0f));",
"                        var dir = pb - pa; float len = dir.magnitude; if (len < 1e-4f) continue; dir /= len;",
"                        var upT = Vector3.ProjectOnPlane(up, dir); if (upT.sqrMagnitude < 1e-8f) continue; var rotT = Quaternion.LookRotation(dir, upT.normalized);",
"                        int m = Physics.BoxCastNonAlloc((pa + pb) * 0.5f + up * 0.25f, new Vector3(0.08f, 0.001f, len * 0.5f), -up, hits, rotT, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }",
"                    }",
"                    if (sobe <= 0.0005f) break;",
"                    baseP += up * (sobe + 0.001f);",
"                }"])
if t.count(VELHO) != 1: sys.exit(f"ERRO Assentar: {t.count(VELHO)}x")
open(F, "w", encoding="utf-8", newline="").write(t.replace(VELHO, NOVO)); print("ok RampaSuperficie.cs (S3: Assentar com BoxCast)")
