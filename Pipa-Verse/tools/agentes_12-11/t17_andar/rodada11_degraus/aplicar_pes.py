# t17 rodada11 — edição MÍNIMA no Scripts/PesNoChao.cs, SÓ no IK relativo do "andar_jogador" (Relativo(), rodada 10). No plano nada muda
# (todas as contas abaixo dão o mesmo número que hoje em chão plano); outras animações: exatamente como antes. 3 defeitos que o código
# atual tem em degrau/rampa (vistos pela conta, sem Play):
#  1. QUADRIL PULA no meio-fio: o CharacterController sobe/desce o degrau de uma vez (stepOffset 0,2) e a base anda 10–20 cm num quadro;
#     o corpo visível é filho da base e o offQuadril (suavizado a 12/s) só corrige ~18 % por quadro → o quadril pula ~12 cm.
#     Correção: no quadro em que a base salta (1–35 cm) o offQuadril desconta o salto (o quadril fica no mundo onde estava) e vai ao
#     lugar novo a ≤ 1,5 m/s (2,5 cm por quadro a 60/s).
#  2. PÉ FLUTUANDO NA RAMPA (subida): o piso do pé é o MAIOR dos dois raios (tornozelo e ponta, 13 cm à frente) — certo na quina, mas na
#     rampa o da ponta é 0,13·tg θ mais alto → o pé apoiado fica 0,13·tg θ no ar (1,1 cm a 5°, 2,3 cm a 10°; o limite é 8 mm).
#     Correção: pé APOIADO com os dois raios no MESMO plano inclinado (normais iguais e a ponta onde o plano do tornozelo prevê, ±6 mm)
#     → vale o plano sob o tornozelo.
#  3. PONTA DO PÉ ENTRA NA FACE DO DEGRAU: o pé em balanço passa a 13 mm do chão (andar aprovado) e só "vê" o degrau quando o raio da
#     ponta passa a quina, com o piso suavizado a 18/s → a ponta bate na face do meio-fio. Correção: pé em BALANÇO olha o chão até onde
#     vai pisar (quadril + 0,4 m à frente, 3 raios); degrau (≥ 2 cm acima do plano do chão sob o pé) levanta o pé antes; o piso do pé em
#     balanço vai ao alvo a ≤ 1,5 m/s (sobe e desce o degrau em ~0,1 s). Rampa (raios no mesmo plano) não levanta.
# Uso: python aplicar_pes.py [testar] [--arq <PesNoChao.cs>]
import sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
arq = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/PesNoChao.cs"
args = [a for a in sys.argv[1:]]
if "--arq" in args: i = args.index("--arq"); arq = args[i + 1]; del args[i:i + 2]
modo = args[0] if args else "aplicar"
T = [
("""        float tempoParado;
""",
"""        float tempoParado;
        // 15/11/2026 (t17 rodada11): base do quadro anterior (salto da cápsula no degrau) e o IK relativo deste quadro
        float baseAnt = float.NaN; bool relQ;
"""),
("""            if (peso <= 0f) { offQuadril = 0f; return; }

            float baseY = raiz.position.y;
""",
"""            if (peso <= 0f) { offQuadril = 0f; baseAnt = float.NaN; return; }

            float baseY = raiz.position.y;
            relQ = Relativo();
            // 15/11/2026 (t17 rodada11): a cápsula sobe/desce o meio-fio de uma vez (stepOffset): no IK relativo o quadril visível fica
            // onde estava no mundo e vai ao lugar novo suave (antes pulava junto com a cápsula ~12 cm num quadro)
            if (relQ && !float.IsNaN(baseAnt)) { float db = baseY - baseAnt; if (Mathf.Abs(db) > 0.01f && Mathf.Abs(db) < 0.35f) offQuadril -= db; }
            baseAnt = baseY;
"""),
("""            offQuadril = Mathf.Lerp(offQuadril, precisa, 1f - Mathf.Exp(-dt * 12f));
""",
"""            float offAntes = offQuadril;
            offQuadril = Mathf.Lerp(offQuadril, precisa, 1f - Mathf.Exp(-dt * 12f));
            if (relQ) offQuadril = Mathf.MoveTowards(offAntes, offQuadril, 1.5f * dt);   // 15/11 (t17 rodada11): ≤ 2,5 cm por quadro a 60/s
"""),
("""            float k = 1f - Mathf.Exp(-dt * 18f);
            chao = tem ? Mathf.Lerp(chao, y, k) : y;
""",
"""            if (relQ)
            {
                // 15/11/2026 (t17 rodada11, IK relativo do andar_jogador; chão plano: mesmo resultado de antes)
                if ((slot == 0 ? apoioE : apoioD) >= 0.5f)
                {
                    // apoiado numa RAMPA: tornozelo e ponta no mesmo plano → vale o plano sob o tornozelo (o raio mais alto, o da ponta,
                    // deixava o pé flutuando 0,13·tg θ na subida)
                    if (a1 && a2 && n1.y < 0.999f && n1.y > 0.5f && Vector3.Dot(n1, n2) > 0.9995f)
                    {
                        float yp = y1 - (n1.x * frente.x + n1.z * frente.z) * 0.13f / n1.y;
                        if (Mathf.Abs(y2 - yp) < 0.006f) { y = y1; n = n1; }
                    }
                }
                else
                {
                    // em BALANÇO: olha o chão até onde vai pisar (0,4 m à frente do quadril); degrau (≥ 2 cm acima do plano do chão sob o
                    // pé) levanta o pé antes de a ponta chegar na quina; rampa não. O piso do pé no ar vai ao alvo a ≤ 1,5 m/s.
                    if (perto && quadril != null)
                    {
                        var de = pe + frente * 0.13f; var ate = quadril.position + frente * 0.4f; de.y = ate.y = baseY;
                        if (Vector3.Dot(ate - de, frente) > 0.05f)
                            for (int i = 1; i <= 3; i++)
                            {
                                var q = Vector3.Lerp(de, ate, i / 3f);
                                if (!PisoEm(slot + 1, q, baseY, out float yi, out Vector3 ni)) continue;
                                float plano = a1 && n1.y > 0.5f ? y1 - (n1.x * (q.x - pe.x) + n1.z * (q.z - pe.z)) / n1.y : y;
                                if (yi > plano + 0.02f && yi > y) { y = yi; n = Vector3.up; }
                            }
                    }
                    chao = tem ? Mathf.MoveTowards(chao, y, 1.5f * dt) : y;
                    normal = Vector3.Slerp(normal, n, 1f - Mathf.Exp(-dt * 18f)).normalized;
                    tem = true;
                    return;
                }
            }
            float k = 1f - Mathf.Exp(-dt * 18f);
            chao = tem ? Mathf.Lerp(chao, y, k) : y;
"""),
]
s = io.open(arq, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
def n(x): return x.replace("\n", "\r\n") if crlf else x
falta = [i for i, (a, b) in enumerate(T) if s.count(n(a)) != 1]
ja = all(s.count(n(b)) == 1 for a, b in T)
if modo == "testar":
    print("JA_APLICADO" if ja else ("TEXTO_OK" if not falta else "TEXTO_MUDOU trechos %s" % falta)); sys.exit(0 if not falta and not ja else 3)
if ja: print("já aplicado"); sys.exit(0)
if falta: print("TEXTO_MUDOU trechos %s — nada feito" % falta); sys.exit(3)
for a, b in T: s = s.replace(n(a), n(b))
io.open(arq, "w", encoding="utf-8", newline="").write(s); print("PesNoChao.cs: %d trechos aplicados" % len(T))
