# P01 24/11/2026 21:xx — PACOTE V2 (depois da final8: 13/53). Junta a causa3 e as causas achadas nos CSV/logs da final8.
# Cada item diz a causa medida e o que muda. Edições pontuais por âncora; ensaio numa cópia: python aplicar_v2.py <pasta> <antes>.
#  S1 Skate — roda enterrada 1–3 mm (25 casos) e shape 143 mm a 9,9 m/s: o chão do destino era lido com o ponto do corpo descido
#     na VERTICAL (alvo − up·AlturaShape) e as rodas na posição do shape reto; o shape é posto depois descendo pela NORMAL a partir de
#     onde o CharacterController parou (que num passo grande contra a rampa não sobe tudo). Agora, depois do cc.Move, (a) o corpo vai ao
#     plano do chão do destino no x/z em que parou (causa3) e (b) as 4 rodas são conferidas EXATAMENTE onde o Colocar vai pô-las (mesma
#     conta do shape) contra o chão na vertical; o corpo sobe o que faltar (até 30 cm). Só sobe.
#  S2 Skate — pé dentro do shape 19–42 mm no 1º quadro da rampa de transição (quarter sul a 0,5 m, quarter leste W+Shift; também 25,6 mm
#     ANTES da P01, no T32): ao entrar na rampa remando, EntrarRampa trocava Remar → Andar COM mistura de 0,2 s: o pé que empurrava
#     (no chão, abaixo da lixa) passava por dentro do shape durante a mistura. Agora, vindo da remada, a troca é sem mistura.
#  S3 Skate — contador PesAfastados (quantas vezes o AfastarPes agiu), para o teste provar se o afastamento disparou.
#  B1 Bike — roda da frente DENTRO do ledge/corrimão/degrau (ledge e corrimão: centro da roda dentro da caixa, 279–335 q "enterrada"):
#     só a cápsula do ciclista colide e a roda da frente fica ~0,55 m à frente dela. Agora uma esfera na roda da frente varre o passo;
#     se acerta parede (normal.y < 0,6), o passo para antes e conta como batida (a Batida de sempre decide raspão/frente/queda).
#  B2 Bike — vert do quarter/bowl com o Espaço sem conseguir sair (−160 e −215 mm): o aplicar_final tirava a meia-volta no ar quando
#     ia sair; se não saía, a bike voltava de costas e virava 180° num quadro na quina. Volta a meia-volta no ar de sempre; ao sair
#     (SairDoVert) ela é zerada.
#  B3 Bike — roda enterrada 1,8–2,3 mm na junção da funbox a 11 m/s: o círculo da roda era conferido em 9 amostras (6 cm); agora 17 (3 cm).
#  B4 Bike/rampa — roda da frente 7 mm dentro na meia-volta do topo do quarter: o Assentar só afastava da malha a roda de trás; agora a
#     da frente também (e o entre-eixos é refeito).
#  B5 Bike — sem gravidade no chão inclinado comum pedalando (funbox: 4,50 → 4,50 e 11,00 → 11,00 m/s, naRampa = 0 em todo o CSV):
#     Pedalar.cs linha 542 só aplicava −g·sen θ com o W SOLTO (frCru <= 0.1f) e a linha 537 prendia v ao alvo do pedal (MoveTowards a
#     6 m/s², mais que os 3,1 m/s² da gravidade a 18°). Agora a gravidade ao longo do chão age sempre no chão (pedalando também); subindo,
#     o pedal é limitado pela potência (W/kg ÷ v, campos potenciaPedal/potenciaPedalEmPe); descendo mais rápido que o alvo, o pedal não
#     freia até o alvo. No plano (|sen θ| < 0,02) nada muda.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
NL = "\n"

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_v2.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skate.cs", [
 # S1 (causa3 + rodas exatas)
 ("                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; }",
  "                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; planoDestino = true; planoP = pD; planoN = nD; }"),
 ("            float extra = 0f; paredeQuadro = false;",
  "            float extra = 0f; paredeQuadro = false; planoDestino = false;"),
 ("            var flags = cc.Move(desl); flagsAnt = flags; extraAnt = extra; tContato += dt;",
  "            var flags = cc.Move(desl); flagsAnt = flags; extraAnt = extra; tContato += dt;" + NL +
  "            if (chao && !soCapsula) AssentarDepoisDoMove();                                    // P01 V2: corpo e rodas no chão do destino"),
 ("        bool paredeQuadro;",
  "        bool paredeQuadro; bool planoDestino; Vector3 planoP, planoN = Vector3.up;   // P01 V2: plano do chão do fim do passo" + NL +
  "        static readonly RaycastHit[] hitsAssentar = new RaycastHit[8];" + NL +
  "        /// <summary>P01 24/11 (V2): depois do cc.Move — (a) o corpo não fica abaixo do plano do chão do destino no x/z em que o CC parou" + NL +
  "        /// (num passo grande contra a rampa o CC não sobe tudo); (b) as 4 rodas, EXATAMENTE onde o Colocar vai pô-las (shape descido pela" + NL +
  "        /// normal a partir do corpo, com o caimento rotSolo), não ficam abaixo do chão na vertical. Só sobe, até 30 cm.</summary>" + NL +
  "        void AssentarDepoisDoMove()" + NL +
  "        {" + NL +
  "            if (planoDestino && planoN.y > 0.2f)" + NL +
  "            {" + NL +
  "                var X = transform.position; var Q = X - planoN * board.AlturaShape;" + NL +
  "                float yQ = planoP.y - (planoN.x * (Q.x - planoP.x) + planoN.z * (Q.z - planoP.z)) / planoN.y;" + NL +
  "                float falta = (yQ + planoN.y * board.AlturaShape) - X.y;" + NL +
  "                if (falta > 0.0005f && falta < 0.3f) MoverJogador(X + Vector3.up * falta);" + NL +
  "            }" + NL +
  "            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);" + NL +
  "            var baseRodas = transform.position - rot * Vector3.up * board.AlturaShape; float sobe = 0f;" + NL +
  "            foreach (var pr in board.PosRodas)" + NL +
  "            {" + NL +
  "                var w = baseRodas + rot * pr;" + NL +
  "                int m = Physics.RaycastNonAlloc(w + Vector3.up * 0.3f, Vector3.down, hitsAssentar, 0.35f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);" + NL +
  "                for (int i = 0; i < m; i++)" + NL +
  "                {" + NL +
  "                    var h = hitsAssentar[i]; if (h.collider == null || h.distance <= 0f || h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;" + NL +
  "                    sobe = Mathf.Max(sobe, h.point.y - w.y);" + NL +
  "                }" + NL +
  "            }" + NL +
  "            if (sobe > 0.0005f && sobe < 0.3f) MoverJogador(transform.position + Vector3.up * (sobe + 0.0005f));" + NL +
  "        }"),
 # S2
 ("            if (anim != Anim.Andar) Trocar(Anim.Andar);",
  "            if (anim != Anim.Andar) Trocar(Anim.Andar, anim != Anim.Remar && anim != Anim.RemarEntra && anim != Anim.RemarSai);   // P01 V2: vindo da remada, sem mistura (o pé que empurrava atravessava o shape)"),
 # S3
 ("        public float pesDistMin = 0.12f;",
  "        public float pesDistMin = 0.12f;" + NL + "        /// <summary>P01 V2: quantas vezes o AfastarPes abriu a perna (para o teste).</summary>" + NL + "        public int PesAfastados;"),
 ("                coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation;",
  "                coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation; PesAfastados++;"),
])

editar("Pedalar.cs", [
 # B5 (gravidade no chão inclinado também pedalando)
 ("        public float gravidadeRolar = 9.81f;",
  "        public float gravidadeRolar = 9.81f;" + NL +
  "        /// <summary>P01 V2: potência do pedal por kg (W/kg) ao SUBIR chão inclinado: a aceleração do pedal fica ≤ potência ÷ v." + NL +
  "        /// Sentado 6 W/kg (~450 W), em pé (Shift) 12 W/kg (~900 W, arrancada forte). No plano o pedal segue as taxas do AjustesBike.</summary>" + NL +
  "        public float potenciaPedal = 6f, potenciaPedalEmPe = 12f;"),
 ("            float vAntes = v;\n            v = Mathf.MoveTowards(v, alvo, taxa * dt);\n            if (pulando && frCru > -0.1f) v = vAntes;",
  "            float vAntes = v;" + NL +
  "            // P01 V2: gravidade ao longo do chão inclinado TAMBÉM pedalando (antes só com o W solto: a funbox ficava a 4,50 → 4,50 m/s)." + NL +
  "            bool rolaChao = !pulando && man == null && !descendo && cc.isGrounded; float syChao = 0f;" + NL +
  "            if (rolaChao) { bike.NoChao(transform.position, Tri.Rot(yaw), out var rotChao0); syChao = (rotChao0 * Vector3.forward).y; }" + NL +
  "            float taxaEf = taxa;" + NL +
  "            if (rolaChao && fr > 0.1f && syChao > 0.02f && v > 0f) taxaEf = Mathf.Min(taxa, (rp ? potenciaPedalEmPe : potenciaPedal) / Mathf.Max(1f, v));   // subindo: limitado pela potência" + NL +
  "            if (!(rolaChao && fr > 0.1f && syChao < -0.02f && v > alvo)) v = Mathf.MoveTowards(v, alvo, taxaEf * dt);         // descendo embalado: o pedal não freia" + NL +
  "            if (pulando && frCru > -0.1f) v = vAntes;"),
 ("            if (!pulando && man == null && frCru <= 0.1f && !descendo && cc.isGrounded)\n            {\n                bike.NoChao(transform.position, Tri.Rot(yaw), out var rotChao);\n                float sy = (rotChao * Vector3.forward).y;                                      // seno da inclinação no rumo\n                if (Mathf.Abs(v) > 0.3f || Mathf.Abs(sy) > 0.14f) v += -gravidadeRolar * sy * dt;\n            }",
  "            if (rolaChao)                                                                     // P01 V2: pedalando também (era frCru <= 0.1f)" + NL +
  "            {" + NL +
  "                float sy = syChao;                                                             // seno da inclinação no rumo" + NL +
  "                if (fr > 0.1f || Mathf.Abs(v) > 0.3f || Mathf.Abs(sy) > 0.14f) v += -gravidadeRolar * sy * dt;" + NL +
  "            }"),
 # B1
 ("            var flags = cc.Move(deslH + Vector3.up * (vyMedia * dt + subida));",
  "            // P01 V2: a roda da frente é sólida — só a cápsula do ciclista colidia e a roda (~0,55 m à frente) entrava no ledge/corrimão" + NL +
  "            bool frenteBateu = false; var deslOrig = deslH;" + NL +
  "            if (bike != null && deslH.sqrMagnitude > 1e-8f && !naRampa)" + NL +
  "            {" + NL +
  "                var cF = bike.transform.position + bike.transform.forward * bike.ZFrente + bike.transform.up * Bicicleta.RAIO_RODA; float dist = deslH.magnitude;" + NL +
  "                int nh = Physics.SphereCastNonAlloc(cF, Bicicleta.RAIO_RODA * 0.8f, deslH / dist, hitsFrente, dist + 0.01f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);" + NL +
  "                float menor = float.MaxValue; RaycastHit hf = default;" + NL +
  "                for (int i = 0; i < nh; i++) { var h = hitsFrente[i]; if (h.collider == null || h.distance <= 0f || h.normal.y >= 0.6f || h.collider.GetComponentInParent<Bicicleta>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue; if (h.distance < menor) { menor = h.distance; hf = h; } }" + NL +
  "                if (menor < dist) { deslH = deslH / dist * Mathf.Max(0f, menor - 0.005f); frenteBateu = true; bateu = true; bateuNormal = hf.normal; bateuPonto = hf.point; }" + NL +
  "            }" + NL +
  "            var flags = cc.Move(deslH + Vector3.up * (vyMedia * dt + subida));" + NL +
  "            if (frenteBateu) flags |= CollisionFlags.Sides;"),
 ("            if ((flags & CollisionFlags.Sides) != 0 && bateu) Batida(p0, deslH);",
  "            if ((flags & CollisionFlags.Sides) != 0 && bateu) Batida(p0, frenteBateu ? deslOrig : deslH);"),
 ("        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;",
  "        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;" + NL + "        static readonly RaycastHit[] hitsFrente = new RaycastHit[8];   // P01 V2: roda da frente sólida"),
 # B2
 ("                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) giroVis = 0f; else                 // P01: vai sair: sem a meia-volta no ar\n",
  ""),

 # B2b: logo depois de sair do vert para o deck, a bike (ainda na borda) entrava de novo na rampa e o Sondar a puxava 0,6 m para baixo
 #      (quarter W+Shift: −215 mm). Por 0,6 s depois da saída ela não entra na rampa.
 ("naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS);",
  "naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS); tSaiuVert = Time.time;"),
 ("            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0)) return false;",
  "            if (Time.time - tSaiuVert < 0.6f) return false;                                     // P01 V2: acabou de sair do vert para o deck" + NL +
  "            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0)) return false;"),
 ("        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;" + NL + "        static readonly RaycastHit[] hitsFrente",
  "        float tPuloRampa = 99f, rVh, tSaiuVert = -9f; const float RAMPA_PULO_BUFFER = 0.4f;" + NL + "        static readonly RaycastHit[] hitsFrente"),
])

editar("Bicicleta.cs", [
 ("            for (int k = -4; k <= 4; k++)", "            for (int k = -8; k <= 8; k++)"),
 ("                float dx = k * R * 0.24f;", "                float dx = k * R * 0.12f;                                                         // P01 V2: 17 amostras (3 cm)"),
])

editar("RampaSuperficie.cs", [
 ("                cf = cb + d * L;",
  "                cf = cb + d * L;" + NL +
  "                { var cf2 = cf; Afastar(ref cf2, d, Vector3.ProjectOnPlane(up, d).normalized, r); if ((cf2 - cf).sqrMagnitude > 1e-8f) { d = (cf2 - cb).normalized; cf = cb + d * L; } }   // P01 V2: a roda da frente também sai da malha"),
])
