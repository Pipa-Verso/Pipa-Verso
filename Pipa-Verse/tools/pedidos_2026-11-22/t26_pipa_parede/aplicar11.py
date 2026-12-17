# T26 (23/11, correção CQ 2, rodada cq7): (1) pipa pousada que algo invade depois (carro do tráfego passando por cima, 293 mm):
# a cada 0,25 s a pipa pousada confere se algo entrou nela ou se o chão sumiu; se sim, sai de baixo/de dentro e pousa de novo, ou
# volta a cair. (2) cauda: folga do raio de colisão 12 -> 40 mm (fita perto da raiz ainda 26–28 mm no chão).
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

editar("PipaParede.cs", [("""        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>""",
"""        float conferirT;

        /// <summary>
        /// 23/11/2026 (T26): pipa pousada (Perdida, ou Caída apoiada): a cada 0,25 s confere se algo entrou nela depois do pouso (carro do
        /// tráfego passando por cima, portão) ou se o chão sumiu embaixo (carro em que pousou foi embora). Invadida: sai pelo lado mais
        /// perto do que entrou e pousa de novo; sem chão (ou sem lugar): volta a cair. Custo: só as pipas pousadas, 1 esfera + 1 raio +
        /// 16 raios rasos a cada 0,25 s.
        /// </summary>
        void ConferirPouso(float dt)
        {
            conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f;
            if (kiteMesh == null) return;
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var n = apoioN.y >= CHAO_MIN ? apoioN.normalized : Vector3.up;
            float r = corpoRaio + FOLGA_TOQUE;
            Collider invasor = null;
            var dentro = Physics.OverlapSphere(position, 0.03f, mask, QT);
            if (dentro.Length > 0) invasor = dentro[0];
            if (invasor == null && Physics.Raycast(position + n * 1.2f, -n, out var hc, 1.2f, mask, QT) && Vector3.Dot(hc.point - position, n) < 0.15f) invasor = hc.collider;   // encostado em cima dela
            if (invasor == null)
            {
                var t1 = Vector3.Cross(n, Vector3.forward); if (t1.sqrMagnitude < 1e-4f) t1 = Vector3.Cross(n, Vector3.right); t1.Normalize();
                var t2 = Vector3.Cross(n, t1);
                for (int k = 0; k < 16 && invasor == null; k++)
                {
                    float ang = k * Mathf.PI / 8f; var dir = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                    if (Physics.Raycast(position + n * 0.01f, dir, out var hw, r, mask, QT) && Vector3.Dot(hw.normal, n) <= 0.8f) invasor = hw.collider;
                }
            }
            bool semChao = !Physics.Raycast(position + n * 0.05f, -n, corpoTras + FOLGA_TOQUE + 0.2f, mask, QT);
            if (invasor == null && !semChao) return;
            var c = position;
            if (invasor != null && invasor.bounds.size.magnitude < 15f)
            {
                // carro, portão, banco: sai pelo lado mais perto da caixa dele, no chão
                var bb = invasor.bounds;
                float[] dd = { bb.max.x - c.x, c.x - bb.min.x, bb.max.z - c.z, c.z - bb.min.z };
                Vector3[] ds = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
                int mi = 0; for (int i = 1; i < 4; i++) if (dd[i] < dd[mi]) mi = i;
                c += ds[mi] * (Mathf.Max(0f, dd[mi]) + r + 0.05f);
            }
            var c2 = c + Vector3.up * RAIO_TOQUE;
            if (Pousar(ref c2, out var nn) && !Physics.CheckSphere(c2, 0.03f, mask, QT))
            {
                position = prev = c2; apoioN = nn; apoiada = true; velocity = Vector3.zero;
                kiteMesh.position = position;
                d = -apoioN; CalcularBico();
                if (Vector3.Cross(-d, nose).sqrMagnitude > 1e-8f) kiteMesh.rotation = Quaternion.LookRotation(-d, nose);
                return;
            }
            // sem lugar para deitar aqui: volta a cair (a Perdida vira avoada sem linha; a Caída volta a cair na linha)
            apoiada = false; velocity = Vector3.zero; prev = position = c;
            if (state == EstadoPipa.Perdida) { state = EstadoPipa.Cortada; sobraComp = 0f; }
        }

        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>""")])

editar("Pipa.cs", [
("""            if (state == EstadoPipa.Guardada || state == EstadoPipa.Perdida) return;""",
 """            if (state == EstadoPipa.Perdida) ConferirPouso(dt);   // 23/11/2026 (T26): carro passou por cima / chão sumiu: sai e pousa de novo
            if (state == EstadoPipa.Guardada || state == EstadoPipa.Perdida) return;"""),
("""                    if (!apoiada) { PassoCaidaLivre(dt); return; }   // 22/11/2026 (T26): bateu na parede = escorrega e cai até o chão""",
 """                    if (apoiada) ConferirPouso(dt);   // 23/11/2026 (T26): carro passou por cima / chão sumiu: sai e pousa de novo
                    if (!apoiada) { PassoCaidaLivre(dt); return; }   // 22/11/2026 (T26): bateu na parede = escorrega e cai até o chão"""),
])

editar("CaudaFisica.cs", [("""                for (int k = 0; k < n; k++) ch.rcK[k] = Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.012f);""",
"""                for (int k = 0; k < n; k++) ch.rcK[k] = Mathf.Max(0.015f, Mathf.Min(lg.espK[c][k], 0.25f) + 0.04f);   // folga 4 cm (com 1,2 cm a fita perto da raiz ainda entrava 2–3 cm)""")])
