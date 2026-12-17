# P01 24/11/2026 23:4x — V8: causa de cada falha da V3, isolada pelo log por roda e pelos CSV (sem Unity). Uma edição por âncora.
#  L) ledge 1/2 e plataforma −x parados na face: as DUAS rodas 46,3/47,2 mm acima do deck, arfagem 0, em TODO quadro parado (82 de 226
#     quadros = 1 a cada 3, a amostragem do teste). A B1 (V2) para a bike quando uma esfera de raio 0,8·R no eixo da frente encosta na face
#     (−5 mm): o pneu (raio R) fica R − 0,8R − 0,005 = 0,0458 m DENTRO da face; o "roda nunca dentro" de 23/11 (Pedalar.cs:995–1000,
#     FolgaRoda em leque) vê a roda 46 mm dentro e SOBE a bike (até 8 cm) → 46–47 mm. Correção: a esfera da B1 tem o raio da roda (R − 3 mm,
#     para não raspar o chão) — o pneu para a 8 mm da face e nada sobe.
#  P) plataforma descendo (W−2 −28,5 mm, WS−2 −7,9 mm): Back Wheel, cc no ar, arfagem 0, logo depois da quina. Com a V7 as duas rodas
#     ficaram sem apoio (chão > 0,35 m abaixo do corpo) e a bike ia na altura do corpo; o círculo da roda de trás cortava a quina. Agora a
#     roda sem chão de apoio ainda é apoiada pelas QUINAS perto (amostras com a base no corpo). Amostras do círculo 17 → 33 (1,5 cm): com
#     3 cm a quina caía entre amostras (sim_v8_plataforma.py: até −7,7 mm).
#     A quina ATRÁS da roda (a que ela acabou de descer) apoia mesmo com o corpo já mais baixo (até 0,6 m a mais): na simulação, com o corpo
#     caindo, a regra de 0,9·R soltava a quina e a roda entrava 36 mm; à frente, acima de 0,9·R, continua parede (ledge).
#  B) bowl W+Shift+Espaço (−153,9 mm): Back Wheel, arfagem −78,5°, ROLAGEM 58°, naRampa+vert = meia-volta no ar do vert (giroVis): a roda
#     de trás varre a parede do bowl de lado. A V6 (TirarRodasDaMalha) só procurava a malha no plano da bike: com a bike rolada 58° a parede
#     fica fora desse plano. No quarter leste não havia giro (rolagem −0,3°). Agora procura também em 26 direções (3D), até 6 passadas.
#  Q) quarter sul W4 (−9,9 mm, 1 quadro, Front Wheel no lábio, arfagem −59°, naRampa): o lugar em que o leste passou (−0,7 mm); é o quadro
#     de desaceleração mais forte (v 1,37 → 0,59 m/s em 47 ms). Mesmo trecho de B (TirarRodasDaMalha só no plano, 3 passadas) → busca 3D.
#  S1) skate no bowl, roda enterrada 1,0–1,6 mm (3 casos): sempre no quadro em que sai do modo rampa (CSV rampa 1 → 0, ex. t=12,872
#     s=3,29). Nesse quadro o shape vem do Assentar da rampa e a conferência das rodas depois do Move (V2) não roda. Agora roda ao sair.
#  S2) skate no bowl xp velP (shape 6,3 mm, t=14,75 s=16,62 h −0,18, rampa=1, depois voa): vert do skate no lábio — o corpo vai a
#     lipRaiz + up·rH com RotVert e o shape NÃO é conferido (a mesma falta do −207 da bike). Agora o vert do skate passa pelo
#     TirarRodasDaMalha com o baixo do shape (3 cm).
#  NÃO é regressão: o skate no bowl já falhava na final8 (shape 15,1/21,3 mm, roda enterrada 1–3 q), não rodou na V2 e melhorou na V3.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M"); NL = "\n"

def editar(nome, trocas):
    F = os.path.join(S, nome); t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_v8.cs"))); crlf = "\r\n" in t
    for a, b in trocas:
        if crlf: a = a.replace("\n", "\r\n"); b = b.replace("\n", "\r\n")
        if t.count(a) != 1: sys.exit(f"ERRO {nome}: {t.count(a)}x {a[:80]!r}")
        t = t.replace(a, b)
    open(F, "w", encoding="utf-8", newline="").write(t); print("ok", nome)

editar("Pedalar.cs", [
 ("Physics.SphereCastNonAlloc(cF, Bicicleta.RAIO_RODA * 0.8f,",
  "Physics.SphereCastNonAlloc(cF, Bicicleta.RAIO_RODA - 0.003f,   /* P01 V8: raio da roda (era 0,8R: o pneu entrava 46 mm na face e a bike subia 47 mm) */"),
])

editar("Bicicleta.cs", [
 ("            if (okF && yF < p.y - 0.35f) okF = false; if (okT && yT < p.y - 0.35f) okT = false;   // P01 V7: chão > 0,35 m abaixo do corpo não apoia (no ar sobre ele)\n"
  "            if (!okF && !okT) return p;",
  "            bool longeF = okF && yF < p.y - 0.35f, longeT = okT && yT < p.y - 0.35f;             // P01 V7: chão > 0,35 m abaixo do corpo não apoia (no ar sobre ele)\n"
  "            if (longeF) okF = false; if (longeT) okT = false;\n"
  "            if (!okF && !okT && !longeF && !longeT) return p;"),
 ("            if (!okF) yF = yT; if (!okT) yT = yF;",
  "            if (!okF && longeF) yF = ApoioRoda(p, f, zFrente, p.y, 1f);                         // P01 V8: sem chão de apoio, só as quinas perto apoiam (base no corpo)\n"
  "            if (!okT && longeT) yT = ApoioRoda(p, f, zTras, p.y, 1f);\n"
  "            if (!okF && !longeF) yF = yT; if (!okT && !longeT) yT = yF;"),
])

editar("RampaSuperficie.cs", [
 ("        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r)\n"
  "        {\n"
  "            var f = rot * Vector3.forward; var up = rot * Vector3.up;\n"
  "            for (int it = 0; it < 3; it++)\n"
  "            {\n"
  "                var cT = origem + up * r + f * zTras; var cT2 = cT; Afastar(ref cT2, f, up, r + 0.002f);\n"
  "                var cF = origem + up * r + f * zFrente; var cF2 = cF; Afastar(ref cF2, f, up, r + 0.002f);\n",
  "        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r, float baixoTabua = -1f)\n"
  "        {\n"
  "            var f = rot * Vector3.forward; var up = rot * Vector3.up;\n"
  "            for (int it = 0; it < 6; it++)                                                      // P01 V8: 6 passadas, leque plano + 26 direções no espaço\n"
  "            {\n"
  "                var cT = origem + up * r + f * zTras; var cT2 = cT; Afastar(ref cT2, f, up, r + 0.002f); Afastar3D(ref cT2, r + 0.002f);\n"
  "                var cF = origem + up * r + f * zFrente; var cF2 = cF; Afastar(ref cF2, f, up, r + 0.002f); Afastar3D(ref cF2, r + 0.002f);\n"),
 ("            return origem;\n        }\n\n        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)",
  "            if (baixoTabua > 0f)                                                                // P01 V8: baixo do shape (skate) também fora, como no Assentar\n"
  "            {\n"
  "                float L2 = zFrente - zTras, sobe = 0f;\n"
  "                for (int k = -4; k <= 12; k++)\n"
  "                {\n"
  "                    float z = zTras + L2 * k / 8f, alem = Mathf.Max(0f, Mathf.Max(zTras - z, z - zFrente) - 0.05f);\n"
  "                    var q = origem + f * z + up * (baixoTabua + alem * 0.364f);\n"
  "                    int m = Physics.RaycastNonAlloc(q + up * 0.25f, -up, hits, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n"
  "                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }\n"
  "                }\n"
  "                if (sobe > 0.0005f) origem += up * (sobe + 0.0005f);\n"
  "            }\n"
  "            return origem;\n        }\n\n"
  "        static readonly Vector3[] DIR3D = MontarDir3D();\n"
  "        static Vector3[] MontarDir3D() { var l = new System.Collections.Generic.List<Vector3>(); for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized); return l.ToArray(); }\n"
  "        /// <summary>P01 V8: tira o centro c da malha procurando em 26 direções no espaço (malha fora do plano da roda: bike rolada no vert).</summary>\n"
  "        static void Afastar3D(ref Vector3 c, float r)\n"
  "        {\n"
  "            for (int it = 0; it < 4; it++)\n"
  "            {\n"
  "                float pior = 0f; Vector3 dp = Vector3.zero;\n"
  "                foreach (var d in DIR3D)\n"
  "                {\n"
  "                    int m = Physics.RaycastNonAlloc(c, d, hits, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n"
  "                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider)) continue; if (r - h.distance > pior) { pior = r - h.distance; dp = d; } }\n"
  "                }\n"
  "                if (pior <= 0.0003f) break;\n"
  "                c -= dp * (pior + 0.0005f);\n"
  "            }\n"
  "        }\n\n"
  "        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)"),
])

editar("Skate.cs", [
 ("                    MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return;",
  "                    { float czV = board.CentroRodas.z, meV = board.EntreEixos * 0.5f; var baseV = lipRaiz + Vector3.up * rH - normalSolo * board.AlturaShape;   // P01 V8: no vert o shape e as rodas saem da malha\n"
  "                      baseV = RampaSuperficie.TirarRodasDaMalha(baseV, rotSolo, czV - meV, czV + meV, board.RaioRoda, 0.03f); MoverJogador(baseV + normalSolo * board.AlturaShape); }\n"
  "                    dtAnim = dt; Colocar(); return;"),
 ("                naRampa = false;                                                              // de volta ao chão (e sem rampa logo à frente): física de sempre",
  "            { naRampa = false; planoDestino = false; AssentarDepoisDoMove(); }                                     // de volta ao chão (P01 V8: rodas conferidas já neste quadro)"),
])
