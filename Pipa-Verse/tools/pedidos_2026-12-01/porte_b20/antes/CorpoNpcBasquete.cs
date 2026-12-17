using UnityEngine;

namespace PipaVerse.Quadras
{
    /// <summary>
    /// Corpo de um morador jogando basquete: fonte de pose de CORPO INTEIRO (IFontePose, pernas = 1) do PoseCalculadaGenies do avatar
    /// Genies dele — as mesmas 49 animações aprovadas do jogador — e a posição do morador na quadra (Morador.Reposicionar).
    /// </summary>
    public class CorpoNpcBasquete : MonoBehaviour, ICorpo, IFontePose, IFontePosePernas
    {
        Morador m; Avatares.AvatarJogador av; PoseCalculadaGenies pose;
        bool ativa; string clipe, clipe2; float quadro, quadro2, mistura, peso; Vector3 origem; Quaternion rot = Quaternion.identity;

        public bool Pronto => av != null && av.Pronto && av.Raiz != null;

        public void Iniciar(Morador mo)
        {
            m = mo; av = mo.GetComponent<Avatares.AvatarJogador>();
            if (!Pronto) return;
            pose = av.Raiz.GetComponent<PoseCalculadaGenies>() ?? av.Raiz.gameObject.AddComponent<PoseCalculadaGenies>();
            pose.enabled = true; pose.Configurar(this, av.Raiz);
            ativa = false;
        }

        public void Parar() { ativa = false; andandoSemPose = false; }

        // ---- 01/12/2026 (bug 7, ninguém desliza): o Mover desloca o corpo também sem pose de basquete cobrindo o corpo (antes de a fonte
        // de pose pegar o avatar, na entrada da pose): o Personagem ficava no clipe de espera e o morador escorregava pela quadra. Agora, sem
        // pose cobrindo, toca andar/correr no ritmo do deslocamento e volta à espera quando para de ser movido.
        Personagem pers; bool andandoSemPose; int quadroMover = -10;
        /// <summary>Velocidade (m/s × escala do corpo) acima da qual troca andar→correr (no projeto web é NavegacaoNpc.CORRER_ACIMA; aqui o
        /// NavegacaoNpc é outra versão, sem essa constante).</summary>
        const float CORRER_ACIMA = 2.8f;
        /// <summary>A pose do basquete (corpo inteiro, pernas = 1) está cobrindo o corpo visível.</summary>
        bool PoseCobre => PoseAtiva && peso > 0.5f;
        void AnimarSemPose(float v)
        {
            if (pers == null) pers = m != null && m.model != null ? m.model : GetComponent<Personagem>();
            if (pers == null) return;
            if (!PoseCobre && v > Demo.PersonagemMovel.VEL_ANDA)
            {
                // troca andar→correr num limite fixo de velocidade × escala (não pela velocidade natural do clipe de andar, que muda)
                float esc = pers.Animator != null ? pers.Animator.transform.lossyScale.y : 1f;
                string c = v > CORRER_ACIMA * esc ? "correr" : "andar";
                float nat = pers.VelocidadeNatural(c) ?? (c == "andar" ? 1.4f : 6.2f);
                pers.Tocar(c, 0.25f, Mathf.Clamp(v / Mathf.Max(0.3f, nat), Demo.PersonagemMovel.RITMO_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX));
                andandoSemPose = true;
            }
            else if (andandoSemPose) PararAndarSemPose();
        }
        void PararAndarSemPose()
        {
            andandoSemPose = false;
            if (pers != null && !PoseCobre) pers.Tocar("idle_peso", 0.3f);   // a mesma espera que a PartidaBasquete devolve ao soltar
        }
        void LateUpdate()
        {
            // parou de ser movido (a locomoção parada não chama o Mover): sai da caminhada
            if (andandoSemPose && Time.frameCount - quadroMover > 1) PararAndarSemPose();
        }

        // ---- ICorpo
        public Transform T => transform;
        public float YawLivre => m != null ? m.Yaw : Tri.YawDe(transform);
        public void Mover(Vector3 vel, float dt)
        {
            var p = transform.position + new Vector3(vel.x, 0f, vel.z) * dt;
            var Q = QuadraBasquete.Instancia; if (Q != null) p.y = Q.Chao(0f, 0f).y;
            if (m != null) m.Reposicionar(p, Tri.YawDe(rot * Vector3.forward)); else transform.position = p;
            quadroMover = Time.frameCount;
            AnimarSemPose(new Vector2(vel.x, vel.z).magnitude);   // 01/12/2026 (bug 7)
        }
        public void Colocar(Vector3 pos, float yaw) { if (m != null) m.Reposicionar(pos, yaw); else transform.position = pos; }
        public void Pose(string c, float q, Vector3 o, Quaternion r, string ant, float qAnt, float pesoAnt, float p)
        {
            clipe = c; quadro = q; origem = o; rot = r; clipe2 = ant; quadro2 = qAnt; mistura = pesoAnt; peso = p; ativa = true;
            if (m != null) m.Reposicionar(transform.position, Tri.YawDe(r * Vector3.forward));
        }
        public void SemPose() { ativa = false; }

        // ---- IFontePose
        public bool PoseAtiva => ativa && clipe != null;
        public string PoseClipe => clipe;
        public float PosePeso => peso;
        public float PoseQuadro => quadro;
        public Vector3 PoseOrigem => origem;
        public Quaternion PoseRot => rot;
        public string PoseClipe2 => mistura > 0.001f ? clipe2 : null;
        public float PoseMistura => mistura;
        public bool PoseZerarLateral => false;
        public bool PoseTransicao => mistura > 0.001f && clipe2 != null;
        public Quaternion PoseGiro => Quaternion.identity;
        public float PoseQuadro2 => quadro2;
        public Vector3 PoseOrigem2 => origem;
        public Quaternion PoseRot2 => rot;
        public float PoseEscala => 1f;
        public float PosePesoPernas => 1f;
    }
}
