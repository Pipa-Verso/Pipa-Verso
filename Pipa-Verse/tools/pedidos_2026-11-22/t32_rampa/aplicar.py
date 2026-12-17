# T32 (22/11/2026): edições pontuais (âncoras) em Skate.cs, Pedalar.cs e QuedaBicicleta.cs + RampaSuperficie.cs novo.
# Rodar SÓ com tools/.trava_unity e tools/.trava_codigo nas mãos e o editor fora do Play. Faz a cópia datada antes.
import os, shutil, sys, datetime
R = "D:/Pipa Verse/Pipa-Verse"; S = R + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"; T = R + "/tools/pedidos_2026-11-22/t32_rampa/"
if os.environ.get("T32_SECO"): S = os.environ["T32_SECO"] + "/Scripts/"   # simulação numa cópia
hora = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
ARQ = {"Skate": S + "Skate.cs", "Pedalar": S + "Pedalar.cs", "Queda": S + "GTA4/Corpo/QuedaBicicleta.cs"}
for k, f in ARQ.items():
    if not os.environ.get("T32_SECO"): shutil.copy2(f, T + "antes/" + os.path.basename(f).replace(".cs", f"_{hora}.cs"))

def troca(txt, a, b, nome):
    n = txt.count(a)
    if n != 1: sys.exit(f"ÂNCORA {nome}: {n} ocorrências")
    return txt.replace(a, b)

# ------------------------------------------------------------------ Skate.cs
f = ARQ["Skate"]; s = open(f, encoding="utf-8").read()
if "AtualizarRampa" in s: sys.exit("Skate.cs já tem a rampa")
s = troca(s, "            if (grindando) { AtualizarGrind(dt, g, quer); return; }\n",
 "            if (grindando) { AtualizarGrind(dt, g, quer); return; }\n"
 "            if (naRampa) { AtualizarRampa(dt, g, ld); return; }                               // T32 22/11: colado na rampa de transição\n", "sk1")
s = troca(s, "            if (chao) { normalSolo = soCapsula ? Vector3.up : normal; rotSolo = soCapsula ? rotYaw : rotCaimento; }\n",
 "            if (chao) { normalSolo = soCapsula ? Vector3.up : normal; rotSolo = soCapsula ? rotYaw : rotCaimento; }\n"
 "            // T32 22/11: chão a mais de ~26° embaixo das rodas (quarter/half-pipe) → anda colado na superfície (AtualizarRampa)\n"
 "            if (chao && !soCapsula && rodasNoChao >= 2 && normal.y < RampaSuperficie.ENTRA_NY && anim != Anim.Pop && anim != Anim.Ar && anim != Anim.Manual\n"
 "                && EntrarRampa(noChao - normal * board.AlturaOrigem, normal)) { AtualizarRampa(dt, g, ld); return; }\n", "sk2")
s = troca(s, "                    if (!noAr && fr < -0.1f && Mathf.Abs(v) > 0.3f) Trocar(Anim.Frear);\n                    else if (!noAr && rp && !desc && v < TetoRemada) Trocar(Anim.RemarEntra);\n",
 "                    if (!noAr && !naRampa && fr < -0.1f && Mathf.Abs(v) > 0.3f) Trocar(Anim.Frear);          // T32: na rampa não freia com o pé\n"
 "                    else if (!noAr && !naRampa && rp && !desc && v < TetoRemada) Trocar(Anim.RemarEntra);    // T32: nem rema\n", "sk3")
s = troca(s, "            var rotCorpo = Quaternion.FromToRotation(Vector3.up, normalSolo) * Tri.Rot(YawCorpo);\n",
 "            // T32 22/11: na rampa o corpo vai no referencial do shape assentado (rumo × normal), como no chão\n"
 "            var rotCorpo = naRampa ? rotSolo * (fakie ? MEIA_VOLTA : Quaternion.identity) : Quaternion.FromToRotation(Vector3.up, normalSolo) * Tri.Rot(YawCorpo);\n", "sk4")
s = troca(s, "            v = 0f; vy = 0f; inclina = 0f; inclinaVel = 0f; rodas = 0f; tRemada = -1f; noAr = false; fase = Fase.Andando;\n",
 "            v = 0f; vy = 0f; inclina = 0f; inclinaVel = 0f; rodas = 0f; tRemada = -1f; noAr = false; fase = Fase.Andando; naRampa = false; rampaVert = false;\n", "sk5")
s = troca(s, "            var b = board; board = null; grindando = false; grindArmado = null; TempoDesceu = Time.time; extraAnt = 0f; tPreso = 0f; truquePendente = null;\n",
 "            var b = board; board = null; grindando = false; grindArmado = null; TempoDesceu = Time.time; extraAnt = 0f; tPreso = 0f; truquePendente = null; naRampa = false; rampaVert = false;\n", "sk6")
BLOCO_SK = r'''
        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)
        // Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem de bike ... ele deveria, quando vir na rampa, subir
        // a rampa e descer na mesma rampa". Causa: o chão era lido por raios VERTICAIS a partir do pé (o curso de 5 cm medido na
        // vertical: acima de ~45° as rodas "saíam do chão") e o movimento era o do CharacterController em pé (a cápsula bate na
        // curva como numa parede). Agora, com o chão a mais de ~26°, o skate anda COLADO na superfície (RampaSuperficie): sonda
        // pela normal da rampa, rodas de trás e da frente assentadas na malha, gravidade ao longo da rampa (perde velocidade
        // subindo), a componente de lado curva o rumo para baixo; parou no alto → volta de costas pela mesma rampa (fakie, como
        // no skate de verdade); passou do lábio → sobe reto e cai de volta na rampa (vert). Abaixo de ~18° volta à física de sempre.
        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH;
        /// <summary>T32: andando colado numa rampa de transição (ou no ar reto acima do lábio dela).</summary>
        public bool NaRampa => naRampa;
        /// <summary>T32: no ar reto acima do lábio da rampa (vert).</summary>
        public bool NoVert => naRampa && rampaVert;

        bool EntrarRampa(Vector3 centro, Vector3 normal)
        {
            if (!RampaSuperficie.Sondar(centro, normal, out var p, out var n)) return false;
            if (v < 0f) { fakie = !fakie; yaw += Mathf.PI; v = -v; }                          // entrou rolando de costas: segue em fakie
            var t = Vector3.ProjectOnPlane(Tri.Frente(yaw), n); if (t.sqrMagnitude < 1e-4f) return false;
            rP = p; rN = n; rT = t.normalized; naRampa = true; rampaVert = false; extraAnt = 0f; tRemada = -1f; noAr = false; vy = 0f;
            if (anim != Anim.Andar) Trocar(Anim.Andar);
            return true;
        }

        void AtualizarRampa(float dt, float g, float ld)
        {
            if (rampaVert)
            {
                float vy0 = rVy; rVy -= g * dt; rH += 0.5f * (vy0 + rVy) * dt;
                if (rH > 0f || rVy >= 0f) { MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return; }
                // voltou ao lábio: desce a mesma rampa de costas (fakie), com a velocidade da subida
                rampaVert = false; rH = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;
                fakie = !fakie; yaw += Mathf.PI;
            }
            // trucks: inclinar vira também na rampa (kingpin 35°, mesma conta do chão)
            float inclinaAlvo = v > 0.05f ? -ld * INCLINA_MAX : 0f;
            inclina = Mathf.SmoothDamp(inclina, inclinaAlvo, ref inclinaVel, INCLINA_TEMPO, Mathf.Infinity, dt);
            float giroTruck = 0f;
            if (v > 0.05f && Mathf.Abs(inclina) > 0.01f)
            {
                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad)) * Mp("trucks");
                float omega = Mathf.Min(2f * v * Mathf.Tan(delta) / board.EntreEixos, ADERENCIA_G * Mp("rodas") * g / Mathf.Max(v, 0.5f));
                giroTruck = -Mathf.Sign(inclina) * omega;                                    // inclinação + = esquerda; giro + = direita
            }
            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, g, ATRITO_ROLAR, ARRASTO, giroTruck, dt, out bool inverteu);
            if (inverteu) { fakie = !fakie; yaw += Mathf.PI; }                               // parou no alto: volta de costas (fakie)
            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                dtAnim = dt; Colocar(); return;
            }
            if (r == 2)
            {   // perdeu a superfície pela beirada (lado da rampa): segue no ar de sempre
                naRampa = false; var h = rT; h.y = 0f;
                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);
                vy = v * rT.y; v *= h.magnitude; noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
                dtAnim = dt; Colocar(); return;
            }
            // rodas de trás e da frente na malha (centro de cada roda a um raio dela)
            float cz = board.CentroRodas.z, meio = board.EntreEixos * 0.5f;
            RampaSuperficie.Assentar(rP, rT, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot);
            rotSolo = rot; normalSolo = rot * Vector3.up;
            var hz = rT; hz.y = 0f; if (hz.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hz.normalized);
            MoverJogador(baseRodas + normalSolo * board.AlturaShape);
            rodas += v / board.RaioRoda * dt;
            if (rN.y >= RampaSuperficie.SAI_NY) naRampa = false;                              // de volta ao chão: física de sempre
            dtAnim = dt; Colocar();
            if (medirContatos) MedirContatos();
        }
'''
s = troca(s, "        public bool medirContatos = true;\n", "        public bool medirContatos = true;\n" + BLOCO_SK, "sk7")
s = troca(s, "                if (!Skateboard.Chao(centro + f * (roda + s), out float yN, out _)) continue;\n",
 "                if (!Skateboard.Chao(centro + f * (roda + s), out float yN, out var nDeg)) continue;\n"
 "                // T32 22/11: superfície inclinada à frente é RAMPA (o pé de um quarter/bank), não degrau: a física da rampa sobe por ela.\n"
 "                // Antes o pé da curva (sobe > 22 cm num palmo) era lido como parede e o skate rebatia a 30% (vídeo do Eduardo).\n"
 "                if (nDeg.y < 0.97f) continue;\n", "sk8")
open(f, "w", encoding="utf-8").write(s)

# ------------------------------------------------------------------ Pedalar.cs
f = ARQ["Pedalar"]; s = open(f, encoding="utf-8").read()
if "AtualizarRampa" in s: sys.exit("Pedalar.cs já tem a rampa")
s = troca(s, "            if (fase == Fase.Montando) { Colocar(); return; }\n",
 "            if (fase == Fase.Montando) { Colocar(); return; }\n"
 "            // T32 22/11: rampa de transição (quarter/half-pipe) → anda colado na superfície (AtualizarRampa)\n"
 "            if (naRampa || (fase == Fase.Andando && man == null && !pulando && empina <= 0.001f && cc.isGrounded && EntrarRampa())) { pular = false; AtualizarRampa(dt, ld); return; }\n", "pd1")
s = troca(s, "            var noChao = bike.NoChao(transform.position, rotCorpo, out var rotCaimento);\n",
 "            Vector3 noChao; Quaternion rotCaimento;                                            // T32 22/11: na rampa, as rodas assentadas na malha\n"
 "            if (naRampa) { noChao = rampaOrigem; rotCaimento = rampaRot; } else noChao = bike.NoChao(transform.position, rotCorpo, out rotCaimento);\n", "pd2")
s = troca(s, "            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f;\n",
 "            pulando = false; noAr = false; decolou = false; empina = 0f; vLadoAr = Vector3.zero; hopMeioFio = false; saiPulo = 0f; naRampa = false; rampaVert = false; giroVis = 0f;\n", "pd3")
s = troca(s, "            var b = bike; bike = null;\n", "            var b = bike; bike = null; naRampa = false; rampaVert = false; giroVis = 0f;\n", "pd4")
BLOCO_PD = r'''        // ================================================================ RAMPA DE TRANSIÇÃO (T32, 22/11/2026)
        // Eduardo: "não dá pra andar direito na rampa da pista nem de skate e nem de bike ... subir a rampa e descer na mesma rampa".
        // Causa: a bike andava com o CharacterController em pé e velocidade da tecla (sem gravidade ao longo da rampa): na curva a
        // cápsula parava como numa parede (slopeLimit 50°) e o chão era lido na vertical. Agora, com o chão a mais de ~26°, a bike
        // anda COLADA na superfície (RampaSuperficie): as duas rodas assentadas na malha, gravidade ao longo da rampa (perde
        // velocidade subindo, não pedala na curva), parou no alto → meia-volta em GIRO_RAMPA s e desce de frente pela mesma rampa;
        // passou do lábio → sobe reto girando 180° no ar e volta para a rampa. Abaixo de ~18° volta à física de sempre.
        const float GIRO_RAMPA = 0.3f, ATRITO_RAMPA = 0.008f;
        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz, rampaOrigem; Quaternion rampaRot = Quaternion.identity;
        float rVy, rH, giroVis, giroVisVel, thetaRampa;
        /// <summary>T32: andando colado numa rampa de transição (ou no ar reto acima do lábio dela).</summary>
        public bool NaRampa => naRampa;
        /// <summary>T32: no ar reto acima do lábio da rampa (vert).</summary>
        public bool NoVert => naRampa && rampaVert;
        /// <summary>T32: velocidade da bike (m/s, ao longo do rumo).</summary>
        public float Velocidade => v;

        bool EntrarRampa()
        {
            if (!RampaSuperficie.ChaoVertical(transform.position, out var p0, out var n0) || n0.y >= RampaSuperficie.ENTRA_NY) return false;
            if (!RampaSuperficie.Sondar(p0, n0, out var p, out var n)) return false;
            giroVis = 0f;
            if (v < 0f) { yaw += Mathf.PI; v = -v; giroVis = 180f; giroVisVel = 180f / GIRO_RAMPA; }   // entrou de ré: meia-volta
            var t = Vector3.ProjectOnPlane(Tri.Frente(yaw), n); if (t.sqrMagnitude < 1e-4f) return false;
            rP = p; rN = n; rT = t.normalized; naRampa = true; rampaVert = false; vy = -1f; parado = 0f; semPedalar = 0f; tPreso = 0f;
            thetaRampa = theta + Mathf.Repeat(THETA_PULO - theta, 2f * Mathf.PI);           // pedais na horizontal (desce sem pedalar)
            return true;
        }

        void AtualizarRampa(float dt, float ld)
        {
            float g = j.gravidade;
            guidao = Mathf.MoveTowards(guidao, Mathf.Clamp(ld, -1f, 1f), aj.respostaGuidao * dt);
            inclina = Mathf.MoveTowards(inclina, 0f, aj.taxaInclinar * dt);
            if (rampaVert)
            {
                float vy0 = rVy; rVy -= g * dt; rH += 0.5f * (vy0 + rVy) * dt;
                giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);
                if (rH > 0f || rVy >= 0f)
                {
                    rampaOrigem = lipRaiz + Vector3.up * rH;
                    rampaRot = Quaternion.LookRotation(Quaternion.AngleAxis(giroVis, lipN) * -lipT, lipN);
                    MoverJogador(rampaOrigem); RodasRampa(dt); Colocar(); return;
                }
                rampaVert = false; rH = 0f; giroVis = 0f; v = -rVy / Mathf.Max(0.3f, lipT.y); rP = lipP; rN = lipN; rT = -lipT;   // voltou ao lábio, já de frente para baixo
            }
            float giroGuidao = guidao * aj.giroLento * Mathf.Deg2Rad * Mp("guidao");          // A/D curva na rampa (+ = direita)
            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, g, ATRITO_RAMPA, 0f, giroGuidao, dt, out bool inverteu);
            if (inverteu) { giroVis = 180f; giroVisVel = 180f / GIRO_RAMPA; }                 // parou no alto: meia-volta e desce de frente
            if (r == 1)
            {   // passou do lábio: sobe reto, gira 180° no ar (no tempo do voo) e volta para a rampa
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                giroVis = 180f; giroVisVel = 180f / Mathf.Max(0.3f, 2f * rVy / g);
                rampaRot = Quaternion.LookRotation(lipT, lipN); RodasRampa(dt); Colocar(); return;
            }
            if (r == 2)
            {   // perdeu a superfície pela beirada (lado da rampa): segue no ar de sempre (CharacterController)
                naRampa = false; giroVis = 0f; var h = rT; h.y = 0f;
                if (h.sqrMagnitude > 0.01f) yaw = Tri.YawDe(h.normalized);
                vy = v * rT.y; v *= h.magnitude; Colocar(); return;
            }
            giroVis = Mathf.MoveTowards(giroVis, 0f, giroVisVel * dt);
            var hz = rT; hz.y = 0f; if (hz.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hz.normalized);
            var tVis = Quaternion.AngleAxis(giroVis, rN) * rT;                                  // meia-volta visível
            RampaSuperficie.Assentar(rP, tVis, rN, bike.ZTras, bike.ZFrente, Bicicleta.RAIO_RODA, out rampaOrigem, out rampaRot);
            MoverJogador(rampaOrigem);
            RodasRampa(dt);
            if (rN.y >= RampaSuperficie.SAI_NY && giroVis <= 0.5f) { naRampa = false; vy = -1f; }   // de volta ao chão: física de sempre
            Colocar();
        }

        /// <summary>T32: rodas pela velocidade, pedais vão à horizontal e ficam (desce a rampa sem pedalar).</summary>
        void RodasRampa(float dt)
        {
            if (!rampaVert) roda += v / Bicicleta.RAIO_RODA * dt;
            theta = Mathf.MoveTowards(theta, thetaRampa, CADENCIA_MAX * dt);
            parado = 0f; semPedalar = 0f; saiPulo = Mathf.MoveTowards(saiPulo, 0f, dt * 30f / MISTURA_PULO);
            emPe = Mathf.MoveTowards(emPe, Mathf.InverseLerp(EM_PE_DE, EM_PE_ATE, Mathf.Abs(v)), dt / 0.4f);
            sprint = Mathf.MoveTowards(sprint, 0f, dt / 0.4f);
        }

'''
s = troca(s, "        void AplicarGuidao()", BLOCO_PD + "        void AplicarGuidao()", "pd5")
open(f, "w", encoding="utf-8").write(s)

# ------------------------------------------------------------------ QuedaBicicleta.cs
f = ARQ["Queda"]; s = open(f, encoding="utf-8").read()
s = troca(s, "            if (!Montado || (sk != null && sk.Grindando)) { temAnt = false; tMaisAlta = -9f; return; }\n",
 "            // T32 22/11: na rampa de transição a velocidade HORIZONTAL cai subindo a curva (e zera no ar reto do lábio) sem batida nenhuma\n"
 "            if (!Montado || (sk != null && (sk.Grindando || sk.NaRampa)) || (pd != null && pd.NaRampa)) { temAnt = false; tMaisAlta = -9f; return; }\n", "qb1")
open(f, "w", encoding="utf-8").write(s)

shutil.copy2(T + "novo/RampaSuperficie.cs", S + "RampaSuperficie.cs")
print("ok", hora)
