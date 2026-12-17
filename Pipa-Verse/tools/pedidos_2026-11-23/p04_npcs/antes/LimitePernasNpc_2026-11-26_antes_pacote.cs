using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>25/11/2026 (JOGADOR-BIO, LEI DO EDUARDO — CLAUDE.md): limite das pernas dos NPCs humanos pela medida da classe Biomecanica
    /// (tools/animacao/biomecanica.py): extensão do quadril (−20), rotação do quadril (±60) e pé fora do plano da perna (±45).
    /// Medido ao vivo em 25/11: os moradores com rota própria mostram o clipe "andar" cru, com a perna direita fora da lei
    /// (joelho_rot −87°, quadril_rot +82°, quadril_flex −37°).
    /// <para>SEM MOVER O PÉ (objetos são sólidos: a sola não pode entrar no chão). Girar a coxa, como no jogador, abaixa o pé de trás
    /// (medido: sola de −11 para −59 mm). Aqui: (1) rotação do quadril e pé fora do plano = o JOELHO gira em volta do eixo quadril–tornozelo
    /// (quadril e tornozelo ficam onde estão) e o pé recebe de volta a rotação que tinha; (2) extensão do quadril = só o osso da PELVE inclina,
    /// e a coluna e as duas coxas voltam à posição e à rotação que tinham. Só age no quadro em que a medida passa do limite exato da lei e só o
    /// que falta. Depois do Animator, do PesNoChaoNpc (10050) e da pose calculada (20000); só enquanto o NPC anda ou corre. Clipes intactos.
    /// Quem cria: PesNoChaoNpc.Usar.</para></summary>
    [DefaultExecutionOrder(20100)]
    public class LimitePernasNpc : LimiteTornozeloJogador
    {
        /// <summary>Chave do limite das pernas dos NPCs. DESLIGADO por padrão: medido em Play (25/11 20:43, medidas/biomecanica_npcs_andar.txt),
        /// ele baixa de 431 para 78 as medidas fora e não afunda a sola, mas CRIA hiperextensão do joelho (+27…+32°, lei 0…5) em 43 quadros e
        /// deixa o tornozelo fora (até −34°). Não ligar no jogo antes de resolver isso. O medidor tools/ue/rs/jb_npcs.cs liga só para medir.</summary>
        public static bool LigadoNpc = false;
        /// <summary>Passo da procura do giro do joelho (graus) e giro máximo procurado.</summary>
        public static float PASSO_JOELHO = 0.5f, GIRO_JOELHO_MAX = 120f;
        /// <summary>Quem diz o clipe que está tocando.</summary>
        public Personagem personagem;

        readonly List<Transform> filhos = new List<Transform>(); readonly List<Vector3> posFilhos = new List<Vector3>(); readonly List<Quaternion> rotFilhos = new List<Quaternion>();

        protected override bool Agir
        {
            get
            {
                if (!LigadoNpc || an == null || !an.isActiveAndEnabled || personagem == null) return false;
                var a = personagem.Animacao;
                return a != null && (a.StartsWith("andar") || a.StartsWith("correr"));
            }
        }

        protected override void LimitarPernas(bool quadril)
        {
            if (!quadril || !Preparar()) return;   // tudo na 1ª chamada do quadro
            EixosDaPelve(out var frente, out var direita, out var cima);
            // (1) joelho em volta do eixo quadril–tornozelo: muda o plano da perna sem mexer no quadril, no tornozelo nem no pé
            for (int k = 0; k < 2; k++)
            {
                int b = 1 + 4 * k; var fora = k == 0 ? direita : -direita;
                Vector3 pq = osso[b].position, pj = osso[b + 1].position, pt = osso[b + 2].position;
                Vector3 coxa = (pj - pq).normalized, canela = (pt - pj).normalized, pe = (osso[b + 3].position - pt).normalized;
                float rot = RotacaoDoQuadril(coxa, canela, pe, fora), jr = ForaDoPlano(coxa, canela, pe, fora) - joelhoRot0[k];
                if (Mathf.Abs(rot) <= QUADRIL_ROT && Mathf.Abs(jr) <= JOELHO_ROT) continue;
                var eixo = pt - pq; if (eixo.sqrMagnitude < 1e-8f) { SemSolucao++; continue; }
                eixo.Normalize();
                float melhor = 0f; bool achou = false;
                for (float g = PASSO_JOELHO; g <= GIRO_JOELHO_MAX && !achou; g += PASSO_JOELHO)
                    for (int s = -1; s <= 1 && !achou; s += 2)
                    {
                        var pj2 = pq + Quaternion.AngleAxis(g * s, eixo) * (pj - pq);
                        Vector3 coxa2 = (pj2 - pq).normalized, canela2 = (pt - pj2).normalized;
                        if (Mathf.Abs(RotacaoDoQuadril(coxa2, canela2, pe, fora)) <= QUADRIL_ROT && Mathf.Abs(ForaDoPlano(coxa2, canela2, pe, fora) - joelhoRot0[k]) <= JOELHO_ROT) { melhor = g * s; achou = true; }
                    }
                if (!achou) { SemSolucao++; continue; }
                var rotPe = osso[b + 2].rotation;
                osso[b].rotation = Quaternion.AngleAxis(melhor, eixo) * osso[b].rotation;   // a perna inteira em volta do eixo que passa pelo quadril e pelo tornozelo
                osso[b + 2].rotation = rotPe;                                                 // o pé fica como estava (posição: está no eixo)
                if (Mathf.Abs(rot) > QUADRIL_ROT) CorrecoesQuadrilRot++; if (Mathf.Abs(jr) > JOELHO_ROT) CorrecoesJoelhoRot++;
                if (Mathf.Abs(rot) <= LEI_QUADRIL_ROT && Mathf.Abs(jr) <= LEI_JOELHO_ROT) CorrecoesComCruDentro++;
            }
            // (2) extensão do quadril: a pelve inclina só o que falta para a coxa mais estendida voltar a QUADRIL_EXT; coluna e coxas não saem do lugar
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
            CorrecoesQuadrilExt++; if (pior >= LEI_QUADRIL_EXT) CorrecoesComCruDentro++;
        }
    }
}
