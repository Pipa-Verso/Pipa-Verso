using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Queda na rua (GTA IV): os comportamentos NM e as entradas. Tempos conferidos com as fichas (ParametrosQueda.tempos):
    //  • empurrão/esbarrão → NMBalance: cambaleia com PASSOS de recuperação (shoved_b/l/r 0,80–0,87 s, shoved_f 1,97 s / 7 toques);
    //  • golpe fraco → NMFlinch (inclina para longe, arqueia, mãos à frente); golpe médio → NMShot MELEE (até 100 passos);
    //  • golpe forte → MELEE_KNOCK_DOWN: cabeça/braços soltos 0,3–0,5 s e pernas cedem → quadril no chão em ~0,5–0,7 s (ko_*);
    //  • nocaute → desaba sem proteger (inconsciente) e fica mais tempo no chão;
    //  • atropelamento → NMBrace antes + impacto pelo vetor/velocidade do carro (pernas varridas, capô, lançado);
    //  • tropeço no meio-fio → o pé prende, o tronco segue (trip_up: 0,97 s), cai se vinha rápido;
    //  • queda de altura → NMHFall (moinho de braços + pedalar) e, 0,3 s antes do chão, catchFall (braços à frente);
    //  • bicicleta → NMJumpRollFromRoadVehicle (herda a velocidade, +3 m/s, corta 90 % do giro, rola depois de 1 s).
    public partial class CorpoAtivo
    {
        // passos de recuperação (DBMFootPlacement)
        readonly Vector3[] pePlantado = new Vector3[2];
        int passoPe = -1; Vector3 passoDe, passoAte; float tPasso, tFimPasso; int passos;
        Vector3 baseAnimInicio;        // meio dos pés animados quando começou a cambalear (para levar a raiz junto com os passos)
        bool inconsciente; float rollUpEm = -1f, tDeitadoAlvo, tDeitado;
        float fimFlinch; Vector3 flinchDe; float flinchLean, flinchBack;

        // ------------------------------------------------------------------ alvos do equilíbrio
        Vector3 BasePes() => (AlvoPe(0) + AlvoPe(1)) * 0.5f;
        Vector3 BaseAnim() => (partes[(int)ParteCorpo.PeE].animPos + partes[(int)ParteCorpo.PeD].animPos) * 0.5f;

        Vector3 AlvoPe(int s)
        {
            if (Estado != EstadoCorpo.Cambaleando) return partes[s == 0 ? (int)ParteCorpo.PeE : (int)ParteCorpo.PeD].animPos;
            if (s != passoPe) return pePlantado[s];
            float u = Mathf.Clamp01(tPasso / Mathf.Max(0.05f, cb.duracaoPasso));
            float sx = u * u * (3f - 2f * u);
            return Vector3.Lerp(passoDe, passoAte, sx) + cimaMundo * cb.stepHeight * escala * Mathf.Sin(u * Mathf.PI);
        }

        // o quadril procura ficar em cima dos pés (que andam com os passos), na altura da animação
        Vector3 AlvoQuadril()
        {
            var q = partes[0];
            if (Estado != EstadoCorpo.Cambaleando) return q.animPos;
            return q.animPos + Plano(BasePes() - BaseAnim());
        }

        // ------------------------------------------------------------------ estados de entrada
        // NMBalance (2109) / NMShot MELEE em pé: cambaleia sustentado pela "mão invisível" e dá passos de recuperação
        void Cambalear(float duracao, float pesoMax)
        {
            if (NoChao) return;
            FicarDinamico();
            if (Estado != EstadoCorpo.Cambaleando)
            {
                pePlantado[0] = partes[(int)ParteCorpo.PeE].rb.position; pePlantado[1] = partes[(int)ParteCorpo.PeD].rb.position;
                baseAnimInicio = BaseAnim(); passoPe = -1; passos = 0; tEstado = 0f;
            }
            Estado = EstadoCorpo.Cambaleando;
            suporte = Mathf.Max(0.1f, sh.uprightStiffness);
            pesoAlvo = pesoMax; velPeso = 12f;
            fimEstado = Mathf.Max(fimEstado, Time.time + duracao);
            fimBracos = Time.time + bb.armsOutOnPushTimeout;
            for (int i = 1; i < partes.Length; i++)
                partes[i].rigidez = EhPerna(i) ? cb.legStiffness : (i == 1 || i == 2) ? bb.spineStiffness : EhCabecaOuBraco(i) ? bb.balanceStiffness : sh.bodyStiffness;
            PausarDono();
        }

        // NMFlinch (2114): inclina para longe do ponto, arqueia as costas, mãos à frente do rosto. Só o tronco, a cabeça e os
        // braços ganham física por cima da animação (as pernas continuam animadas): não cai, não para de andar, o jogador não
        // perde o controle. Dura leanMaxTime (MELEE 1,0–1,5 s).
        void Encolher(Vector3 de, VarianteNM v)
        {
            Resolver(TarefaNM.Encolher, v);
            FicarDinamico();
            if (Estado != EstadoCorpo.Animado) return;
            suporte = Mathf.Max(suporte, sh.uprightStiffness * 2f);
            for (int i = 1; i < partes.Length; i++) partes[i].rigidez = EhPerna(i) ? cb.legStiffness : fl.bodyStiffness;
            fimFlinch = Time.time + fl.leanMaxTime.Sortear(); flinchDe = de; flinchLean = fl.leanAwayAmount; flinchBack = fl.backBendAmount;
        }

        void PassoFlinch(float agora)
        {
            float resta = fimFlinch - agora;
            float env = Mathf.Clamp01(resta / 0.35f) * Mathf.Clamp01((agora - ultimoImpacto) / 0.08f + 0.3f);
            for (int i = 1; i < partes.Length; i++) if (!EhPerna(i)) partes[i].extraPeso = Mathf.Max(partes[i].extraPeso, 0.6f * env);
            float back = Mathf.Clamp(flinchBack * 30f, -15f, 15f);   // −0,55 → −15° (extensão), dentro do limite da coluna
            AlvoAnat(ParteCorpo.Lombar, back, 0f, 0f); AlvoAnat(ParteCorpo.Peito, back, 0f, 0f);
            AlvoAnat(ParteCorpo.Cabeca, 20f, 0f, 0f);                  // queixo para baixo, protege o rosto
            AlvoAnat(ParteCorpo.BracoE, 70f, 0f, 40f); AlvoAnat(ParteCorpo.BracoD, 70f, 0f, 40f);
            AlvoAnat(ParteCorpo.AntebracoE, 110f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 110f, 0f, 0f);
            var longe = Plano(partes[2].rb.position - flinchDe); if (longe.sqrMagnitude > 1e-4f) partes[2].rb.AddForce(longe.normalized * flinchLean * 6f, ForceMode.Acceleration);
        }

        // CatchFall (NMFallDown 2116): braços vão à frente/atrás conforme a queda, depois relaxa (NMRelax 2104)
        void Cair(Vector3 dir)
        {
            if (Estado == EstadoCorpo.Caido) return;
            if (cf == null) Resolver(TarefaNM.Cair, VarianteNM.DEFAULT);
            FicarDinamico();
            if (Estado == EstadoCorpo.Cambaleando) tCambaleioMedido = Time.time - tInicioQueda;
            Estado = EstadoCorpo.Caido; tEstado = 0f; tParado = 0f; tDeitado = 0f; suporte = 0f; passoPe = -1;
            // 03/11 (RitmoLuta): acordado levanta logo (0,30–0,45 s parado); nocaute fica o tempo medido do IV × 2
            tDeitadoAlvo = inconsciente ? P.tempos.tempoDeitado.Sortear() * RitmoLuta.MultDeitadoNocaute
                                        : UnityEngine.Random.Range(RitmoLuta.DeitadoMin, RitmoLuta.DeitadoMax);
            pesoAlvo = 1f; velPeso = 10f;
            dir = Vector3.ProjectOnPlane(dir, cimaMundo);
            direcaoQueda = dir.sqrMagnitude > 1e-4f ? dir.normalized : -raizDono.forward;
            for (int i = 1; i < partes.Length; i++)
                partes[i].rigidez = inconsciente ? 1.5f : EhBraco(i) ? cf.armsStiffness : EhPerna(i) ? cf.legsStiffness : cf.torsoStiffness;
            if (cf.zAxisSpinReduction > 0f) ReduzirGiroVertical(cf.zAxisSpinReduction);
            PausarDono();
            AoCair?.Invoke(this);
        }

        void ReduzirGiroVertical(float fracao)
        {
            foreach (var p in partes)
            {
                var w = p.rb.angularVelocity; float y = Vector3.Dot(w, cimaMundo);
                p.rb.angularVelocity = w - cimaMundo * y * Mathf.Clamp01(fracao);
            }
        }

        // ------------------------------------------------------------------ comportamentos (passo fixo)
        void Comportamentos(float dt)
        {
            float agora = Time.time;
            foreach (var p in partes) p.extraPeso = Mathf.MoveTowards(p.extraPeso, 0f, dt * 2.5f);
            if (agora > fimDorColuna) { partes[1].multAlvo = Mathf.Max(partes[1].multAlvo, 1f); partes[2].multAlvo = Mathf.Max(partes[2].multAlvo, 1f); }
            if (agora > fimSolto && fimSolto > 0f) { fimSolto = 0f; for (int i = 1; i < partes.Length; i++) if (EhCabecaOuBraco(i)) partes[i].multAlvo = 1f; }

            // Shot: levar a mão ao ferimento (reachForWound) — força na mão até o ponto; a junta segura a anatomia
            if (maoAlcance >= 0 && parteFerida >= 0 && agora >= tAlcance && agora < fimAlcance && !inconsciente)
            {
                var alvo = partes[parteFerida].rb.transform.TransformPoint(feridaLocal);
                var mao = partes[maoAlcance].rb;
                mao.AddForce(Vector3.ClampMagnitude((alvo - mao.position) * 60f - mao.linearVelocity * 8f, 40f), ForceMode.Acceleration);
            }
            // Shot: a perna ferida cede (timeBeforeCollapseWoundLeg)
            if (pernaCede >= 0 && agora >= tPernaCede)
            {
                int coxa = pernaCede, canela = pernaCede + 1;
                partes[coxa].multAlvo = partes[canela].multAlvo = 0.15f; pernaCede = -1;
            }

            switch (Estado)
            {
                case EstadoCorpo.Cambaleando: PassoCambalear(dt, agora); break;
                case EstadoCorpo.Animado:
                    if (agora < fimFlinch) { PassoFlinch(agora); break; }
                    if (fimFlinch > 0f) { fimFlinch = 0f; SoltarAlvos(); }
                    bool soltoTudo = true; foreach (var p in partes) if (p.extraPeso > 0.01f) { soltoTudo = false; break; }
                    if (!cinematico && peso <= 0.001f && soltoTudo) FicarCinematico();
                    break;
                case EstadoCorpo.QuedaAlta: PassoQuedaAlta(dt); break;
                case EstadoCorpo.Caido: PassoCaido(dt, agora); break;
                case EstadoCorpo.Levantando: PassoLevantarFisico(dt); break;
            }
        }

        void PassoCambalear(float dt, float agora)
        {
            var cm = CentroDeMassa();
            var basePes = BasePes();
            var desvio = Plano(cm - basePes);
            var peito = partes[2].rb.transform.rotation * Vector3.up;
            float incl = Vector3.Angle(peito, cimaMundo) * Mathf.Deg2Rad;
            float d = desvio.magnitude;

            // passo em andamento
            if (passoPe >= 0)
            {
                tPasso += dt;
                if (tPasso >= cb.duracaoPasso) { pePlantado[passoPe] = passoAte; passoPe = -1; tFimPasso = agora; }
            }
            // desistiu: CoM longe demais da base ou tronco inclinado além do somersaultAngle → cai (CatchFall)
            float abortar = cb.balanceAbortThreshold * escala;
            if ((d > abortar && passoPe < 0 && (cb.maxSteps >= 0 && passos >= cb.maxSteps || d > abortar * 1.6f)) || incl > bb.somersaultAngle)
            { Cair(desvio.sqrMagnitude > 1e-4f ? desvio : direcaoQueda); return; }
            // novo passo de recuperação: pisa onde o CoM vai cair (um pouco à frente dele), com o pé que está mais "para trás"
            if (d > 0.1f * escala && passoPe < 0 && (cb.maxSteps < 0 || passos < cb.maxSteps) && agora - tFimPasso > 0.03f)
            {
                var dir = desvio / Mathf.Max(d, 1e-4f);
                var velCm = Plano(partes[0].rb.linearVelocity);
                int pe = Vector3.Dot(pePlantado[0] - basePes, dir) <= Vector3.Dot(pePlantado[1] - basePes, dir) ? 0 : 1;
                var lado = Vector3.Cross(cimaMundo, dir).normalized; float sinal = Vector3.Dot(pePlantado[pe] - basePes, lado) >= 0f ? 1f : -1f;
                var alvo = Plano(cm) + dir * 0.08f * escala + velCm * cb.duracaoPasso * 0.5f + lado * sinal * 0.1f * escala;
                alvo.y = ChaoEm(alvo, pePlantado[pe].y);
                var passo = alvo - pePlantado[pe];
                float maxP = cb.passoMax * cb.stepClampScale * escala;
                if (Plano(passo).magnitude > maxP) { var pl = Plano(passo).normalized * maxP; alvo = pePlantado[pe] + pl; alvo.y = ChaoEm(alvo, pePlantado[pe].y); }
                passoPe = pe; passoDe = pePlantado[pe]; passoAte = alvo; tPasso = 0f; passos++; passosMedidos = passos;
                AoPedirPasso?.Invoke(Plano(alvo - passoDe));
            }
            // braços abertos no empurrão (armsOutOnPush, por armsOutOnPushTimeout = 1,1 s)
            if (bb.armsOutOnPush && agora < fimBracos && d > 0.06f * escala)
            {
                AlvoAnat(ParteCorpo.BracoE, 10f, 0f, 30f); AlvoAnat(ParteCorpo.BracoD, 10f, 0f, 30f);
                float cot = bb.armsOutStraightenElbows ? 5f : 25f;
                AlvoAnat(ParteCorpo.AntebracoE, cot, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, cot, 0f, 0f);
            }
            else if (agora >= fimBracos) { partes[(int)ParteCorpo.BracoE].temAlvo = partes[(int)ParteCorpo.BracoD].temAlvo = false; partes[(int)ParteCorpo.AntebracoE].temAlvo = partes[(int)ParteCorpo.AntebracoD].temAlvo = false; }
            // recuperou: base parada, CoM em cima dos pés e acabou o tempo → volta para a animação (recover_balance 0,533 s)
            bool parado = passoPe < 0 && d < 0.08f * escala && partes[0].rb.linearVelocity.magnitude < 0.6f;
            if ((agora > fimEstado && parado) || tEstado > bb.bodyTurnTimeout + bb.armsOutOnPushTimeout + 1.5f)
            {
                if (!parado && d > abortar * 0.7f) { Cair(desvio); return; }
                Recuperar();
            }
        }

        // volta para a animação no lugar onde os passos levaram o corpo
        void Recuperar()
        {
            tCambaleioMedido = Time.time - tInicioQueda;
            var desloc = Plano(BasePes() - BaseAnim());
            if (desloc.sqrMagnitude > 1e-4f) MoverRaiz(raizDono.position + desloc, null);
            Estado = EstadoCorpo.Animado; pesoAlvo = 0f; velPeso = 1f / Mathf.Max(0.05f, Mathf.Min(P.tempos.recuperarEquilibrio, RitmoLuta.MisturaRecuperar));
            passoPe = -1; SoltarAlvos();   // a "mão invisível" segue (agora no lugar novo da animação) até a mistura acabar
            DevolverDono();
        }

        void PassoQuedaAlta(float dt)
        {
            var q = partes[0].rb;
            float vy = -Vector3.Dot(q.linearVelocity, cimaMundo);                   // + = caindo
            bool temChao = Physics.Raycast(q.position, -cimaMundo, out var hit, 60f, mascaraChao, QueryTriggerInteraction.Ignore);
            float h = temChao ? Mathf.Max(0f, hit.distance - 0.15f * escala) : 60f;
            float g = Mathf.Max(0.1f, -Physics.gravity.y);
            float tempoAteChao = vy > -10f ? (-vy + Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * g * h))) / g : 99f;   // h = v·t + g·t²/2
            if (tempoAteChao > hf.catchFallTime)
            {
                // ArmsWindmillAdaptive (period 1,75 s, amplitude 0,5 rad, armsUp 0,1) + Pedal (raio 0,30 m, 3,5 rad/s)
                float fase = tEstado * Mathf.PI * 2f / Mathf.Max(0.2f, hf.armPeriod);
                float amp = hf.armAmplitude * Mathf.Rad2Deg;                       // 0,5 rad ≈ 29°
                float cima = 40f + hf.armsUp * Mathf.Rad2Deg;
                AlvoAnat(ParteCorpo.BracoE, cima + amp * Mathf.Sin(fase), 0f, 20f + amp * Mathf.Cos(fase));
                AlvoAnat(ParteCorpo.BracoD, cima + amp * Mathf.Sin(fase + Mathf.PI), 0f, 20f + amp * Mathf.Cos(fase + Mathf.PI));
                AlvoAnat(ParteCorpo.AntebracoE, 30f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 30f, 0f, 0f);
                float pf = tEstado * hf.legAngSpeed; float k = Mathf.Clamp01(hf.legRadius / 0.4f);
                AlvoAnat(ParteCorpo.CoxaE, 35f + 30f * k * Mathf.Sin(pf), 0f, 0f); AlvoAnat(ParteCorpo.CanelaE, 50f + 35f * k * Mathf.Cos(pf), 0f, 0f);
                AlvoAnat(ParteCorpo.CoxaD, 35f + 30f * k * Mathf.Sin(pf + Mathf.PI), 0f, 0f); AlvoAnat(ParteCorpo.CanelaD, 50f + 35f * k * Mathf.Cos(pf + Mathf.PI), 0f, 0f);
                AlvoAnat(ParteCorpo.PeE, 10f, 0f, 0f); AlvoAnat(ParteCorpo.PeD, 10f, 0f, 0f);
                if (hf.orientateBodyToFallDirection)
                {
                    var hv = Plano(q.linearVelocity);
                    if (hv.sqrMagnitude > 0.5f) q.AddTorque(Vector3.Cross(q.transform.rotation * Vector3.up, cimaMundo) * 8f, ForceMode.Acceleration);
                }
            }
            else
            {
                // catchFall: hfCatchFallTime 0,3 s antes do chão — joelhos e quadril dobrados, pés neutros, braços à frente e para baixo
                AlvoAnat(ParteCorpo.CoxaE, 35f, 0f, 0f); AlvoAnat(ParteCorpo.CanelaE, 60f, 0f, 0f); AlvoAnat(ParteCorpo.PeE, 0f, 0f, 0f);
                AlvoAnat(ParteCorpo.CoxaD, 35f, 0f, 0f); AlvoAnat(ParteCorpo.CanelaD, 60f, 0f, 0f); AlvoAnat(ParteCorpo.PeD, 0f, 0f, 0f);
                AlvoAnat(ParteCorpo.BracoE, 75f, 0f, 45f); AlvoAnat(ParteCorpo.BracoD, 75f, 0f, 45f);
                AlvoAnat(ParteCorpo.AntebracoE, 15f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 15f, 0f, 0f);
                AlvoAnat(ParteCorpo.MaoE, -40f, 0f, 0f); AlvoAnat(ParteCorpo.MaoD, -40f, 0f, 0f);
                for (int i = 4; i <= 9; i++) partes[i].rigidez = hf.bodyStiffness * 1.2f;
            }
            if (tEstado > 0.2f && (vy < 1f || (temChao && hit.distance < 0.3f * escala))) Cair(Plano(q.linearVelocity));
        }

        void PassoCaido(float dt, float agora)
        {
            var q = partes[0].rb;
            // RollDownStairs: chão inclinado (escadaria/morro) e ainda rolando — ou o rollUp do tombo de bicicleta depois de 1 s
            bool inclinado = Physics.Raycast(q.position + cimaMundo * 0.3f, -cimaMundo, out var hit, 1.5f, mascaraChao, QueryTriggerInteraction.Ignore)
                             && Vector3.Angle(hit.normal, cimaMundo) > rd.inclinacaoMinima;
            bool rollUp = TipoQuedaAtual == TipoQueda.Bicicleta && rollUpEm > 0f && agora >= rollUpEm;
            rolando = (inclinado || rollUp) && q.linearVelocity.magnitude > 1f && !inconsciente;
            if (rolando)
            {
                float alvoRig = rollUp ? jr.rollUpDecayTarget : rd.stiffnessDecayTarget;
                float decai = rollUp ? jr.rollUpDecayTime : rd.stiffnessDecayTime;
                for (int i = 1; i < partes.Length; i++) partes[i].rigidez = Mathf.MoveTowards(partes[i].rigidez, alvoRig, dt * Mathf.Abs(partes[i].rigidez - alvoRig) / Mathf.Max(0.1f, decai) + dt);
                float alcance = rollUp ? jr.rollUpArmReachLength : rd.armReachLength;
                float braco = Mathf.Lerp(30f, 80f, Mathf.Clamp01(alcance / 0.6f));
                if (rd.useArmToSlowDown || rollUp) { AlvoAnat(ParteCorpo.BracoE, braco, 0f, 50f); AlvoAnat(ParteCorpo.BracoD, braco, 0f, 50f); }
                AlvoAnat(ParteCorpo.AntebracoE, 70f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 70f, 0f, 0f);
                if (rd.tryToAvoidHeadbuttingGround) AlvoAnat(ParteCorpo.Cabeca, 35f, 0f, 0f);   // queixo no peito
                float assim = rollUp ? jr.rollUpAsymmetricalLegs * 20f : rd.asymmetricalLegs ? 20f : 0f;
                float encolhe = rollUp ? Mathf.Lerp(30f, 70f, Mathf.Clamp01(jr.rollUpLegPush)) : 30f;
                AlvoAnat(ParteCorpo.CoxaE, encolhe + assim, 0f, 0f); AlvoAnat(ParteCorpo.CoxaD, encolhe - assim, 0f, 0f);
                AlvoAnat(ParteCorpo.CanelaE, encolhe + 20f, 0f, 0f); AlvoAnat(ParteCorpo.CanelaD, encolhe + 20f, 0f, 0f);
                float empurra = rollUp ? jr.rollUpForceMag : rd.legPush;
                var nrm = inclinado ? hit.normal : cimaMundo;
                if (empurra > 0f) q.AddForce(Vector3.ProjectOnPlane(q.linearVelocity, nrm).normalized * empurra * 5f, ForceMode.Acceleration);
                if (rollUp) ReduzirGiroVertical(jr.zAxisSpinReduction * dt * 4f);
                tParado = 0f;
                return;
            }
            AtritoNoChao(dt);
            if (tEstado < Mathf.Min(cf.tempoProteger, RitmoLuta.ProtegerMax) && !inconsciente)
            {
                // CatchFall: mãos vão para o lado da queda, cotovelos levemente dobrados
                var peito = partes[2].rb.transform.rotation * frenteLocalPeito;
                bool deFrente = Vector3.Dot(peito, direcaoQueda) > 0f;
                float flex = deFrente ? Mathf.Lerp(40f, 95f, Mathf.Clamp01(cf.forwardMaxArmOffset / 0.5f)) : Mathf.Lerp(-10f, -40f, Mathf.Clamp01(-cf.backwardsMinArmOffset / 0.5f));
                AlvoAnat(ParteCorpo.BracoE, flex, 0f, 55f); AlvoAnat(ParteCorpo.BracoD, flex, 0f, 55f);
                AlvoAnat(ParteCorpo.AntebracoE, 20f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 20f, 0f, 0f);
                AlvoAnat(ParteCorpo.MaoE, -40f, 0f, 0f); AlvoAnat(ParteCorpo.MaoD, -40f, 0f, 0f);   // palma para o chão (extensão ≤ 80)
                AlvoAnat(ParteCorpo.Cabeca, deFrente ? -20f : 30f, 0f, 0f);
            }
            else
            {
                // NMRelax: solta aos poucos
                for (int i = 1; i < partes.Length; i++) { partes[i].temAlvo = false; partes[i].rigidez = Mathf.MoveTowards(partes[i].rigidez, inconsciente ? 1f : 3f, dt * 6f); }
            }
            if (q.linearVelocity.magnitude < 0.25f && q.angularVelocity.magnitude < 0.6f) tParado += dt; else tParado = 0f;
            if (tParado > RitmoLuta.LimiarParado) tDeitado += dt;
            // fica deitado o tempo do GTA IV (relax 1,5 s · inj_back_idle 1,83 s; nocaute ×2) e levanta
            float proteger = inconsciente ? cf.tempoProteger : Mathf.Min(cf.tempoProteger, RitmoLuta.ProtegerMax);
            if ((tDeitado >= tDeitadoAlvo && tEstado > proteger) || tEstado > RitmoLuta.TetoNoChao + tDeitadoAlvo) IniciarLevantar();
        }

        // 20/10 (T2, medido: o corpo atropelado deslizava a ~30 m/s por segundos, ~3 m/s² de freio): corpo deitado arrastando no
        // asfalto/chão freia ~0,7 g (atrito roupa/pele × asfalto 0,6–0,8; reconstrução de atropelamento usa 0,7–0,9 g no deslize).
        // O atrito padrão dos colisores só segura as partes que encostam (~3 m/s² medido); aqui completa até ~7 m/s² nas partes
        // que estão a menos de 25 cm do chão. Nos 1,5 s depois do impacto, além disso, nenhuma parte passa do limite do impacto
        // (contato com o capô/caixa do carro não pode bombear velocidade).
        float limiteVelQueda = 0f, fimLimiteVel;
        const float FreioChao = 4f;     // m/s² a mais que o atrito dos colisores (≈ 3 m/s² medido) → ~7 m/s² ≈ 0,7 g
        // 20/10 (T2, medido no Play: corpo em apoio arrastado pela caixa do carro a 44 m/s com o carro a 9 m/s; 138 m/s a 13 m/s):
        // o contato com a caixa CINEMÁTICA do carro (e a depenetração) bombeia velocidade no corpo físico. Teto físico em todo passo
        // em que o corpo é dinâmico: horizontal ≤ 15 m/s (mais rápido que qualquer corrida/bike; o tombo da BMX a 11 m/s cabe) ou o
        // limite do atropelamento (1,2× o carro) nos 1,5 s depois do impacto, se for maior; vertical +8 / −40 m/s (queda de altura).
        public const float VelFisicaMaxH = 15f, VelFisicaMaxSobe = 8f, VelFisicaMaxDesce = 40f;
        // 21/10 (T06): teto do arremesso depois do atropelamento (ImpulsoRealista.LimitarArremesso). O tempo é contado aqui, em
        // passos fixos (não por Time.time), do passo do choque até janelaAtropelo — e enquanto o carro ainda anda (empurrando, o
        // corpo vai com ele, nunca mais rápido; teto de 10 s). Golpe/empurrão: o centro de massa fica a ≤ RaioQuedaMax do lugar do
        // golpe por JanelaQueda s (ImpulsoRealista.LimitarRaio).
        float v0Atropelo, tAtropelo, janelaAtropelo; Vector3 dirAtropelo; GameObject carroAtropelo;
        float tGolpe, janelaGolpe; Vector3 origemGolpe;
        void MarcarOrigemGolpe()
        {
            if (tGolpe < janelaGolpe && tGolpe < 0.3f) return;   // nocaute logo depois do golpe: mesmo lugar
            origemGolpe = ImpulsoRealista.CentroDeMassa(RbsImpulso(), out _); tGolpe = 0f; janelaGolpe = ImpulsoRealista.JanelaQueda;
        }
        void LimitarVelocidades()
        {
            float limH = VelFisicaMaxH;
            if (Time.time < fimLimiteVel && limiteVelQueda > 0f) limH = Mathf.Max(limH, limiteVelQueda);
            if (tAtropelo < janelaAtropelo)
            {
                tAtropelo += Time.fixedDeltaTime;
                float vCarro = carroAtropelo != null ? Vector3.Dot(Plano(GatilhosCorpo.VelocidadeVeiculo(carroAtropelo)), dirAtropelo) : 0f;
                if (vCarro > 0.5f && tAtropelo >= janelaAtropelo - Time.fixedDeltaTime && tAtropelo < 10f) janelaAtropelo = tAtropelo + Time.fixedDeltaTime;
                // (o contato com o carro/capô continua com o teto de sempre: medido, apertar o contato fazia o carro entrar no corpo)
                ImpulsoRealista.LimitarArremesso(RbsImpulso(), cimaMundo, v0Atropelo, tAtropelo, vCarro);
            }
            if (tGolpe < janelaGolpe)
            {
                tGolpe += Time.fixedDeltaTime;
                ImpulsoRealista.LimitarRaio(RbsImpulso(), cimaMundo, origemGolpe, ImpulsoRealista.RaioQuedaMax);
            }
            capContato.cap = limH;        // o mesmo teto vale DENTRO do passo de física (ModificarContatos)
            for (int i = 0; i < partes.Length; i++)
            {
                var rb = partes[i].rb; if (rb.isKinematic) continue;
                var v = rb.linearVelocity; float vy = Vector3.Dot(v, cimaMundo); var h = v - cimaMundo * vy;
                bool mudou = false;
                if (h.sqrMagnitude > limH * limH) { h = h.normalized * limH; mudou = true; }
                if (vy > VelFisicaMaxSobe || vy < -VelFisicaMaxDesce) { vy = Mathf.Clamp(vy, -VelFisicaMaxDesce, VelFisicaMaxSobe); mudou = true; }
                if (mudou) { rb.linearVelocity = h + cimaMundo * vy; VelocidadeLimitada++; }
            }
        }
        // 20/10 (T2) — POR QUE O PICO ESCAPAVA (27,9 m/s medidos com o teto de 15): o LimitarVelocidades roda no FixedUpdate,
        // ANTES do passo de física. Dentro do passo, o contato com a caixa CINEMÁTICA do carro (massa infinita, andando a 9–13 m/s,
        // com contatos especulativos do ContinuousSpeculative) dá ao corpo o impulso que for preciso — e esse ganho só era cortado
        // no passo seguinte (o teste lia a velocidade depois da física). A depenetração já era limitada (maxDepenetrationVelocity
        // = 3 m/s nos Rigidbodies do corpo, ver Montar) e o esqueleto físico NÃO é filho da raiz (o "CorpoAtivo_<nome>" fica na
        // raiz da cena): mover/teletransportar a raiz do jogador não mexe nos Rigidbodies. O que faltava era o teto dentro do passo:
        // modificação de contatos do PhysX — em todo contato de uma parte do corpo com um colisor que TEM Rigidbody (carro, capô,
        // objeto solto; chão e paredes estáticos ficam como estão), o impulso máximo por ponto é massa × (teto − velocidade atual)
        // / nº de pontos, com no mínimo 1 m/s por passo (o capô ainda sustenta o corpo contra a gravidade). Corpo × corpo: livre.
        sealed class CapCorpo { public volatile float cap = VelFisicaMaxH; }
        sealed class InfoContato { public float massa; public CapCorpo corpo; }
        const float DvMinimoContato = 1f;
        static readonly Dictionary<int, InfoContato> contatoCorpo = new Dictionary<int, InfoContato>(256);
        static bool contatosInscritos;
        readonly CapCorpo capContato = new CapCorpo();
        readonly List<int> meusColisores = new List<int>(32);

        void RegistrarContatos()
        {
            DesregistrarContatos();
            if (!contatosInscritos)
            {
                contatosInscritos = true;
                Physics.ContactModifyEvent += ModificarContatos;
                Physics.ContactModifyEventCCD += ModificarContatos;
            }
            foreach (var p in partes)
            {
                if (p.rb == null) continue;
                foreach (var c in p.rb.GetComponentsInChildren<Collider>(true))
                {
                    c.hasModifiableContacts = true;
                    int id = c.GetInstanceID();
                    contatoCorpo[id] = new InfoContato { massa = p.rb.mass, corpo = capContato };
                    meusColisores.Add(id);
                }
            }
        }

        void DesregistrarContatos()
        {
            for (int i = 0; i < meusColisores.Count; i++) contatoCorpo.Remove(meusColisores[i]);
            meusColisores.Clear();
        }

        // roda nas threads da física, durante o passo (só leitura do dicionário; ele só muda no thread principal, fora do passo)
        static void ModificarContatos(PhysicsScene cena, NativeArray<ModifiableContactPair> pares)
        {
            for (int i = 0; i < pares.Length; i++)
            {
                var par = pares[i];
                bool aCorpo = contatoCorpo.TryGetValue(par.colliderInstanceID, out var ia);
                bool bCorpo = contatoCorpo.TryGetValue(par.otherColliderInstanceID, out var ib);
                if (aCorpo == bCorpo) continue;                                   // nada do corpo, ou corpo × corpo
                int outro = aCorpo ? par.otherBodyInstanceID : par.bodyInstanceID;
                if (outro == 0) continue;                                         // cenário estático: contato normal
                var info = aCorpo ? ia : ib;
                var v = aCorpo ? par.bodyVelocity : par.otherBodyVelocity;
                float dv = Mathf.Max(info.corpo.cap - v.magnitude, DvMinimoContato);
                int n = par.contactCount; if (n <= 0) continue;
                float maxImp = info.massa * dv / n;
                for (int k = 0; k < n; k++) if (par.GetMaxImpulse(k) > maxImp) par.SetMaxImpulse(k, maxImp);
            }
        }

        /// <summary>Quantas vezes (partes × passos) o teto de velocidade cortou — para o teste medido.</summary>
        public int VelocidadeLimitada { get; private set; }

        void AtritoNoChao(float dt)
        {
            bool limitar = Time.time < fimLimiteVel && limiteVelQueda > 0f;
            for (int i = 0; i < partes.Length; i++)
            {
                var rb = partes[i].rb; if (rb.isKinematic) continue;
                var v = rb.linearVelocity;
                if (limitar && v.sqrMagnitude > limiteVelQueda * limiteVelQueda) { v = v.normalized * limiteVelQueda; rb.linearVelocity = v; }
                var h = Vector3.ProjectOnPlane(v, cimaMundo); float vh = h.magnitude;
                if (vh < 0.05f) continue;
                var pos = rb.worldCenterOfMass;
                if (!Physics.Raycast(pos + cimaMundo * 0.1f, -cimaMundo, out var hit, 0.35f * escala + 0.1f, mascaraChao, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.attachedRigidbody != null) continue;      // em cima do carro não é chão
                float dv = Mathf.Min(vh, FreioChao * dt);
                rb.linearVelocity = v - h / vh * dv;
            }
        }

        // ------------------------------------------------------------------ vigias automáticos
        float tVigia, topoQuadril = float.MinValue; Vector3 quadrilAnt; bool temQuadrilAnt;
        // queda de altura: quando a altura total da queda (do ponto mais alto até o chão lá embaixo) passa do limiar → NMHFall
        void VigiarQuedaAlta(float dt)
        {
            var oq = OssoQuadril;
            if (oq == null || dt <= 1e-4f) return;
            var q = oq.position;
            if (!temQuadrilAnt) { quadrilAnt = q; temQuadrilAnt = true; topoQuadril = q.y; return; }
            float vy = Vector3.Dot(q - quadrilAnt, cimaMundo) / dt;
            quadrilAnt = q;
            var h = P.highFall;
            // 18/11/2026 (T14, casa do jogador: "entrei em casa e o avatar caiu e ficou deitado na garagem"): teleporte para uma sala
            // cujo chão vem com a cena de setor perto — o StreamingSetores SEGURA o jogador no ar até ela chegar; a gravidade entre
            // os quadros puxa o quadril para baixo e, sem chão embaixo (vão de 80 m), isto virava "queda alta" e o corpo físico
            // derrubava o jogador. Segurado não é queda.
            if (EhJogador && PipaVerse.Mundo.StreamingSetores.Segurando) { topoQuadril = q.y; tVigia = 0f; return; }
            if (vy >= -0.5f || NoChaoAgora()) { topoQuadril = q.y; tVigia = 0f; return; }
            topoQuadril = Mathf.Max(topoQuadril, q.y);
            if (-vy < h.velocidadeMinima || OcupadoEmOutraCoisa()) { tVigia = 0f; return; }
            float gap = Physics.Raycast(q, -cimaMundo, out var hit, 80f, mascaraChao, QueryTriggerInteraction.Ignore) ? hit.distance : 80f;
            float queda = (topoQuadril - q.y) + gap - alturaQuadrilEmPe;
            float limiar = EhJogador ? h.alturaQuedaAltaJogador : h.alturaQuedaAltaNpc;
            if (queda >= limiar && gap > alturaQuadrilEmPe + 0.6f)
            {
                tVigia += dt;
                if (tVigia > 0.05f) { tVigia = 0f; IniciarQuedaAlta(); }
            }
            else tVigia = 0f;
        }

        bool NoChaoAgora()
        {
            if (jog != null) return jog.grounded;
            if (cc != null && cc.enabled) return cc.isGrounded;
            return false;
        }

        // o jogador está planando, escalando, nadando, na bike/skate ou rolando: não vira ragdoll sozinho
        bool OcupadoEmOutraCoisa()
        {
            if (jog == null) return mor != null && mor.NoBanco;
            if (jog.Escalando) return true;
            // componentes guardados no AcharDono (antes: 4 GetComponent por quadro durante a queda)
            if (plan != null && plan.Ativo) return true;
            if (pedal != null && pedal.Ativo) return true;
            if (skt != null && skt.Ativo) return true;
            if (rolam != null && rolam.Ativo) return true;
            return false;
        }

        // tropeço no meio-fio/degrau: correndo, o pé da frente encontra um degrau de 8–30 cm logo adiante → chance de tropeçar
        float tVigiaTropeco, tUltimoTropeco = -99f; Vector3 raizAnt; bool temRaizAnt;
        void VigiarTropeco(float dt)
        {
            var g = P.gatilhos;
            if (raizDono == null || (EhJogador ? !g.tropecoJogador : !g.tropecoNpc)) return;
            tVigiaTropeco += dt; if (tVigiaTropeco < 0.1f) return;
            float passo = tVigiaTropeco; tVigiaTropeco = 0f;
            var r = raizDono.position;
            if (!temRaizAnt) { raizAnt = r; temRaizAnt = true; return; }
            var vel = Plano(r - raizAnt) / passo; raizAnt = r;
            float v = vel.magnitude;
            if (v < g.tropecoVelocidadeMin || Time.time - tUltimoTropeco < 2f || OcupadoEmOutraCoisa()) return;
            var oq = OssoQuadril; if (oq == null) return;
            if ((oq.position - PontoDeVista()).sqrMagnitude > P.desempenho.distanciaFisica * P.desempenho.distanciaFisica) return;
            var dir = vel / v;
            for (int s = 0; s < 2; s++)
            {
                var op = OssoPe(s); if (op == null) continue;
                var pe = op.position;
                float y0 = ChaoEm(pe, float.NaN); if (float.IsNaN(y0)) continue;
                var adiante = pe + dir * 0.3f * escala;
                float y1 = ChaoEm(adiante, float.NaN); if (float.IsNaN(y1)) continue;
                float degrau = y1 - y0;
                if (degrau < g.tropecoDegrau.x || degrau > g.tropecoDegrau.y) continue;
                tUltimoTropeco = Time.time;
                if (SorteioNM.Chance(g.tropecoChance)) Tropecar(dir, v, s);
                return;
            }
        }

        // ------------------------------------------------------------------ entradas (EXE-17)
        public int ParteDe(string nome, Vector3 ponto)
        {
            if (!string.IsNullOrEmpty(nome))
            {
                string n = nome.ToLowerInvariant();
                if (n.Contains("cabe") || n.Contains("rosto") || n.Contains("head")) return (int)ParteCorpo.Cabeca;
                if (n.Contains("peito") || n.Contains("chest") || n.Contains("costela")) return (int)ParteCorpo.Peito;
                if (n.Contains("barriga") || n.Contains("spine") || n.Contains("lombar")) return (int)ParteCorpo.Lombar;
                if (n.Contains("quadril") || n.Contains("hips")) return (int)ParteCorpo.Quadril;
            }
            int melhor = 0; float d = float.MaxValue;
            for (int i = 0; i < partes.Length; i++)
            {
                var c = partes[i].col != null ? PipaVerse.Tri.PontoMaisPerto(partes[i].col, ponto) : partes[i].rb.position;
                float q = (c - ponto).sqrMagnitude; if (q < d) { d = q; melhor = i; }
            }
            return melhor;
        }

        // velocidade da animação (a pose é capturada no LateUpdate: divide pelo passo do quadro, não pelo passo fixo)
        // 20/10 (T2): limitada como a herdada (LimitarHerdada) — um pulo da raiz num quadro não é velocidade da pessoa
        Vector3 VelocidadeAnimadaV() { var q = partes[0]; return Vector3.ClampMagnitude(Plano(q.animPos - q.animPosAnt) / Mathf.Max(dtAnim, 1e-3f), VelHerdadaMaxH); }
        float VelocidadeAnimada() => VelocidadeAnimadaV().magnitude;

        float ultimoImpacto = -9f; Vector3 ultimaForca;
        public float UltimoImpacto => ultimoImpacto;

        // IReceptorImpacto: golpe genérico — a variante sai da força (jab/direto = MELEE só encolhe; forte = MELEE_KNOCK_DOWN).
        public void ReceberImpacto(Vector3 ponto, Vector3 forca, string parteDoCorpo)
        {
            if (!Montar()) return;
            var g = P.gatilhos; float f = forca.magnitude;
            var v = f >= g.limiarDerrubar ? VarianteNM.MELEE_KNOCK_DOWN : VarianteNM.MELEE;
            ReceberImpacto(ponto, forca, parteDoCorpo, TarefaNM.Tiro, v);
        }

        // NMShot (2107) com variante explícita. forca = impulso em N·s. Devolve false se não virou físico (longe/teto).
        public bool ReceberImpacto(Vector3 ponto, Vector3 forca, string parteDoCorpo, TarefaNM tarefa, VarianteNM variante)
        {
            if (!Admitir()) return false;
            ultimoImpacto = Time.time; ultimaForca = forca;
            bool andando = VelocidadeAnimada() > P.gatilhos.velocidadeIsMoving;   // NMShot_IsMoving (FUN_00c600f0)
            Acordar(); Resolver(tarefa, variante);
            int i = ParteDe(parteDoCorpo, ponto);
            var g = P.gatilhos; float f = forca.magnitude;
            if (andando)
            {
                var m = pq.shotIsMoving;
                cb.balanceAbortThreshold = m.abortThreshold; cb.maxSteps = Mathf.Min(cb.maxSteps, m.maxSteps); sh.bodyStiffness = m.bodyStiffness;
            }
            bool forte = variante == VarianteNM.MELEE_KNOCK_DOWN || f >= g.limiarDerrubar;
            if (!NoChao)
            {
                if (forte)
                {
                    MarcarInicio(TipoQueda.Golpe);
                    Cambalear(P.tempos.tempoAteChaoNocaute.max, 1f);
                    // LUT-23: cabeça e braços quase sem rigidez por 0,3–0,5 s; pernas cedem → o quadril chega ao chão em ~0,5–0,7 s (ko_*)
                    float solto = Mathf.Max(0.3f, sh.tempoSolto.Sortear());
                    fimSolto = Time.time + solto;
                    for (int k = 1; k < partes.Length; k++)
                    {
                        if (EhCabecaOuBraco(k)) partes[k].mult = partes[k].multAlvo = 0.08f;
                        else if (EhPerna(k)) partes[k].mult = partes[k].multAlvo = 0.35f;
                    }
                    suporte *= 0.25f;
                    cb.balanceAbortThreshold = Mathf.Min(cb.balanceAbortThreshold, 0.3f); cb.maxSteps = Mathf.Min(cb.maxSteps, 2);
                }
                else if (f >= g.limiarEncolher) { MarcarInicio(TipoQueda.Golpe); Cambalear(P.tempos.cambalearEmpurrao.Sortear(), 1f); }
                else { if (TipoQuedaAtual == TipoQueda.Nenhuma || Estado == EstadoCorpo.Animado) MarcarInicio(TipoQueda.Golpe); Encolher(ponto - forca.normalized, VarianteNM.MELEE); }
            }
            var rb = partes[i].rb;
            bool luta = variante == VarianteNM.MELEE || variante == VarianteNM.MELEE_KNOCK_DOWN || variante == VarianteNM.MELEE_BASEBALL;
            if (luta)
            {
                // 21/10 (T06): golpe da luta = impulso pelo corpo inteiro (ImpulsoRealista). Antes os 35–150 N·s iam TODOS para a
                // parte atingida (cabeça 5,6 kg → até 27 m/s, cortado em 15) e o corpo era arremessado. Agora: centro de massa
                // ≤ 0,8 m/s (soco) / ≤ 1,5 m/s (forte), a parte atingida ≤ 2,5 m/s a mais. A queda do forte vem das pernas cedendo.
                MarcarOrigemGolpe();
                ImpulsoRealista.Aplicar(RbsImpulso(), forca, cimaMundo, forte ? ImpulsoRealista.DvNocauteMax : ImpulsoRealista.DvGolpeMax,
                                        i, ImpulsoRealista.FracaoLocal);
            }
            else
            {
                rb.AddForceAtPosition(forca, ponto, ForceMode.Impulse);
                if (sh.fling && i != 0) partes[0].rb.AddForce(forca * 0.15f, ForceMode.Impulse);
            }

            // loosenessAmount: a parte atingida e o pai amolecem por um instante
            partes[i].mult = Mathf.Min(partes[i].mult, Mathf.Clamp01(1f - sh.loosenessAmount * 0.8f));
            if (partes[i].pai >= 0) partes[partes[i].pai].mult = Mathf.Min(partes[partes[i].pai].mult, Mathf.Clamp01(1f - sh.loosenessAmount * 0.5f));
            partes[i].extraPeso = 1f;
            if (!forte) partes[i].multAlvo = 1f;   // a rigidez volta aos poucos (mult → multAlvo no FixedUpdate)
            // spinePain: golpe no tronco amolece a coluna por spinePainTime (MELEE: 0 — não acontece)
            float dor = sh.spinePainTime.Sortear();
            if ((i == 1 || i == 2) && dor > 0f) { partes[1].multAlvo = partes[2].multAlvo = 1f / Mathf.Max(1f, sh.spinePainMultiplier.Sortear()); fimDorColuna = Time.time + dor; }
            // shockSpin (MELEE_BASEBALL: sempre, 90–220 °/s)
            if (sh.alwaysAddShockSpin || (sh.addShockSpin && variante != VarianteNM.MELEE && variante != VarianteNM.MELEE_KNOCK_DOWN))
            {
                float giro = sh.shockSpin.Sortear() * Mathf.Deg2Rad * (sh.randomizeShockSpinDirection || UnityEngine.Random.value < 0.5f ? -1f : 1f);
                partes[2].rb.angularVelocity += cimaMundo * giro * Mathf.Max(0.1f, sh.shockSpinScalePerComponent * 2f);
                if (sh.shockSpinLiftForceMult > 0f) partes[2].rb.AddForce(cimaMundo * sh.shockSpinLiftForceMult * 10f, ForceMode.Acceleration);
            }
            // reachForWound: a mão leva ao ferimento (tronco/quadril/coxa) — não em golpe forte (está caindo)
            if (sh.reachForWound && !forte && (i <= 2 || i == 4 || i == 7))
            {
                maoAlcance = UnityEngine.Random.value < 0.5f ? (int)ParteCorpo.MaoE : (int)ParteCorpo.MaoD;
                parteFerida = i; feridaLocal = rb.transform.InverseTransformPoint(ponto);
                tAlcance = Time.time + sh.timeBeforeReachForWound.Sortear(); fimAlcance = tAlcance + sh.headLookAtWoundTimer.Sortear() + 0.6f;
            }
            // perna ferida cede (Hit_ai_legs_NM: golpe na perna derruba)
            if (i >= 4 && i <= 9) { pernaCede = i <= 6 ? (int)ParteCorpo.CoxaE : (int)ParteCorpo.CoxaD; tPernaCede = Time.time + Mathf.Min(sh.timeBeforeCollapseWoundLeg.Sortear(), 0.4f); }
            return true;
        }

        // IReceptorImpacto: nocaute (PonteLuta chama depois do ReceberImpacto) — desaba inconsciente, sem proteger com as mãos
        [ContextMenu("Teste: derrubar (nocaute)")]
        /// <summary>23/11/2026 (T23 novo4): um chute/pisão no chão está a caminho — caído, continua deitado pelo menos mais 's' segundos.</summary>
        public void SegurarNoChao(float s) { if (Estado == EstadoCorpo.Caido) tDeitadoAlvo = Mathf.Max(tDeitadoAlvo, tDeitado + s); }

        public void Derrubar()
        {
            if (!Admitir()) return;
            Acordar();
            if (cf == null || Time.time - ultimoImpacto > 0.3f) Resolver(TarefaNM.Cair, VarianteNM.MELEE_KNOCK_DOWN);
            var dir = Time.time - ultimoImpacto < 0.3f && ultimaForca.sqrMagnitude > 1e-4f ? ultimaForca : -raizDono.forward;
            inconsciente = true;
            if (TipoQuedaAtual != TipoQueda.Golpe || Time.time - tInicioQueda > 0.3f) MarcarInicio(TipoQueda.Nocaute); else TipoQuedaAtual = TipoQueda.Nocaute;
            if (Estado != EstadoCorpo.Cambaleando) Cambalear(P.tempos.tempoAteChaoNocaute.max, 1f);
            // as pernas cedem de uma vez; o tronco segue o golpe
            for (int k = 1; k < partes.Length; k++) partes[k].mult = partes[k].multAlvo = EhPerna(k) ? 0.12f : 0.2f;
            suporte = 0f; cb.maxSteps = 0;
            // 21/10 (T06): antes 42 N·s só no peito (13,3 kg → +3,2 m/s); agora pelo corpo inteiro: 0,6 m/s no centro de massa
            // e o golpe + o nocaute juntos não passam de DvNocauteMax no centro de massa (o golpe forte já deu a maior parte)
            var dirN = Plano(dir).normalized; var rbsN = RbsImpulso();
            float falta = Mathf.Clamp(ImpulsoRealista.DvNocauteMax - Vector3.Dot(ImpulsoRealista.VelocidadeCentro(rbsN), dirN), 0f, 0.6f);
            MarcarOrigemGolpe();
            if (falta > 0f) ImpulsoRealista.Aplicar(rbsN, dirN * massaCorpo * falta, cimaMundo, ImpulsoRealista.DvNocauteMax);
        }

        // 21/10 (T06): os Rigidbodies das partes, na ordem de ParteCorpo, para o ImpulsoRealista (sem alocar a cada golpe)
        Rigidbody[] rbsImpulso;
        Rigidbody[] RbsImpulso()
        {
            if (rbsImpulso == null || rbsImpulso.Length != partes.Length) rbsImpulso = new Rigidbody[partes.Length];
            for (int k = 0; k < partes.Length; k++) rbsImpulso[k] = partes[k].rb;
            return rbsImpulso;
        }

        // NMBalance (2109): empurrão/esbarrão — DEFAULT, MELEE, AGGRESSIVE ou WEAK. Devolve false se não virou físico.
        public bool Empurrar(Vector3 impulso, VarianteNM variante = VarianteNM.DEFAULT)
        {
            if (!Admitir()) return false;
            ultimoImpacto = Time.time; ultimaForca = impulso;
            Acordar(); Resolver(TarefaNM.Equilibrio, variante);
            if (Estado == EstadoCorpo.Animado) MarcarInicio(TipoQueda.Empurrao);
            float dv = impulso.magnitude / Mathf.Max(1f, massaCorpo);
            var T = P.tempos;
            // empurrão de frente/lado (até ~1,7 m/s) = shoved_b/l/r 0,80–0,87 s; forte por trás = shoved_f 1,97 s
            bool deTras = Vector3.Dot(Plano(impulso).normalized, raizDono.forward) > 0.5f;
            Cambalear(deTras && dv > 1.2f ? T.cambalearEmpurraoFrente : T.cambalearEmpurrao.Sortear(), 1f);
            // 21/10 (T06, "lançados pra longe"): antes 60 % no peito (13,3 kg) e 40 % no quadril (11,2 kg) — 120 N·s davam 5,4 m/s
            // no peito. Agora o corpo inteiro recebe o impulso: centro de massa ≤ 1,7 m/s (shoved_* 1,5–1,65 m/s) e tomba.
            MarcarOrigemGolpe();
            ImpulsoRealista.Aplicar(RbsImpulso(), impulso, cimaMundo, ImpulsoRealista.DvEmpurraoMax);
            return true;
        }

        // Tropeço (NMBalance): o pé 'pe' (0 = E, 1 = D) prende no degrau; o corpo segue com a velocidade que vinha
        public bool Tropecar(Vector3 direcao, float velocidade, int pe = -1)
        {
            if (!Admitir()) return false;
            Acordar(); Resolver(TarefaNM.Equilibrio, VarianteNM.DEFAULT);
            MarcarInicio(TipoQueda.Tropeco);
            FicarDinamico();
            var dir = Plano(direcao).normalized; if (dir.sqrMagnitude < 0.5f) dir = raizDono.forward;
            foreach (var p in partes) { var lv = p.rb.linearVelocity; p.rb.linearVelocity = lv - Plano(lv) + dir * velocidade; }
            if (pe < 0) pe = Vector3.Dot(partes[(int)ParteCorpo.PeE].rb.position - partes[(int)ParteCorpo.PeD].rb.position, dir) > 0f ? 0 : 1;
            int pePart = pe == 0 ? (int)ParteCorpo.PeE : (int)ParteCorpo.PeD, canela = pePart - 1;
            partes[pePart].rb.linearVelocity = Vector3.zero; partes[canela].rb.linearVelocity *= 0.3f;
            partes[2].rb.AddForce(dir * massaCorpo * 0.15f * Mathf.Min(velocidade, 6f), ForceMode.Impulse);
            Cambalear(P.tempos.tropecoDuracao, 1f);
            pePlantado[pe] = partes[pePart].rb.position;
            return true;
        }

        // NMBrace (2106): vai ser atropelado — braços estendidos para o carro, pernas firmes, apoio por braceGrabHoldTimer
        float tApoio = -9f;
        /// <summary>Time.time do último NMBrace (o detector do carro e o evento QuaseAtropelado não repetem o apoio).</summary>
        public float UltimoApoio => tApoio;
        public bool Apoiar(Vector3 deOnde, bool fraco = false)
        {
            if (NoChao || Time.time - tApoio < 0.5f || !Admitir()) return false;
            // 20/10 (T2): montado na BMX/skate não há apoio no capô (as mãos estão no guidão/o corpo em cima do shape). Antes o brace
            // pausava o dono COM a bike/skate ainda andando: o CharacterController desligado, o Pedalar/Skate seguiam movendo a raiz
            // por baixo do corpo físico (no skate o corpo foi lançado a ~70 m/s, medido) e a pausa guardava o estado "montado" que
            // depois prendia o jogador. Quem está montado só reage na batida (GatilhosCorpo.Atropelar tira da bike e derruba).
            if ((pedal != null && pedal.Ativo) || (skt != null && skt.Ativo)) return false;
            Acordar(); Resolver(TarefaNM.Apoiar, fraco ? VarianteNM.WEAK : VarianteNM.DEFAULT);
            // 29/10/2026 (T29, teste medido no Play: carro passando com a lataria a 3 cm do corpo SEM encostar — o brace pedido 0,45 s
            // antes soltava as pernas (Cambalear: dono pausado, CharacterController desligado) e o avatar caía sozinho, sem batida;
            // e, com o CharacterController desligado, o passo do carro nem via mais a pessoa). De pé, o brace é só a parte de cima:
            // inclina para longe do carro e põe as mãos à frente (NMFlinch: pernas animadas, não cai, não perde o controle).
            // Quem derruba é a BATIDA (Atropelar), que vem do contato real com a lataria.
            if (Estado == EstadoCorpo.Animado)
            {
                Encolher(deOnde, fraco ? VarianteNM.WEAK : VarianteNM.DEFAULT);
                tApoio = Time.time;
                return true;
            }
            sh.uprightStiffness = br.stayUprightStiffness; cb.legStiffness = br.braceLegStiffness; cb.stepClampScale = br.balanceStepClampScale;
            Cambalear(br.braceGrabHoldTimer.Sortear(), 0.8f);
            tApoio = Time.time;
            var paraCarro = Plano(deOnde - partes[2].rb.position);
            float frente = paraCarro.sqrMagnitude > 1e-4f ? Vector3.Dot(paraCarro.normalized, raizDono.forward) : 1f;
            float flex = Mathf.Lerp(20f, 85f, Mathf.Clamp01((frente + 1f) * 0.5f));   // carro de frente: braços à frente; de lado: mais abertos
            AlvoAnat(ParteCorpo.BracoE, flex, 0f, frente > 0.3f ? 10f : 0f); AlvoAnat(ParteCorpo.BracoD, flex, 0f, frente > 0.3f ? 10f : 0f);
            AlvoAnat(ParteCorpo.AntebracoE, 25f, 0f, 0f); AlvoAnat(ParteCorpo.AntebracoD, 25f, 0f, 0f);
            AlvoAnat(ParteCorpo.MaoE, -50f, 0f, 0f); AlvoAnat(ParteCorpo.MaoD, -50f, 0f, 0f);   // palmas para o carro
            fimBracos = Time.time + br.braceGrabHoldTimer.max;
            return true;
        }

        // Atropelamento: pelo vetor e pela velocidade do carro (relativa). De frente e rápido: pernas varridas pelo para-choque,
        // o corpo dobra sobre o capô/para-brisa (colisores temporários do carro) e é lançado; devagar: derrubado; quase parado: esbarrão.
        // 15/10 (conserto): o impulso é aplicado NO MESMO passo físico do contato — o AtropelamentoTrafego chama isto do FixedUpdate,
        // no passo em que o para-choque alcança a pessoa — e as velocidades formam um CAMPO DE CORPO RÍGIDO (translação + giro em
        // volta do quadril) ajustado aos fatores do GTA IV (pernas 1,0 · quadril 0,75 · lombar 0,55 · peito 0,4 · cabeça/braços 0,3).
        // Antes cada parte levava uma velocidade solta: entre pernas (11 m/s) e peito (4,4 m/s) a junta tinha de absorver ~7 m/s
        // num passo — o solver estourava os limites (os avisos "fora do limite") e a pose era presa contra a física (distorção).
        /// <summary>Time.fixedTime e Time.frameCount do passo em que o último impulso de atropelamento foi aplicado.</summary>
        public float PassoImpulso { get; private set; } = -1f;
        public int QuadroImpulso { get; private set; } = -1;
        public bool ImpulsoNoPassoFisico { get; private set; }

        public bool Atropelar(Vector3 velocidadeCarro, Vector3 ponto, GameObject carro = null)
        {
            long tA = System.Diagnostics.Stopwatch.GetTimestamp();
            bool r = AtropelarAgora(velocidadeCarro, ponto, carro);
            SomarEtapaExterna(10, System.Diagnostics.Stopwatch.GetTimestamp() - tA);
            return r;
        }

        bool AtropelarAgora(Vector3 velocidadeCarro, Vector3 ponto, GameObject carro)
        {
            if (!Admitir()) return false;
            ultimoImpacto = Time.time; ultimaForca = velocidadeCarro * massaCorpo;
            bool braced = Time.time - tApoio < 1.0f;
            var vPessoa = VelocidadeAnimadaV();
            Acordar(); Resolver(TarefaNM.Apoiar, VarianteNM.STRONG);
            var at = P.atropelamento;
            var vRel = Plano(velocidadeCarro) - (cinematico ? vPessoa : Plano(partes[0].rb.linearVelocity));
            float v = vRel.magnitude;
            PassoImpulso = Time.fixedTime; QuadroImpulso = Time.frameCount; ImpulsoNoPassoFisico = Time.inFixedTimeStep;
            // 21/10 (T06): carro quase parado empurra no máximo com a própria velocidade (antes ×1,2 e 60 % no peito → 5,7 m/s no peito)
            if (v < at.vEsbarrao) { Empurrar(vRel.normalized * massaCorpo * Mathf.Max(v, 0.8f), VarianteNM.DEFAULT); TipoQuedaAtual = TipoQueda.Atropelamento; return true; }
            MarcarInicio(TipoQueda.Atropelamento);
            var dir = vRel / v;
            bool frontal = true;
            if (carro != null)
            {
                var frenteCarro = Plano(velocidadeCarro).sqrMagnitude > 0.01f ? Plano(velocidadeCarro).normalized : Plano(carro.transform.forward).normalized;
                var paraPessoa = Plano(partes[0].rb.position - carro.transform.position);
                // de frente = a pessoa está à frente do carro (no corredor do para-choque), não raspando na lateral
                var local = carro.transform.InverseTransformDirection(paraPessoa);
                frontal = Vector3.Angle(frenteCarro, paraPessoa) < at.anguloFrontal || (Mathf.Abs(local.x) < 0.6f * Mathf.Abs(local.z));
            }
            FicarDinamico();
            bool capo = false;
            if (frontal && carro != null && v >= at.vDerrubar) capo = CapoTemporario.Criar(carro, this, at);
            // campo rígido: v(h) = kQ·v·dir − s·v·h·dir (h = altura acima do quadril). s pelo mínimo quadrado (pesado pela massa)
            // contra os fatores das partes; giro ω = s·v·(dir × cima) faz as pernas irem mais rápido que o peito → o corpo gira
            // por cima do capô, como no IV. Raspão de lado: fatores puxados para 0,8 (o corpo vai mais junto, gira menos).
            // 21/10 (T06): o cálculo do campo foi para ImpulsoRealista.CampoAtropelamento (mesma conta; a simulação de prova usa a mesma)
            float kQ = frontal ? at.fatorQuadril : Mathf.Lerp(at.fatorQuadril, 0.8f, 0.5f);
            var kParte = new float[partes.Length];
            for (int i = 1; i < partes.Length; i++)
            {
                float k = EhPerna(i) ? at.fatorPernas : i == 1 ? at.fatorLombar : i == 2 ? at.fatorPeito : at.fatorCabecaBracos;
                kParte[i] = frontal ? k : Mathf.Lerp(k, 0.8f, 0.5f);
            }
            float subida = frontal && v >= at.vCapo && capo ? v * at.subidaCapo * 0.75f   // capô ergue o corpo (média pela massa de 0,15/0,09/0,05·v)
                         : frontal && v >= at.vDerrubar ? v * 0.03f : 0f;
            ImpulsoRealista.CampoAtropelamento(RbsImpulso(), kParte, kQ, dir, v, cimaMundo, subida);
            // NMBrace: mãos no capô vão com o carro (só o que falta para 0,6·v; o ombro tem folga larga).
            // 16/10 — CONSERTO (teste medido: antebraço/mão da FÍSICA fora do limite em 12–19 quadros): antes o antebraço e a mão
            // levavam cada um o seu "falta" (velocidades diferentes → até ~6 m/s entre cotovelo e punho num passo; o solver estourava
            // as juntas). Agora o braço inteiro (braço, antebraço, mão) leva o MESMO acréscimo, pela média pesada pela massa: nada
            // muda dentro do braço e só o ombro (folga larga) absorve.
            if (braced)
                for (int lado = 0; lado < 2; lado++)
                {
                    int b0 = lado == 0 ? (int)ParteCorpo.BracoE : (int)ParteCorpo.BracoD;
                    float m = 0f, mv = 0f;
                    for (int i = b0; i < b0 + 3; i++) { var rb = partes[i].rb; m += rb.mass; mv += rb.mass * Vector3.Dot(rb.linearVelocity, dir); }
                    float falta = m > 0f ? 0.6f * v - mv / m : 0f;
                    if (falta > 0f) for (int i = b0; i < b0 + 3; i++) partes[i].rb.linearVelocity += dir * falta;
                }
            if (!frontal) ReduzirGiroVertical(at.reducaoGiroVertical);
            // 20/10 (T2, medido: corpo a 138 m/s com o carro a 13 m/s): nenhuma parte sai mais rápido que 1,2× a velocidade do carro
            // (ou da própria pessoa, se ela vinha mais rápido) — o para-choque não dá ao corpo mais velocidade do que ele mesmo tem.
            // O giro também fica limitado (perna varrida ≈ v / 0,9 m ≈ 15 rad/s a 50 km/h).
            float limV = 1.2f * Mathf.Max(Plano(velocidadeCarro).magnitude, vPessoa.magnitude, 1f);
            for (int i = 0; i < partes.Length; i++)
            {
                var rb = partes[i].rb;
                if (rb.linearVelocity.sqrMagnitude > limV * limV) rb.linearVelocity = rb.linearVelocity.normalized * limV;
                rb.angularVelocity = Vector3.ClampMagnitude(rb.angularVelocity, Mathf.Max(6f, limV * 1.5f));
            }
            // 21/10 (T06, 2ª correção — medido: a 20 km/h o corpo ia 4,0 m e o centro de massa chegava a 6,9 m/s com o carro a
            // 5,6 m/s): no choque o centro de massa não sai mais rápido que o carro, e DEPOIS dele (LimitarVelocidades, todo passo
            // fixo, até JanelaArremesso) o centro de massa não anda mais rápido que um corpo largado na velocidade do carro e freado
            // pelo asfalto a 0,82 g — ou que o carro, se ele ainda empurra. Arremesso ≤ v²/(2·0,82 g): 1,9 m a 20 km/h.
            v0Atropelo = Mathf.Max(Plano(velocidadeCarro).magnitude, vPessoa.magnitude, 1f);
            dirAtropelo = dir; carroAtropelo = carro; tAtropelo = 0f; janelaAtropelo = ImpulsoRealista.JanelaArremesso(v0Atropelo); tGolpe = janelaGolpe;
            ImpulsoRealista.LimitarArremesso(RbsImpulso(), cimaMundo, v0Atropelo, 0f, v0Atropelo);
            limiteVelQueda = limV; fimLimiteVel = Time.time + 1.5f;
            // pernas e quadril perdem a força na hora (o para-choque tira o apoio)
            for (int i = 4; i <= 9; i++) { partes[i].mult = 0.3f; partes[i].multAlvo = 1f; }
            Cair(dir);
            return true;
        }

        // HighFall (NMHFall 2108): moinho de braços + pedalar no ar; pdStrength 1,0 no jogador × 0,2 nos NPCs
        public bool IniciarQuedaAlta(VarianteNM v = VarianteNM.DEFAULT)
        {
            if (!Admitir()) return false;
            Acordar(); Resolver(TarefaNM.QuedaAlta, v);
            MarcarInicio(TipoQueda.QuedaAlta);
            FicarDinamico();
            Estado = EstadoCorpo.QuedaAlta; tEstado = 0f; suporte = 0f; pesoAlvo = 1f; velPeso = 8f;
            float pd = EhJogador ? hf.pdStrengthJogador : hf.pdStrengthNpc;
            for (int i = 1; i < partes.Length; i++) partes[i].rigidez = hf.bodyStiffness * Mathf.Lerp(0.5f, 1f, pd);   // NPC: músculos fracos (0,2) — mais mole no ar
            PausarDono();
            AoCair?.Invoke(this);
            return true;
        }

        // Queda de bicicleta (NMJumpRollFromRoadVehicle): herda a velocidade (≤ 40 m/s), +3 m/s para cima, corta 90 % do giro
        // vertical, segura o tombo com rigidez 12 e rola depois de 1 s (rollUp 10 → 8 em 3 s).
        public bool CairDaBicicleta(Vector3 velocidade, Vector3 giro = default)
        {
            if (!Admitir()) return false;
            Acordar(); Resolver(TarefaNM.PularDoVeiculo, VarianteNM.DEFAULT);
            MarcarInicio(TipoQueda.Bicicleta);
            FicarDinamico();
            var vel = Vector3.ClampMagnitude(velocidade, jr.velocityMaxMag);
            vel.y = Mathf.Max(vel.y, 0f) + jr.initialUpwardsLift;
            var w = giro - cimaMundo * Vector3.Dot(giro, cimaMundo) * jr.zAxisSpinReduction;
            foreach (var p in partes) { p.rb.linearVelocity = vel; p.rb.angularVelocity = w; }
            Cair(Plano(velocidade));
            for (int i = 1; i < partes.Length; i++) partes[i].rigidez = jr.catchFallBodyStiffness;
            rollUpEm = Time.time + jr.timeTillRollUp;
            // 03/11/2026 (Eduardo: "quando cai do skate demora pra caralho pra levantar")
            if (PipaVerse.Skate.CaiuAgora(raizDono != null ? raizDono.gameObject : gameObject)) { rollUpEm = Time.time + PipaVerse.Skate.QuedaRolar; tDeitadoAlvo = PipaVerse.Skate.QuedaDeitado; }
            return true;
        }

        // NMExplosion (2110): magOfForce radial em todos os corpos
        public bool Explodir(Vector3 centro, float magnitude, float raio)
        {
            if (!Admitir()) return false;
            Acordar(); Resolver(TarefaNM.Explosao, VarianteNM.EXPLOSION);
            MarcarInicio(TipoQueda.Explosao);
            FicarDinamico(); Cair(Vector3.ProjectOnPlane(partes[0].rb.position - centro, cimaMundo));
            float m = MassaFisica();
            foreach (var p in partes) p.rb.AddExplosionForce(magnitude * p.rb.mass / m, centro, raio, 0.6f, ForceMode.Impulse);
            return true;
        }

        // ------------------------------------------------------------------ menus de teste (no componente)
        [ContextMenu("Teste: empurrão")] void TesteEmpurrao() => Empurrar(-raizDono.forward * 100f, VarianteNM.DEFAULT);
        [ContextMenu("Teste: soco forte no rosto")] void TesteSoco() { if (Montar()) ReceberImpacto(partes[3].osso.position + raizDono.forward * 0.1f, -raizDono.forward * 160f, "cabeca"); }
        [ContextMenu("Teste: atropelamento de frente 40 km/h")] void TesteAtropelo() { if (Montar()) Atropelar(-raizDono.forward * 11f, partes[0].osso.position); }
        [ContextMenu("Teste: tropeço correndo")] void TesteTropeco() => Tropecar(raizDono.forward, 5f);
    }
}
