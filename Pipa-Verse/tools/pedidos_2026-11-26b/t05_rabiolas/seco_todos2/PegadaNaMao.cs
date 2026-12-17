using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 03/11/2026 (Eduardo, fotos da loja: "a rabiola fica fora da mão direita"; "as mãos atravessam a pipa"): o objeto segurado na
    /// loja de pipas preso nas mãos DE VERDADE do avatar, não só no lugar gravado no Blender.
    ///
    /// O lugar gravado (Resources/segurar_*_na_mao.json, pipa_na_mao.json) é relativo à RAIZ do avatar e foi medido no esqueleto
    /// padrão do Genies. Desde 29/10 a <see cref="AvatarProprio.FormaCorpo"/> (menino/menina, tipo de corpo) mexe nas juntas: com as
    /// MESMAS rotações da pose, a mão real fica alguns centímetros longe da mão gravada. Aqui, depois da pose aplicada nos ossos:
    /// <list type="number">
    /// <item>desvio de cada mão = soma, do quadril até a mão, de (posição local real − posição local de repouso do esqueleto padrão)
    /// girada pelo pai já posado (cinemática direta exata: as rotações de mundo são as da pose);</item>
    /// <item>objeto da pose aprovada: anda o desvio da mão que segura (peso por pegada, Resources/PegadasPipa/pegadas.json); a outra
    /// mão volta à relação gravada com o objeto por IK de dois ossos;</item>
    /// <item>pipa-modelo (as 49 <see cref="PipasModelos"/>, ex. raia/delta): a pegada da pipa aprovada é levada para a borda da
    /// armação do modelo na mesma altura relativa, a pipa ganha a escala que põe as duas bordas na distância das mãos, fica centrada
    /// entre as mãos reais e cada mão vai à sua borda por IK.</item>
    /// </list>
    /// LEI DO EDUARDO (tools/animacao/biomecanica.py): o IK só gira ombro e cotovelo no plano do cotovelo da pose; o cotovelo fica em
    /// 0…<c>cotoveloMax</c> (145°); a mão guarda a rotação de mundo da pose e, se o punho tiver de mudar mais que <c>maxGiroPunho</c>
    /// em relação ao antebraço, o IK anda só a fração que cabe (nunca torce). O antebraço não é torcido (os ossos Twist seguem a pose).
    /// </summary>
    [DefaultExecutionOrder(20020)]   // depois da PoseCalculadaGenies (20000) e antes das capas/carretel (21000)
    public class PegadaNaMao : MonoBehaviour
    {
        // ------------------------------------------------------------ ajustes (Resources/PegadasPipa/pegadas.json)
        [System.Serializable] public class Item { public string pegada; public float pesoDireita = 0.5f; }
        [System.Serializable]
        public class Ajustes
        {
            /// <summary>Maior correção aceita por mão (m): acima disso é erro de dado, não proporção do corpo.</summary>
            public float maxCorrecao = 0.15f;
            /// <summary>Quanto o punho pode mudar (graus, em relação ao antebraço) para a mão chegar à pegada.</summary>
            public float maxGiroPunho = 20f;
            /// <summary>Flexão máxima do cotovelo (graus; LEI: 0…145).</summary>
            public float cotoveloMax = 145f;
            /// <summary>Faixa de altura (fração da altura da pipa) em que se procura a borda da armação.</summary>
            public float faixaLinha = 0.06f;
            /// <summary>Escala da pipa-modelo na mão em relação à da pipa aprovada (limites).</summary>
            public float escalaModeloMin = 0.5f, escalaModeloMax = 1.6f;
            /// <summary>Abaixo disso (m) a mão já está na pegada: sem IK.</summary>
            public float toleranciaIK = 0.001f;
            public Item[] itens;
        }
        static Ajustes ajustes;
        /// <summary>Ajustes lidos uma vez (padrões do código se o arquivo faltar).</summary>
        public static Ajustes Config
        {
            get
            {
                if (ajustes != null) return ajustes;
                var ta = Resources.Load<TextAsset>("PegadasPipa/pegadas");
                try { ajustes = ta != null ? JsonUtility.FromJson<Ajustes>(ta.text) : null; } catch { ajustes = null; }
                if (ajustes == null) { Debug.LogWarning("[PegadaNaMao] falta Resources/PegadasPipa/pegadas.json; usando os padrões"); ajustes = new Ajustes(); }
                return ajustes;
            }
        }
        static float PesoDireita(string pegada)
        {
            var it = Config.itens;
            if (it != null) foreach (var i in it) if (i != null && i.pegada == pegada) return Mathf.Clamp01(i.pesoDireita);
            return 0.5f;
        }

        // ------------------------------------------------------------ esqueleto
        Animator animator;
        Transform quadril, ombroE, cotoveloE, maoE, ombroD, cotoveloD, maoD;
        Dictionary<Transform, (Vector3 p, Vector3 s)> repouso;
        static readonly FieldInfo campoRepouso = typeof(AvatarProprio.AvatarMontado).GetField("repouso", BindingFlags.Instance | BindingFlags.NonPublic);

        // ------------------------------------------------------------ objeto deste quadro
        Transform objeto; string pegada, modelo; int quadroMarcado = -1;
        Transform objetoMedido;   // objeto para o qual a pegada do modelo foi calculada
        bool modeloPronto; float escalaModelo;
        readonly Vector3[] gripLocal = new Vector3[2];   // 0 = esquerda, 1 = direita; no referencial girado da pipa, em metros

        /// <summary>Distância (m) que faltou para cada mão chegar à pegada depois do IK (0 = esquerda, 1 = direita). Verificação.</summary>
        public readonly float[] Residuo = new float[2];
        /// <summary>Flexão do cotovelo (graus) depois do IK (0 = esquerda, 1 = direita). Verificação (LEI: 0…145).</summary>
        public readonly float[] Cotovelo = new float[2];
        /// <summary>Desvio (m) da mão real em relação à mão do esqueleto padrão (0 = esquerda, 1 = direita).</summary>
        public readonly float[] DesvioMao = new float[2];
        bool relatado;

        /// <summary>Prende ao avatar visível (ossos do humanoide; repouso do esqueleto padrão do <see cref="AvatarProprio.AvatarMontado"/>).</summary>
        public void Configurar(Animator a)
        {
            if (a == animator && quadril != null) return;
            animator = a; repouso = null;
            if (a == null || !a.isHuman) { quadril = null; return; }
            quadril = a.GetBoneTransform(HumanBodyBones.Hips);
            ombroE = a.GetBoneTransform(HumanBodyBones.LeftUpperArm); cotoveloE = a.GetBoneTransform(HumanBodyBones.LeftLowerArm); maoE = a.GetBoneTransform(HumanBodyBones.LeftHand);
            ombroD = a.GetBoneTransform(HumanBodyBones.RightUpperArm); cotoveloD = a.GetBoneTransform(HumanBodyBones.RightLowerArm); maoD = a.GetBoneTransform(HumanBodyBones.RightHand);
            var m = GetComponentInParent<AvatarProprio.AvatarMontado>();
            if (m == null) m = a.GetComponentInParent<AvatarProprio.AvatarMontado>();
            if (m != null && campoRepouso != null) repouso = campoRepouso.GetValue(m) as Dictionary<Transform, (Vector3 p, Vector3 s)>;
            if (repouso == null) Debug.LogWarning("[PegadaNaMao] sem o repouso do esqueleto padrão (AvatarMontado.repouso): o objeto fica no lugar gravado");
            objetoMedido = null;
        }

        /// <summary>
        /// Chamado a cada quadro por quem pôs o objeto no lugar gravado (JogoCenasLoja.SegurarPipa), ANTES da pose: neste quadro o
        /// objeto é corrigido para as mãos reais. <paramref name="modeloRef"/> = pipa-modelo (pegada adaptada à armação dela).
        /// </summary>
        public void Marcar(Transform obj, string nomePegada, string modeloRef)
        {
            if (obj != objeto) { objetoMedido = null; relatado = false; }
            objeto = obj; pegada = nomePegada; modelo = string.IsNullOrEmpty(modeloRef) ? null : modeloRef;
            quadroMarcado = Time.frameCount;
        }

        // ------------------------------------------------------------ 26/11/2026 (t06): peça de outra medida na pose aprovada
        Vector3 extraE, extraD; float giroPunhoExtra = -1f; int quadroExtra = -1;

        /// <summary>
        /// 26/11/2026 (t06, rolinho de linha / carretel novo na pose aprovada "carretel"): neste quadro, além da relação gravada, cada
        /// mão anda <paramref name="deltaE"/>/<paramref name="deltaD"/> (m, mundo) para encostar na peça nova, pelo mesmo IK de dois
        /// ossos (ombro e cotovelo no plano da pose; a mão guarda a rotação de mundo). <paramref name="maxGiroPunho"/> (graus) aperta o
        /// limite do punho só para esta peça (LEI: punho ±80°/±30° a partir do da pose aprovada). Chamar depois de <see cref="Marcar"/>.
        /// </summary>
        public void Afastar(Vector3 deltaE, Vector3 deltaD, float maxGiroPunho)
        {
            extraE = deltaE; extraD = deltaD; giroPunhoExtra = maxGiroPunho; quadroExtra = Time.frameCount;
        }

        void LateUpdate()
        {
            if (quadroMarcado != Time.frameCount || objeto == null || quadril == null || maoE == null || maoD == null
                || ombroE == null || cotoveloE == null || ombroD == null || cotoveloD == null) return;
            var cfg = Config;
            var dE = Desvio(maoE); var dD = Desvio(maoD);
            DesvioMao[0] = dE.magnitude; DesvioMao[1] = dD.magnitude;
            if (modelo != null) { SegurarModelo(cfg, dE, dD); Relatar(); return; }
            // pose aprovada: o objeto anda o desvio da mão que segura; cada mão volta à relação gravada com ele
            float w = PesoDireita(pegada);
            var dObj = Vector3.Lerp(dE, dD, w);
            objeto.position += dObj;
            bool ex = quadroExtra == Time.frameCount;   // t06: a peça nova pede as mãos mais longe/perto do centro
            float giro = ex && giroPunhoExtra >= 0f ? Mathf.Min(giroPunhoExtra, cfg.maxGiroPunho) : cfg.maxGiroPunho;
            Residuo[0] = Braco(ombroE, cotoveloE, maoE, maoE.position + (dObj - dE) + (ex ? extraE : Vector3.zero), cfg, 0, giro);
            Residuo[1] = Braco(ombroD, cotoveloD, maoD, maoD.position + (dObj - dD) + (ex ? extraD : Vector3.zero), cfg, 1, giro);
            Relatar();
        }

        void Relatar()
        {
            if (relatado) return;
            relatado = true;
            if (quadroExtra == Time.frameCount)
                Debug.Log($"[PegadaNaMao] {pegada} peça nova: mão E andou {extraE.magnitude * 1000f:0.0} mm, D {extraD.magnitude * 1000f:0.0} mm (punho ≤ {giroPunhoExtra:0}°)");
            Debug.Log($"[PegadaNaMao] {pegada}{(modelo != null ? " modelo " + modelo + " escala " + escalaModelo.ToString("0.000") : "")}: " +
                      $"desvio da mão real E {DesvioMao[0] * 1000f:0.0} mm D {DesvioMao[1] * 1000f:0.0} mm; falta depois do IK E {Residuo[0] * 1000f:0.0} mm " +
                      $"D {Residuo[1] * 1000f:0.0} mm; cotovelo E {Cotovelo[0]:0}° D {Cotovelo[1]:0}°");
        }

        /// <summary>
        /// Posição da mão real − posição da mesma mão no esqueleto padrão com as mesmas rotações (m, mundo). Zero se não há repouso.
        /// </summary>
        Vector3 Desvio(Transform mao)
        {
            if (repouso == null) return Vector3.zero;
            var d = Vector3.zero;
            for (var t = mao; t != null && t != quadril; t = t.parent)
            {
                var p = t.parent;
                if (p == null) return Vector3.zero;   // a mão não descende do quadril: não mede
                if (repouso.TryGetValue(t, out var r)) d += p.TransformVector(t.localPosition - r.p);
            }
            float max = Config.maxCorrecao;
            return d.sqrMagnitude > max * max ? d.normalized * max : d;
        }

        // ------------------------------------------------------------ pipa-modelo
        /// <summary>Pontos da pipa aprovada (a de sempre) no referencial da raiz dela: medidos uma vez.</summary>
        static List<Vector3> pontosAprovada;
        static Bounds caixaAprovada;

        void SegurarModelo(Ajustes cfg, Vector3 dE, Vector3 dD)
        {
            var rot = objeto.rotation;
            if (objetoMedido != objeto)
            {
                objetoMedido = objeto;
                modeloPronto = MedirModelo(cfg, dE, dD, rot);
            }
            if (!modeloPronto) return;
            objeto.localScale = Vector3.one * escalaModelo;
            // centrada entre as mãos reais; cada mão vai à sua borda
            var meioMaos = 0.5f * (maoE.position + maoD.position);
            var meioGrip = 0.5f * (gripLocal[0] + gripLocal[1]);
            objeto.position = meioMaos - rot * meioGrip;
            Residuo[0] = Braco(ombroE, cotoveloE, maoE, objeto.position + rot * gripLocal[0], cfg, 0);
            Residuo[1] = Braco(ombroD, cotoveloD, maoD, objeto.position + rot * gripLocal[1], cfg, 1);
        }

        /// <summary>
        /// Leva a pegada da pipa aprovada para o modelo: no lugar gravado (o que o JogoCenasLoja acabou de pôr, escala da aprovada) a
        /// mão do esqueleto padrão fica a um vetor fixo da borda da armação; no modelo, a mesma altura relativa, a borda do mesmo lado
        /// e o mesmo vetor (em metros: a espessura da palma não muda com a escala). A escala põe as duas pegadas na distância da pose.
        /// </summary>
        bool MedirModelo(Ajustes cfg, Vector3 dE, Vector3 dD, Quaternion rot)
        {
            if (pontosAprovada == null)
            {
                var ap = Pipa.ConstruirMalha(Color.white, vitrine: true);
                ap.SetActive(false);
                pontosAprovada = Pontos(ap.transform, out caixaAprovada);
                Destroy(ap);
            }
            var pm = Pontos(objeto, out var caixaM);
            if (pontosAprovada.Count == 0 || pm.Count == 0 || caixaAprovada.size.y < 1e-3f || caixaM.size.y < 1e-3f) return false;
            float s0 = Mathf.Max(1e-3f, objeto.localScale.x);   // escala gravada (a da pipa aprovada na mão)
            var inv = Quaternion.Inverse(rot);
            var e = new Vector3[2]; var off = new Vector3[2]; var eM = new Vector3[2]; var lr = new Vector3[2];
            var maos = new[] { maoE.position - dE, maoD.position - dD };   // mãos do esqueleto padrão (as da gravação)
            for (int h = 0; h < 2; h++)
            {
                lr[h] = inv * (maos[h] - objeto.position) / s0;   // na raiz da pipa (sem escala)
                int lado = lr[h].x >= caixaAprovada.center.x ? 1 : -1;
                float yn = (lr[h].y - caixaAprovada.min.y) / caixaAprovada.size.y;
                e[h] = Borda(pontosAprovada, caixaAprovada, yn, lado, cfg.faixaLinha);
                off[h] = (lr[h] - e[h]) * s0;
                eM[h] = Borda(pm, caixaM, yn, lado, cfg.faixaLinha);
            }
            float larguraRef = (lr[1].x - lr[0].x) * s0;
            float vao = eM[1].x - eM[0].x;
            float s = Mathf.Abs(vao) > 0.05f * caixaM.size.x
                ? (larguraRef - (off[1].x - off[0].x)) / vao
                : s0 * caixaAprovada.size.y / caixaM.size.y;   // as duas mãos do mesmo lado: mesma altura da aprovada
            if (!(s > 0f) || float.IsInfinity(s)) s = s0;
            escalaModelo = Mathf.Clamp(s, s0 * cfg.escalaModeloMin, s0 * cfg.escalaModeloMax);
            for (int h = 0; h < 2; h++) gripLocal[h] = eM[h] * escalaModelo + off[h];
            return true;
        }

        /// <summary>Ponto da armação mais para o <paramref name="lado"/> (x) na altura relativa <paramref name="yn"/> (0 = base, 1 = bico).</summary>
        static Vector3 Borda(List<Vector3> pts, Bounds b, float yn, int lado, float faixa)
        {
            float y = b.min.y + Mathf.Clamp01(yn) * b.size.y;
            for (int tentativa = 0; tentativa < 3; tentativa++)
            {
                float tol = faixa * b.size.y * (1 + 2 * tentativa);
                bool achou = false; Vector3 melhor = Vector3.zero;
                foreach (var p in pts)
                    if (Mathf.Abs(p.y - y) <= tol && (!achou || lado * p.x > lado * melhor.x)) { melhor = p; achou = true; }
                if (achou) return melhor;
            }
            return new Vector3(lado > 0 ? b.max.x : b.min.x, y, b.center.z);
        }

        /// <summary>
        /// Vértices da armação e da vela (MeshFilter; a cauda com pele, SkinnedMeshRenderer, fica de fora) no referencial da raiz,
        /// sem a escala da raiz. Malha não legível: os cantos da caixa dela.
        /// </summary>
        static List<Vector3> Pontos(Transform raiz, out Bounds caixa)
        {
            var l = new List<Vector3>();
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue;
                if (m.isReadable)
                {
                    var vs = m.vertices; int passo = Mathf.Max(1, vs.Length / 4000);
                    for (int i = 0; i < vs.Length; i += passo) l.Add(raiz.InverseTransformPoint(mf.transform.TransformPoint(vs[i])));
                }
                else
                {
                    var b = m.bounds;
                    for (int k = 0; k < 8; k++)
                        l.Add(raiz.InverseTransformPoint(mf.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)))));
                }
            }
            caixa = new Bounds(l.Count > 0 ? l[0] : Vector3.zero, Vector3.zero);
            foreach (var p in l) caixa.Encapsulate(p);
            return l;
        }

        // ------------------------------------------------------------ IK de dois ossos dentro dos limites
        /// <summary>
        /// Leva a mão até <paramref name="alvo"/> girando ombro e cotovelo no plano do cotovelo da pose; a mão guarda a rotação de
        /// mundo. Cotovelo limitado a 0…cotoveloMax; se o punho mudaria mais que maxGiroPunho, anda só a fração que cabe.
        /// Devolve a distância que faltou (m).
        /// </summary>
        float Braco(Transform ombro, Transform cot, Transform mao, Vector3 alvo, Ajustes cfg, int lado) => Braco(ombro, cot, mao, alvo, cfg, lado, cfg.maxGiroPunho);

        float Braco(Transform ombro, Transform cot, Transform mao, Vector3 alvo, Ajustes cfg, int lado, float maxGiroPunho)
        {
            Vector3 H0 = mao.position;
            if ((alvo - H0).magnitude <= cfg.toleranciaIK) { Cotovelo[lado] = Flexao(ombro, cot, mao); return (alvo - H0).magnitude; }
            var rO = ombro.rotation; var rC = cot.rotation; var rM = mao.rotation;
            var punho0 = Quaternion.Inverse(rC) * rM;
            float peso = 1f;
            for (int it = 0; it < 6; it++)
            {
                ombro.rotation = rO; cot.rotation = rC; mao.rotation = rM;
                Resolver(ombro, cot, mao, Vector3.Lerp(H0, alvo, peso), cfg.cotoveloMax);
                mao.rotation = rM;
                float giro = Quaternion.Angle(punho0, Quaternion.Inverse(cot.rotation) * rM);
                if (giro <= maxGiroPunho + 0.01f) break;
                peso *= Mathf.Clamp01(maxGiroPunho / giro) * 0.98f;
                if (it == 5) { ombro.rotation = rO; cot.rotation = rC; mao.rotation = rM; }
            }
            Cotovelo[lado] = Flexao(ombro, cot, mao);
            return (alvo - mao.position).magnitude;
        }

        /// <summary>Flexão do cotovelo em graus (0 = esticado).</summary>
        static float Flexao(Transform ombro, Transform cot, Transform mao) =>
            180f - Vector3.Angle(ombro.position - cot.position, mao.position - cot.position);

        static void Resolver(Transform ombro, Transform cot, Transform mao, Vector3 alvo, float cotoveloMax)
        {
            Vector3 S = ombro.position, E = cot.position, H = mao.position;
            float l1 = Vector3.Distance(S, E), l2 = Vector3.Distance(E, H);
            if (l1 < 1e-4f || l2 < 1e-4f) return;
            var d = alvo - S; if (d.sqrMagnitude < 1e-8f) return;
            // flexão ≤ cotoveloMax: o ângulo interno do cotovelo ≥ 180 − cotoveloMax
            float interno = (180f - Mathf.Clamp(cotoveloMax, 0f, 179f)) * Mathf.Deg2Rad;
            float dMin = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 + l2 * l2 - 2f * l1 * l2 * Mathf.Cos(interno)));
            float dist = Mathf.Clamp(d.magnitude, dMin, l1 + l2 - 1e-4f); var dn = d.normalized;
            var polo = E - S; var n = polo - dn * Vector3.Dot(polo, dn);
            if (n.sqrMagnitude < 1e-8f) return;   // braço esticado na direção do alvo: sem plano, não mexe
            n.Normalize();
            float ca = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            var En = S + dn * (l1 * ca) + n * (l1 * Mathf.Sqrt(1f - ca * ca));
            ombro.rotation = Quaternion.FromToRotation(E - S, En - S) * ombro.rotation;
            var E2 = cot.position; var H2 = mao.position;
            cot.rotation = Quaternion.FromToRotation(H2 - E2, (S + dn * dist) - E2) * cot.rotation;
        }
    }
}
