using UnityEngine;

namespace PipaVerse
{
    // 22/11/2026 (T26, Eduardo: "Pipa caiu dentro da parede cara, isso não pode acontecer, nenhuma pipa pode bater numa parede e
    // ficar dentro dela, se ela bater na parede ela deve cair no chão"). Causa: o Colidir antigo (desde o projeto inicial) testava só
    // um raio no CENTRO da pipa e, ao bater em QUALQUER coisa, parava a pipa ali mesmo (velocidade zero, 12 cm na frente do ponto
    // batido) — a cortada virava Perdida grudada na parede no alto, a da linha virava Caída grudada; e o corpo (1,3 m), girado pela
    // velocidade zerada (deitado com a frente para baixo), e a rabiola, levada pelo vento, entravam na parede.
    // Agora: bateu em parede (ou telhado inclinado / teto) = escorrega pela parede, encostada nela pelas costas, e cai até um chão,
    // laje ou telhado de verdade (normal para cima); pousa deitada de costas na superfície, afastada das paredes do lado o tanto
    // que o corpo dela mede. A rabiola, as caudas dos modelos e o pedaço de linha da cortada não passam do plano da parede.
    // Custo: a pipa voando continua com UM raio por passo (como antes); só a que cai/avoa usa uma esfera.
    public partial class Pipa
    {
        /// <summary>07/12/2026: vetor reaproveitado das consultas de sobreposição (sem lixo por quadro).</summary>
        static readonly Collider[] bufParede = new Collider[16];
        /// <summary>Raio (m) da esfera da pipa que cai/escorrega (encosta na parede antes do centro; o corpo inteiro é medido no pouso).</summary>
        const float RAIO_TOQUE = 0.2f;
        /// <summary>Normal com y acima disto = chão, laje ou telhado onde a pipa pousa; abaixo = parede/telhado íngreme: escorrega.</summary>
        const float CHAO_MIN = 0.6f;
        /// <summary>Folga (m) entre a malha da pipa e a superfície em que encosta.</summary>
        const float FOLGA_TOQUE = 0.015f;

        /// <summary>Normal da última superfície em que a pipa encostou.</summary>
        Vector3 apoioN = Vector3.up;
        /// <summary>Time.time do último toque (escorregando na parede).</summary>
        float apoioEm = -99f;
        /// <summary>Ponto da parede em que encostou (enquanto a pipa estiver a menos de um corpo deste plano, fica de costas nele).</summary>
        Vector3 apoioP;
        /// <summary>Pousada num chão/laje/telhado (Caída parada, ou Perdida).</summary>
        bool apoiada;
        /// <summary>23/11/2026 (T26): pousada em pé na fresta (não cabia deitada): de costas na parede, com a ponta no chão.</summary>
        bool encaixada;
        Vector3 falhaP; float falhaT0 = -99f, falhaTUlt = -99f;
        CaudaFisica fisCache; Transform fisDe; int fisFilhos = -1;

        // medidas do corpo (do próprio modelo: MeshFilters do corpo, sem a rabiola)
        Transform corpoMedido; int corpoFilhos = -1; float corpoTras = 0.06f, corpoRaio = 0.8f;
        /// <summary>24/11/2026 (T26 b19_corpo): raio (m) da esfera em volta do centro que contém o corpo inteiro, em qualquer giro.</summary>
        float corpoEsfera = 0.85f;

        /// <summary>
        /// Mede o corpo da pipa: quanto ele vai para trás do centro (lado das costas, −Z do corpo) e o maior raio no plano da vela.
        /// Só recalcula quando o corpo muda (troca de modelo).
        /// </summary>
        void MedirCorpo()
        {
            if (kiteMesh == null) return;
            if (corpoMedido == kiteMesh && corpoFilhos == kiteMesh.childCount) return;
            corpoMedido = kiteMesh; corpoFilhos = kiteMesh.childCount;
            float tras = 0f, raio = 0f, esf = 0f; bool algum = false;
            var c = kiteMesh.position; var f = kiteMesh.forward;
            foreach (var mf in kiteMesh.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var b = m.bounds;
                if (b.size.y > 2.5f) continue;   // rabiola parada de modelo (não é corpo)
                for (int k = 0; k < 8; k++)
                {
                    var q = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z);
                    var w = mf.transform.TransformPoint(q) - c;
                    float z = Vector3.Dot(w, f);
                    tras = Mathf.Max(tras, -z);
                    raio = Mathf.Max(raio, (w - f * z).magnitude);
                    esf = Mathf.Max(esf, w.magnitude);
                    algum = true;
                }
            }
            if (!algum) return;
            corpoTras = Mathf.Clamp(tras, 0.01f, 0.5f);
            corpoRaio = Mathf.Clamp(raio, 0.3f, 1.5f);
            corpoEsfera = Mathf.Clamp(esf, corpoRaio, 1.6f);
        }

        /// <summary>
        /// Varre o movimento do passo (prev → position) contra o cenário. 0 = nada; 1 = encostou numa parede e escorrega (a posição e a
        /// velocidade já estão ajustadas); 2 = pousou num chão/laje/telhado (parada, deitada nele).
        /// Voando: um raio no centro, como sempre (o custo das 114 pipas das crianças não muda). Caindo/avoada: esfera de
        /// <see cref="RAIO_TOQUE"/> (e o raio, se a esfera já começou encostada).
        /// </summary>
        int Varrer(bool free)
        {
            if (!free && state == EstadoPipa.Recolhendo) return 0;
            apoiada = false; encaixada = false;
            // 24/11/2026 (T26 b19_corpo): poste/tronco/placa a menos de um corpo: a pipa que cai sai para o lado (o corpo não entra nele)
            if (state == EstadoPipa.Caida || state == EstadoPipa.Cortada) AfastarDoFino();
            var mv = position - prev;
            float len = mv.magnitude;
            if (len < 1e-5f) return 0;
            mv /= len;
            bool esfera = state != EstadoPipa.Voando;
            RaycastHit hit; Vector3 c;
            if (esfera && Physics.SphereCast(prev, RAIO_TOQUE, mv, out hit, len + 0.02f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hit.distance > 0f)
                c = prev + mv * hit.distance;
            else if (Physics.Raycast(prev, mv, out hit, len + (esfera ? RAIO_TOQUE : 0.15f), Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                c = hit.point + hit.normal * RAIO_TOQUE;
            else
            {
                // a menos de um corpo de uma parede (sem encostar): a pipa já fica de costas para ela (deitada, com 0,8 m de raio,
                // entraria nela). Só a que cai/avoa: uma esfera do tamanho do corpo.
                if (esfera)
                {
                    MedirCorpo();
                    if (Physics.SphereCast(prev, corpoRaio, mv, out var hg, len + 0.02f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hg.distance > 0f && hg.normal.y < CHAO_MIN)
                    {
                        if (ParedeAtiva() && Vector3.Dot(hg.normal, apoioN) < 0.7f) FugirDaQuina(hg.point, hg.normal);   // quina: fica na primeira, longe da outra
                        else { apoioN = hg.normal; apoioP = hg.point; apoioEm = Time.time; }
                    }
                }
                return PousoPelaPonta() ? 2 : 0;
            }
            var n = hit.normal;
            // quina: já de costas numa parede e encostou em outra (outra direção): continua de costas na primeira, afastada da segunda
            bool quina = n.y < CHAO_MIN && ParedeAtiva() && Vector3.Dot(n, apoioN) < 0.7f;
            Vector3 nAnt = apoioN, pAnt = apoioP;
            apoioN = n; apoioEm = Time.time; apoioP = hit.point;
            if (n.y >= CHAO_MIN)
            {
                var cToque = c;
                if (Pousar(ref c, out var nc)) { position = c; velocity = Vector3.zero; apoiada = true; apoioN = nc; return 2; }
                if (FalhouPousoAqui(c) && Encaixar(c)) return 2;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                // não cabe deitada (beiral, peitoril): Pousar já a afastou da parede até passar da beira; segue caindo
                position = c;
                velocity = new Vector3(0f, Mathf.Min(0f, velocity.y), 0f);
                // 24/11/2026 (T26 b19_corpo): apoio estreito no alto (topo de poste/pilar) em que Pousar NÃO a afastou: ficava parada
                // ali para sempre, com o corpo dentro. Escorrega para fora do ponto de apoio e continua caindo
                EscorregarDoApoio(cToque, hit.point, n);
                apoioN = Vector3.up; apoioEm = -99f;
                return 1;
            }
            // parede, telhado íngreme ou teto: encosta pelas costas e escorrega (atrito na parede; não sobe)
            MedirCorpo();
            position = c + n * Mathf.Max(0.02f, corpoTras + FOLGA_TOQUE + 0.02f - RAIO_TOQUE);
            // relevo da parede embaixo do corpo inteiro (vigas, pilares, molduras de laje que saltam do tijolo, como na foto): uma
            // esfera do tamanho do corpo vem de fora até a parede; a superfície em que ela encosta é a mais saliente ali — as costas
            // da pipa ficam na frente dela
            float s0 = corpoRaio + 0.3f;
            if (Physics.SphereCast(position + n * s0, corpoRaio, -n, out var hr, s0 + 0.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hr.distance > 0f)
            {
                float falta = Vector3.Dot(hr.point - position, n) + corpoTras + FOLGA_TOQUE;
                if (falta > 0f) position += n * falta;
            }
            var v = Vector3.ProjectOnPlane(velocity, n);
            v.x *= 0.6f; v.z *= 0.6f; if (v.y > 0f) v.y *= 0.3f;
            velocity = v;
            if (quina) { var pOutra = hit.point; apoioN = nAnt; apoioP = pAnt; FugirDaQuina(pOutra, n); }
            return PousoPelaPonta() ? 2 : 1;
        }

        float conferirT;

        /// <summary>
        /// 23/11/2026 (T26): pipa pousada (Perdida, ou Caída apoiada): a cada 0,25 s confere se algo entrou nela depois do pouso (carro do
        /// tráfego passando por cima, portão) ou se o chão sumiu embaixo (carro em que pousou foi embora). Invadida: sai pelo lado mais
        /// perto do que entrou e pousa de novo; sem chão (ou sem lugar): volta a cair. Custo: só as pipas pousadas, 1 esfera + 1 raio +
        /// 16 raios rasos a cada 0,25 s.
        /// </summary>
        void ConferirPouso(float dt)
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
            // 07/12/2026 (reformulação do combate, item 18): sem lixo por quadro (era OverlapSphere que aloca um vetor novo a cada chamada)
            int nOv = Physics.OverlapSphereNonAlloc(position, r + 0.4f, bufParede, mask, QT);
            for (int iOv = 0; iOv < nOv; iOv++)
            {
                var col = bufParede[iOv];
                var rb = col.attachedRigidbody; if (rb == null) continue;
                var bb = CaixaDesenhada(rb);
                if (bb.Intersects(corpoCx)) { carro = bb; break; }
            }
            if (carro == null) { conferirT -= dt; if (conferirT > 0f) return; conferirT = 0.25f; }
            if (encaixada && carro == null)
            {
                // em pé na fresta: só confere se o chão continua embaixo da ponta
                if (Physics.Raycast(position, Vector3.down, corpoRaio + FOLGA_TOQUE + 0.2f, mask, QT)) return;
                apoiada = false; encaixada = false; velocity = Vector3.zero; prev = position;
                if (state == EstadoPipa.Perdida) { state = EstadoPipa.Cortada; sobraComp = 0f; }
                return;
            }
            Collider invasor = null;
            if (Physics.OverlapSphereNonAlloc(position, 0.03f, bufParede, mask, QT) > 0) invasor = bufParede[0];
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
            if (invasor == null && !semChao && carro == null) return;
            var c = position;
            if (carro != null || (invasor != null && invasor.bounds.size.magnitude < 15f))
            {
                // carro, portão, banco: sai pelo lado mais perto da caixa dele, no chão
                var bb = carro ?? invasor.bounds;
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

        static readonly System.Collections.Generic.Dictionary<Rigidbody, Renderer[]> desenhoVeiculo = new System.Collections.Generic.Dictionary<Rigidbody, Renderer[]>();

        /// <summary>Caixa desenhada (renderers) de um veículo; os renderers são guardados por Rigidbody.</summary>
        static Bounds CaixaDesenhada(Rigidbody rb)
        {
            if (!desenhoVeiculo.TryGetValue(rb, out var rs) || rs == null) desenhoVeiculo[rb] = rs = rb.GetComponentsInChildren<Renderer>();
            Bounds bb = default; bool algum = false;
            foreach (var re in rs) { if (re == null || !re.enabled || re is ParticleSystemRenderer || re is LineRenderer || re is TrailRenderer) continue; if (!algum) { bb = re.bounds; algum = true; } else bb.Encapsulate(re.bounds); }
            return algum ? bb : new Bounds(rb.position, Vector3.zero);
        }

        /// <summary>23/11/2026 (T26): o pouso deitado falhou de novo perto do mesmo lugar há mais de 0,6 s (fresta mais estreita que a pipa).</summary>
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

        /// <summary>De costas numa parede agora (encostou há pouco ou ainda está a menos de um corpo dela).</summary>
        bool ParedeAtiva()
        {
            if (apoioN.y >= CHAO_MIN || apoioEm < 0f) return false;
            if (Time.time - apoioEm <= 0.3f) return true;
            MedirCorpo();
            return Vector3.Dot(position - apoioP, apoioN) <= corpoRaio + 0.05f;
        }

        /// <summary>
        /// Quina: a pipa está de costas na parede (apoioN) e há outra parede (<paramref name="nOutra"/>) perto: anda no plano da
        /// primeira, para longe da segunda, até o corpo (raio <see cref="corpoRaio"/>) caber.
        /// </summary>
        void FugirDaQuina(Vector3 pOutra, Vector3 nOutra)
        {
            MedirCorpo();
            var t = Vector3.ProjectOnPlane(nOutra, apoioN);
            if (t.sqrMagnitude < 1e-4f) return;
            t.Normalize();
            float dn = Vector3.Dot(position - pOutra, nOutra);
            float cos = Mathf.Max(0.3f, Vector3.Dot(t, nOutra));
            float falta = (corpoRaio + FOLGA_TOQUE - dn) / cos;
            if (falta > 0f) { position += t * Mathf.Min(falta, 1f); var vt = Vector3.Dot(velocity, t); if (vt < 0f) velocity -= t * vt; }
        }

        /// <summary>
        /// Caindo (em pé na parede ou rodando no ar): a ponta de baixo chega no chão antes do centro (a esfera é menor que o corpo). Um
        /// raio para baixo do tamanho do corpo: chegou = pousa ali (deitada). Só a que cai/avoa, descendo.
        /// </summary>
        bool PousoPelaPonta()
        {
            // toda pipa caindo (encostada na parede, em pé, ou rodando no ar): a ponta mais baixa chega antes da esfera do centro
            if (velocity.y > 0f || (state != EstadoPipa.Caida && state != EstadoPipa.Cortada)) return false;
            MedirCorpo();
            if (!Physics.Raycast(position, Vector3.down, out var hc, corpoRaio + FOLGA_TOQUE, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || hc.normal.y < CHAO_MIN) return false;
            var pc = hc.point + hc.normal * RAIO_TOQUE;
            if (!Pousar(ref pc, out var nc))
            {
                if (FalhouPousoAqui(pc) && Encaixar(pc)) return true;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                position = new Vector3(pc.x, position.y, pc.z); return false;
            }
            position = pc; velocity = Vector3.zero; apoiada = true; apoioN = nc;
            return true;
        }

        /// <summary>
        /// Pouso no chão/laje/telhado embaixo de <paramref name="c"/>: deitada de costas na superfície, afastada das paredes do lado o
        /// tanto que o corpo mede no plano (8 raios na altura dela). False = ali não cabe (beiral estreito): segue caindo.
        /// </summary>
        bool Pousar(ref Vector3 c, out Vector3 n)
        {
            n = Vector3.up;
            MedirCorpo();
            float r = corpoRaio + FOLGA_TOQUE;
            float px = 0f, nx = 0f, pz = 0f, nz = 0f;
            for (int k = 0; k < 16; k++)
            {
                // rente ao chão (meio-fio, degrau, rodapé) e na altura do cabresto, que fica para cima
                var o = c + Vector3.up * ((k < 8 ? 0.04f : 0.25f) - RAIO_TOQUE);
                var dir = Quaternion.Euler(0f, (k & 7) * 45f, 0f) * Vector3.forward;
                if (!Physics.Raycast(o, dir, out var h, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || h.normal.y >= CHAO_MIN) continue;
                var hn = new Vector3(h.normal.x, 0f, h.normal.z);
                if (hn.sqrMagnitude < 1e-6f) continue;
                hn.Normalize();
                float falta = (r - h.distance) * Mathf.Max(0.2f, -Vector3.Dot(dir, hn));
                var e = hn * falta;
                px = Mathf.Max(px, e.x); nx = Mathf.Min(nx, e.x); pz = Mathf.Max(pz, e.z); nz = Mathf.Min(nz, e.z);
            }
            var novo = c + new Vector3(px + nx, 0f, pz + nz);
            if (!Physics.Raycast(novo + Vector3.up * 0.6f, Vector3.down, out var hc, 0.6f + RAIO_TOQUE + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                || hc.normal.y < CHAO_MIN || hc.point.y < c.y - RAIO_TOQUE - 0.4f) { c = novo; return false; }
            n = hc.normal;
            c = hc.point + n * (corpoTras + FOLGA_TOQUE);
            // 23/11/2026 (T26): meio-fio, degrau, pedra, beira de calçada embaixo do corpo: 17 raios no disco do corpo (centro, 8 a 50% e
            // 8 a 100% do raio) medem o que está embaixo de cada parte; a pipa (plana, inclinada como o chão do centro) sobe o que falta
            // para nenhuma parte entrar (eram 4 raios a 60%, e só em chão: a ponta entrava 8 cm no meio-fio)
            float sobe = 0f, ny = Mathf.Max(0.3f, n.y);
            for (int k = 0; k < 17; k++)
            {
                var off = k == 0 ? Vector3.zero : Quaternion.Euler(0f, (k - 1) * 45f + (k > 8 ? 22.5f : 0f), 0f) * Vector3.forward * (corpoRaio * (k > 8 ? 1f : 0.5f));
                float planoY = hc.point.y - (n.x * off.x + n.z * off.z) / ny;
                var q = new Vector3(c.x + off.x, planoY + 0.6f, c.z + off.z);
                if (Physics.Raycast(q, Vector3.down, out var hq, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hq.distance > 0f)
                    sobe = Mathf.Max(sobe, hq.point.y - planoY);
            }
            c.y += sobe;
            // 23/11/2026 (T26): parede/fachada/mureta do lado, medida NO PLANO da pipa (em telhado inclinado o raio horizontal batia no
            // próprio telhado): 16 raios do centro até a borda do corpo; batendo em algo que não é o chão em que ela deita, o corpo se
            // afasta o que falta (3 voltas) e o chão embaixo é medido de novo
            for (int volta = 0; volta < 3; volta++)
            {
                var emp = Vector3.zero;
                var t1 = Vector3.Cross(n, Vector3.forward); if (t1.sqrMagnitude < 1e-4f) t1 = Vector3.Cross(n, Vector3.right); t1.Normalize();
                var t2 = Vector3.Cross(n, t1);
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * Mathf.PI / 8f;
                    var dir = t1 * Mathf.Cos(ang) + t2 * Mathf.Sin(ang);
                    foreach (float alt in new[] { 0.01f, 0.12f })
                    {
                        if (!Physics.Raycast(c + n * alt, dir, out var hw, r, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                        if (Vector3.Dot(hw.normal, n) > 0.8f) continue;   // o próprio chão/telhado
                        var fora = Vector3.ProjectOnPlane(hw.normal, n);
                        if (fora.sqrMagnitude < 1e-4f) continue;
                        fora.Normalize();
                        float falta = (r - hw.distance) * Mathf.Max(0.2f, -Vector3.Dot(dir, fora));
                        if (falta > Vector3.Dot(emp, fora)) emp += fora * (falta - Vector3.Dot(emp, fora));
                    }
                }
                if (emp.sqrMagnitude < 1e-6f) break;
                var novoC = c + emp;
                if (!Physics.Raycast(novoC + n * 0.6f, -n, out var hn2, 1.4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || hn2.normal.y < CHAO_MIN) { c = novoC; return false; }   // saiu da laje: segue caindo
                n = hn2.normal;
                c = hn2.point + n * (corpoTras + FOLGA_TOQUE);
            }
            // 24/11/2026 (T26 b19_corpo): pose final conferida no corpo INTEIRO (não só no centro e em 16 raios): sobe o que falta para
            // nada do disco ficar dentro (borda de patamar, degrau, meio-fio, pedra) e, se assentar melhor, deita pelos pontos de apoio
            AssentarCorpo(ref c, ref n);
            // a raiz da cauda do modelo (nó/fita presa na ponta da pipa) fica no plano da pipa: sobe o que falta para a espessura dela caber
            var fisR = kiteMesh != null ? PipasModelos.Fisica(kiteMesh.gameObject) : null;
            if (fisR != null) { float faltaRaiz = fisR.FolgaRaiz - (corpoTras + FOLGA_TOQUE); if (faltaRaiz > 0f) c += n * faltaRaiz; }
            return true;
        }

        // ------------------------------------------------------------------------------------------ 24/11/2026 (T26 b19_corpo)
        /// <summary>Obstáculo fino e alto: caixa do colisor com no máximo esta largura (m) nos dois lados do chão...</summary>
        const float FINO_LARGURA = 1.0f;
        /// <summary>...e pelo menos esta altura (m): poste, tronco, placa. Mureta, meio-fio e parede não entram (regras de antes).</summary>
        const float FINO_ALTURA = 1.5f;
        /// <summary>Folga (m) entre a esfera do corpo e a caixa do obstáculo fino.</summary>
        const float FINO_FOLGA = 0.03f;
        /// <summary>Apoio estreito no alto: passo (m) e velocidade (m/s) com que a pipa escorrega para fora dele.</summary>
        const float ESCORREGA_PASSO = 0.06f, ESCORREGA_VEL = 1.5f;
        /// <summary>Pouso: altura (m) de onde o disco do corpo desce, meia-espessura (m) das caixas do disco, subida (m) abaixo da qual a
        /// pose fica como está, subida (m) a partir da qual se tenta o plano dos pontos de apoio, e o menor y da normal desse plano.</summary>
        const float ASSENTA_ALTO = 0.6f, ASSENTA_ESP = 0.004f, ASSENTA_MIN = 0.002f, ASSENTA_INCLINA = 0.01f, ASSENTA_NY = 0.8f;
        static readonly Collider[] finoBuf = new Collider[32];
        static readonly RaycastHit[] assentaBuf = new RaycastHit[16];
        static readonly float[] assentaY = new float[17];

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w0_M45: corpo 144 mm no Poste_04, e 327 mm atravessando): a pipa que cai só era sólida no centro
        /// (esfera de <see cref="RAIO_TOQUE"/>); um poste a menos de um corpo do centro passava pelo meio dela. Agora, obstáculo fino e
        /// alto (pela caixa do colisor) a menos de <see cref="corpoEsfera"/> do centro: o centro sai para o lado até a esfera do corpo
        /// não tocar a caixa. O corpo cabe na esfera e o colisor cabe na caixa: em nenhum giro o corpo entra nele. A pipa escorrega
        /// para fora e continua caindo. Custo: 1 OverlapSphere por passo, só da pipa Caída/Cortada.
        /// </summary>
        void AfastarDoFino()
        {
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float R = corpoEsfera + FINO_FOLGA;
            int nb = Physics.OverlapSphereNonAlloc(position, R, finoBuf, mask, QT);
            for (int i = 0; i < nb; i++)
            {
                var col = finoBuf[i]; finoBuf[i] = null;
                if (col == null || col.attachedRigidbody != null || col is CharacterController) continue;   // veículo/gente: regras de antes
                var bb = col.bounds;
                if (Mathf.Max(bb.size.x, bb.size.z) > FINO_LARGURA || bb.size.y < FINO_ALTURA) continue;
                var q = bb.ClosestPoint(position);
                var h = position - q; float dy = h.y; h.y = 0f;
                float precisa2 = R * R - dy * dy;
                if (precisa2 <= 0f) continue;
                float precisa = Mathf.Sqrt(precisa2), tem = h.magnitude, falta;
                Vector3 fora;
                if (tem > 1e-3f) { if (tem >= precisa) continue; fora = h / tem; falta = precisa - tem; }
                else
                {
                    // centro em cima, embaixo ou dentro da caixa: sai para o lado em que já está (ou de onde veio)
                    fora = position - bb.center; fora.y = 0f;
                    if (fora.sqrMagnitude < 1e-6f) { fora = prev - position; fora.y = 0f; }
                    if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
                    fora.Normalize();
                    falta = precisa + Mathf.Max(bb.extents.x, bb.extents.z);
                }
                // só anda até onde o caminho está livre (outra coisa do lado: fica encostada nela, a varredura do passo resolve)
                if (Physics.SphereCast(position, RAIO_TOQUE, fora, out var hw, falta, mask, QT) && hw.collider != col) falta = Mathf.Max(0f, hw.distance - 0.01f);
                position += fora * falta;
                float vn = Vector3.Dot(velocity, fora);
                if (vn < 0f) velocity -= fora * vn;
            }
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w0_M45: "Cortada" 25 s parada a 8,19 m): a esfera encostou numa superfície "de chão" (normal para
        /// cima) em que a pipa não cabe deitada, e <see cref="Pousar"/> não a afastou (sem parede do lado) — topo de poste ou de pilar.
        /// Ficava no mesmo ponto para sempre, com a velocidade horizontal zerada. Se não há chão de verdade embaixo do centro, anda para
        /// o lado de fora do ponto de apoio e ganha velocidade para fora: escorrega e continua caindo. Com chão embaixo do centro
        /// (fresta) ou afastada por Pousar (beiral): nada muda.
        /// </summary>
        void EscorregarDoApoio(Vector3 cToque, Vector3 pApoio, Vector3 nApoio)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float ax = position.x - cToque.x, az = position.z - cToque.z;
            if (ax * ax + az * az > 1e-4f) return;   // Pousar já a tirou da beira
            if (Physics.Raycast(position, Vector3.down, out var hb, RAIO_TOQUE + 0.4f, mask, QT) && hb.normal.y >= CHAO_MIN) return;   // fresta: regra de antes
            var fora = position - pApoio; fora.y = 0f;
            if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(nApoio.x, 0f, nApoio.z);
            if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            fora.Normalize();
            if (!Physics.Raycast(position, fora, RAIO_TOQUE + ESCORREGA_PASSO, mask, QT)) position += fora * ESCORREGA_PASSO;
            velocity += fora * ESCORREGA_VEL;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo): quanto (m) a pipa deitada em <paramref name="c"/> com a normal <paramref name="n"/> tem de subir
        /// pela normal para NADA do disco do corpo ficar dentro do que está embaixo. O disco (polígono de 16 lados de raio
        /// <see cref="corpoRaio"/> = união de 8 caixas finas giradas de 22,5° em 22,5°) desce de <see cref="ASSENTA_ALTO"/> acima até
        /// encostar: não há vão entre medidas (os raios deixavam até 0,6 m sem medir na borda). 0 = já está assentada.
        /// </summary>
        float SobraCorpo(Vector3 c, Vector3 n)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var t1 = Vector3.Cross(n, Vector3.forward); if (t1.sqrMagnitude < 1e-4f) t1 = Vector3.Cross(n, Vector3.right); t1.Normalize();
            var b0 = Quaternion.LookRotation(t1, n);
            float ap = corpoRaio * Mathf.Cos(Mathf.PI / 16f), meia = ap * Mathf.Tan(Mathf.PI / 16f);
            var he = new Vector3(meia, ASSENTA_ESP, ap);
            float sobe = 0f;
            for (int k = 0; k < 8; k++)
            {
                var rot = Quaternion.AngleAxis(k * 22.5f, n) * b0;
                int nh = Physics.BoxCastNonAlloc(c + n * ASSENTA_ALTO, he, -n, assentaBuf, rot, ASSENTA_ALTO + 0.6f, mask, QT);
                for (int i = 0; i < nh; i++)
                {
                    float dist = assentaBuf[i].distance;
                    if (dist <= 0f) continue;   // já tocava na partida (parede do lado, beiral em cima): não é o apoio
                    sobe = Mathf.Max(sobe, ASSENTA_ALTO - dist - ASSENTA_ESP + corpoTras + FOLGA_TOQUE);
                }
            }
            return sobe;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo): plano ajustado (mínimos quadrados) aos pontos de apoio reais embaixo do corpo: centro, 8 a 50% e
        /// 8 a 100% do raio, por raios para baixo. False = algum raio não achou apoio, ou o plano é íngreme demais para pousar.
        /// </summary>
        bool PlanoDasPontas(Vector3 c, Vector3 n, out Vector3 c2, out Vector3 n2)
        {
            c2 = c; n2 = n;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float ny = Mathf.Max(0.3f, n.y), sy = 0f, sxy = 0f, szy = 0f, sxx = 0f, szz = 0f;
            for (int k = 0; k < 17; k++)
            {
                var off = k == 0 ? Vector3.zero : Quaternion.Euler(0f, (k - 1) * 45f + (k > 8 ? 22.5f : 0f), 0f) * Vector3.forward * (corpoRaio * (k > 8 ? 1f : 0.5f));
                float planoY = c.y - (n.x * off.x + n.z * off.z) / ny;
                if (!Physics.Raycast(new Vector3(c.x + off.x, planoY + ASSENTA_ALTO, c.z + off.z), Vector3.down, out var hq, 2f * ASSENTA_ALTO, mask, QT) || hq.distance <= 0f) return false;
                assentaY[k] = hq.point.y;
                sy += hq.point.y; sxy += off.x * hq.point.y; szy += off.z * hq.point.y; sxx += off.x * off.x; szz += off.z * off.z;
            }
            if (sxx < 1e-6f || szz < 1e-6f) return false;
            // os 17 pontos são simétricos em volta do centro (somas de x, z e xz = 0): y = média + (sxy/sxx)·x + (szy/szz)·z
            var nn = new Vector3(-sxy / sxx, 1f, -szy / szz).normalized;
            if (nn.y < ASSENTA_NY) return false;
            n2 = nn;
            c2 = new Vector3(c.x, sy / 17f, c.z) + nn * (corpoTras + FOLGA_TOQUE);
            return true;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w2_V0: corpo 56 mm e rabiola ponto 0 46 mm na borda do Vila_Patamares_pedra): a pose final do
        /// pouso é conferida no corpo inteiro. Chão plano (subida até <see cref="ASSENTA_MIN"/>): fica como está. Senão sobe pela normal
        /// o que falta; se precisou subir mais de <see cref="ASSENTA_INCLINA"/>, tenta o plano dos pontos de apoio (deitada na borda,
        /// inclinada) e fica com ele se assentar mais perto — sempre sem nada do disco dentro.
        /// </summary>
        void AssentarCorpo(ref Vector3 c, ref Vector3 n)
        {
            float sobe = SobraCorpo(c, n);
            if (sobe <= ASSENTA_MIN) return;
            if (sobe > ASSENTA_INCLINA && PlanoDasPontas(c, n, out var c2, out var n2))
            {
                float sobe2 = SobraCorpo(c2, n2);
                if (sobe2 < sobe - 0.005f) { c = c2 + n2 * sobe2; n = n2; return; }
            }
            c += n * sobe;
        }

        /// <summary>
        /// Caída (bateu voando) e ainda não pousou: cai com a gravidade, levada de leve pelo vento, escorregando na parede, até um chão
        /// de verdade. A linha do carretel acompanha (até <see cref="maxLine"/>).
        /// </summary>
        void PassoCaidaLivre(float dt)
        {
            var w = windField.Amostra(position);
            float k = Mathf.Min(1f, 2f * dt);
            velocity.x += (w.x * ventoCortada - velocity.x) * k;
            velocity.z += (w.z * ventoCortada - velocity.z) * k;
            velocity.y -= GRAVIDADE * dt;
            if (velocity.y < -quedaMaxCortada) velocity.y = -quedaMaxCortada;
            prev = position;
            position += velocity * dt;
            var r = position - anchor; float L = r.magnitude;
            if (L > maxLine && L > 1e-4f) { position = anchor + r * (maxLine / L); L = maxLine; }
            lineLength = Mathf.Clamp(Mathf.Max(lineLength, L), 1.5f, maxLine);
            heading = Tri.Wrap(heading + dt * 0.8f);
            Varrer(false);
        }

        /// <summary>A pipa caída/avoada encostada numa superfície fica de costas nela (direção d = −normal); senão, false.</summary>
        bool ApoioVisual(out Vector3 dApoio)
        {
            dApoio = Vector3.zero;
            // 23/11/2026 (T26): pousada no chão = a cauda do modelo não sobe com o vento (subia 7 m e entrava por baixo dos beirais)
            if (kiteMesh != null)
            {
                if (fisDe != kiteMesh || fisFilhos != kiteMesh.childCount) { fisDe = kiteMesh; fisFilhos = kiteMesh.childCount; fisCache = PipasModelos.Fisica(kiteMesh.gameObject); }
                if (fisCache != null) fisCache.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
            }
            rabiola.pousada = state == EstadoPipa.Perdida || (state == EstadoPipa.Caida && apoiada);
            if (state != EstadoPipa.Caida && state != EstadoPipa.Cortada && state != EstadoPipa.Perdida) return false;
            // ainda perto da parede em que encostou (escorregando sem o vento a empurrar contra ela): continua de costas nela
            if (!apoiada && Time.time - apoioEm > 0.3f && !ParedeAtiva()) return false;
            dApoio = -apoioN;
            return true;
        }

        readonly float[] linhaChao = new float[33]; float linhaChaoT;

        /// <summary>
        /// Pipa caída (ainda na linha): a linha da mão até ela não fica embaixo do chão (a barriga deitava a linha dentro do chão).
        /// O chão embaixo de cada ponto é procurado a cada 0,3 s (só a pipa caída, que é rara).
        /// </summary>
        void LinhaNoChao(float dt)
        {
            int n = linePts.Length;
            linhaChaoT -= dt;
            if (linhaChaoT <= 0f)
            {
                linhaChaoT = 0.05f;   // 23/11/2026 (T26): era 0,3 s (a pipa movida deixava a linha com o chão velho)
                for (int i = 0; i < n; i++)
                {
                    // a partir da reta mão → pipa (a barriga só desce abaixo dela): não pega telhado/toldo acima da linha
                    var p = linePts[i];
                    // 23/11/2026 (T26): de 1 m acima do ponto, no mínimo (meio-fio/mureta mais altos que a reta mão → pipa ficavam por cima)
                    float topo = Mathf.Max(Mathf.Lerp(anchor.y, position.y, i / (float)(n - 1)) + 0.3f, p.y + 1f);
                    linhaChao[i] = Physics.Raycast(new Vector3(p.x, topo, p.z), Vector3.down, out var h, Mathf.Max(0f, topo - p.y) + 5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                        ? h.point.y : float.NegativeInfinity;
                }
            }
            for (int i = 1; i < n - 1; i++) if (linePts[i].y < linhaChao[i] + 0.01f) linePts[i].y = linhaChao[i] + 0.01f;
            // 23/11/2026 (T26): o trecho entre dois pontos não corta quina (mureta, degrau, beira de laje): o ponto sobe por cima dela
            for (int i = 1; i < n - 1; i++)
            {
                if (!Physics.Linecast(linePts[i - 1], linePts[i], out var h, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                // o trecho cruza algo (escada, portão, mureta, carro): o ponto sobe por cima do que está naquela coluna (raio de 12 m
                // acima para baixo) — a linha passa por cima, como passaria de verdade
                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, Mathf.Max(cx.y, h.point.y) + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && ht.point.y + 0.02f > cx.y)
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z);
            }
            // 2ª volta: o trecho até a pipa e os que ainda cortam quina na diagonal
            for (int i = n - 2; i >= 1; i--)
            {
                bool cruza = Physics.Linecast(linePts[i], linePts[i + 1], Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || Physics.Linecast(linePts[i - 1], linePts[i], Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                if (!cruza) continue;
                var cx = linePts[i];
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
            }
        }

        /// <summary>Põe a pipa pousada em <paramref name="p"/> (a pipa perdida que escorregou do telhado para a rua), afastada das paredes.</summary>
        void PousarEm(Vector3 p)
        {
            var c = p + Vector3.up * RAIO_TOQUE;
            if (Pousar(ref c, out var n)) { position = c; apoioN = n; apoiada = true; }
            else position = p;
            kiteMesh.position = position;
            if (apoiada)
            {
                d = -apoioN; CalcularBico();
                if (Vector3.Cross(-d, nose).sqrMagnitude > 1e-8f) kiteMesh.rotation = Quaternion.LookRotation(-d, nose);
            }
        }

        // pedaço de linha da avoada: chão e paredes (planos procurados a cada 0,2 s)
        readonly Vector3[] sobraPlanoP = new Vector3[2], sobraPlanoN = new Vector3[2];
        int sobraPlanos; float sobraChaoY = float.NegativeInfinity, sobraT;

        /// <summary>O pedaço de linha da cortada não entra no chão nem na parede.</summary>
        void ColidirSobra(float dt)
        {
            int n = linePts.Length;
            sobraT -= dt;
            if (sobraT <= 0f)
            {
                sobraT = 0.2f;
                sobraPlanos = ParedeCauda.Planos(position, linePts, n, sobraPlanoP, sobraPlanoN);
                var ponta = linePts[n - 1];
                sobraChaoY = Physics.Raycast(new Vector3(ponta.x, Mathf.Max(ponta.y, position.y) + 0.1f, ponta.z), Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : float.NegativeInfinity;
            }
            for (int i = 1; i < n; i++)
                if (linePts[i].y < sobraChaoY + 0.01f) { linePts[i].y = sobraChaoY + 0.01f; sobraAnt[i] = Vector3.Lerp(sobraAnt[i], linePts[i], 0.8f); }
            ParedeCauda.Empurrar(linePts, sobraAnt, 1, n, sobraPlanoP, sobraPlanoN, sobraPlanos, 0.01f);
        }
    }

    /// <summary>
    /// 22/11/2026 (T26): rabiola, caudas e pedaço de linha não passam da parede. A cada 0,2 s, 3 raios da raiz (ponta da pipa) até
    /// 1/3, 2/3 e a ponta da corrente acham até 2 paredes (normal deitada); a cada passo, todo ponto atrás do plano volta para a
    /// frente dele com a folga pedida. Barato: 3 raios a cada 0,2 s por rabiola visível, e produtos escalares.
    /// </summary>
    public static class ParedeCauda
    {
        /// <summary>Normal com |y| abaixo disto = parede (o chão é tratado à parte, pelo raio para baixo).</summary>
        const float PAREDE_MAX_Y = 0.7f;

        /// <summary>Procura até 2 planos de parede entre <paramref name="raiz"/> e a corrente <paramref name="pts"/> (n pontos).</summary>
        public static int Planos(Vector3 raiz, Vector3[] pts, int n, Vector3[] pp, Vector3[] pn)
        {
            int k = 0;
            if (n < 2) return 0;
            int a = Mathf.Max(1, n / 3), b = Mathf.Max(1, (2 * n) / 3), c = n - 1;
            for (int s = 0; s < 3 && k < pp.Length; s++)
            {
                int idx = s == 0 ? a : s == 1 ? b : c;
                if (s > 0 && idx == (s == 1 ? a : b)) continue;
                var d = pts[idx] - raiz; float len = d.magnitude;
                if (len < 0.05f) continue;
                if (!Physics.Raycast(raiz, d / len, out var h, len + 0.1f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(h.normal.y) >= PAREDE_MAX_Y) continue;
                bool igual = false;
                for (int j = 0; j < k; j++) if (Vector3.Dot(pn[j], h.normal) > 0.95f && Mathf.Abs(Vector3.Dot(h.point - pp[j], pn[j])) < 0.1f) { igual = true; break; }
                if (igual) continue;
                pp[k] = h.point; pn[k] = h.normal; k++;
            }
            return k;
        }

        /// <summary>Todo ponto de <paramref name="de"/> a n−1 a menos de <paramref name="folga"/> do plano (ou atrás dele) volta para a frente.</summary>
        public static void Empurrar(Vector3[] pts, Vector3[] prev, int de, int n, Vector3[] pp, Vector3[] pn, int k, float folga)
        {
            for (int j = 0; j < k; j++)
            {
                var P = pp[j]; var N = pn[j];
                for (int i = de; i < n; i++)
                {
                    float s = Vector3.Dot(pts[i] - P, N);
                    if (s >= folga) continue;
                    var e = N * (folga - s);
                    pts[i] += e;
                    prev[i] = Vector3.Lerp(prev[i] + e, pts[i], 0.6f);   // atrito na parede
                }
            }
        }

        static readonly Vector3[] DIRS = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        static Vector3[] dirs26;
        /// <summary>23/11/2026 (T26 b18): as 26 direções do cubo (6 faces, 12 arestas, 8 cantos), normalizadas.</summary>
        public static Vector3[] Dirs26
        {
            get
            {
                if (dirs26 != null) return dirs26;
                var l = new System.Collections.Generic.List<Vector3>();
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) l.Add(new Vector3(x, y, z).normalized);
                return dirs26 = l.ToArray();
            }
        }

        static readonly System.Collections.Generic.Dictionary<int, Vector3[]> dirsCache = new System.Collections.Generic.Dictionary<int, Vector3[]>();
        /// <summary>23/11/2026 (T26 b18): <paramref name="n"/> direções espalhadas na esfera (espiral de Fibonacci) + as 26 do cubo. Com 1200,
        /// o vértice extremo em qualquer direção fica a menos de 0,3 mm do extremo de uma destas num laço de 14 cm de alcance.</summary>
        public static Vector3[] Dirs(int n)
        {
            if (dirsCache.TryGetValue(n, out var l)) return l;
            l = new Vector3[n + 26]; float ga = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++) { float y = 1f - 2f * (i + 0.5f) / n; float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); float a = ga * i; l[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            var D = Dirs26; for (int i = 0; i < 26; i++) l[n + i] = D[i];
            dirsCache[n] = l; return l;
        }
        public static Vector3[] DirsN => Dirs(1200);

        /// <summary>23/11/2026 (T26 b18): vértices extremos de <paramref name="m"/> em ~1200 direções (sem malha legível: 8 cantos da caixa).</summary>
        public static Vector3[] Extremos(Mesh m)
        {
            if (m == null) return new Vector3[0];
            var b = m.bounds; var l = new System.Collections.Generic.List<Vector3>();
            if (!m.isReadable)
            {
                for (int q = 0; q < 8; q++) l.Add(new Vector3((q & 1) == 0 ? b.min.x : b.max.x, (q & 2) == 0 ? b.min.y : b.max.y, (q & 4) == 0 ? b.min.z : b.max.z));
                return l.ToArray();
            }
            var v = m.vertices; var D = DirsN; var ja = new System.Collections.Generic.HashSet<int>();
            for (int d = 0; d < D.Length; d++)
            {
                float mx = float.MinValue; int bi = -1;
                for (int i = 0; i < v.Length; i++) { float s = Vector3.Dot(v[i] - b.center, D[d]); if (s > mx) { mx = s; bi = i; } }
                if (bi >= 0 && ja.Add(bi)) l.Add(v[bi]);
            }
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): o que conferir numa peça rígida pequena (laço): TODOS os vértices, sem repetir (os extremos
        /// sozinhos não veem a quina que entra pelo meio da asa); malha grande (> 400 vértices) ou ilegível: só os extremos.</summary>
        public static Vector3[] Amostras(Mesh m)
        {
            if (m == null) return new Vector3[0];
            if (!m.isReadable || m.vertexCount > 400) return Extremos(m);
            var ja = new System.Collections.Generic.HashSet<Vector3>(); var l = new System.Collections.Generic.List<Vector3>();
            foreach (var v in m.vertices) if (ja.Add(v)) l.Add(v);
            return l.ToArray();
        }

        /// <summary>23/11/2026 (T26 b18): a amostra que mais entrou no cenário (m; 0 = nenhuma) e a normal por onde sair. Mesma conta
        /// da prova: raio do centro ao vértice; profundidade = (ponto batido − vértice)·normal.</summary>
        static float PiorAmostra(Vector3 p, Quaternion R, Vector3 esc, Vector3[] am, int mask, out Vector3 nP)
        {
            float pior = 0f; nP = Vector3.zero;
            for (int s = 0; s < am.Length; s++)
            {
                var w = p + R * Vector3.Scale(esc, am[s]);
                if (!Physics.Linecast(p, w, out var h, mask, QueryTriggerInteraction.Ignore)) continue;
                float prof = Vector3.Dot(h.point - w, h.normal);
                if (prof > pior) { pior = prof; nP = h.normal; }
            }
            return pior;
        }

        /// <summary>
        /// 23/11/2026 (T26 b18): centro <paramref name="c"/> de uma peça sólida (laço/fita) com rotação <paramref name="R"/> e escala
        /// <paramref name="esc"/>: cada amostra (vértice extremo, espaço local) ligada ao centro por Linecast; a que cruza o cenário empurra
        /// o centro pela normal o que passou + <paramref name="margem"/> (até 8 voltas: quina = 2 superfícies). Só anda para um lugar se o
        /// trecho de <paramref name="cima"/> até ele não cruza nada e ele está livre. Devolve o centro (igual a <paramref name="c"/> se
        /// nada entrou ou não deu para melhorar) e, em <paramref name="resto"/>, o quanto a pior amostra AINDA entra no lugar devolvido
        /// (0 = a peça inteira está fora).
        /// </summary>
        public static Vector3 AmostrasFora(Vector3 c, Quaternion R, Vector3 esc, Vector3[] am, Vector3 cima, float margem, out float resto)
        {
            resto = 0f;
            if (am == null || am.Length == 0) return c;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float pior0 = PiorAmostra(c, R, esc, am, mask, out var nP);
            if (pior0 <= 0f) return c;
            var p = c; float pior = pior0;
            for (int it = 0; it < 8 && pior > 0f; it++)
            {
                var q = p + nP * (pior + margem);
                if (Physics.Linecast(cima, q, mask, QT) || Physics.CheckSphere(q, 0.003f, mask, QT)) break;   // não há para onde sair por aqui
                p = q; pior = PiorAmostra(p, R, esc, am, mask, out nP);
            }
            if (pior >= pior0) { resto = pior0; return c; }
            resto = pior; return p;
        }

        /// <summary>
        /// 23/11/2026 (T26): corrente sólida (cauda dos modelos e rabiola de laços). Cada ponto é uma esfera de raio <paramref name="rc"/>
        /// que vai do último lugar livre (<paramref name="ok"/>) até o novo e para na superfície — chão, parede, teto, beiral, laje, de
        /// qualquer lado —, escorregando nela; o trecho do ponto de cima até ele nunca cruza uma superfície (se cruza, o ponto para
        /// nela: nunca fica do outro lado). <paramref name="cn"/> = normal da superfície em que o ponto encosta (ou que está a menos de
        /// <paramref name="perto"/>), zero = solto. Longe de tudo (pipa no céu): só 1 CheckBox. Devolve se há cenário perto.
        /// </summary>
        public static bool Solida(Vector3[] p, Vector3[] prev, Vector3[] ok, Vector3[] cn, int n, float rc, float perto, float[] rcK = null, float[] comp = null)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float rMax = rc; if (rcK != null) for (int k = 1; k < n; k++) rMax = Mathf.Max(rMax, rcK[k]);
            var b = new Bounds(p[0], Vector3.zero);
            for (int k = 1; k < n; k++) { b.Encapsulate(p[k]); if ((ok[k] - p[k]).sqrMagnitude < 4f) b.Encapsulate(ok[k]); }
            b.Expand(2f * (perto + rMax + 0.06f));
            if (!Physics.CheckBox(b.center, b.extents, Quaternion.identity, mask, QT))
            {
                for (int k = 0; k < n; k++) { ok[k] = p[k]; cn[k] = Vector3.zero; }
                return false;
            }
            ok[0] = p[0];
            for (int k = 1; k < n; k++)
            {
                float r = rcK != null ? rcK[k] : rc;
                var pa = p[k - 1];
                var de = ok[k];
                if ((de - p[k]).sqrMagnitude > 4f || Physics.CheckSphere(de, r, mask, QT) || Physics.Linecast(pa, de, mask, QT)) de = pa;   // ponto novo/teleporte/tocando
                var alvo = p[k]; var cnK = Vector3.zero;
                for (int it = 0; it < 3; it++)
                {
                    var mv = alvo - de; float len = mv.magnitude; if (len < 1e-5f) break;
                    mv /= len;
                    if (!Physics.SphereCast(de, r, mv, out var h, len, mask, QT)) break;
                    var enc = de + mv * Mathf.Max(0f, h.distance - 0.002f) + h.normal * 0.002f;
                    cnK = h.normal;
                    alvo = it == 2 ? enc : enc + Vector3.ProjectOnPlane(alvo - enc, h.normal);   // escorrega na superfície
                    de = enc;
                }
                // o trecho do ponto de cima até este nunca cruza uma superfície (raio zero: sem o ponto cego da esfera que já começa encostada)
                for (int it = 0; it < 3; it++)
                {
                    if (!Physics.Linecast(pa, alvo, out var hl, mask, QT)) break;
                    cnK = hl.normal;
                    var resto = alvo - hl.point;
                    alvo = hl.point + hl.normal * Mathf.Min(r, 0.02f) + Vector3.ProjectOnPlane(resto, hl.normal);   // desliza na superfície
                }
                if (Physics.Linecast(pa, alvo, out var hl2, mask, QT)) { alvo = hl2.point + hl2.normal * 0.005f; cnK = hl2.normal; }
                // superfície a menos de "perto" (chão, parede, teto, de qualquer lado): a mais perto dá a normal em que o laço/fita deita;
                // se o centro ficou a menos de r dela, sai para fora
                if (Physics.CheckSphere(alvo, perto + r, mask, QT))
                {
                    float melhor = float.MaxValue; var nPerto = Vector3.zero;
                    for (int d = 0; d < 7; d++)
                    {
                        var dir = d < 6 ? DIRS[d] : (cn[k] != Vector3.zero ? -cn[k] : Vector3.down);
                        if (Physics.Raycast(alvo, dir, out var hq, perto + r, mask, QT) && hq.distance < melhor) { melhor = hq.distance; nPerto = hq.normal; }
                    }
                    if (cnK == Vector3.zero) cnK = nPerto;
                    if (melhor < r && nPerto != Vector3.zero)
                    {
                        var fora = alvo + nPerto * (r - melhor + 0.002f);
                        if (!Physics.Linecast(pa, fora, mask, QT)) alvo = fora;
                    }
                }
                // o trecho volta ao comprimento de repouso (a pele vem do osso de cima com esse comprimento: trecho curto = a fita passa do
                // osso para dentro do que o parou); desliza na superfície em que encostou, ou se afasta dela
                if (comp != null)
                {
                    var d0 = alvo - pa; float len = d0.magnitude; float L = comp[k];
                    if (len > 1e-5f && Mathf.Abs(len - L) > 0.005f)
                    {
                        var nn = cnK != Vector3.zero ? cnK : Vector3.up;
                        var tg = Vector3.ProjectOnPlane(d0, nn); tg = tg.sqrMagnitude > 1e-8f ? tg.normalized : Vector3.zero;
                        var c1 = pa + d0 / len * L;
                        var c2 = pa + (tg + nn * 0.15f).normalized * L;
                        var c3 = pa + (tg * 0.5f + nn).normalized * L;
                        var c4 = pa + nn * L;
                        foreach (var cand in new[] { c1, c2, c3, c4 })
                            if (!Physics.CheckSphere(cand, r * 0.9f, mask, QT) && !Physics.Linecast(pa, cand, mask, QT)) { alvo = cand; break; }
                    }
                }
                if ((alvo - p[k]).sqrMagnitude > 1e-12f) prev[k] = Vector3.Lerp(prev[k] + (alvo - p[k]), alvo, 0.8f);   // atrito
                p[k] = alvo; ok[k] = alvo; cn[k] = cnK;
            }
            return true;
        }

        /// <summary>Normal da superfície (parede achada ou chão em <paramref name="chaoY"/>) a menos de <paramref name="dist"/> do ponto.</summary>
        public static bool Perto(Vector3 p, Vector3[] pp, Vector3[] pn, int k, float chaoY, float dist, out Vector3 n)
        {
            for (int j = 0; j < k; j++) if (Vector3.Dot(p - pp[j], pn[j]) < dist) { n = pn[j]; return true; }
            if (p.y - chaoY < dist) { n = Vector3.up; return true; }
            n = Vector3.up; return false;
        }
    }
}
