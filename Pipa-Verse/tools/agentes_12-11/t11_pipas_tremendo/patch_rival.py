# t11 (12/11/2026) — patch pontual em Rival.cs (pipa do NPC "tremendo"): relê o arquivo do disco, troca só 3 trechos exatos.
# Uso: python patch_rival.py <caminho Rival.cs> [--conferir]   (--conferir: só diz se aplica, sem gravar)
# Sai 0 = aplicado (ou já estava aplicado); 2 = trecho não achado (alguém mudou o arquivo: NÃO aplica nada).
import sys, io
BOM = bytes([0xEF, 0xBB, 0xBF])

caminho = sys.argv[1]; so_conferir = "--conferir" in sys.argv
raw = open(caminho, "rb").read(); bom = raw.startswith(BOM)
src = raw.decode("utf-8-sig")
nl = "\r\n" if "\r\n" in src else "\n"
MARCA = "(t11, Eduardo"
if MARCA in src:
    print("JA_APLICADO"); sys.exit(0)

def N(s): return s.replace("\n", nl)

trocas = [
    # 1) campos novos
    ("""        int phase, decisionTick = -1;
""",
     """        int phase, decisionTick = -1;
        /// <summary>
        /// 12/11/2026 (t11, Eduardo: "essa pipa bugadinha ali, ó, tremendo"): bico pedido quando só está empinando, suavizado. O bico
        /// seguia a direção da velocidade (atan2 lado/cima): com a pipa quase parada no lugar dela essa direção pula de um lado para o
        /// outro (e para baixo, a cada volta do vaivém) e o bico virava até de cabeça para baixo, sacudindo. Agora: viés BICO_V0 m/s
        /// para cima (devagar = bico em pé), limite ±BICO_MAX rad e suavização BICO_SUAVE /s. Caçando continua como era.
        /// </summary>
        float alvoBico;
        const float BICO_V0 = 2.5f, BICO_MAX = 1.2f, BICO_SUAVE = 3f;
        /// <summary>12/11/2026 (t11): ajuste de linha no lugar (sem caçar): a linha acompanha o lugar pedido a GANHO_LINHA /s, no máximo
        /// FOLGA_LINHA m além da distância da pipa. Antes era o "dar linha" do carretel (c.release), que liga o giro de soltar
        /// (5 rad/s) e a folga de 1,2 m (giro da linha frouxa): a pipa rodava ~75° a cada ajuste, várias vezes por minuto.</summary>
        const float GANHO_LINHA = 2f, FOLGA_LINHA = 0.3f;
        /// <summary>Só para teste (t11_prova.cs mede antes/depois no mesmo Play): true = bico e linha da molecada como antes de 12/11/2026.</summary>
        public static bool TremorAntigo;
"""),
    # 2) linha: ajuste sem o giro de soltar quando só está empinando
    ("""                float need = Vector3.Distance(target, hand);
                if (k.lineLength < need - 1f) c.release = true;
                else if (k.lineLength > need + (hunting ? 3f : sobraLinha)) c.pull = true;
""",
     """                float need = Vector3.Distance(target, hand);
                bool ajusteNoLugar = !TremorAntigo && !hunting && !contact && k.EngateEm == null && k.state == EstadoPipa.Voando;   // 12/11/2026 (t11)
                if (ajusteNoLugar && k.lineLength < need)
                {
                    float dist0 = Vector3.Distance(k.position, hand);
                    k.lineLength = Mathf.Max(k.lineLength, Mathf.Min(k.lineLength + Mathf.Min(k.releaseSpeed, (need - k.lineLength) * GANHO_LINHA) * dt, dist0 + FOLGA_LINHA));
                }
                else if (!ajusteNoLugar && k.lineLength < need - 1f) c.release = true;
                else if (k.lineLength > need + (hunting ? 3f : sobraLinha)) c.pull = true;
"""),
    # 3) bico
    ("""                float wantHeading = Mathf.Atan2(Vector3.Dot(k.velocity, side), Vector3.Dot(k.velocity, up));
                float diff = wantHeading - k.heading;
""",
     """                float vLado = Vector3.Dot(k.velocity, side), vCima = Vector3.Dot(k.velocity, up);
                float wantHeading;
                if (hunting || TremorAntigo) { wantHeading = Mathf.Atan2(vLado, vCima); alvoBico = k.heading; }
                else
                {
                    // 12/11/2026 (t11): bico em pé com a pipa devagar; vira para o lado só com velocidade de verdade, sem pulo
                    float pedido = Mathf.Clamp(Mathf.Atan2(vLado, vCima + BICO_V0), -BICO_MAX, BICO_MAX);
                    alvoBico = Tri.Wrap(alvoBico + Tri.Wrap(pedido - alvoBico) * Mathf.Min(1f, dt * BICO_SUAVE));
                    wantHeading = alvoBico;
                }
                float diff = wantHeading - k.heading;
"""),
]
for velho, novo in trocas:
    n = src.count(N(velho))
    if n != 1:
        print(f"TRECHO_NAO_ACHADO ({n}x): {velho.strip().splitlines()[0][:90]}"); sys.exit(2)
for velho, novo in trocas:
    src = src.replace(N(velho), N(novo))
if so_conferir:
    print("APLICA"); sys.exit(0)
open(caminho, "wb").write((BOM if bom else b"") + src.encode("utf-8"))
print("APLICADO")
