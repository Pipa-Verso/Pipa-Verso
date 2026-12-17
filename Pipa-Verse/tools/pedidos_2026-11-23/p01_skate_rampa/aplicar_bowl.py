# P01 23/11/2026 (2ª parte, medida no Play): bowl e saída da rampa. Edições pontuais em RampaSuperficie.cs, Skate.cs e Pedalar.cs.
# Ensaio a seco: python aplicar_bowl.py <pasta_com_as_3_copias> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_bowl.cs")))
    for velho, novo in trocas:
        velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

# 1) RampaSuperficie.Passo: borda convexa DESCENDO (entrada do bowl): gruda na rampa logo abaixo em vez de voar por cima dela
editar("RampaSuperficie.cs", [(
'''            if (!Sondar(alvo, n, out var p1, out var n1) || Vector3.Angle(n1, n) > NORMAL_MAX || (p1 - alvo).magnitude > 0.3f + v * dt)
                return t.y > LIP_TY ? 1 : 2;''',
'''            if (!Sondar(alvo, n, out var p1, out var n1) || Vector3.Angle(n1, n) > NORMAL_MAX || (p1 - alvo).magnitude > 0.3f + v * dt)
            {
                // P01 23/11: borda convexa descendo (a entrada do bowl, o "drop-in"): logo abaixo do alvo, na vertical, há uma rampa
                // que DESCE no rumo (normal virada para a frente, até ~75°) e perto (≤ 0,35 m + v·dt) → a roda acompanha a borda e o
                // skate/bike desce a rampa ganhando velocidade. Antes voava por cima da transição e caía 2 m no fundo do bowl sem
                // ganhar nada (e depois não tinha velocidade para sair). Acima de ROLL_IN_VMAX sai no ar como antes.
                if (t.y <= 0.1f && v <= ROLL_IN_VMAX && ChaoVertical(alvo, out var p2, out var n2) && alvo.y - p2.y <= 0.35f + v * dt
                    && n2.y >= 0.25f && Vector3.Dot(n2, t) > 0.05f)
                {
                    var t2 = Vector3.ProjectOnPlane(t, n2); if (t2.sqrMagnitude > 1e-6f) { p = p2; n = n2; t = t2.normalized; return 0; }
                }
                return t.y > LIP_TY ? 1 : 2;
            }'''), (
'''        public const float LIP_TY = 0.35f;''',
'''        public const float LIP_TY = 0.35f;
        /// <summary>P01 23/11: até esta velocidade (m/s) o veículo acompanha uma borda convexa que desce para uma rampa (drop-in).</summary>
        public const float ROLL_IN_VMAX = 7.5f;''')])

# 2) Skate: Espaço na rampa = ollie para fora no lábio (sai com o embalo e cai no deck). Sem Espaço volta pela mesma rampa (T32).
editar("Skate.cs", [(
'''            if (naRampa) { AtualizarRampa(dt, g, ld); return; }                               // T32 22/11: colado na rampa de transição''',
'''            if (naRampa) { tPuloRampa = quer ? 0f : tPuloRampa + dt; AtualizarRampa(dt, g, ld); return; }   // T32 22/11: colado na rampa de transição (P01: Espaço guardado p/ o lábio)'''), (
'''        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH;''',
'''        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH;
        /// <summary>P01 23/11: tempo (s) desde o último Espaço na rampa; até RAMPA_PULO_BUFFER antes do lábio vira ollie para fora.</summary>
        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f, RAMPA_POP = 1.5f;'''), (
'''            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)''',
'''            if (r == 1 && tPuloRampa <= RAMPA_PULO_BUFFER)
            {   // P01 23/11: Espaço perto do lábio = ollie para fora: sai com o embalo (a parte horizontal leva ao deck/borda do bowl)
                naRampa = false; tPuloRampa = 99f; var hS = rT; hS.y = 0f;
                if (hS.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hS.normalized);
                vy = v * rT.y + RAMPA_POP; v *= hS.magnitude; noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
                dtAnim = dt; Colocar(); return;
            }
            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)''')])

# 3) Bike: entra no modo rampa já no plano com a borda de uma rampa logo à frente (bowl), fica nele até a borda, e Espaço no
#    lábio = sai com o embalo (como o skate)
editar("Pedalar.cs", [(
'''            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0) || n0.y >= RampaSuperficie.ENTRA_PE_NY) return false;''',
'''            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0)) return false;
            // P01 23/11: no plano só entra com a borda de uma rampa de verdade logo à frente (entrada do bowl: desce colado nela)
            if (n0.y >= RampaSuperficie.ENTRA_PE_NY && !RampaSuperficie.RampaAFrente(p0, Tri.Frente(yaw) * Mathf.Sign(v), 0.35f + Mathf.Abs(v) * Time.deltaTime, RampaSuperficie.ENTRA_NY)) return false;'''), (
'''            if (naRampa || (fase == Fase.Andando && man == null && !pulando && empina <= 0.001f && cc.isGrounded && EntrarRampa())) { pular = false; AtualizarRampa(dt, ld); return; }''',
'''            if (naRampa || (fase == Fase.Andando && man == null && !pulando && empina <= 0.001f && cc.isGrounded && EntrarRampa())) { tPuloRampa = (pular || PularTeste) ? 0f : tPuloRampa + dt; pular = false; PularTeste = false; AtualizarRampa(dt, ld); return; }'''), (
'''        float rVy, rH, giroVis, giroVisVel, thetaRampa;''',
'''        float rVy, rH, giroVis, giroVisVel, thetaRampa;
        /// <summary>P01 23/11: tempo (s) desde o último Espaço na rampa; até RAMPA_PULO_BUFFER antes do lábio a bike sai com o embalo.</summary>
        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f;'''), (
'''            if (r == 1)
            {   // passou do lábio: sobe reto, gira 180° no ar (no tempo do voo) e volta para a rampa''',
'''            if (r == 1 && tPuloRampa <= RAMPA_PULO_BUFFER) r = 2;                               // P01 23/11: Espaço no lábio = sai com o embalo
            if (r == 1)
            {   // passou do lábio: sobe reto, gira 180° no ar (no tempo do voo) e volta para a rampa'''), (
'''            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f) { naRampa = false; vy = -1f; }   // de volta ao chão: física de sempre''',
'''            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f && !RampaSuperficie.RampaAFrente(transform.position, rT, 0.3f + v * dt, RampaSuperficie.ENTRA_PE_NY)) { naRampa = false; vy = -1f; }   // de volta ao chão: física de sempre (P01: com a borda do bowl logo à frente segue colado)''')])
