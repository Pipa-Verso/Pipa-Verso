# P01 24/11/2026 23:5x — V8b (bike, depois do aplicar_v8.py): Bicicleta.ApoioRoda com a quina EXATA.
#  Simulação fora do Unity (sim_v8_plataforma.py, perfil da plataforma × posição das rodas pelo CSV v3_bike_plataforma_degraus_xp_W_-2):
#  com 17 amostras (3 cm) a quina cai entre duas amostras e a roda entra até 7,7 mm; com 33 (1,5 cm), até 1,4 mm. Agora: 33 amostras e,
#  quando duas amostras vizinhas diferem mais de 2 cm (degrau), acha a quina por bissecção (5 passos, ~0,5 mm) e apoia a roda nela.
#  E a quina ATRÁS da roda (a que ela acabou de descer) apoia até 0,6 m acima do topo aceito (o corpo já caindo); à frente, acima de
#  0,9·R do chão da roda ou do corpo, continua parede (ledge de 0,48 m: a bike para na face).
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Bicicleta.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Bicicleta_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v8b.cs"))
VELHO = [
    "            float R = RAIO_RODA, c = y0 + R / Mathf.Max(0.3f, ny0);                                // no plano: tangente",
    "            for (int k = -8; k <= 8; k++)",
    "            {",
    "                if (k == 0) continue;",
    "                float dx = k * R * 0.12f;                                                         // P01 V2: 17 amostras (3 cm)",
    "                if (!Chao(p + f * (z + dx), out float y)) continue;",
    "                float ci = y + Mathf.Sqrt(R * R - dx * dx);",
    "                if (ci > c && y <= Mathf.Max(y0, p.y) + 0.9f * R) c = ci;                         // P01 V6: quina até 0,9·R acima do chão da roda OU do corpo = apoio (rola pela quina do degrau); acima = parede (ledge 0,48 m)",
    "            }",
]
NOVO = [
    "            float R = RAIO_RODA, c = y0 + R / Mathf.Max(0.3f, ny0);                                // no plano: tangente",
    "            float topo = Mathf.Max(y0, p.y) + 0.9f * R, dxAnt = 0f, yAnt = float.NaN;",
    "            for (int k = -16; k <= 16; k++)                                                     // P01 V8b: 33 amostras (1,5 cm) + a quina exata entre duas",
    "            {",
    "                float dx = k * R * 0.06f;",
    "                if (!Chao(p + f * (z + dx), out float y)) { yAnt = float.NaN; continue; }",
    "                if (k != 0) Apoiar(ref c, R, dx, y, topo);",
    "                if (!float.IsNaN(yAnt) && Mathf.Abs(y - yAnt) > 0.02f)",
    "                {   // degrau entre as duas amostras: acha a quina (bissecção) e apoia nela",
    "                    float a = dxAnt, b = dx, ya = yAnt;",
    "                    for (int it = 0; it < 5; it++) { float m = 0.5f * (a + b); if (Chao(p + f * (z + m), out float ym) && Mathf.Abs(ym - ya) < 0.01f) a = m; else b = m; }",
    "                    float xe = y > yAnt ? b : a; Apoiar(ref c, R, xe, Mathf.Max(y, yAnt), topo);",
    "                }",
    "                dxAnt = dx; yAnt = y;",
    "            }",
]
ANCORA = "        /// <summary>P01 23/11: chão (o mais alto) na vertical de q e o normal.y dele.</summary>"
APOIAR = [
    "        /// <summary>P01 V8b: um ponto do chão (dx ao longo da bike, altura y) apoia a roda se fica abaixo do topo aceito; ATRÁS da roda",
    "        /// (a quina que ela acabou de descer) até 0,6 m a mais; à frente, acima do topo, é parede (ledge).</summary>",
    "        static void Apoiar(ref float c, float R, float dx, float y, float topo)",
    "        {",
    "            if (Mathf.Abs(dx) >= R) return;",
    "            float ci = y + Mathf.Sqrt(R * R - dx * dx);",
    "            if (ci > c && y <= topo + (dx < 0f ? 0.6f : 0f)) c = ci;",
    "        }",
    "",
]
nl = "\r\n" if "\r\n" in t else "\n"
v, n = nl.join(VELHO), nl.join(NOVO)
if t.count(v) != 1: sys.exit(f"ERRO ApoioRoda: {t.count(v)}x")
if t.count(ANCORA) != 1: sys.exit(f"ERRO âncora Chao: {t.count(ANCORA)}x")
t = t.replace(v, n).replace(ANCORA, nl.join(APOIAR) + nl + ANCORA)
open(F, "w", encoding="utf-8", newline="").write(t); print("ok Bicicleta.cs (v8b)")
