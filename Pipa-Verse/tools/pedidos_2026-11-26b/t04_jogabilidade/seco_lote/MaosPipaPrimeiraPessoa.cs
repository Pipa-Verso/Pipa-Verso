using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T04): braços do avatar do jogador na PRIMEIRA PESSOA empinando (composição do vídeo "Jogabilidade da pipa": carretel
    /// grande na mão esquerda, no canto de baixo à esquerda; mão direita com a linha em pinça, levantada para o lado da pipa; céu
    /// ocupando a tela). Pose calculada nos ossos, sobre a pose aprovada do empinar (pose_empinar_lados), sem clipe novo.
    /// <para>Como a lei do CLAUDE.md manda (classe Biomecanica, limites espelhados aqui):</para>
    /// <list type="bullet">
    /// <item>Cotovelo: o antebraço só gira em volta da DOBRADIÇA do cotovelo medida na pose aprovada (eixo cotovelo do próprio
    /// clipe, no referencial do braço) — nunca torce; flexão presa em 5…140° (lei 0…145°).</item>
    /// <item>Ombro: o braço inteiro gira para levar o punho ao alvo e o cotovelo aponta para baixo/fora; a mão nunca passa de
    /// <c>elevacaoMaxMao</c> acima do ombro (com a pipa muito alta as mãos saem por baixo da tela, como no vídeo).</item>
    /// <item>Punho: parte da relação mão/antebraço da pose aprovada; o ajuste para os dedos apontarem a linha é limitado e depois o
    /// punho é medido como na Biomecanica (direção antebraço × direção da mão, decomposta em flexão/extensão e desvio
    /// radial/ulnar pelo eixo dos nós dos dedos) e preso em ±70° / ±25° (lei ±80° / ±30°). Nada de torção nova no punho.</item>
    /// <item>Nenhum membro entra no corpo: a mão fica no mínimo <see cref="FOLGA_PEITO"/> m à frente do peito.</item>
    /// </list>
    /// Não é MonoBehaviour: o <see cref="CarretelNaMao"/> chama no LateUpdate dele (depois da pose), antes de desenhar o trecho da linha.
    /// </summary>
    public class MaosPipaPrimeiraPessoa
    {
        /// <summary>Limites usados (graus): margem dentro da lei (cotovelo 0…145, punho ±80/±30).</summary>
        public const float COTOVELO_MIN = 5f, COTOVELO_MAX = 140f, PUNHO_FLEX = 70f, PUNHO_DESVIO = 25f;
        /// <summary>Folga mínima (m) da mão à frente do peito.</summary>
        public const float FOLGA_PEITO = 0.22f;   // 26/11 conferência: 0,18 deixava 1 vértice do antebraço no peito puxando à esquerda com a pipa baixa

        /// <summary>Peso da pose calculada (entra/sai em 0,3 s).</summary>
        public float Peso { get; private set; }
        /// <summary>Centro do carretel e rotação base (eixo de giro = X local) para este quadro.</summary>
        public Vector3 CentroCarretel { get; private set; }
        public Quaternion RotCarretel { get; private set; } = Quaternion.identity;
        /// <summary>Diagnóstico: cotovelos (flexão) e punhos (flexão/desvio) medidos nos ossos agora (calculado só quando lido).</summary>
        public string Juntas => animUsado != null ? MedirJuntas(animUsado) : "";
        Animator animUsado;

        float ladoS, puxS, solS, recS, circulo;
        bool temCarretel;

        /// <summary>
        /// Um quadro. <paramref name="ativo"/> = primeira pessoa com a pipa na mão (o peso sobe/desce suave). Devolve se mexeu nos ossos.
        /// </summary>
        /// <param name="maoEsq">Medida da mão esquerda (<see cref="Mao.Medir"/>: centro da palma e eixo polegar–mindinho).</param>
        /// <param name="meiaLargura">Do centro do carretel à face dele no eixo X (m; a maior das duas).</param>
        /// <param name="raioCarretel">Raio externo do carretel (m).</param>
        public bool Aplicar(Animator an, Transform corpo, Camera cam, Vector3 pipa, AjustesPipaJogador aj, bool ativo,
                            float lado, bool puxando, bool soltando, bool recolhendo, float dt, Mao maoEsq, float meiaLargura, float raioCarretel)
        {
            Peso = Mathf.MoveTowards(Peso, ativo ? 1f : 0f, dt / 0.3f);
            if (Peso <= 0f || an == null || cam == null || aj == null || !an.isHuman) { temCarretel = false; return false; }
            float k = 1f - Mathf.Exp(-Mathf.Max(0.5f, aj.respostaMaos) * dt);
            ladoS += (Mathf.Clamp(lado, -1f, 1f) - ladoS) * k;
            puxS += ((puxando ? 1f : 0f) - puxS) * k;
            solS += ((soltando ? 1f : 0f) - solS) * k;
            recS += ((recolhendo ? 1f : 0f) - recS) * k;
            circulo += dt * 2f * Mathf.PI * 1.5f * recS;   // recolhendo: 1,5 volta/s em volta do carretel

            var ct = cam.transform;
            Vector3 olho = ct.position, cf = ct.forward, cu = ct.up, cr = ct.right;
            // 26/11 (conferência T04): as mãos se compõem numa câmera de no máximo pitchMaosMax (braço de 0,41 m do Genies): olhando
            // mais para cima, as mãos saem por baixo da tela em vez de o braço esticar travado para o alto
            var fh = Vector3.ProjectOnPlane(cf, Vector3.up); fh = fh.sqrMagnitude > 1e-6f ? fh.normalized : -cu;
            float pitch = Mathf.Asin(Mathf.Clamp(cf.y, -1f, 1f)), pm = Mathf.Min(pitch, aj.pitchMaosMax * Mathf.Deg2Rad);
            var cfm = fh * Mathf.Cos(pm) + Vector3.up * Mathf.Sin(pm); var cum = -fh * Mathf.Sin(pm) + Vector3.up * Mathf.Cos(pm);
            Vector3 Tela(Vector3 v) => olho + cr * v.x + cum * v.y + cfm * v.z;

            var peito = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            var frenteCorpo = corpo != null ? corpo.forward : cf; frenteCorpo.y = 0f;
            frenteCorpo = frenteCorpo.sqrMagnitude > 1e-4f ? frenteCorpo.normalized : Vector3.forward;

            // ---- mão esquerda: o carretel no canto de baixo à esquerda
            var alvoE = Tela(aj.carretelTela);
            bool okE = Braco(an, false, alvoE, Vector3.zero, frenteCorpo, peito, aj, cum, cr);
            // 26/11 (conferência T04): o carretel fica PRESO NA MÃO (era no espaço da câmera: entrava 29 mm na mão). Eixo X = eixo
            // polegar–mindinho da palma, para o lado do polegar; a face do carretel a meiaLargura + folgaCarretelMao do centro da
            // palma (medido no esqueleto Genies: 0 vértice da mão/antebraço dentro)
            var polegarE = an.GetBoneTransform(HumanBodyBones.LeftThumbProximal);
            if (okE && maoEsq != null && maoEsq.osso != null)
            {
                var c = maoEsq.Centro; var lat = maoEsq.Lateral;
                if (polegarE != null && Vector3.Dot(lat, polegarE.position - c) < 0f) lat = -lat;
                CentroCarretel = c + lat * (meiaLargura + aj.folgaCarretelMao);
                var cima = Vector3.ProjectOnPlane(cu, lat); if (cima.sqrMagnitude < 1e-6f) cima = Vector3.ProjectOnPlane(cf, lat);
                cima.Normalize();
                RotCarretel = Quaternion.LookRotation(Vector3.Cross(lat, cima), cima);   // X local = lat, Y = cima
                temCarretel = true;
            }
            else temCarretel = false;

            // ---- mão direita: pinça da linha
            var tela = aj.maoLinhaTela + new Vector3(ladoS * aj.ladoMao, 0f, 0f);
            var alvoD = Tela(tela);
            var dk = pipa - alvoD; dk = dk.sqrMagnitude > 1e-6f ? dk.normalized : cf;
            alvoD += Vector3.ProjectOnPlane(dk, cfm) * (aj.maoSegueLinha * 0.12f);          // segue a pipa na tela
            alvoD += (-cfm * 0.55f - cum * 0.45f).normalized * (aj.puxadaMao * puxS);      // puxada: para trás e para baixo
            alvoD += dk * (aj.darLinhaMao * solS);                                          // dando linha: para frente, para a pipa
            if (recS > 0.001f && temCarretel)
            {
                // recolhendo: a mão gira junto da face de fora do carretel enrolando a linha (plano perpendicular ao eixo X)
                var eixo = RotCarretel * Vector3.right;
                var u = Vector3.Cross(eixo, cf); if (u.sqrMagnitude < 1e-4f) u = cu; u.Normalize();
                var v = Vector3.Cross(eixo, u).normalized;
                var giro = CentroCarretel + eixo * (meiaLargura + aj.giroMaoForaDaFace) + (u * Mathf.Cos(circulo) + v * Mathf.Sin(circulo)) * 0.06f;
                alvoD = Vector3.Lerp(alvoD, giro, recS);
            }
            // nada entra em nada: a pinça fica fora do carretel (cilindro do carretel + folgaMaoCarretel)
            if (temCarretel)
            {
                var ex = RotCarretel * Vector3.right;
                alvoD = ForaDoCarretel(alvoD, CentroCarretel, ex, meiaLargura, raioCarretel, aj.folgaMaoCarretel);
                // o antebraço também: a reta ombro → pinça (onde o braço passa) fica fora do carretel + folgaAntebracoCarretel
                var ombroD = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (ombroD != null)
                {
                    var maior = Vector3.zero;
                    for (int i = 5; i <= 10; i++)
                    {
                        var q = Vector3.Lerp(ombroD.position, alvoD, i / 10f);
                        var dq = ForaDoCarretel(q, CentroCarretel, ex, meiaLargura, raioCarretel, aj.folgaAntebracoCarretel) - q;
                        if (dq.sqrMagnitude > maior.sqrMagnitude) maior = dq;
                    }
                    alvoD += maior;
                }
            }
            var dedosAlvo = (dk * 0.6f + cu * 0.4f).normalized;
            bool okD = Braco(an, true, alvoD, dedosAlvo, frenteCorpo, peito, aj, cum, cr);
            // conferido nos ossos já posados: antebraço e mão (cotovelo → punho → nó do dedo médio) fora do carretel + folgaAntebraco;
            // se encostou, a pinça anda o que falta e o braço é refeito (até 2 vezes; só com a pose inteira, peso 1)
            if (okD && temCarretel && Peso >= 0.999f)
            {
                var cot = an.GetBoneTransform(HumanBodyBones.RightLowerArm); var pun = an.GetBoneTransform(HumanBodyBones.RightHand);
                var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                var ex = RotCarretel * Vector3.right;
                for (int volta = 0; volta < 2 && cot != null && pun != null && med != null; volta++)
                {
                    var maior = Vector3.zero;
                    for (int i = 0; i <= 12; i++)
                    {
                        var q = i <= 8 ? Vector3.Lerp(cot.position, pun.position, i / 8f) : Vector3.Lerp(pun.position, med.position, (i - 8) / 4f);
                        var dq = ForaDoCarretel(q, CentroCarretel, ex, meiaLargura, raioCarretel, aj.folgaAntebracoCarretel) - q;
                        if (dq.sqrMagnitude > maior.sqrMagnitude) maior = dq;
                    }
                    if (maior.sqrMagnitude < 1e-6f) break;
                    alvoD += maior * 1.2f;
                    Braco(an, true, alvoD, dedosAlvo, frenteCorpo, peito, aj, cum, cr);
                }
            }
            animUsado = an;
            return okE || okD;
        }

        /// <summary>Ponto empurrado para fora do cilindro do carretel (centro <paramref name="c"/>, eixo <paramref name="x"/>) aumentado de
        /// <paramref name="folga"/>: sai pelo lado mais perto (borda ou face).</summary>
        public static Vector3 ForaDoCarretel(Vector3 p, Vector3 c, Vector3 x, float meia, float raio, float folga)
        {
            var d = p - c; float a = Vector3.Dot(d, x); var r = d - x * a; float lr = r.magnitude;
            float A = meia + folga, R = raio + folga;
            if (Mathf.Abs(a) >= A || lr >= R) return p;
            if (R - lr <= A - Mathf.Abs(a))
            {
                var dir = lr > 1e-5f ? r / lr : Vector3.ProjectOnPlane(Vector3.up, x).normalized;
                return c + x * a + dir * R;
            }
            return c + x * (a >= 0f ? A : -A) + r;
        }

        static readonly HumanBodyBones[] OssosD = { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal };
        static readonly HumanBodyBones[] OssosE = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal };

        /// <summary>
        /// Leva o braço (direito: a PINÇA; esquerdo: o punho) a <paramref name="alvo"/>: cotovelo por dobradiça, ombro por giro, punho
        /// limitado. <paramref name="dedos"/> ≠ 0 = para onde os dedos apontam (direita).
        /// </summary>
        bool Braco(Animator an, bool direito, Vector3 alvo, Vector3 dedos, Vector3 frenteCorpo, Transform peito, AjustesPipaJogador aj, Vector3 cu, Vector3 cr)
        {
            var o = direito ? OssosD : OssosE;
            var A = an.GetBoneTransform(o[0]); var B = an.GetBoneTransform(o[1]); var C = an.GetBoneTransform(o[2]);
            var medio = an.GetBoneTransform(o[3]); var indic = an.GetBoneTransform(o[4]); var mind = an.GetBoneTransform(o[5]);
            if (A == null || B == null || C == null) return false;
            float lado = direito ? 1f : -1f;

            // pose aprovada (antes de mexer): rotações e a dobradiça do cotovelo no referencial do braço
            Quaternion rA0 = A.rotation, rC0 = C.rotation;
            var relAnte0 = Quaternion.Inverse(A.rotation) * B.rotation;   // antebraço no referencial do braço (vale com osso de torção no meio)
            var relMao = Quaternion.Inverse(B.rotation) * C.rotation;     // punho da pose (relação mão/antebraço)
            Vector3 S = A.position, E = B.position, W = C.position;
            float la = (E - S).magnitude, lb = (W - E).magnitude;
            if (la < 1e-3f || lb < 1e-3f) return false;
            var cima0 = E - S; var ante0 = W - E;
            var dob = Vector3.Cross(cima0, ante0);
            if (dob.sqrMagnitude < 1e-8f) dob = Vector3.Cross(cima0, -frenteCorpo * lado + Vector3.down * 0.01f);   // braço reto na pose: dobra para a frente
            var dobLocal = Quaternion.Inverse(A.rotation) * dob.normalized;
            float flex0 = Vector3.Angle(cima0, ante0);

            // direita: o alvo é a pinça (o punho fica atrás dela, como na pose)
            Vector3 deslocPinca = Vector3.zero;
            if (direito)
            {
                var pd = an.GetBoneTransform(HumanBodyBones.RightThumbDistal); var pi = an.GetBoneTransform(HumanBodyBones.RightThumbIntermediate);
                if (pd != null && pi != null && indic != null)
                {
                    var pinca = ((pd.position + (pd.position - pi.position) * 0.8f) + indic.position) * 0.5f;
                    deslocPinca = Quaternion.Inverse(C.rotation) * (pinca - W);   // no referencial da mão
                }
            }

            // ---- limites do alvo: acima do ombro no máximo elevacaoMax; à frente do peito no mínimo FOLGA_PEITO
            var v = alvo - S;
            float lv = v.magnitude;
            if (lv > 1e-4f)
            {
                float elev = Mathf.Asin(Mathf.Clamp(v.y / lv, -1f, 1f)) * Mathf.Rad2Deg;
                if (elev > aj.elevacaoMaxMao)
                {
                    var hz = new Vector3(v.x, 0f, v.z); hz = hz.sqrMagnitude > 1e-6f ? hz.normalized : frenteCorpo;
                    float e = aj.elevacaoMaxMao * Mathf.Deg2Rad;
                    alvo = S + (hz * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * lv;
                }
            }
            if (peito != null)
            {
                float f = Vector3.Dot(alvo - peito.position, frenteCorpo);
                if (f < FOLGA_PEITO) alvo += frenteCorpo * (FOLGA_PEITO - f);
            }

            // ---- mão desejada: punho da pose sobre o antebraço novo + dedos para a linha (limitado), calculada depois do braço
            // ---- cotovelo: flexão pela distância ombro → punho (lei dos cossenos), presa em COTOVELO_MIN…COTOVELO_MAX
            var alvoPunho = alvo - (direito ? rC0 * deslocPinca : Vector3.zero);
            for (int it = 0; it < 2; it++)
            {
                float d = (alvoPunho - S).magnitude;
                float cosI = Mathf.Clamp((la * la + lb * lb - d * d) / (2f * la * lb), -1f, 1f);   // ângulo interno do cotovelo
                float flex = Mathf.Clamp(180f - Mathf.Acos(cosI) * Mathf.Rad2Deg, COTOVELO_MIN, COTOVELO_MAX);
                // antebraço: só a dobradiça (eixo medido na pose, no referencial do braço)
                B.rotation = Quaternion.AngleAxis(flex - flex0, A.rotation * dobLocal) * (A.rotation * relAnte0);
                // ombro: gira o braço inteiro para o punho ir ao alvo
                var Wn = C.position;
                A.rotation = Quaternion.FromToRotation(Wn - S, alvoPunho - S) * A.rotation;
                // cotovelo para baixo/fora: giro em volta do eixo ombro → punho
                var eixo = (alvoPunho - S).normalized;
                var cot = B.position - S; var dica = (-cu * 0.8f + cr * (0.45f * lado)).normalized;
                var cP = Vector3.ProjectOnPlane(cot, eixo); var dP = Vector3.ProjectOnPlane(dica, eixo);
                if (cP.sqrMagnitude > 1e-8f && dP.sqrMagnitude > 1e-8f) A.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(cP, dP, eixo), eixo) * A.rotation;
                // mão: punho da pose no antebraço novo, dedos para a linha (até 35°)
                var mao = B.rotation * relMao;
                if (dedos != Vector3.zero && medio != null)
                {
                    var dAtual = mao * (Quaternion.Inverse(C.rotation) * (medio.position - C.position));
                    var ajuste = Quaternion.FromToRotation(dAtual, dedos);
                    ajuste.ToAngleAxis(out float ang, out var ax);
                    if (ang > 180f) ang -= 360f;
                    if (Mathf.Abs(ang) > 35f && ax.sqrMagnitude > 1e-6f) ajuste = Quaternion.AngleAxis(Mathf.Sign(ang) * 35f, ax);
                    mao = ajuste * mao;
                }
                C.rotation = mao;
                // a pinça mudou com a mão nova: o punho vai para trás dela (2ª volta acerta)
                if (direito) alvoPunho = alvo - C.rotation * deslocPinca;
            }
            LimitarPunho(B, C, medio, indic, mind);

            // ---- peso (entra/sai suave): mistura com a pose aprovada
            if (Peso < 0.999f)
            {
                var rA1 = A.rotation; var relAnte1 = Quaternion.Inverse(A.rotation) * B.rotation; var relMao1 = Quaternion.Inverse(B.rotation) * C.rotation;
                A.rotation = Quaternion.Slerp(rA0, rA1, Peso);
                B.rotation = A.rotation * Quaternion.Slerp(relAnte0, relAnte1, Peso);   // a dobradiça mistura no referencial do braço
                C.rotation = B.rotation * Quaternion.Slerp(relMao, relMao1, Peso);
                LimitarPunho(B, C, medio, indic, mind);
            }
            return true;
        }

        /// <summary>
        /// Punho como a classe Biomecanica mede: direção do antebraço F (cotovelo → punho) × direção da mão H (punho → nó do dedo médio),
        /// decomposta pelo eixo dos nós (indicador → mindinho, no plano ⟂ F) em flexão/extensão e desvio; presa em ±PUNHO_FLEX / ±PUNHO_DESVIO.
        /// </summary>
        public static void LimitarPunho(Transform ante, Transform mao, Transform medio, Transform indic, Transform mind)
        {
            if (ante == null || mao == null || medio == null || indic == null || mind == null) return;
            var F = mao.position - ante.position; if (F.sqrMagnitude < 1e-8f) return; F.Normalize();
            var H = medio.position - mao.position; if (H.sqrMagnitude < 1e-8f) return; H.Normalize();
            var K = indic.position - mind.position; if (K.sqrMagnitude < 1e-8f) return; K.Normalize();
            var R = Vector3.ProjectOnPlane(K, F); if (R.sqrMagnitude < 1e-8f) return; R.Normalize();
            var P = Vector3.Cross(F, R);
            float hF = Vector3.Dot(H, F), hR = Vector3.Dot(H, R), hP = Vector3.Dot(H, P);
            float desvio = Mathf.Atan2(hR, Mathf.Sqrt(hF * hF + hP * hP)) * Mathf.Rad2Deg;
            float flex = Mathf.Atan2(hP, hF) * Mathf.Rad2Deg;
            float d2 = Mathf.Clamp(desvio, -PUNHO_DESVIO, PUNHO_DESVIO), f2 = Mathf.Clamp(flex, -PUNHO_FLEX, PUNHO_FLEX);
            if (Mathf.Abs(d2 - desvio) < 0.01f && Mathf.Abs(f2 - flex) < 0.01f) return;
            float dr = d2 * Mathf.Deg2Rad, fr = f2 * Mathf.Deg2Rad;
            var H2 = (F * Mathf.Cos(fr) + P * Mathf.Sin(fr)) * Mathf.Cos(dr) + R * Mathf.Sin(dr);
            // eixo dos nós novo no plano F–R (o mesmo R: nenhuma torção nova), com o mesmo ângulo dedos × nós da mão (mão rígida).
            // Conferido na conta (20 mil mãos sorteadas): depois disto flexão ≤ 70,000°, desvio ≤ 25,000°, torção 0,0000°.
            var inv = Quaternion.Inverse(mao.rotation);
            var hL = inv * H; var kL = inv * K;
            float c0 = Vector3.Dot(hL, kL);
            float al = Mathf.Sin(dr), be = Mathf.Cos(dr) * Mathf.Cos(fr), m = Mathf.Sqrt(al * al + be * be);
            if (m < 1e-5f) return;
            float psi = Mathf.Atan2(be, al), acc = Mathf.Acos(Mathf.Clamp(c0 / m, -1f, 1f));
            float phi = Mathf.Cos(psi + acc) >= Mathf.Cos(psi - acc) ? psi + acc : psi - acc;
            var K2 = R * Mathf.Cos(phi) + F * Mathf.Sin(phi);
            if (Vector3.Cross(H2, K2).sqrMagnitude < 1e-8f || Vector3.Cross(hL, kL).sqrMagnitude < 1e-8f) return;
            mao.rotation = Quaternion.LookRotation(H2, K2) * Quaternion.Inverse(Quaternion.LookRotation(hL, kL));
        }

        /// <summary>Cotovelos (flexão) e punhos (flexão/desvio) medidos nos ossos agora, para o diagnóstico.</summary>
        static string MedirJuntas(Animator an)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var (o, nome) in new[] { (OssosD, "D"), (OssosE, "E") })
            {
                var A = an.GetBoneTransform(o[0]); var B = an.GetBoneTransform(o[1]); var C = an.GetBoneTransform(o[2]);
                var M = an.GetBoneTransform(o[3]); var I = an.GetBoneTransform(o[4]); var L = an.GetBoneTransform(o[5]);
                if (A == null || B == null || C == null) continue;
                sb.Append($"cotovelo{nome} {Vector3.Angle(B.position - A.position, C.position - B.position):F0} ");
                if (M == null || I == null || L == null) continue;
                var F = (C.position - B.position).normalized; var H = (M.position - C.position).normalized;
                var R = Vector3.ProjectOnPlane(I.position - L.position, F).normalized; var P = Vector3.Cross(F, R);
                float hF = Vector3.Dot(H, F), hR = Vector3.Dot(H, R), hP = Vector3.Dot(H, P);
                sb.Append($"punho{nome} {Mathf.Atan2(hP, hF) * Mathf.Rad2Deg:F0}/{Mathf.Atan2(hR, Mathf.Sqrt(hF * hF + hP * hP)) * Mathf.Rad2Deg:F0} ");
            }
            return sb.ToString();
        }
    }
}
