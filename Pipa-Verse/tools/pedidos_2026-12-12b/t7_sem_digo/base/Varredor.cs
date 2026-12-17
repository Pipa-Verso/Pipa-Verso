using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Gari varrendo, procedural por cima da pose parada: as cerdas da vassoura
    /// ficam no chão e varrem num arco à frente (vai e volta, com o ritmo de
    /// quem varre de verdade: ida firme, volta mais leve), o tronco inclina e
    /// acompanha o arco, e os dois braços seguram o cabo por IK — a mão de
    /// cima perto do topo do cabo, a de baixo no meio.
    /// </summary>
    // depois da cópia de pose para o avatar Genies (EspelhoHumanoide, 10000): a IK vale nos ossos que se vê
    [DefaultExecutionOrder(25000)]
    public class Varredor : MonoBehaviour, IPoseVisual
    {
        Morador morador;
        Personagem personagem;
        Transform vassoura;
        Transform visual;
        float comprimento;
        Mao maoEsq, maoDir;
        Transform ombroE, cotoveloE, pulsoE, ombroD, cotoveloD, pulsoD, spine, spine1, hips;
        float t;
        float escala = 1f;
        bool avisouLonge;

        public void Configurar(Morador m, Transform broom, float comp)
        {
            morador = m;
            personagem = m.GetComponent<Personagem>();
            vassoura = broom;
            comprimento = comp;
            LigarOssos(m.transform);
            escala = m.transform.lossyScale.x;
            // a vassoura: cerdas na base (−Y do pivô). Descobre de que lado ficam as cerdas
            // (o lado mais largo) e deixa as cerdas em −Y.
            try { AjustarLadoDasCerdas(); }
            catch (System.Exception e) { Debug.LogWarning("Varredor cerdas: " + e.Message); }
            // corpo: pose parada com o peso de uma perna para a outra
            m.info.espera = personagem.Tem("idle_peso") ? "idle_peso" : "idle";
            personagem.Tocar(m.info.espera, 0.2f);
            t = Random.value * 3f;
        }

        /// <summary>Passa a IK e o tronco para os ossos do avatar visível (Genies).</summary>
        public void UsarVisual(Transform r)
        {
            if (r == null) return;
            visual = r;
            LigarOssos(r);
            escala = EscalaUtil(r);
        }

        static float EscalaUtil(Transform r)
        {
            float s = r != null ? r.lossyScale.x : 1f;
            if (s < 0.2f || s > 3f) s = 1f;
            return s;
        }

        void LigarOssos(Transform r)
        {
            Animator humano = null;
            Animator reserva = null;
            foreach (var a in r.GetComponentsInChildren<Animator>(true))
            {
                if (!a.isHuman || a.GetBoneTransform(HumanBodyBones.LeftHand) == null) continue;
                if (reserva == null) reserva = a;
                foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (smr.enabled && smr.sharedMesh != null) { humano = a; break; }
                if (humano != null) break;
            }
            if (humano == null) humano = reserva;
            if (humano != null)
            {
                ombroE = humano.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                cotoveloE = humano.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                pulsoE = humano.GetBoneTransform(HumanBodyBones.LeftHand);
                ombroD = humano.GetBoneTransform(HumanBodyBones.RightUpperArm);
                cotoveloD = humano.GetBoneTransform(HumanBodyBones.RightLowerArm);
                pulsoD = humano.GetBoneTransform(HumanBodyBones.RightHand);
                spine = humano.GetBoneTransform(HumanBodyBones.Spine);
                spine1 = humano.GetBoneTransform(HumanBodyBones.Chest);
                hips = humano.GetBoneTransform(HumanBodyBones.Hips);
            }
            else
            {
                ombroE = Tri.Achar(r, "LeftArm"); cotoveloE = Tri.Achar(r, "LeftForeArm"); pulsoE = Tri.Achar(r, "LeftHand");
                ombroD = Tri.Achar(r, "RightArm"); cotoveloD = Tri.Achar(r, "RightForeArm"); pulsoD = Tri.Achar(r, "RightHand");
                spine = Tri.Achar(r, "Spine"); spine1 = Tri.Achar(r, "Spine1"); hips = Tri.Achar(r, "Hips");
            }
            if (pulsoE == null || pulsoD == null) return;
            maoEsq = Mao.Medir(r, "LeftHand") ?? MaoPeloOsso(pulsoE);
            maoDir = Mao.Medir(r, "RightHand") ?? MaoPeloOsso(pulsoD);
        }

        static Mao MaoPeloOsso(Transform osso)
        {
            if (osso == null) return null;
            return new Mao { osso = osso, centroLocal = Vector3.zero, dedosLocal = Vector3.up, lateralLocal = Vector3.right, palmaLocal = Vector3.forward, largura = 0.08f };
        }

        void AjustarLadoDasCerdas()
        {
            var mfs = vassoura.GetComponentsInChildren<MeshFilter>();
            float larguraCima = 0f, larguraBaixo = 0f;
            foreach (var mf in mfs)
            {
                var m = mf.sharedMesh; if (m == null) continue;
                foreach (var v in m.vertices)
                {
                    var w = vassoura.InverseTransformPoint(mf.transform.TransformPoint(v));
                    float lateral = new Vector2(w.x, w.z).magnitude;
                    if (w.y > comprimento * 0.3f / vassoura.lossyScale.y) larguraCima = Mathf.Max(larguraCima, lateral);
                    if (w.y < -comprimento * 0.3f / vassoura.lossyScale.y) larguraBaixo = Mathf.Max(larguraBaixo, lateral);
                }
            }
            if (larguraCima > larguraBaixo)
            {
                var ch = vassoura.GetChild(0);
                ch.RotateAround(vassoura.position, vassoura.right, 180f);
            }
        }

        void LateUpdate()
        {
            if (morador == null || vassoura == null) return;
            t += Time.deltaTime;
            var r = morador.transform;
            var frente = r.forward;
            var lado = r.right;
            float ciclo = 1.35f; // s por ida e volta
            float fase = (t % ciclo) / ciclo;
            // ida (0→0,6) mais longa e firme; volta (0,6→1) mais rápida
            float s = fase < 0.6f ? Mathf.SmoothStep(-1f, 1f, fase / 0.6f) : Mathf.SmoothStep(1f, -1f, (fase - 0.6f) / 0.4f);

            // tronco inclinado para a frente e girando com o arco
            float incl = 18f + Mathf.Abs(s) * 4f;
            var rotSpine = spine != null ? spine.rotation : Quaternion.identity;
            var rotSpine1 = spine1 != null ? spine1.rotation : Quaternion.identity;
            if (spine != null) spine.rotation = Quaternion.AngleAxis(incl * 0.55f, lado) * Quaternion.AngleAxis(-s * 9f, Vector3.up) * rotSpine;
            if (spine1 != null) spine1.rotation = Quaternion.AngleAxis(incl * 0.45f, lado) * rotSpine1;

            // O motor invisível não serve: a IK tem de cair no esqueleto que a malha usa.
            if (visual != null && (pulsoD == null || !pulsoD.IsChildOf(visual))) LigarOssos(visual);
            else if (ombroE == null || pulsoD == null || maoEsq == null || maoDir == null) LigarOssos(visual != null ? visual : r);
            if (visual != null) escala = EscalaUtil(visual);
            // O cabo fica diagonal, cerdas no chão. A direção não vira a linha entre
            // as mãos: se a IK fica curta, essa linha é horizontal e a vassoura atravessa a barriga.
            float alcanceE = Alcance(ombroE, cotoveloE, pulsoE);
            float alcanceD = Alcance(ombroD, cotoveloD, pulsoD);
            var ombroEL = ombroE != null ? ombroE.position : r.position + Vector3.up * (1.25f * escala) - lado * (0.16f * escala);
            var ombroDL = ombroD != null ? ombroD.position : r.position + Vector3.up * (1.25f * escala) + lado * (0.16f * escala);
            Vector3 cerdas = r.position + frente * (0.62f * escala) + lado * (s * 0.16f * escala);
            cerdas.y = r.position.y + 0.02f;
            Vector3 topo = r.position + Vector3.up * (1.12f * escala) + frente * (0.26f * escala) + lado * (0.04f * escala);
            Vector3 dir = topo - cerdas;
            if (dir.y < 0.35f * escala) dir.y = 0.35f * escala;
            dir.Normalize();
            for (int tentativa = 0; tentativa < 5; tentativa++)
            {
                var pBaixo = cerdas + dir * (comprimento * 0.36f);
                var pCima = cerdas + dir * (comprimento * 0.64f);
                bool cabe = (pBaixo - ombroDL).magnitude <= alcanceD * 0.92f && (pCima - ombroEL).magnitude <= alcanceE * 0.92f;
                if (cabe) break;
                cerdas = Vector3.Lerp(cerdas, r.position + Vector3.up * 0.02f + frente * (0.25f * escala), 0.4f);
                topo = Vector3.Lerp(topo, (ombroEL + ombroDL) * 0.5f + Vector3.up * (0.15f * escala) + frente * (0.12f * escala), 0.4f);
                dir = topo - cerdas;
                if (dir.y < 0.3f * escala) dir.y = 0.3f * escala;
                if (dir.sqrMagnitude < 0.04f) dir = Vector3.up;
                dir.Normalize();
            }
            var alvoE = cerdas + dir * (comprimento * 0.62f);
            var alvoD = cerdas + dir * (comprimento * 0.36f);
            alvoE = PontoNoAlcance(ombroEL, alcanceE * 0.88f, alvoE);
            alvoD = PontoNoAlcance(ombroDL, alcanceD * 0.88f, alvoD);
            for (int volta = 0; volta < 3; volta++)
            {
                for (int it = 0; it < 2; it++)
                {
                    Braco(ombroE, cotoveloE, pulsoE, maoEsq, alvoE, dir, -lado);
                    Braco(ombroD, cotoveloD, pulsoD, maoDir, alvoD, dir, lado);
                }
                var cE = maoEsq != null ? maoEsq.Centro : (pulsoE != null ? pulsoE.position : alvoE);
                var cD = maoDir != null ? maoDir.Centro : (pulsoD != null ? pulsoD.position : alvoD);
                var meioCabo = cerdas + dir * (comprimento * 0.5f);
                var erro = (cE + cD) * 0.5f - meioCabo;
                var ladoErro = erro - dir * Vector3.Dot(erro, dir);
                if (ladoErro.magnitude > 0.22f) ladoErro = ladoErro.normalized * 0.22f;
                cerdas += ladoErro;
                ColocarVassoura(frente, lado, cerdas, dir);
                alvoE = PontoNoAlcance(ombroEL, alcanceE * 0.88f, ProjetarNoCabo(cerdas, dir, cE));
                alvoD = PontoNoAlcance(ombroDL, alcanceD * 0.88f, ProjetarNoCabo(cerdas, dir, cD));
            }
            if (maoEsq != null) Dedos.Curvar(pulsoE, maoEsq.Palma, maoEsq.Lateral, 58f, 30f);
            if (maoDir != null) Dedos.Curvar(pulsoD, maoDir.Palma, maoDir.Lateral, 58f, 30f);
            var pele = visual != null ? visual.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (!avisouLonge && pele != null && pele.sharedMesh != null && pele.sharedMesh.vertexCount > 500 && maoEsq != null && maoDir != null)
            {
                avisouLonge = true;
                var meio = cerdas + dir * (comprimento * 0.5f);
                float fe = DistanciaAoEixo(meio, maoEsq.Centro, dir);
                float fd = DistanciaAoEixo(meio, maoDir.Centro, dir);
                Debug.Log("Varredor cabo visual e=" + fe.ToString("0.00") + " d=" + fd.ToString("0.00"));
            }
        }

        static Vector3 ProjetarNoCabo(Vector3 cerdas, Vector3 dir, Vector3 mao)
        {
            float t = Mathf.Clamp(Vector3.Dot(mao - cerdas, dir), 0.18f, 1.35f);
            return cerdas + dir * t;
        }

        void ColocarVassoura(Vector3 frente, Vector3 lado, Vector3 cerdas, Vector3 dir)
        {
            var frenteCabo = Vector3.Cross(lado, dir);
            if (frenteCabo.sqrMagnitude < 1e-4f) frenteCabo = Vector3.Cross(frente, dir);
            if (frenteCabo.sqrMagnitude < 1e-4f) frenteCabo = frente;
            vassoura.SetPositionAndRotation(cerdas + dir * (comprimento * 0.5f), Quaternion.LookRotation(frenteCabo.normalized, dir));
        }

        static Vector3 PontoNoAlcance(Vector3 ombro, float alcance, Vector3 desejado)
        {
            var d = desejado - ombro;
            float lim = Mathf.Max(0.2f, alcance);
            if (d.sqrMagnitude < 1e-6f || d.magnitude <= lim) return desejado;
            return ombro + d.normalized * lim;
        }

        static float DistanciaAoEixo(Vector3 origem, Vector3 ponto, Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-6f) return 0f;
            return Vector3.Cross(dir.normalized, ponto - origem).magnitude;
        }

        static float Alcance(Transform a, Transform b, Transform c)
        {
            if (a == null || b == null || c == null) return 0.5f;
            return Mathf.Max(0.25f, (b.position - a.position).magnitude + (c.position - b.position).magnitude);
        }

        void Braco(Transform a, Transform b, Transform c, Mao mao, Vector3 alvoPunho, Vector3 eixoCabo, Vector3 ladoCotovelo)
        {
            if (a == null || b == null || c == null || mao == null) return;
            // o osso do pulso vai para onde o centro do punho fica no cabo
            var offset = mao.Centro - c.position;
            var alvo = alvoPunho - offset;
            var dica = b.position + ladoCotovelo * 0.3f - Vector3.up * 0.2f;
            IK.DoisOssos(a, b, c, alvo, dica);
            // punho fechado em volta do cabo: eixo polegar→mindinho ao longo do cabo
            var lat = mao.Lateral;
            var alvoLat = Vector3.Dot(lat, eixoCabo) >= 0f ? eixoCabo : -eixoCabo;
            c.rotation = Quaternion.FromToRotation(lat, alvoLat) * c.rotation;
        }
    }
}
