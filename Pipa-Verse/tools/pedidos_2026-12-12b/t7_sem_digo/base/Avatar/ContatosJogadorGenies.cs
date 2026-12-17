using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>Alvos de contato resolvidos nas proporções do próprio Genies, sem outro rig.</summary>
    [DefaultExecutionOrder(20010)]
    public sealed class ContatosJogadorGenies : MonoBehaviour
    {
        Jogador jogador;
        Animator animator;
        Transform[] bracos = new Transform[6];
        Transform[] pernas = new Transform[6];
        float pesoPipa;
        /// <summary>Altura do tornozelo acima do chão na espera (medida no próprio avatar): alvo do pé apoiado.</summary>
        float tornozelo = 0.078f;
        bool tornozeloMedido;

        public void Configurar(Jogador j, Animator a)
        {
            jogador = j; animator = a;
            var ids = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
            for (int i = 0; i < ids.Length; i++) bracos[i] = a.GetBoneTransform(ids[i]);
            var idp = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
            for (int i = 0; i < idp.Length; i++) pernas[i] = a.GetBoneTransform(idp[i]);
        }

        void LateUpdate()
        {
            if (jogador == null || animator == null || jogador.PoseAtiva) return;
            foreach (var osso in bracos) if (osso == null) return;
            var r = jogador.transform;
            if (jogador.ApoiosTravessia(out var ap))
            {
                Travessia(ap);
                pesoPipa = 0f;
                return;
            }
            MedirTornozelo();
            if (jogador.AlvosEscalada(out var esquerda, out var direita))
            {
                var coluna = animator.GetBoneTransform(HumanBodyBones.Spine);
                if (coluna != null) coluna.rotation = Quaternion.AngleAxis(35f * jogador.PesoMaosEscalada, r.right) * coluna.rotation;
                Braco(0, esquerda, r.position - r.right * 0.6f + r.forward * 0.25f + Vector3.up, jogador.PesoMaosEscalada);
                Braco(3, direita, r.position + r.right * 0.6f + r.forward * 0.25f + Vector3.up, jogador.PesoMaosEscalada);
                pesoPipa = 0f;
                return;
            }
            // recolher: os braços vêm do clipe do Blender (mão esquerda no eixo, direita na manivela), sem alvo por código
            bool pipa = jogador.AcaoAtualPipa != AcaoPipa.Nenhuma && jogador.AcaoAtualPipa != AcaoPipa.Recolher && !jogador.congelado && !jogador.Escalando;
            pesoPipa = Mathf.MoveTowards(pesoPipa, pipa ? 1f : 0f, Time.deltaTime * 6f);
            if (pesoPipa <= 0f) return;
            float altura = animator.GetBoneTransform(HumanBodyBones.Hips).position.y - r.position.y;
            float acao = jogador.AcaoAtualPipa == AcaoPipa.Puxar ? Mathf.Sin(Time.time * 5f) * 0.075f :
                jogador.AcaoAtualPipa == AcaoPipa.Recolher ? Mathf.Sin(Time.time * 7f) * 0.045f : 0f;
            var baseMaos = r.position + Vector3.up * (altura + 0.18f) + r.forward * (0.30f + acao);
            Braco(0, baseMaos - r.right * 0.19f, baseMaos - r.right * 0.5f - Vector3.up * 0.3f, pesoPipa);
            Braco(3, baseMaos + r.right * 0.19f, baseMaos + r.right * 0.5f - Vector3.up * 0.3f, pesoPipa);
        }

        /// <summary>Tornozelo na espera, parado no chão: a raiz do modelo já está assentada no piso real.</summary>
        void MedirTornozelo()
        {
            if (tornozeloMedido || !jogador.grounded || jogador.Escalando || pernas[2] == null || pernas[5] == null) return;
            var an = jogador.personagem != null ? jogador.personagem.Animacao : null;
            if (an == null || !an.StartsWith("idle")) return;
            float piso = animator.transform.position.y;
            tornozelo = Mathf.Clamp((pernas[2].position.y + pernas[5].position.y) * 0.5f - piso, 0.03f, 0.12f);
            tornozeloMedido = true;
        }

        /// <summary>
        /// Travessia: a raiz já segue o apoio que sustenta o corpo; aqui cada mão apoiada recebe a diferença de altura
        /// que sobrou e cada pé em contato é cravado na superfície real (chão de partida ou topo), com a sola como no
        /// clipe. Tudo por IK de duas juntas limitada ao comprimento dos ossos: nada é esticado.
        /// </summary>
        void Travessia(Jogador.Apoios ap)
        {
            if (ap.maoE > 0f) Mao(0, true, ap.maoE, ap);
            if (ap.maoD > 0f) Mao(3, false, ap.maoD, ap);
            Pe(0, ap.peChaoE, ap.peTopoE, ap.yChao, ap.yTopo);
            Pe(3, ap.peChaoD, ap.peTopoD, ap.yChao, ap.yTopo);
            PeNuncaAbaixo(0, ap);
            PeNuncaAbaixo(3, ap);
        }

        /// <summary>
        /// Regra geral: a sola nunca fica abaixo da superfície sobre a qual o pé está (chão antes da borda, topo depois
        /// dela). Com o clipe de um muro mais alto tocando num mais baixo, o pé pendurado ou em balanço seria enterrado.
        /// </summary>
        void PeNuncaAbaixo(int i, Jogador.Apoios ap)
        {
            var pe = pernas[i + 2];
            if (pe == null || pernas[i] == null || pernas[i + 1] == null) return;
            // dois pontos da sola: sob o tornozelo (pé plano) e a ponta dos dedos (pé apontando para baixo)
            float deficit = Deficit(pe.position + Vector3.down * tornozelo, ap);
            var dedos = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
            if (dedos != null)
            {
                var dir = (dedos.position - pe.position); dir.y = Mathf.Min(dir.y, 0f);
                var ponta = dedos.position + (dir.sqrMagnitude > 1e-6f ? dir.normalized * 0.06f : Vector3.zero) + Vector3.down * 0.012f;
                deficit = Mathf.Max(deficit, Deficit(ponta, ap));
            }
            if (deficit <= 0.002f) return;
            var alvo = pe.position + Vector3.up * deficit;
            var polo = pernas[i + 1].position + jogador.transform.forward * 0.05f;
            var rotPe = pe.rotation;
            IK.DoisOssos(pernas[i], pernas[i + 1], pe, alvo, polo, 1f);
            pe.rotation = rotPe;
        }

        /// <summary>Quanto um ponto está abaixo da superfície sobre a qual ele se encontra (chão antes da borda, topo depois).</summary>
        static float Deficit(Vector3 p, Jogador.Apoios ap)
        {
            bool sobreTopo = Vector3.Dot(p - ap.borda, ap.dentro) > -0.02f;
            return (sobreTopo ? ap.yTopo : ap.yChao) - p.y;
        }

        /// <summary>Palma (centro entre o pulso e a base do dedo médio) pousada no topo real, meia espessura da mão acima.</summary>
        void Mao(int i, bool esq, float peso, Jogador.Apoios ap)
        {
            float yTopo = ap.yTopo;
            var pulso = bracos[i + 2];
            var dedo = animator.GetBoneTransform(esq ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            var palma = dedo != null ? Vector3.Lerp(pulso.position, dedo.position, 0.6f) : pulso.position;
            float subir = yTopo + 0.012f - palma.y;
            float recuar = 0f;
            int dif = HumanBodyBones.RightIndexDistal - HumanBodyBones.LeftIndexDistal;
            // dedos curvados para baixo da palma (pegada de borda no clipe) não entram no topo: a mão apoia nos dedos
            foreach (var d in new[] { HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftMiddleDistal, HumanBodyBones.LeftRingDistal, HumanBodyBones.LeftLittleDistal })
            {
                var t = animator.GetBoneTransform(esq ? d : d + dif);
                if (t != null) subir = Mathf.Max(subir, yTopo + 0.008f - (t.position.y - 0.006f));
            }
            // pendurada na face (palma antes da borda): nenhum osso de dedo ou polegar abaixo do topo entra na face
            foreach (var d in new[] { HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal,
                HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftMiddleIntermediate,
                HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleProximal })
            {
                var t = animator.GetBoneTransform(esq ? d : d + dif);
                if (t == null || t.position.y + subir >= yTopo - 0.004f) continue;
                float dentro = Vector3.Dot(t.position - ap.borda, ap.dentro) + 0.008f;
                if (dentro > recuar) recuar = dentro;
            }
            var alvo = pulso.position + Vector3.up * subir - ap.dentro * recuar;
            Braco(i, alvo, bracos[i + 1].position + jogador.transform.forward * 0.02f, peso);
        }

        void Pe(int i, float pesoChao, float pesoTopo, float yChao, float yTopo)
        {
            float peso = Mathf.Clamp01(pesoChao + pesoTopo);
            if (peso <= 0f) return;
            foreach (var o in new[] { pernas[i], pernas[i + 1], pernas[i + 2] }) if (o == null) return;
            var pe = pernas[i + 2];
            float yAlvo = (pesoChao * (yChao + tornozelo) + pesoTopo * (yTopo + tornozelo)) / (pesoChao + pesoTopo);
            var alvo = pe.position; alvo.y = yAlvo;
            // joelho para a frente do corpo, como no clipe
            var polo = pernas[i + 1].position + jogador.transform.forward * 0.05f;
            var rotPe = pe.rotation;
            IK.DoisOssos(pernas[i], pernas[i + 1], pe, alvo, polo, peso);
            pe.rotation = rotPe;   // sola como no clipe (plana no apoio)
        }

        void Braco(int i, Vector3 alvo, Vector3 cotovelo, float peso)
        {
            // O solver limita a distância ao comprimento dos ossos; nunca escala o esqueleto.
            var rotMao = bracos[i + 2].rotation;
            IK.DoisOssos(bracos[i], bracos[i + 1], bracos[i + 2], alvo, cotovelo, peso);
            bracos[i + 2].rotation = rotMao;
        }
    }
}
