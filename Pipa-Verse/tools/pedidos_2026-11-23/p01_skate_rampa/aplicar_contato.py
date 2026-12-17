# P01 23/11/2026 (3ª parte, medida no Play): nada entra em nada nas transições da pista.
#  - chão: a 7–8 m/s e ~20 qps do editor o skate anda 35–40 cm por quadro; a altura vinha do chão do COMEÇO do passo → no pé
#    da funbox as rodas da frente entravam até 148 mm na rampa por 1 quadro e, na base da descida, o shape entrava no piso;
#  - pé × shape: no 1º quadro da rampa de transição (T32) o pé ficava até 40 mm dentro do shape e o ajuste (±3 cm) não alcançava;
#  - borda do bowl: com as rodas dos dois lados da borda convexa o meio do shape entrava na quina.
# Ensaio: python aplicar_contato.py <pasta_com_Skate_e_RampaSuperficie> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_contato.cs")))
    for velho, novo in trocas:
        velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skate.cs", [(
'''                var alvo = centro + normalSolo * board.AlturaShape + frentePlano * v * dt + Vector3.up * extra;   // + rampa do degrau''',
'''                var alvo = centro + normalSolo * board.AlturaShape + frentePlano * v * dt + Vector3.up * extra;   // + rampa do degrau
                // P01 23/11: assenta no chão do FIM do passo. A altura vinha do chão do começo: a 7–8 m/s (35–40 cm por quadro no
                // editor) as rodas da frente entravam até 148 mm no pé da funbox por um quadro e, na base da descida, o shape entrava
                // no piso. Relê as 4 rodas no destino; só vale para o chão contínuo (de 10 cm abaixo a 25 cm acima). Degrau (extra)
                // segue a rampa invisível de sempre; queda maior que 10 cm é ar, como antes.
                if (extra <= 0f && extraAnt <= 0f && board.NoChao(alvo - Vector3.up * board.AlturaShape, rotYaw, out var ncD, out var rcD, out var nD) >= 2 && nD.y > 0.2f)
                {
                    var pD = ncD - nD * board.AlturaOrigem; var sobD = alvo - nD * board.AlturaShape;
                    float yD = pD.y - (nD.x * (sobD.x - pD.x) + nD.z * (sobD.z - pD.z)) / nD.y;
                    float dy = yD - sobD.y;
                    if (dy > -0.10f && dy < 0.25f) { alvo = new Vector3(sobD.x, yD, sobD.z) + nD * board.AlturaShape; normalSolo = nD; rotSolo = rcD; }
                }'''), (
'''            ajustePe = Mathf.Clamp(PE_FOLGA - f, -PE_AJUSTE_MAX, PE_AJUSTE_MAX);''',
'''            // P01 23/11: para baixo no máx. 3 cm por quadro (sem tranco); para CIMA o que for preciso até 6 cm: o pé nunca fica dentro do
            // shape (no 1º quadro da rampa de transição ficava até 40 mm dentro e o limite de 3 cm deixava 10 mm)
            ajustePe = Mathf.Clamp(PE_FOLGA - f, -PE_AJUSTE_MAX, Mathf.Max(PE_AJUSTE_MAX, Mathf.Min(PE_FOLGA - f, PE_SOBE_MAX)));'''), (
'''        const float PE_FOLGA = 0.001f, PE_AJUSTE_MAX = 0.03f,''',
'''        const float PE_SOBE_MAX = 0.06f;   // P01 23/11: o pé sai de dentro do shape no mesmo quadro (até 6 cm)
        const float PE_FOLGA = 0.001f, PE_AJUSTE_MAX = 0.03f,'''), (
'''            RampaSuperficie.Assentar(rP, rT, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot);''',
'''            RampaSuperficie.Assentar(rP, rT, rN, cz - meio, cz + meio, board.RaioRoda, out var baseRodas, out var rot, 0.03f);   // P01: baixo do shape a 3 cm do plano das rodas''')])

editar("RampaSuperficie.cs", [(
'''        public static void Assentar(Vector3 p, Vector3 t, Vector3 n, float zTras, float zFrente, float r, out Vector3 origem, out Quaternion rot)
        {''',
'''        public static void Assentar(Vector3 p, Vector3 t, Vector3 n, float zTras, float zFrente, float r, out Vector3 origem, out Quaternion rot, float baixoTabua = -1f)
        {'''), (
'''            origem = baseP; rot = Quaternion.LookRotation(f, up);
        }''',
'''            // P01 23/11: borda convexa entre os eixos (lábio do bowl, topo da funbox): o shape é rígido e apoia NA quina (como no
            // drop-in de verdade); antes as rodas ficavam dos dois lados e o meio do shape entrava na quina. Sonda o baixo do shape
            // (baixoTabua acima do plano das rodas) em 7 pontos entre os eixos e sobe o veículo o que entrou.
            if (baixoTabua > 0f)
            {
                float L2 = zFrente - zTras, sobe = 0f;
                for (int k = 1; k <= 7; k++)
                {
                    var q = baseP + f * (zTras + L2 * k / 8f) + up * baixoTabua;
                    int m = Physics.RaycastNonAlloc(q + up * 0.25f, -up, hits, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < m; i++) { var h = hits[i]; if (Ignorar(h.collider) || h.distance <= 0f) continue; sobe = Mathf.Max(sobe, 0.25f - h.distance); }
                }
                if (sobe > 0f) baseP += up * (sobe + 0.001f);
            }
            origem = baseP; rot = Quaternion.LookRotation(f, up);
        }''')])
