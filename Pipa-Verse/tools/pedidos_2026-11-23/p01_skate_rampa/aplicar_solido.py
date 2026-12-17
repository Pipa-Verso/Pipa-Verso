# P01 23/11/2026 (10ª parte, depois da reprovação do CQ): "objetos são sólidos, nada entra em nada" em TODO quadro.
# Medido: shape 95–237 mm na quina do lábio (bowl/quarter, saindo com o Espaço ou voltando de lado), 216 mm na quina do degrau
# descendo a escada; rodas da bike 13–249 mm. As sondas só para cima (e com limite de 8 cm) não cobriam quina de lado.
# Agora: volumes do shape (miolo entre os eixos + nose + tail com o kick de 20°) e das rodas (esferas) e, para cada colisor do
# cenário que os toca, Physics.ComputePenetration dá a direção e a distância para fora; o jogador + o shape (ou a bike) saem
# por ela (até 3 passadas). Vale no chão, no ar, na rampa e no vert.
# Ensaio: python aplicar_solido.py <pasta_com_Skate_e_Pedalar> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
NL = "\n"

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_solido.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skate.cs", [(
'''        void TirarShapeDeDentro()
        {
            if (board == null) return;''',
'''        void TirarShapeDeDentro()
        {
            if (board == null) return;
            SolidoShape();                                                                    // P01: para fora em qualquer direção (quina de lado)'''), (
'''        static readonly RaycastHit[] hitsShape = new RaycastHit[8];''',
'''        static readonly RaycastHit[] hitsShape = new RaycastHit[8];
        static readonly Collider[] tocaShape = new Collider[16];
        BoxCollider[] volShape; SphereCollider volRoda;
        /// <summary>P01 23/11/2026 (LEI: nada entra em nada): volumes do shape — miolo entre os eixos, nose e tail com o kick de 20° —
        /// e as 4 rodas; para cada colisor do cenário que os toca, Physics.ComputePenetration dá a direção e a distância para fora, e o
        /// jogador e o shape saem por ela (até 3 passadas). Os volumes são colisores desligados num objeto oculto, só para a conta.</summary>
        void SolidoShape()
        {
            if (volShape == null || volShape[0] == null)
            {
                var go = new GameObject("P01_volumes_shape") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
                volShape = new BoxCollider[3]; for (int i = 0; i < 3; i++) { volShape[i] = go.AddComponent<BoxCollider>(); volShape[i].enabled = false; }
                volRoda = go.AddComponent<SphereCollider>(); volRoda.enabled = false;
            }
            var bt = board.transform; float meioE = board.EntreEixos * 0.5f, cz = board.CentroRodas.z, larg = board.MeiaBitola + 0.03f;
            for (int passada = 0; passada < 3; passada++)
            {
                var base0 = bt.position - bt.up * board.AlturaOrigem; Vector3 total = Vector3.zero;
                var rotN = bt.rotation * Quaternion.Euler(-20f, 0f, 0f); var rotT = bt.rotation * Quaternion.Euler(20f, 0f, 0f);
                var pN = base0 + bt.forward * (cz + meioE + 0.05f) + bt.up * 0.03f; var pT = base0 + bt.forward * (cz - meioE - 0.05f) + bt.up * 0.03f;
                for (int b = 0; b < 3; b++)
                {
                    Vector3 c, meia; Quaternion r;
                    if (b == 0) { c = base0 + bt.forward * cz + bt.up * 0.045f; meia = new Vector3(larg, 0.015f, meioE + 0.05f); r = bt.rotation; }
                    else if (b == 1) { c = pN + rotN * new Vector3(0f, 0.015f, 0.075f); meia = new Vector3(larg, 0.015f, 0.075f); r = rotN; }
                    else { c = pT + rotT * new Vector3(0f, 0.015f, -0.075f); meia = new Vector3(larg, 0.015f, 0.075f); r = rotT; }
                    volShape[b].size = meia * 2f; total += Empurrar(volShape[b], c, r, meia.magnitude);
                }
                volRoda.radius = Mathf.Max(0.005f, board.RaioRoda - 0.003f);
                foreach (var pr in board.PosRodas) total += Empurrar(volRoda, base0 + bt.rotation * pr + bt.up * board.RaioRoda, bt.rotation, board.RaioRoda);
                if (total.sqrMagnitude < 0.0005f * 0.0005f || total.sqrMagnitude > 0.4f * 0.4f) break;
                MoverJogador(transform.position + total); bt.position += total;
            }
        }

        /// <summary>P01: maior saída (direção × distância) de um volume para fora dos colisores do cenário que ele toca.</summary>
        static Vector3 Empurrar(Collider vol, Vector3 c, Quaternion r, float raio)
        {
            int n = Physics.OverlapSphereNonAlloc(c, raio + 0.01f, tocaShape, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            Vector3 maior = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var col = tocaShape[i]; if (col == null || col.GetComponentInParent<Skateboard>() != null || col.GetComponentInParent<Jogador>() != null || col.GetComponentInParent<Bicicleta>() != null) continue;
                if (Physics.ComputePenetration(vol, c, r, col, col.transform.position, col.transform.rotation, out var dir, out float dist) && dist > maior.magnitude) maior = dir * dist;
            }
            return maior;
        }''')])

editar("Pedalar.cs", [(
'''            if (!naRampa && !pulando)
            {   // P01 23/11: roda nunca dentro da malha (na quina do topo/pé da funbox o chão lido na vertical do eixo deixava a roda
                // 12–15 mm dentro): sobe a bike o que a roda mais funda entrou, até 8 cm
                var fB = rotCaimento * Vector3.forward; var uB = rotCaimento * Vector3.up; float piorB = 0f;
                foreach (float zB in new[] { bike.ZTras, bike.ZFrente }) piorB = Mathf.Min(piorB, RampaSuperficie.FolgaRoda(noChao + uB * Bicicleta.RAIO_RODA + fB * zB, fB, uB, Bicicleta.RAIO_RODA));
                if (piorB < -0.0005f && piorB > -0.08f) noChao += uB * (-piorB + 0.0005f);
            }''',
'''            if (!pulando)
            {   // P01 23/11: roda nunca dentro da malha — em qualquer direção (quina do topo/pé da funbox, borda do bowl, quina do degrau):
                // esfera de cada roda × colisores do cenário (Physics.ComputePenetration), a bike sai por onde entrou (até 3 passadas)
                if (volRodaBike == null) { var go = new GameObject("P01_volume_roda_bike") { hideFlags = HideFlags.HideAndDontSave, layer = 2 }; volRodaBike = go.AddComponent<SphereCollider>(); volRodaBike.enabled = false; volRodaBike.radius = Bicicleta.RAIO_RODA - 0.003f; }
                for (int passada = 0; passada < 3; passada++)
                {
                    var fB = rotCaimento * Vector3.forward; var uB = rotCaimento * Vector3.up; Vector3 sai = Vector3.zero;
                    foreach (float zB in new[] { bike.ZTras, bike.ZFrente })
                    {
                        var cB = noChao + uB * Bicicleta.RAIO_RODA + fB * zB;
                        int nB = Physics.OverlapSphereNonAlloc(cB, Bicicleta.RAIO_RODA + 0.01f, tocaRoda, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                        for (int i = 0; i < nB; i++)
                        {
                            var col = tocaRoda[i]; if (col == null || col.GetComponentInParent<Bicicleta>() != null || col.GetComponentInParent<Jogador>() != null || col.GetComponentInParent<Skateboard>() != null) continue;
                            if (Physics.ComputePenetration(volRodaBike, cB, rotCaimento, col, col.transform.position, col.transform.rotation, out var dB, out float distB) && distB > sai.magnitude) sai = dB * distB;
                        }
                    }
                    if (sai.sqrMagnitude < 0.0005f * 0.0005f || sai.sqrMagnitude > 0.4f * 0.4f) break;
                    noChao += sai;
                }
            }'''), (
'''        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;''',
'''        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;
        SphereCollider volRodaBike; static readonly Collider[] tocaRoda = new Collider[16];   // P01 23/11: volume da roda, só para a conta''')])
