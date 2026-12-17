# P01 23/11/2026: patch CANDIDATO da bike (Pedalar.cs), aplicado só se a medida do Play mostrar que a bike perde força.
# Edições pontuais, relendo o arquivo do disco; cada trecho tem de aparecer 1 vez. Só com as travas na mão.
# Ensaio a seco: python aplicar_bike.py <cópia.cs> <pasta_antes>
import sys, shutil, datetime
F = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Pedalar.cs"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: F, A = sys.argv[1], sys.argv[2]
t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, A + r"\Pedalar_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_aplicar.cs")

def troca(velho, novo):
    global t
    velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")   # o Pedalar.cs é CRLF
    n = t.count(velho)
    if n != 1: sys.exit(f"ERRO: trecho aparece {n}x: {velho[:80]!r}")
    t = t.replace(velho, novo)

# 1) campo: gravidade do rolar (a mesma do Skate.gravidadeRolar)
troca('''        public float velNormal = 4.5f, velRapida = 11f, velRe = 1.5f, acelera = 3f, freia = 6f, solta = 1.5f, giroMax = 80f;''',
'''        public float velNormal = 4.5f, velRapida = 11f, velRe = 1.5f, acelera = 3f, freia = 6f, solta = 1.5f, giroMax = 80f;
        /// <summary>23/11/2026 (P01): gravidade (m/s²) da componente AO LONGO da rampa de transição (quarter, bowl). Era a do pulo do
        /// jogo (Jogador.gravidade = 22, 2,24× a real): a bike perdia o embalo na subida como numa rampa 2,24× mais alta. No ar
        /// (acima do lábio) continua a do jogo.</summary>
        public float gravidadeRolar = 9.81f;''')

# 2) rampa de transição (T32): gravidade real ao longo dela; o atrito fica o mesmo de antes (ATRITO_RAMPA × g do jogo)
troca('''            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, g, ATRITO_RAMPA, 0f, giroGuidao, dt, out bool inverteu);''',
'''            int r = RampaSuperficie.Passo(ref rP, ref rN, ref rT, ref v, gravidadeRolar, ATRITO_RAMPA * g / Mathf.Max(0.1f, gravidadeRolar), 0f, giroGuidao, dt, out bool inverteu);   // P01: gravidade real ao longo da rampa''')

# 3) pulo automático de meio-fio: subida GRADUAL (rampa de 11–14°, ou o topo de uma rampa visto do meio dela) não é degrau
troca('''                float d = y - yAnt;
                if (d >= DEGRAU_MIN && d <= DEGRAU_MAX)                                       // subiu de uma vez: degrau entre x-0,25 e x''',
'''                float d = y - yAnt;
                // P01 23/11: no meio do passo de 0,25 m uma rampa está a meia altura; um degrau está embaixo ou em cima. Rampa de
                // 11–14° (abaixo do limite de 0,97 do RampaAFrente) subia 5–6 cm por passo e virava "meio-fio" (pulo à toa).
                if (d >= DEGRAU_MIN && d <= DEGRAU_MAX && Bicicleta.ChaoY(p0 + f * (x - 0.125f), out float yMeio) && Mathf.Abs(yMeio - 0.5f * (yAnt + y)) < 0.25f * d) { yAnt = y; continue; }
                if (d >= DEGRAU_MIN && d <= DEGRAU_MAX)                                       // subiu de uma vez: degrau entre x-0,25 e x''')

open(F, "w", encoding="utf-8", newline="").write(t)
print("ok Pedalar.cs")
