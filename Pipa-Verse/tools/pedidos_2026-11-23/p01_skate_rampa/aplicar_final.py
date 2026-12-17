# P01 23/11/2026 (8ª parte, medida no Play):
#  - bike na rampa da funbox (modo de chão): o chão de cada roda era lido na VERTICAL do eixo; numa rampa de 18,4° a roda (raio
#    25,4 cm) apoiada nesse ponto entra R·(1/cos − 1) = 13,5 mm na malha (medido 13–18 mm). Agora cada roda sobe o que falta para
#    tocar a rampa pela tangente (Bicicleta.NoChao).
#  - saída do bowl/quarter com o Espaço (skate e bike): saía do ponto em que a superfície acaba, ainda abaixo da quina do deck, e o
#    shape/as rodas entravam na quina por 2–3 quadros (até 91 mm no skate e 200 mm na bike). Agora a saída é pelo vert do T32: o
#    veículo sobe reto acima do lábio e, com o Espaço guardado, só vai para o deck quando o baixo dele já passou do chão de lá (se
#    não tiver velocidade para passar, volta pela rampa, como no skate de verdade).
# Ensaio: python aplicar_final.py <pasta_com_Skate_Pedalar_Bicicleta> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_final.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Bicicleta.cs", [(
'''            bool okF = Chao(p + f * zFrente, out float yF), okT = Chao(p + f * zTras, out float yT);
            if (!okF && !okT) return p;''',
'''            bool okF = Chao(p + f * zFrente, out float yF, out float nyF), okT = Chao(p + f * zTras, out float yT, out float nyT);
            if (!okF && !okT) return p;
            // P01 23/11: a roda toca a rampa pela tangente, não no ponto da vertical do eixo (lá ela entrava R·(1/cos − 1) na malha:
            // 13,5 mm numa rampa de 18,4°)
            if (okF) yF += RAIO_RODA * (1f / Mathf.Max(0.5f, nyF) - 1f);
            if (okT) yT += RAIO_RODA * (1f / Mathf.Max(0.5f, nyT) - 1f);'''), (
'''        static bool Chao(Vector3 q, out float y)
        {''',
'''        static bool Chao(Vector3 q, out float y) => Chao(q, out y, out _);

        /// <summary>P01 23/11: chão (o mais alto) na vertical de q e o normal.y dele.</summary>
        static bool Chao(Vector3 q, out float y, out float ny)
        {
            ny = 1f;'''), (
'''            foreach (var h in hs) { if (h.collider.GetComponentInParent<Bicicleta>() != null) continue; if (h.point.y > melhor) { melhor = h.point.y; ok = true; } }''',
'''            foreach (var h in hs) { if (h.collider.GetComponentInParent<Bicicleta>() != null) continue; if (h.point.y > melhor) { melhor = h.point.y; ny = h.normal.y; ok = true; } }''')])

editar("Skate.cs", [(
'''            if (r == 1 && tPuloRampa <= RAMPA_PULO_BUFFER)
            {   // P01 23/11: Espaço perto do lábio = ollie para fora: sai com o embalo (a parte horizontal leva ao deck/borda do bowl)
                naRampa = false; tPuloRampa = 99f; var hS = rT; hS.y = 0f;
                if (hS.sqrMagnitude > 0.01f) yaw = Tri.YawDe(hS.normalized);
                vy = v * rT.y + RAMPA_POP; v *= hS.magnitude; noAr = true; tAr = 0f; normalSolo = Vector3.up; rotSolo = Tri.Rot(yaw);
                dtAnim = dt; Colocar(); return;
            }
            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;''',
'''            if (r == 1)
            {   // passou do lábio subindo: sobe reto e volta para a rampa (o rumo para o deck fica de fora)
                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                rVh = v * Mathf.Sqrt(Mathf.Max(0f, 1f - rT.y * rT.y));                       // P01: a parte horizontal, para a saída com o Espaço'''), (
'''                if (rH > 0f || rVy >= 0f)
                {
                    rotSolo = RampaSuperficie.RotVert(lipT, lipN, 0f, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe''',
'''                if (rH > 0f || rVy >= 0f)
                {
                    // P01 23/11: Espaço (guardado) no vert = sai para o deck/borda — só quando o baixo do shape já passou do chão de lá
                    if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f && SairDoVert()) return;
                    rotSolo = RampaSuperficie.RotVert(lipT, lipN, 0f, rH); normalSolo = rotSolo * Vector3.up;   // endireita conforme sobe'''), (
'''        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH;''',
'''        bool naRampa, rampaVert; Vector3 rP, rN = Vector3.up, rT = Vector3.forward, lipP, lipN, lipT, lipRaiz; float rVy, rH, rVh;

        /// <summary>P01 23/11: no vert acima do lábio, com o Espaço: se o baixo do shape (as duas pontas, já de pé) está acima do chão
        /// que há à frente (deck do quarter, borda do bowl), sai do vert para o ar de sempre indo para lá, com a parte horizontal da
        /// velocidade de quando passou do lábio (mín. 1,5 m/s) e a vertical de agora.</summary>
        bool SairDoVert()
        {
            var fS = lipT; fS.y = 0f; if (fS.sqrMagnitude < 1e-4f) return false; fS.Normalize();
            var p = lipRaiz + Vector3.up * rH; float baixo = p.y - board.AlturaShape, meioS = board.EntreEixos * 0.5f + 0.25f;
            for (int k = 0; k <= 2; k++)
                if (Skateboard.Chao(p + fS * (meioS * k), out float yC, out _) && yC > baixo - 0.02f) return false;   // ainda abaixo da borda
            naRampa = false; rampaVert = false; tPuloRampa = 99f; yaw = Tri.YawDe(fS);
            v = Mathf.Max(1.5f, rVh); vy = rVy; noAr = true; tAr = 0f; rotSolo = Tri.Rot(yaw); normalSolo = Vector3.up;
            MoverJogador(p); dtAnim = 0f; Colocar();
            return true;
        }''')])

editar("Pedalar.cs", [(
'''            if (r == 1 && tPuloRampa <= RAMPA_PULO_BUFFER) r = 2;                               // P01 23/11: Espaço no lábio = sai com o embalo''',
'''            // (P01 23/11: a saída com o Espaço é pelo vert, em SairDoVert)'''), (
'''                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                giroVis = 180f; giroVisVel = 180f / Mathf.Max(0.3f, 2f * rVy / g);''',
'''                lipP = rP; lipN = rN; lipT = rT; lipRaiz = transform.position; rVy = v * rT.y; rH = 0f; rampaVert = true;
                rVh = v * Mathf.Sqrt(Mathf.Max(0f, 1f - rT.y * rT.y));                       // P01: a parte horizontal, para a saída com o Espaço
                if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f) giroVis = 0f; else                 // P01: vai sair: sem a meia-volta no ar
                giroVis = 180f; giroVisVel = 180f / Mathf.Max(0.3f, 2f * rVy / g);'''), (
'''                if (rH > 0f || rVy >= 0f)
                {
                    rampaOrigem = lipRaiz + Vector3.up * rH;''',
'''                if (rH > 0f || rVy >= 0f)
                {
                    if (tPuloRampa <= RAMPA_PULO_BUFFER + 0.6f && SairDoVert()) return;              // P01 23/11: Espaço no vert = sai para o deck
                    rampaOrigem = lipRaiz + Vector3.up * rH;'''), (
'''        float tPuloRampa = 99f; const float RAMPA_PULO_BUFFER = 0.4f;''',
'''        float tPuloRampa = 99f, rVh; const float RAMPA_PULO_BUFFER = 0.4f;

        /// <summary>P01 23/11: no vert acima do lábio, com o Espaço: se as rodas já passaram do chão à frente (deck/borda do bowl),
        /// sai do vert para a física de sempre indo para lá (parte horizontal da velocidade do lábio, mín. 1,5 m/s).</summary>
        bool SairDoVert()
        {
            var fS = lipT; fS.y = 0f; if (fS.sqrMagnitude < 1e-4f) return false; fS.Normalize();
            var p = lipRaiz + Vector3.up * rH;
            for (int k = 0; k <= 2; k++)
                if (Bicicleta.ChaoY(p + fS * (bike.ZFrente * k), out float yC) && yC > p.y - 0.02f) return false;      // ainda abaixo da borda
            naRampa = false; rampaVert = false; tPuloRampa = 99f; giroVis = 0f; yaw = Tri.YawDe(fS);
            v = Mathf.Max(1.5f, rVh); vy = rVy; MoverJogador(p); Colocar();
            return true;
        }''')])
