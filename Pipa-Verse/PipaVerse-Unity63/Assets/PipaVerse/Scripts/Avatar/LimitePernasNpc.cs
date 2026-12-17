using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>26/11/2026 (ANDAR_NPCS, LEI DO EDUARDO — CLAUDE.md): limite das juntas dos NPCs humanos pela medida da classe Biomecanica
    /// (tools/animacao/biomecanica.py), nos valores EXATOS da lei, quando o NPC toca os clipes do jogador que saem da lei no corpo dele:
    /// o "correr" (medido 26/11 00:30: quadril_flex −34°, joelho hiperestendido +8°, tornozelo +43°) e os clipes do futebol (TocadorPES:
    /// tornozelo ±50°, joelho_rot −68°, quadril_rot +78°, ombro_flex −126°, joelho_flex 144°). No "andar_jogador" a medida deu 0 fora: não age.
    /// <para>Ordem (cada passo gira só os ossos abaixo da junta, só o que passa do limite; quem está dentro da lei não muda):
    /// extensão do quadril (−20) inclinando só a PELVE — coluna e coxas voltam à posição e à rotação que tinham, o pé não sai do lugar (girar a
    /// coxa, como no jogador, afundava a sola 5–12 cm nos NPCs) -> abdução do quadril (−25…+60) -> rotação do quadril (±60, a do jogador) ->
    /// joelho (hiperextensão 5, flexão 140) -> tornozelo (−20…+35) -> pé fora do plano da perna (±45, a do jogador) -> ombro para trás (−55).
    /// Simulado sem Unity sobre os quadros gravados (tools/pedidos_2026-11-23/p04_npcs/jbn_simular_limites.py): correr 57 -> 0 fora, futebol
    /// 673 -> 0. Depois do Animator, do PesNoChaoNpc (10050), da pose calculada (20000) e do TocadorPES (20500). Clipes intactos.
    /// Quem cria: PesNoChaoNpc.Usar.</para></summary>
    [DefaultExecutionOrder(20600)]
    public class LimitePernasNpc : LimiteTornozeloJogador
    {
        /// <summary>Chave do limite das juntas dos NPCs (teste antes × agora no mesmo Play).</summary>
        public static bool LigadoNpc = true;
        /// <summary>Limites exatos da lei (graus da classe Biomecanica).</summary>
        public static float ABD_MIN = -25f, ABD_MAX = 60f, JOELHO_HIPER = 5f, JOELHO_FLEX = 140f, TORNOZELO_CIMA = -20f, TORNOZELO_BAIXO = 35f, OMBRO_TRAS = -55f;
        /// <summary>Quantas vezes cada limite próprio do NPC agiu (medida em Play).</summary>
        public static int CorrecoesPelve, CorrecoesAbd, CorrecoesJoelho, CorrecoesTornozeloNpc, CorrecoesOmbro;
        /// <summary>Quem diz o clipe que está tocando.</summary>
        public Personagem personagem;

        FutebolPES.TocadorPES futebol; float proximaBusca;
        readonly List<Transform> filhos = new List<Transform>(); readonly List<Vector3> posFilhos = new List<Vector3>(); readonly List<Quaternion> rotFilhos = new List<Quaternion>();
        // repouso próprio (o da classe-mãe só guarda a pelve): joelho, tornozelo, peito e braços
        Animator prontoNpc; bool okNpc; Quaternion peito0; Transform peito;
        readonly float[] joelho0 = new float[2], tornozelo0 = new float[2];
        readonly Transform[] braco = new Transform[4];   // 0 braço D, 1 antebraço D, 2 braço E, 3 antebraço E

        protected override bool Agir
        {
            get
            {
                if (!LigadoNpc || an == null || !an.isActiveAndEnabled || personagem == null) return false;
                if (Time.time >= proximaBusca) { proximaBusca = Time.time + 1f; if (futebol == null) futebol = personagem.GetComponent<FutebolPES.TocadorPES>(); }
                if (futebol != null && futebol.isActiveAndEnabled && futebol.TocandoPES) return true;
                var c = personagem.ClipeReal;
                return c == "correr" || c == Personagem.ANDAR_NOVO_NPC;
            }
        }

        /// <summary>
        /// 07/12/2026 (sessão 0f182f76, crianças da pipa correndo com o pé preso arrastando 24 cm): este limitador roda DEPOIS da trava do pé
        /// (PesNoChaoNpc, 10050) e gira coxa/canela quando a pose passa da lei — o pé preso andava junto. Aqui a MESMA conta do limitador é
        /// simulada na pose atual, mede-se quanto o pé desta perna andaria e tudo volta como estava. A trava usa isto como juiz da lei.
        /// </summary>
        public bool MoveriaPe(bool esquerda, float tolerancia = 0.002f)
        {
            if (!Agir || !PrepararNpc()) return false;
            int b = esquerda ? 5 : 1; var pe = osso[b + 2]; var q = osso[0]; if (pe == null || q == null) return false;
            simT.Clear(); simP.Clear(); simR.Clear();
            void Guarda(Transform t) { if (t == null) return; simT.Add(t); simP.Add(t.localPosition); simR.Add(t.localRotation); }
            Guarda(q); for (int i = 0; i < q.childCount; i++) Guarda(q.GetChild(i));
            for (int i = 1; i <= 8; i++) Guarda(osso[i]);
            int c1 = CorrecoesPelve, c2 = CorrecoesAbd, c3 = CorrecoesJoelho, c4 = CorrecoesQuadrilExt, c5 = CorrecoesQuadrilRot, c6 = CorrecoesComCruDentro;
            var antes = pe.position;
            LimitarPernas(true);
            float mov = (pe.position - antes).magnitude;
            for (int i = 0; i < simT.Count; i++) simT[i].SetLocalPositionAndRotation(simP[i], simR[i]);
            CorrecoesPelve = c1; CorrecoesAbd = c2; CorrecoesJoelho = c3; CorrecoesQuadrilExt = c4; CorrecoesQuadrilRot = c5; CorrecoesComCruDentro = c6;
            return mov > tolerancia;
        }
        readonly List<Transform> simT = new List<Transform>(); readonly List<Vector3> simP = new List<Vector3>(); readonly List<Quaternion> simR = new List<Quaternion>();

        bool PrepararNpc()
        {
            if (prontoNpc == an) return okNpc;
            prontoNpc = an; okNpc = false;
            if (!Preparar() || an.avatar == null || !an.avatar.isHuman) return false;
            peito = an.GetBoneTransform(HumanBodyBones.UpperChest); if (peito == null) peito = an.GetBoneTransform(HumanBodyBones.Chest);
            braco[0] = an.GetBoneTransform(HumanBodyBones.RightUpperArm); braco[1] = an.GetBoneTransform(HumanBodyBones.RightLowerArm);
            braco[2] = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); braco[3] = an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var sk = new Dictionary<string, SkeletonBone>();
            foreach (var b in an.avatar.humanDescription.skeleton) sk[b.name] = b;
            Matrix4x4 Repouso(Transform x0)
            {
                var cadeia = new List<Transform>(); for (var x = x0; x != null && x != an.transform; x = x.parent) cadeia.Add(x);
                var m = Matrix4x4.identity;
                for (int i = cadeia.Count - 1; i >= 0; i--) { var x = cadeia[i]; m = sk.TryGetValue(x.name, out var b) ? m * Matrix4x4.TRS(b.position, b.rotation, b.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
                return m;
            }
            if (peito != null) peito0 = Repouso(peito).rotation;
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k;
                Vector3 pq = Repouso(osso[b]).GetColumn(3), pj = Repouso(osso[b + 1]).GetColumn(3), pt = Repouso(osso[b + 2]).GetColumn(3), pd = Repouso(osso[b + 3]).GetColumn(3);
                joelho0[k] = Vector3.Angle(pj - pq, pt - pj); tornozelo0[k] = Vector3.Angle(pt - pj, pd - pt);
            }
            okNpc = true; return true;
        }

        protected override void LimitarPernas(bool quadril)
        {
            if (!PrepararNpc()) return;
            if (quadril)
            {
                Pelve(); Abducao();
                base.LimitarPernas(true);    // rotação do quadril (a extensão já ficou em −20 pela pelve: o giro da coxa da classe-mãe não age)
                Joelho();
            }
            else
            {
                Tornozelo();
                base.LimitarPernas(false);   // pé fora do plano da perna
                Ombro();
            }
        }

        /// <summary>Extensão do quadril: a pelve inclina só o que falta para a coxa mais estendida voltar a QUADRIL_EXT; os filhos não saem do lugar.</summary>
        void Pelve()
        {
            EixosDaPelve(out var frente, out var direita, out var cima);
            float falta = 0f, pior = 0f; Vector3 coxaPior = Vector3.zero;
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k; var coxa = (osso[b + 1].position - osso[b].position).normalized;
                float flex = FlexaoDoQuadril(coxa, frente, cima);
                if (flex < QUADRIL_EXT && flex > -90f && QUADRIL_EXT - flex > falta) { falta = QUADRIL_EXT - flex; pior = flex; coxaPior = coxa; }
            }
            if (falta <= 0f) return;
            // sentido do giro em volta do eixo direita da pelve: o que AUMENTA a flexão medida
            float sinal = FlexaoDoQuadril(coxaPior, Quaternion.AngleAxis(1f, direita) * frente, Quaternion.AngleAxis(1f, direita) * cima) > pior ? 1f : -1f;
            var q = osso[0]; filhos.Clear(); posFilhos.Clear(); rotFilhos.Clear();
            for (int i = 0; i < q.childCount; i++) { var f = q.GetChild(i); filhos.Add(f); posFilhos.Add(f.position); rotFilhos.Add(f.rotation); }
            q.rotation = Quaternion.AngleAxis(sinal * falta, direita) * q.rotation;
            for (int i = 0; i < filhos.Count; i++) filhos[i].SetPositionAndRotation(posFilhos[i], rotFilhos[i]);
            CorrecoesPelve++; if (pior >= LEI_QUADRIL_EXT) CorrecoesComCruDentro++;
        }

        /// <summary>Abdução do quadril (asin(coxa · fora)): a coxa volta ao limite mantendo a direção no plano sagital da pelve.</summary>
        void Abducao()
        {
            EixosDaPelve(out var frente, out var direita, out var cima);
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k; float lado = k == 0 ? 1f : -1f;
                var coxa = (osso[b + 1].position - osso[b].position).normalized;
                float cf = Vector3.Dot(coxa, frente), cb = -Vector3.Dot(coxa, cima), cl = Vector3.Dot(coxa, direita);
                float abd = Mathf.Asin(Mathf.Clamp(cl * lado, -1f, 1f)) * Mathf.Rad2Deg;
                float alvo = abd > ABD_MAX ? ABD_MAX : abd < ABD_MIN ? ABD_MIN : abd; if (Mathf.Abs(alvo - abd) < 0.01f) continue;
                float m = Mathf.Sqrt(cf * cf + cb * cb); if (m < 1e-4f) continue;
                float cl2 = Mathf.Sin(alvo * Mathf.Deg2Rad) * lado, e = Mathf.Sqrt(Mathf.Max(0f, 1f - cl2 * cl2)) / m;
                var nova = ((frente * cf - cima * cb) * e + direita * cl2).normalized;
                osso[b].rotation = Quaternion.FromToRotation(coxa, nova) * osso[b].rotation; CorrecoesAbd++;
            }
        }

        /// <summary>Joelho: hiperextensão (canela à FRENTE da coxa) até 5° e flexão até 140°, girando a canela no plano coxa–canela.</summary>
        void Joelho()
        {
            EixosDaPelve(out var frente, out var direita, out var cima);
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k;
                Vector3 coxa = (osso[b + 1].position - osso[b].position).normalized, canela = (osso[b + 2].position - osso[b + 1].position).normalized;
                float ang = Vector3.Angle(coxa, canela); var eixo = Vector3.Cross(coxa, canela); if (eixo.sqrMagnitude < 1e-10f) continue;
                // "frente" da coxa = frente do corpo girada pela flexão do quadril (classe Biomecanica)
                float hf = Mathf.Atan2(Vector3.Dot(coxa, frente), -Vector3.Dot(coxa, cima));
                var frenteCoxa = frente * Mathf.Cos(hf) + cima * Mathf.Sin(hf); frenteCoxa = (frenteCoxa - coxa * Vector3.Dot(frenteCoxa, coxa)).normalized;
                var dobra = canela - coxa * Vector3.Dot(coxa, canela); if (dobra.sqrMagnitude < 1e-10f) continue;
                bool paraFrente = Vector3.Dot(dobra.normalized, frenteCoxa) > 0.25f;
                float sobra = paraFrente ? ang - JOELHO_HIPER : Mathf.Max(0f, ang - joelho0[k]) - JOELHO_FLEX;
                if (sobra <= 0.01f) continue;
                osso[b + 1].rotation = Quaternion.AngleAxis(-sobra, eixo.normalized) * osso[b + 1].rotation; CorrecoesJoelho++;
            }
        }

        /// <summary>Tornozelo (−(ângulo canela×pé − repouso); − = ponta para cima): o pé gira no plano canela–pé até −20…+35.</summary>
        void Tornozelo()
        {
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k;
                Vector3 canela = osso[b + 2].position - osso[b + 1].position, pe = osso[b + 3].position - osso[b + 2].position;
                float tz = -(Vector3.Angle(canela, pe) - tornozelo0[k]);
                float alvo = tz < TORNOZELO_CIMA ? TORNOZELO_CIMA : tz > TORNOZELO_BAIXO ? TORNOZELO_BAIXO : tz; if (Mathf.Abs(alvo - tz) < 0.01f) continue;
                var eixo = Vector3.Cross(canela, pe); if (eixo.sqrMagnitude < 1e-10f) continue;
                osso[b + 2].rotation = Quaternion.AngleAxis(-(alvo - tz), eixo.normalized) * osso[b + 2].rotation; CorrecoesTornozeloNpc++;
            }
        }

        /// <summary>Ombro: braço para trás do tronco até −55° (flexão = atan2(braço · frente, −braço · cima) do peito), mantendo a abertura lateral.</summary>
        void Ombro()
        {
            if (peito == null) return;
            var raiz = an.transform.rotation;
            var d = (Quaternion.Inverse(raiz) * peito.rotation) * Quaternion.Inverse(peito0);
            Vector3 frente = raiz * (d * frente0), direita = raiz * (d * direita0), cima = raiz * (d * cima0);
            for (int k = 0; k < 2; k++)
            {
                Transform ba = braco[2 * k], an2 = braco[2 * k + 1]; if (ba == null || an2 == null) continue;
                var a = (an2.position - ba.position).normalized;
                float cf = Vector3.Dot(a, frente), cb = -Vector3.Dot(a, cima), cl = Vector3.Dot(a, direita);
                float flex = Mathf.Atan2(cf, cb) * Mathf.Rad2Deg;
                if (flex >= OMBRO_TRAS) continue;   // atan2 em −180…180: para trás e para cima passa de −55 até −180
                float m = Mathf.Sqrt(cf * cf + cb * cb), q = OMBRO_TRAS * Mathf.Deg2Rad; if (m < 1e-4f) continue;
                var nova = (frente * (m * Mathf.Sin(q)) - cima * (m * Mathf.Cos(q)) + direita * cl).normalized;
                ba.rotation = Quaternion.FromToRotation(a, nova) * ba.rotation; CorrecoesOmbro++;
            }
        }
    }
}
