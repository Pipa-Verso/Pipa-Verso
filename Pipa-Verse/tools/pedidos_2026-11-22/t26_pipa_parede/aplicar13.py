# T26 (23/11, correção CQ 3, preparado SEM Unity enquanto espera a vaga):
# (a) linha da pipa caída 220 mm abaixo da calçada (cq10 w2_V0): o ponto ficou na sarjeta e o trecho até o ponto anterior (em cima da
#     calçada) cortava a quina da calçada; subir o ponto pela coluna não resolve (embaixo dele é a sarjeta). Agora, se o trecho ainda
#     corta depois de subir pela coluna, o ponto vai para a quina (onde o trecho bateu, pela normal): a linha passa POR CIMA da quina.
# (b) pipa presa numa fresta mais estreita que ela (cq10 w0_M0, 25 s escorregando a 1,28 m): se o pouso deitado falha no mesmo lugar
#     por 0,6 s, ela pousa ENCAIXADA: em pé no chão de verdade, de costas na parede mais perto, afastada das paredes do lado.
# (c) rabiola: o laço tem espessura (tira curvada) — o raio de colisão da rabiola passa a ser a meia-espessura do laço + 1 cm (era 4 cm
#     fixos) e o laço encostado não tremula (o tremor ±8° entrava na parede); afastamento também pelo comprimento do laço (eixo da
#     corrente).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
def editar(arq, pares):
    p = S + arq
    s = io.open(p, encoding="utf-8", newline="").read()
    NL = "\r\n" if "\r\n" in s else "\n"; s = s.replace("\r\n", "\n")
    for a, b in pares:
        n = s.count(a)
        if n != 1: print("FALHOU", arq, n, repr(a[:90])); sys.exit(1)
        s = s.replace(a, b)
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8", newline="").write(s); print("ok", arq)

editar("PipaParede.cs", [
# ---- (b) campos + Encaixar
("""        /// <summary>Pousada num chão/laje/telhado (Caída parada, ou Perdida).</summary>
        bool apoiada;""", """        /// <summary>Pousada num chão/laje/telhado (Caída parada, ou Perdida).</summary>
        bool apoiada;
        /// <summary>23/11/2026 (T26): pousada em pé na fresta (não cabia deitada): de costas na parede, com a ponta no chão.</summary>
        bool encaixada;
        Vector3 falhaP; float falhaT0 = -99f, falhaTUlt = -99f;"""),
("""            if (!free && state == EstadoPipa.Recolhendo) return 0;
            apoiada = false;""", """            if (!free && state == EstadoPipa.Recolhendo) return 0;
            apoiada = false; encaixada = false;"""),
("""                if (Pousar(ref c, out var nc)) { position = c; velocity = Vector3.zero; apoiada = true; apoioN = nc; return 2; }
                // não cabe deitada (beiral, peitoril): Pousar já a afastou da parede até passar da beira; segue caindo""",
 """                if (Pousar(ref c, out var nc)) { position = c; velocity = Vector3.zero; apoiada = true; apoioN = nc; return 2; }
                if (FalhouPousoAqui(c) && Encaixar(c)) return 2;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                // não cabe deitada (beiral, peitoril): Pousar já a afastou da parede até passar da beira; segue caindo"""),
("""            if (!Pousar(ref pc, out var nc)) { position = new Vector3(pc.x, position.y, pc.z); return false; }""",
 """            if (!Pousar(ref pc, out var nc))
            {
                if (FalhouPousoAqui(pc) && Encaixar(pc)) return true;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                position = new Vector3(pc.x, position.y, pc.z); return false;
            }"""),
("""        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>""",
 """        /// <summary>23/11/2026 (T26): o pouso deitado falhou de novo perto do mesmo lugar há mais de 0,6 s (fresta mais estreita que a pipa).</summary>
        bool FalhouPousoAqui(Vector3 c)
        {
            float t = Time.time;
            if ((c - falhaP).sqrMagnitude > 1f || t - falhaTUlt > 0.3f) { falhaP = c; falhaT0 = t; }
            falhaTUlt = t;
            return t - falhaT0 > 0.6f;
        }

        /// <summary>
        /// 23/11/2026 (T26): pouso na fresta (não cabe deitada): em pé no chão de verdade embaixo, de costas na parede mais perto, com a
        /// ponta de baixo no chão (centro a um raio do chão) e afastada das paredes do lado. False = sem chão/parede aqui.
        /// </summary>
        bool Encaixar(Vector3 c)
        {
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            if (!Physics.Raycast(c + Vector3.up * 0.3f, Vector3.down, out var hf, 4f, mask, QT) || hf.normal.y < CHAO_MIN) return false;
            float melhor = float.MaxValue; var wn = Vector3.zero; var wp = Vector3.zero;
            var o = hf.point + Vector3.up * 0.3f;
            for (int k = 0; k < 16; k++)
            {
                var dir = Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward;
                if (Physics.Raycast(o, dir, out var hw, corpoRaio + 0.6f, mask, QT) && Mathf.Abs(hw.normal.y) < 0.6f && hw.distance < melhor)
                { melhor = hw.distance; wn = new Vector3(hw.normal.x, 0f, hw.normal.z).normalized; wp = hw.point; }
            }
            if (wn == Vector3.zero) return false;
            var p = new Vector3(wp.x, hf.point.y, wp.z) + wn * (corpoTras + FOLGA_TOQUE + 0.01f) + Vector3.up * (corpoRaio + FOLGA_TOQUE);
            var lado = Vector3.Cross(Vector3.up, wn).normalized;
            for (int s = -1; s <= 1; s += 2)
                if (Physics.Raycast(p, lado * s, out var hl, corpoRaio + FOLGA_TOQUE, mask, QT)) p -= lado * s * (corpoRaio + FOLGA_TOQUE - hl.distance + 0.01f);
            if (Physics.CheckSphere(p, 0.03f, mask, QT)) return false;
            position = prev = p; velocity = Vector3.zero;
            apoioN = wn; apoioP = wp; apoioEm = Time.time; apoiada = true; encaixada = true;
            return true;
        }

        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>"""),
("""            if (carro == null) { conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f; }""",
 """            if (carro == null) { conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f; }
            if (encaixada && carro == null)
            {
                // em pé na fresta: só confere se o chão continua embaixo da ponta
                if (Physics.Raycast(position, Vector3.down, corpoRaio + FOLGA_TOQUE + 0.2f, mask, QT)) return;
                apoiada = false; encaixada = false; velocity = Vector3.zero; prev = position;
                if (state == EstadoPipa.Perdida) { state = EstadoPipa.Cortada; sobraComp = 0f; }
                return;
            }"""),
# ---- (a) linha: se o trecho ainda corta depois de subir pela coluna, o ponto vai para a quina
("""                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, cx.y + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && ht.point.y + 0.02f > cx.y)
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z);
            }""", """                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, cx.y + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && ht.point.y + 0.02f > cx.y)
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z);
            }
            // 3ª volta (23/11, quina da calçada: ponto na sarjeta, anterior em cima da calçada): se o trecho ainda corta, o ponto vai para
            // onde o trecho bateu (pela normal) — a linha passa por cima da quina; o trecho seguinte parte dali
            for (int i = 1; i < n - 1; i++)
            {
                if (!Physics.Linecast(linePts[i - 1], linePts[i], out var hq, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                var q = hq.point + hq.normal * 0.02f;
                if (!Physics.Linecast(linePts[i - 1], q, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) linePts[i] = q;
            }"""),
])

editar("Pipa.cs", [
("""            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, FOLGA_PAREDE, 0.3f);""",
 """            if (espLaco < 0f && bows[0] != null) MedirLaco();
            ParedeCauda.Solida(points, prev, okR, cnR, presoIdx > 0 ? fim + 1 : n, Mathf.Max(FOLGA_PAREDE, espLaco + 0.01f), 0.3f);   // 23/11: raio = meia-espessura do laço + 1 cm"""),
("""                    if (ax.sqrMagnitude > 1e-4f) { axisX = ax.normalized; tremK = 0.2f; }""",
 """                    if (ax.sqrMagnitude > 1e-4f) { axisX = ax.normalized; tremK = 0f; }   // 23/11: encostado não tremula (o tremor entrava na parede)"""),
("""                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        if (!Physics.Raycast(points[i], axisX * sd, out var hl, meiaLaco + 0.01f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || Vector3.Dot(hl.normal, nPerto) >= 0.8f) continue;
                        var novoP = points[i] + hl.normal * (meiaLaco + 0.01f - hl.distance);""",
 """                    for (int sd = -2; sd <= 1; sd++)
                    {
                        var eixoL = sd < 0 ? axisX * (sd == -2 ? -1f : 1f) : axisY * (sd == 0 ? -1f : 1f);   // largura e comprimento do laço
                        float alc = (sd < 0 ? meiaLaco : compLaco) + 0.01f;
                        if (!Physics.Raycast(points[i], eixoL, out var hl, alc, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || Vector3.Dot(hl.normal, nPerto) >= 0.8f) continue;
                        var novoP = points[i] + hl.normal * (alc - hl.distance);"""),
("""        /// <summary>23/11/2026 (T26): meia-largura (m) do laço no mundo (medida na malha dele; −1 = ainda não medida).</summary>
        float meiaLaco = -1f;""", """        /// <summary>23/11/2026 (T26): meia-largura (m) do laço no mundo (medida na malha dele; −1 = ainda não medida).</summary>
        float meiaLaco = -1f;
        /// <summary>23/11/2026 (T26): meia-espessura e meio comprimento (m) do laço no mundo (eixos z e y da malha).</summary>
        float espLaco = -1f, compLaco = 0.05f;

        void MedirLaco()
        {
            var mfL = bows[0].GetComponent<MeshFilter>();
            if (mfL == null || mfL.sharedMesh == null) { espLaco = 0.03f; return; }
            var b = mfL.sharedMesh.bounds; var e = bows[0].lossyScale;
            meiaLaco = (Mathf.Abs(b.center.x) + b.extents.x) * e.x;
            compLaco = (Mathf.Abs(b.center.y) + b.extents.y) * e.y;
            espLaco = (Mathf.Abs(b.center.z) + b.extents.z) * e.z;
        }"""),
])
