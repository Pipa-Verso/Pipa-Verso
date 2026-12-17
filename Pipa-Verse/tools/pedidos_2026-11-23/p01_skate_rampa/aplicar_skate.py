# P01 23/11/2026: edições pontuais no Skate.cs (relê do disco; cada trecho tem de aparecer 1 vez). Só com as travas na mão.
import sys, shutil, datetime
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Skate.cs"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: F, A = sys.argv[1], sys.argv[2]   # ensaio a seco numa cópia
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, A + r"\Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_aplicar.cs")

def troca(velho, novo):
    global t
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")   # o Skate.cs é CRLF
    n = t.count(velho)
    if n != 1: sys.exit(f"ERRO: trecho aparece {n}x: {velho[:80]!r}")
    t = t.replace(velho, novo)

# 1) campos novos (ajustáveis no Inspector)
troca('''        [Header("Degrau / meio-fio (03/11/2026)")] public float degrauSobeMax = 0.22f;''',
'''        [Header("Degrau / meio-fio (03/11/2026)")] public float degrauSobeMax = 0.22f;
        /// <summary>23/11/2026 (P01, Eduardo: "pra subir essa rampinha aqui ele não tem força, tem que vir muito embalado"): gravidade
        /// (m/s²) da componente AO LONGO do chão quando o skate rola (chão inclinado, funbox, quarter, bowl). Era a gravidade do pulo
        /// do jogo (Jogador.gravidade = 22, 2,24× a real, para o pulo ser rápido): uma rampinha de 0,8 m "custava" como uma de 1,8 m
        /// (precisava de 5,9 m/s só para chegar ao topo). Rolando vale a real; no ar continua a do jogo.</summary>
        [Header("Rampa (P01 23/11/2026)")] public float gravidadeRolar = 9.81f;
        /// <summary>23/11/2026 (P01): face inclinada mais curta que isto (m) logo antes de um topo plano é chanfro do degrau (conta na
        /// altura dele); mais comprida é rampa (o topo dela NÃO é degrau). Antes o topo plano da funbox, visto da rampa, virava um
        /// "degrau" de 10–18 cm: o shape subia por uma rampa invisível acima da malha e perdia até 15% da velocidade.</summary>
        public float degrauChanfroMax = 0.25f;''')

# 2) gravidade ao longo do chão no rolar
troca('''                v += -g * frentePlano.y * dt;                                                 // gravidade ao longo da rampa''',
'''                v += -gravidadeRolar * frentePlano.y * dt;                                    // gravidade ao longo da rampa (P01: a real)''')

# 3) rampa de transição (T32): mesma gravidade do rolar; o atrito de rolamento fica o mesmo de antes (0,01 × g do jogo)
troca('''            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, g, ATRITO_ROLAR, ARRASTO, giroTruck, dt, out bool inverteu);''',
'''            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, gravidadeRolar, ATRITO_ROLAR * g / Mathf.Max(0.1f, gravidadeRolar), ARRASTO, giroTruck, dt, out bool inverteu);   // P01: gravidade real ao longo da rampa''')

# 4) SubidaDegrau: o degrau é um SALTO de altura entre sondas vizinhas (ou um chanfro curto), não a altura acumulada de uma rampa
troca('''            for (float s = 0f; s <= degrauNariz + L + 1e-4f; s += degrauPasso)
            {
                if (!Skateboard.Chao(centro + f * (roda + s), out float yN, out var nDeg)) continue;
                // T32 22/11: superfície inclinada à frente é RAMPA (o pé de um quarter/bank), não degrau: a física da rampa sobe por ela.
                // Antes o pé da curva (sobe > 22 cm num palmo) era lido como parede e o skate rebatia a 30% (vídeo do Eduardo).
                if (nDeg.y < 0.97f) continue;
                float h = yN - centro.y; if (h <= DEGRAU_MAX || h > 0.6f) continue;''',
'''            // P01 23/11: altura do chão da sonda anterior (yAnt) e começo da face inclinada atual (yIni/sIni). Com a roda já na rampa
            // (funbox, bank) a face começa "antes" (sIni = −99): o topo plano dela não é degrau.
            float yAnt = centro.y, yIni = float.NaN, sIni = 0f;
            if (Skateboard.Chao(centro + f * Mathf.Max(0f, roda - degrauPasso), out float y0, out var n0)) { yAnt = y0; if (n0.y < 0.97f) { yIni = y0; sIni = -99f; } }
            for (float s = 0f; s <= degrauNariz + L + 1e-4f; s += degrauPasso)
            {
                if (!Skateboard.Chao(centro + f * (roda + s), out float yN, out var nDeg)) continue;
                // T32 22/11: superfície inclinada à frente é RAMPA (o pé de um quarter/bank), não degrau: a física da rampa sobe por ela.
                // Antes o pé da curva (sobe > 22 cm num palmo) era lido como parede e o skate rebatia a 30% (vídeo do Eduardo).
                if (nDeg.y < 0.97f) { if (float.IsNaN(yIni)) { yIni = yAnt; sIni = s; } yAnt = yN; continue; }
                // P01 23/11: a altura do degrau é o salto desde a sonda anterior; um chanfro curto (≤ degrauChanfroMax) antes do topo
                // conta junto. Antes era a altura acima da roda: no fim da rampa da funbox o topo plano virava degrau.
                float baseY = yAnt;
                if (!float.IsNaN(yIni)) { if (s - sIni <= degrauChanfroMax) baseY = yIni; yIni = float.NaN; }
                yAnt = yN;
                float h = yN - baseY; if (h <= DEGRAU_MAX || h > 0.6f) continue;''')

open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Skate.cs")
