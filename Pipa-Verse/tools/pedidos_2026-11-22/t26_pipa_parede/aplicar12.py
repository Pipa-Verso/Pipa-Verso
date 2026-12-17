# T26 (23/11, correção CQ 2, rodada cq8): (1) carros do tráfego passando por cima da pipa no chão: o colisor do carro é uma caixa
# que começa ~17 cm acima do chão, a lataria desenhada desce até 2 cm (medido em t26_carro.cs) -> a pipa pousada confere TODO quadro
# se um veículo (Rigidbody) a menos de um corpo tem a caixa DESENHADA sobre ela, e sai pelo lado mais perto. (2) laço deitado ao lado
# do meio-fio entrava 85 mm na face dele: o ponto se afasta o que falta para a meia-largura do laço caber. (3) linha da pipa caída: o
# chão embaixo de cada ponto é procurado a cada 0,05 s (era 0,3 s: a pipa movida pelo carro deixava a linha com o chão velho).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
def ler(arq):
    s = io.open(S + arq, encoding="utf-8", newline="").read()
    return s.replace("\r\n", "\n"), ("\r\n" if "\r\n" in s else "\n")
def gravar(arq, s, NL):
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(S + arq, "w", encoding="utf-8", newline="").write(s); print("ok", arq)
def rep(s, a, b):
    n = s.count(a)
    if n != 1: print("FALHOU", n, repr(a[:90])); sys.exit(1)
    return s.replace(a, b)

s, NL = ler("PipaParede.cs")
s = rep(s, """        void ConferirPouso(float dt)
        {
            conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f;
            if (kiteMesh == null) return;
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var n = apoioN.y >= CHAO_MIN ? apoioN.normalized : Vector3.up;
            float r = corpoRaio + FOLGA_TOQUE;
            Collider invasor = null;""", """        void ConferirPouso(float dt)
        {
            if (kiteMesh == null) return;
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var n = apoioN.y >= CHAO_MIN ? apoioN.normalized : Vector3.up;
            float r = corpoRaio + FOLGA_TOQUE;
            // todo quadro: veículo (Rigidbody) perto — o colisor dele começa acima do chão, a lataria desenhada desce até ~2 cm: confere
            // pela caixa desenhada
            Bounds? carro = null;
            var corpoCx = new Bounds(position + n * 0.1f, new Vector3(2f * r, 0.45f, 2f * r));
            foreach (var col in Physics.OverlapSphere(position, r + 0.4f, mask, QT))
            {
                var rb = col.attachedRigidbody; if (rb == null) continue;
                var bb = CaixaDesenhada(rb);
                if (bb.Intersects(corpoCx)) { carro = bb; break; }
            }
            if (carro == null) { conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f; }
            Collider invasor = null;""")
s = rep(s, """            if (invasor == null && !semChao) return;
            var c = position;
            if (invasor != null && invasor.bounds.size.magnitude < 15f)
            {
                // carro, portão, banco: sai pelo lado mais perto da caixa dele, no chão
                var bb = invasor.bounds;""", """            if (invasor == null && !semChao && carro == null) return;
            var c = position;
            if (carro != null || (invasor != null && invasor.bounds.size.magnitude < 15f))
            {
                // carro, portão, banco: sai pelo lado mais perto da caixa dele, no chão
                var bb = carro ?? invasor.bounds;""")
s = rep(s, """        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>""",
"""        static readonly System.Collections.Generic.Dictionary<Rigidbody, Renderer[]> desenhoVeiculo = new System.Collections.Generic.Dictionary<Rigidbody, Renderer[]>();

        /// <summary>Caixa desenhada (renderers) de um veículo; os renderers são guardados por Rigidbody.</summary>
        static Bounds CaixaDesenhada(Rigidbody rb)
        {
            if (!desenhoVeiculo.TryGetValue(rb, out var rs) || rs == null) desenhoVeiculo[rb] = rs = rb.GetComponentsInChildren<Renderer>();
            Bounds bb = default; bool algum = false;
            foreach (var re in rs) { if (re == null || !re.enabled || re is ParticleSystemRenderer || re is LineRenderer || re is TrailRenderer) continue; if (!algum) { bb = re.bounds; algum = true; } else bb.Encapsulate(re.bounds); }
            return algum ? bb : new Bounds(rb.position, Vector3.zero);
        }

        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>""")
s = rep(s, """                linhaChaoT = 0.3f;""", """                linhaChaoT = 0.05f;   // 23/11/2026 (T26): era 0,3 s (a pipa movida deixava a linha com o chão velho)""")
gravar("PipaParede.cs", s, NL)

s, NL = ler("Pipa.cs")
s = rep(s, """                var axisZ = Tri.Cruz(axisX, axisY);
                bows[i - 1].position = points[i];""", """                // 23/11/2026 (T26): a ponta do laço deitado não entra no meio-fio/parede do lado: o ponto se afasta o que falta
                if (nPerto != Vector3.zero)
                {
                    if (meiaLaco < 0f) { var mfL = bows[i - 1].GetComponent<MeshFilter>(); meiaLaco = mfL != null && mfL.sharedMesh != null ? mfL.sharedMesh.bounds.extents.x * bows[i - 1].lossyScale.x : 0.1f; }
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        if (!Physics.Raycast(points[i], axisX * sd, out var hl, meiaLaco + 0.01f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || Vector3.Dot(hl.normal, nPerto) >= 0.8f) continue;
                        var novoP = points[i] + hl.normal * (meiaLaco + 0.01f - hl.distance);
                        if (Physics.Linecast(points[i - 1], novoP, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                        points[i] = novoP; okR[i] = novoP; obj.SetPosition(i, novoP);
                    }
                }
                var axisZ = Tri.Cruz(axisX, axisY);
                bows[i - 1].position = points[i];""")
s = rep(s, """        readonly Vector3[] okR = new Vector3[N], cnR = new Vector3[N];""", """        readonly Vector3[] okR = new Vector3[N], cnR = new Vector3[N];
        /// <summary>23/11/2026 (T26): meia-largura (m) do laço no mundo (medida na malha dele; −1 = ainda não medida).</summary>
        float meiaLaco = -1f;""")
gravar("Pipa.cs", s, NL)
