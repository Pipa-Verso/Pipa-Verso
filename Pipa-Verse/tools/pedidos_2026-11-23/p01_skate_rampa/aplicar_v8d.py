# P01 25/11/2026 00:3x — V8d (rampa: bike e skate), depois de v8 / v8b / v8c. Causa isolada por SIMULAÇÃO com a geometria exata do gerador
# (sim_v8_quarter.py; tools/praca_vento/gerar_praca.py: quarter R 2,4 m, H 1,6 m, 10 facetas, coping = caixa 0,07 × 0,07 na quina do topo):
#  quarter sul W4, Front Wheel −9,9 mm no lábio (arfagem −59°): a simulação reproduz −10,1 mm a 58° com a roda da frente sobre a QUINA DE CIMA
#  DO COPING (2,228; 1,605). Uma quina convexa só é vista por raios num cone estreito: o leque do Afastar (RampaSuperficie.Afastar, 25 raios de
#  7,5°, alcance r) passa ao lado dela e não acha nada (no quadro simulado: 1 raio, a 0,2541 m = fora), enquanto o teste (5°) acha −10,8 mm.
#  Leste e sul têm o mesmo perfil: a janela ruim existe nos dois (9 de 106 posições da roda de trás, u 1,6–1,7); no leste nenhum quadro do
#  teste caiu nela na V3 (na final8 e na V2 caiu: −7 e −11,1 mm). A busca 3D da V8 não resolve (simulação: −8,6 mm).
#  Correção: o leque de 7,5° procura com alcance r + 10 cm (acha a direção da quina mais perto mesmo fora do círculo) e então refina ±7,5° de
#  0,5° em volta dessa direção. Simulação: 0 de 106 posições com roda dentro, pior +1,7 mm. Vale para o coping do bowl (o mesmo tipo de caixa)
#  e para a Folga (giro da roda da frente no Assentar e a proteção de 23/11 no chão), que tinha a mesma cegueira.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "RampaSuperficie.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "RampaSuperficie_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v8d.cs"))
nl = "\r\n" if "\r\n" in t else "\n"
VELHO = nl.join([
"                float pior = 0f; Vector3 dp = Vector3.zero;",
"                for (int k = -12; k <= 12; k++)",
"                {",
"                    float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                    int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }",
"                }",
"                if (pior <= 0.0003f) break;"])
NOVO = nl.join([
"                float pior = 0f; Vector3 dp = Vector3.zero; float t0 = float.MaxValue, th0 = 0f;",
"                for (int k = -12; k <= 12; k++)",
"                {",
"                    float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                    int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);   // P01 V8d: alcance r + 10 cm acha a direção da quina",
"                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (h.distance < t0) { t0 = h.distance; th0 = th; } if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }",
"                }",
"                if (t0 < r + 0.1f)                                                                  // P01 V8d: quina convexa (coping): refina ±7,5° de 0,5° em volta da mais perto",
"                    for (int k = -15; k <= 15; k++)",
"                    {",
"                        float th = th0 + k * 0.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                        int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                        for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }",
"                    }",
"                if (pior <= 0.0003f) break;"])
VF = nl.join([
"            float menor = 1f + r;",
"            for (int k = -12; k <= 12; k++)",
"            {",
"                float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.06f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; menor = Mathf.Min(menor, h.distance); }",
"            }",
"            return menor - r;"])
NF = nl.join([
"            float menor = 1f + r, th0 = 0f;",
"            for (int k = -12; k <= 12; k++)",
"            {",
"                float th = k * 7.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (h.distance < menor) { menor = h.distance; th0 = th; } }",
"            }",
"            if (menor < r + 0.1f)                                                                   // P01 V8d: a quina convexa exata (±7,5° de 0,5°)",
"                for (int k = -15; k <= 15; k++)",
"                {",
"                    float th = th0 + k * 0.5f * Mathf.Deg2Rad; var d = (-up * Mathf.Cos(th) + f * Mathf.Sin(th)).normalized;",
"                    int m = Physics.RaycastNonAlloc(c, d, hits, r + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);",
"                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; menor = Mathf.Min(menor, h.distance); }",
"                }",
"            return Mathf.Min(menor, r + 0.06f) - r;"])
if t.count(VF) != 1: sys.exit(f"ERRO Folga: {t.count(VF)}x")
t = t.replace(VF, NF)
if t.count(VELHO) != 1: sys.exit(f"ERRO Afastar: {t.count(VELHO)}x")
open(F, "w", encoding="utf-8", newline="").write(t.replace(VELHO, NOVO)); print("ok RampaSuperficie.cs (v8d)")
