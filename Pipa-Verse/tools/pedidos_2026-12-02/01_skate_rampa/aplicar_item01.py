# Item 01 (02/12/2026): aplica no Skate.cs a meia-volta de 180° na rampa e a remada no sentido do skate.
# Uso: python aplicar_item01.py <caminho do Skate.cs>   (falha sem gravar se algum trecho não bater exatamente 1 vez)
import io, sys

p = sys.argv[1]
raw = open(p, 'rb').read()
bom = raw.startswith(b'\xef\xbb\xbf')
s = raw.decode('utf-8-sig').replace('\r\n', '\n')

def rep(a, b):
    global s
    c = s.count(a)
    if c != 1:
        raise SystemExit('trecho encontrado %d vezes: %r' % (c, a[:90]))
    s = s.replace(a, b)

# zera a meia-volta ao montar / descer / encaixar no trilho
rep("noAr = false; fase = Fase.Andando; naRampa = false; rampaVert = false;\n",
    "noAr = false; fase = Fase.Andando; naRampa = false; rampaVert = false; giroVis = 0f;\n")
rep("truquePendente = null; naRampa = false; rampaVert = false;\n            b.Montar(false);",
    "truquePendente = null; naRampa = false; rampaVert = false; giroVis = 0f;\n            b.Montar(false);")
rep("grindando = true; noAr = false; vy = 0f; fakie = false; decolou = false;",
    "grindando = true; noAr = false; vy = 0f; fakie = false; decolou = false; giroVis = 0f;")

# decaimento da meia-volta, todo quadro
rep("float dt = Mathf.Min(Time.deltaTime, 0.1f); tSaidaGrind += dt;\n",
    "float dt = Mathf.Min(Time.deltaTime, 0.1f); tSaidaGrind += dt;\n"
    "            giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);                        // 02/12 (item 01): meia-volta visível\n")

# campos
rep("        bool naRampa, rampaVert; Vector3 rP,",
"""        // 02/12/2026 (item 01, Eduardo: "a animação do skate na pista ali na rampa tá bugada, não tá tendo o giro, aí ela rema pra
        // frente mas tá indo pra trás"): parar no alto (ou voltar do vert) NÃO vira mais fakie (descia de costas e, no chão, remava
        // para o lado contrário ao que o skate andava). Agora é meia-volta de 180° (shape e corpo juntos), como a bike (Pedalar.cs):
        // giroVis (graus) é quanto falta girar, em volta da normal do shape; vai a 0 em GIRO_RAMPA s (no vert, no tempo do voo).
        const float GIRO_RAMPA = 0.3f;
        float giroVis, giroVisVel = 180f / GIRO_RAMPA;
        /// <summary>02/12 (item 01): começa a meia-volta visível (o rumo físico já foi virado); tempo = duração (s).</summary>
        void MeiaVolta(float tempo) { giroVis = 180f; giroVisVel = 180f / Mathf.Max(GIRO_RAMPA, tempo); }
        /// <summary>02/12 (item 01): parte da meia-volta que ainda falta (local, em volta do "cima" do shape).</summary>
        Quaternion GiroLocal => giroVis > 0.01f ? Quaternion.AngleAxis(giroVis, Vector3.up) : Quaternion.identity;
        bool naRampa, rampaVert; Vector3 rP,""")

# EntrarRampa: entrou de ré
rep("            if (v < 0f) { fakie = !fakie; yaw += Mathf.PI; v = -v; }                          // entrou rolando de costas: segue em fakie\n",
    "            if (v < 0f) { yaw += Mathf.PI; v = -v; MeiaVolta(GIRO_RAMPA); }                   // entrou rolando de costas: meia-volta e segue de frente (02/12, item 01)\n")

# vert: gira 180° no ar
rep("rotSolo = RampaSuperficie.RotVert(lipT, lipN, 0f, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe",
    "rotSolo = RampaSuperficie.RotVert(-lipT, lipN, giroVis, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe e gira 180° no ar (02/12, item 01)")
rep("""                // voltou ao lábio: desce a mesma rampa de costas (fakie), com a velocidade da subida
                rampaVert = false; rH = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;
                fakie = !fakie; yaw += Mathf.PI;
""", """                // voltou ao lábio: já girou 180° no ar — desce a mesma rampa DE FRENTE, com a velocidade da subida (02/12, item 01:
                // antes alternava o fakie e descia de costas)
                rampaVert = false; rH = 0f; giroVis = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;
                yaw += Mathf.PI;
""")

# parou no alto
rep("            if (inverteu) { fakie = !fakie; yaw += Mathf.PI; }                               // parou no alto: volta de costas (fakie)\n",
    "            if (inverteu) { yaw += Mathf.PI; MeiaVolta(GIRO_RAMPA); }                          // parou no alto: meia-volta e desce de frente (02/12, item 01; era fakie, de costas)\n")

# entrando no vert: meia-volta no tempo do voo
rep("                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += RAMPA_POP;                // P01: Espaço no lábio = pop do ollie (ollie out)\n",
    "                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) rVy += RAMPA_POP;                // P01: Espaço no lábio = pop do ollie (ollie out)\n"
    "                MeiaVolta(2f * Mathf.Max(0f, rVy) / Mathf.Max(0.1f, g));                     // 02/12 (item 01): gira 180° no tempo do voo do vert\n")

# saiu pela beirada
rep("                naRampa = false; var h = rT; h.y = 0f;\n                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);",
    "                naRampa = false; giroVis = 0f; var h = rT; h.y = 0f;\n                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);")

# assentar no rumo visível
rep("            RampaSuperficie.Assentar(rP, rT, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot, 0.03f);",
    "            var tVis = giroVis > 0.01f ? Quaternion.AngleAxis(giroVis, rN) * rT : rT;          // 02/12 (item 01): meia-volta visível (rodas assentadas no rumo em que o shape está)\n"
    "            RampaSuperficie.Assentar(rP, tVis, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot, 0.03f);")

# só sai da rampa com o giro pronto
rep("            if (rN.y >= RampaSuperficie.SAI_NY && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY))\n            { naRampa = false;",
    "            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * Mathf.Max(dt, 0.1f), RampaSuperficie.ENTRA_PE_NY))\n            { naRampa = false;")

# SairDoVert
rep("            naRampa = false; rampaVert = false; tPuloRampa = 99f; yaw = Tri.YawDe(fS);\n",
    "            naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS);\n")

# Colocar: shape fora da rampa
rep("""            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);
            if (tSaidaGrind < TRANS)""", """            var rot = rotSolo * (fakie != shapeVirado ? MEIA_VOLTA : Quaternion.identity);
            if (!naRampa) rot *= GiroLocal;                                                   // 02/12 (item 01): meia-volta visível (na rampa já vem no rotSolo)
            if (tSaidaGrind < TRANS)""")

# Animar: remada de fakie
rep("                    else if (!noAr && !naRampa && rp && !desc && v < TetoRemada) Trocar(Anim.RemarEntra);    // T32: nem rema\n",
"""                    else if (!noAr && !naRampa && rp && !desc && v < TetoRemada)                              // T32: nem rema
                    {
                        // 02/12 (item 01): de fakie o clipe da remada empurra para o lado contrário ao que o skate anda ("rema pra
                        // frente mas tá indo pra trás") — primeiro meia-volta (shape e corpo juntos), depois rema de frente
                        if (fakie) { fakie = false; MeiaVolta(GIRO_RAMPA); }
                        else if (giroVis <= 0.5f) Trocar(Anim.RemarEntra);
                    }
""")

# Animar: corpo fora da rampa
rep("            var rotCorpo = naRampa ? rotSolo * (fakie ? MEIA_VOLTA : Quaternion.identity) : Quaternion.FromToRotation(Vector3.up, normalCorpo) * Tri.Rot(YawCorpo);   // 01/12: normalCorpo (suave, ±20°)\n",
    "            var rotCorpo = naRampa ? rotSolo * (fakie ? MEIA_VOLTA : Quaternion.identity) : Quaternion.FromToRotation(Vector3.up, normalCorpo) * Tri.Rot(YawCorpo);   // 01/12: normalCorpo (suave, ±20°)\n"
    "            if (!naRampa && !grindando) rotCorpo *= GiroLocal;                                // 02/12 (item 01): meia-volta visível (na rampa já vem no rotSolo)\n")

out = s.replace('\n', '\r\n').encode('utf-8')
open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + out)
print('aplicado')
