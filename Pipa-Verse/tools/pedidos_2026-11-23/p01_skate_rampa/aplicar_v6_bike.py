# P01 24/11/2026 22:5x — V6 (bike), causa isolada pelo LOG POR RODA da V3 (bloco 0):
#  plataforma (xp W−2 e WS−2): t=12,66 s=5,33 h=0,30, cc no chão em cima da plataforma, arfagem 27°, Front Wheel −184,3 mm.
#    A roda da frente passa da quina (s 6,0) e o chão na vertical dela é o degrau de baixo (0,56 m abaixo): NoChao inclina a bike 27°
#    para ele (atan 0,56/1,11) e o círculo da roda corta a quina. A quina atrás da roda era descartada como "parede" (V5: mais de 15 cm
#    acima do chão DA RODA). Depois, caindo (t=12,89 s=6,51, cc no ar), Back Wheel −149,9 mm na mesma quina. Agora a referência da parede
#    é o chão do corpo (p.y, onde a bike está): quina até 0,9·R acima do maior entre o chão da roda e o do corpo é apoio (rola pela quina);
#    acima disso é parede (o ledge de 0,48 m continua parede: 0,60 > 0,12 + 0,23).
#  quarters (leste W10, sul W4): Front Wheel −6,5…−10,5 mm, arfagem −59°, naRampa, sem vert, roda da frente no lábio do topo; e
#  quarter W+Shift+Espaço: Back Wheel −207,2 mm, arfagem −67°, naRampa+vert (t=14,18): no vert a bike é posta em lipRaiz + up·rH com a
#    rotação RotVert, SEM conferir as rodas (o Assentar não roda no vert), e no lábio o Assentar deixa a roda da frente na quina.
#    Agora, depois de toda colocação na rampa (Assentar, entrada no vert e cada quadro do vert), as duas rodas saem da malha:
#    RampaSuperficie.TirarRodasDaMalha empurra a origem pelo que a roda mais funda precisa (até 3 passadas, o Afastar de sempre).
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M"); NL = "\n"
def editar(nome, trocas):
    F = os.path.join(S, nome); t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_v6.cs"))); crlf = "\r\n" in t
    for a, b in trocas:
        if crlf: a = a.replace("\n", "\r\n"); b = b.replace("\n", "\r\n")
        if t.count(a) != 1: sys.exit(f"ERRO {nome}: {t.count(a)}x {a[:80]!r}")
        t = t.replace(a, b)
    open(F, "w", encoding="utf-8", newline="").write(t); print("ok", nome)
editar("Bicicleta.cs", [
 ("            if (okF) yF = ApoioRoda(p, f, zFrente, yF, nyF);\n            if (okT) yT = ApoioRoda(p, f, zTras, yT, nyT);",
  "            if (okF) yF = ApoioRoda(p, f, zFrente, yF, nyF);\n            if (okT) yT = ApoioRoda(p, f, zTras, yT, nyT);"),
 ("                if (ci > c && y - y0 <= 0.6f * R) c = ci;                                          // P01 V5: quina só abaixo do eixo; acima é parede (ledge 0,48 m)",
  "                if (ci > c && y <= Mathf.Max(y0, p.y) + 0.9f * R) c = ci;                         // P01 V6: quina até 0,9·R acima do chão da roda OU do corpo = apoio (rola pela quina do degrau); acima = parede (ledge 0,48 m)"),
])
editar("RampaSuperficie.cs", [
 ("        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)",
  "        /// <summary>P01 V6: as duas rodas (centro = origem + up·r + frente·z) fora da malha; devolve a origem empurrada pelo que a roda" + NL +
  "        /// mais funda precisa (até 3 passadas). Usado depois do Assentar, na entrada do vert e em cada quadro do vert.</summary>" + NL +
  "        public static Vector3 TirarRodasDaMalha(Vector3 origem, Quaternion rot, float zTras, float zFrente, float r)" + NL +
  "        {" + NL +
  "            var f = rot * Vector3.forward; var up = rot * Vector3.up;" + NL +
  "            for (int it = 0; it < 3; it++)" + NL +
  "            {" + NL +
  "                var cT = origem + up * r + f * zTras; var cT2 = cT; Afastar(ref cT2, f, up, r);" + NL +
  "                var cF = origem + up * r + f * zFrente; var cF2 = cF; Afastar(ref cF2, f, up, r);" + NL +
  "                var desl = (cT2 - cT).sqrMagnitude >= (cF2 - cF).sqrMagnitude ? cT2 - cT : cF2 - cF;" + NL +
  "                if (desl.sqrMagnitude < 1e-8f) break;" + NL +
  "                origem += desl;" + NL +
  "            }" + NL +
  "            return origem;" + NL +
  "        }" + NL + NL +
  "        static void Afastar(ref Vector3 c, Vector3 f, Vector3 up, float r)"),
])
editar("Pedalar.cs", [
 ("                    rampaRot = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH);                   // endireita conforme sobe e gira 180° no alto\n",
  "                    rampaRot = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH);                   // endireita conforme sobe e gira 180° no alto\n"
  "                    rampaOrigem = RampaSuperficie.TirarRodasDaMalha(rampaOrigem, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA);   // P01 V6: rodas fora da malha no vert\n"),
 ("                rampaRot = Quaternion.LookRotation(lipT, lipN); RodasRampa(dt); Colocar(); return;",
  "                rampaRot = Quaternion.LookRotation(lipT, lipN);" + NL +
  "                rampaOrigem = RampaSuperficie.TirarRodasDaMalha(transform.position, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA); MoverJogador(rampaOrigem); lipRaiz = rampaOrigem;   // P01 V6" + NL +
  "                RodasRampa(dt); Colocar(); return;"),
 ("            RampaSuperficie.Assentar(rP, tVis, rN, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA, out rampaOrigem, out rampaRot);\n",
  "            RampaSuperficie.Assentar(rP, tVis, rN, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA, out rampaOrigem, out rampaRot);\n"
  "            rampaOrigem = RampaSuperficie.TirarRodasDaMalha(rampaOrigem, rampaRot, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA);   // P01 V6: roda da frente no lábio\n"),
])
