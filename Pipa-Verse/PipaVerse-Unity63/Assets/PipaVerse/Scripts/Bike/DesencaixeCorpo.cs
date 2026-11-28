using PipaVerse.GTA4;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (vídeo Bike_caiu, Eduardo: "fui arremessado na rampa e entrei DENTRO dela… fico preso e tenho que reiniciar";
    /// LEI do Eduardo item 5: objetos são sólidos, nada entra em nada, ≤ 1 mm). Vigia o corpo físico (CorpoAtivo) do jogador:
    ///  1. em todo passo de física da queda, cada parte do corpo é medida contra o cenário (Physics.ComputePenetration — vale
    ///     contra MeshCollider côncavo de rampa, caixote, muro) e empurrada para fora pela normal o que passar de 1 mm, tirando
    ///     a velocidade que entrava na superfície;
    ///  2. se uma parte atravessou inteira para dentro de uma malha fechada (nenhum triângulo cruzando, o ComputePenetration
    ///     não vê), o raio de dentro acerta a face de trás: o corpo todo volta para onde aquela parte estava livre;
    ///  3. quando o jogador volta a mandar (levantou), a cápsula do CharacterController é conferida; se está dentro de algo,
    ///     procura em anéis para fora (e em cima do objeto) o lugar livre mais perto, com chão, e põe o jogador lá.
    /// Só roda enquanto o corpo é físico (custo zero andando). Números em <see cref="ParametrosBikeQueda"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public class DesencaixeCorpo : MonoBehaviour
    {
        CorpoAtivo corpo; Jogador jog; CharacterController cc;
        Vector3[] livre; bool[] temLivre;
        bool estavaOcupado; int conferirQuadros;
        static readonly Collider[] buf = new Collider[48];
        static readonly RaycastHit[] bufRaio = new RaycastHit[16];
        static readonly Vector3[] dirsDentro = { Vector3.up, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };

        /// <summary>Medição: maior penetração (m) corrigida desde o último ZerarMedicao, e quantas vezes o corpo voltou de dentro de malha.</summary>
        public float MaiorPenetracao { get; private set; }
        public int VoltasDeDentro { get; private set; }
        public int Realocacoes { get; private set; }
        public void ZerarMedicao() { MaiorPenetracao = 0f; VoltasDeDentro = 0; Realocacoes = 0; }

        ParametrosBikeQueda P => ParametrosBikeQueda.Padrao;

        void Awake() { jog = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        bool AcharCorpo()
        {
            if (corpo != null) return true;
            if (Time.frameCount % 15 != 0) return false;   // o CorpoAtivo é criado sob demanda; procura de vez em quando
            corpo = CorpoAtivo.De(gameObject, false);
            if (corpo != null) corpo.AoLevantar += AoLevantar;
            return corpo != null;
        }

        void OnDestroy() { if (corpo != null) corpo.AoLevantar -= AoLevantar; }

        void AoLevantar(CorpoAtivo c) => conferirQuadros = 3;

        void FixedUpdate()
        {
            if (!AcharCorpo() || !corpo.Montado || !corpo.Acordado) return;
            var cols = corpo.Colisores(); if (cols == null || cols.Length == 0) return;
            if (livre == null || livre.Length != cols.Length) { livre = new Vector3[cols.Length]; temLivre = new bool[cols.Length]; }
            int mascara = P.camadasSolidas;
            Vector3 voltarTudo = Vector3.zero; bool voltar = false;
            for (int i = 0; i < cols.Length; i++)
            {
                var col = cols[i]; if (col == null || !col.enabled) { temLivre[i] = false; continue; }
                var rb = col.attachedRigidbody; if (rb == null || rb.isKinematic) { temLivre[i] = false; continue; }
                bool proprio = col.transform == rb.transform;
                Vector3 pos = proprio ? rb.position : col.transform.position; Quaternion rot = proprio ? rb.rotation : col.transform.rotation;
                var b = col.bounds;
                int n = Physics.OverlapBoxNonAlloc(rb.position + (b.center - col.transform.position), b.extents + Vector3.one * 0.02f, buf, Quaternion.identity, mascara, QueryTriggerInteraction.Ignore);
                Vector3 empurrar = Vector3.zero; bool temMalha = false;
                for (int k = 0; k < n; k++)
                {
                    var o = buf[k];
                    if (o == null || o == col || Solto(o)) continue;
                    if (o is MeshCollider mc && !mc.convex) temMalha = true;
                    if (Physics.ComputePenetration(col, pos + empurrar, rot, o, o.transform.position, o.transform.rotation, out var dir, out float dist)
                        && dist > P.toleranciaPenetracao)
                    {
                        MaiorPenetracao = Mathf.Max(MaiorPenetracao, dist);
                        empurrar += dir * dist;
                    }
                }
                if (empurrar.sqrMagnitude > 0f)
                {
                    empurrar = Vector3.ClampMagnitude(empurrar, P.empurraoMaxPorPasso);
                    rb.position += empurrar;
                    var nrm = empurrar.normalized; var v = rb.linearVelocity; float vn = Vector3.Dot(v, nrm);
                    if (vn < 0f) rb.linearVelocity = v - nrm * vn;
                    continue;   // ainda encostado: não é "livre" neste passo
                }
                // atravessou inteira para dentro de uma malha fechada?
                if (temMalha && DentroDeMalha(pos, mascara))
                {
                    if (temLivre[i] && !voltar) { voltarTudo = livre[i] - pos; voltar = true; }
                    continue;
                }
                livre[i] = pos; temLivre[i] = true;
            }
            if (voltar)
            {
                VoltasDeDentro++;
                foreach (var col in cols)
                {
                    var rb = col != null ? col.attachedRigidbody : null; if (rb == null || rb.isKinematic) continue;
                    rb.position += voltarTudo;
                    var nrm = voltarTudo.normalized; var v = rb.linearVelocity; float vn = Vector3.Dot(v, -nrm);
                    if (vn > 0f) rb.linearVelocity = v + nrm * vn;   // tira a velocidade que levava para dentro
                }
            }
        }

        // colisor de quem se move sozinho (bike caindo, outro corpo, carro físico): o PhysX resolve; aqui só o cenário parado
        static bool Solto(Collider o) { var r = o.attachedRigidbody; return r != null && !r.isKinematic; }

        /// <summary>
        /// Ponto dentro de uma malha fechada: o raio que sai dele acerta a face de TRÁS da malha (normal no mesmo sentido do raio)
        /// para cima e em pelo menos mais uma direção do mesmo colisor (malha aberta de uma face só não engana).
        /// </summary>
        public static bool DentroDeMalha(Vector3 p, int mascara)
        {
            bool antes = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                Collider cima = null;
                for (int d = 0; d < dirsDentro.Length; d++)
                {
                    var dir = dirsDentro[d];
                    int n = Physics.RaycastNonAlloc(p, dir, bufRaio, 30f, mascara, QueryTriggerInteraction.Ignore);
                    float melhor = float.PositiveInfinity; RaycastHit h = default; bool tem = false;
                    for (int i = 0; i < n; i++)
                    {
                        if (!(bufRaio[i].collider is MeshCollider mc) || mc.convex) continue;
                        if (d > 0 && bufRaio[i].collider != cima) continue;
                        if (bufRaio[i].distance < melhor) { melhor = bufRaio[i].distance; h = bufRaio[i]; tem = true; }
                    }
                    if (!tem || Vector3.Dot(h.normal, dir) <= 0f) { if (d == 0) return false; continue; }
                    if (d == 0) cima = h.collider; else return true;
                }
                return false;
            }
            finally { Physics.queriesHitBackfaces = antes; }
        }

        void LateUpdate()
        {
            if (corpo == null) return;
            bool ocupado = corpo.Ocupado;
            if (estavaOcupado && !ocupado) conferirQuadros = Mathf.Max(conferirQuadros, 3);
            estavaOcupado = ocupado;
            if (conferirQuadros <= 0 || ocupado) return;
            conferirQuadros--;
            if (jog == null || cc == null) return;
            if (AcharLugarLivre(transform.position, out var p) && (p - transform.position).sqrMagnitude > 1e-6f)
            {
                Realocacoes++;
                Debug.Log($"[DesencaixeCorpo] jogador estava dentro de um objeto em {transform.position} → lugar livre {p}");
                jog.Teleportar(p);
            }
        }

        /// <summary>
        /// Lugar livre mais perto de <paramref name="pes"/> para a cápsula do jogador (com chão embaixo). Devolve false se não
        /// achou nada no raio de busca (fica onde está). Se o ponto já está livre, devolve ele mesmo.
        /// </summary>
        public bool AcharLugarLivre(Vector3 pes, out Vector3 achado)
        {
            achado = pes;
            if (Livre(pes)) return true;
            int mascara = P.camadasSolidas;
            int dirs = Mathf.Max(4, P.buscaDirecoes);
            for (float r = P.buscaPasso; r <= P.buscaRaioMax + 1e-3f; r += P.buscaPasso)
                for (int k = 0; k < dirs; k++)
                {
                    float a = (k + (Mathf.RoundToInt(r / P.buscaPasso) % 2) * 0.5f) * Mathf.PI * 2f / dirs;
                    var q = pes + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                    // chão: de cima para baixo (pega também o topo da rampa/caixote como lugar para ficar em pé)
                    if (!Physics.Raycast(q + Vector3.up * P.buscaAltura, Vector3.down, out var h, P.buscaAltura + 2f, mascara, QueryTriggerInteraction.Ignore)) continue;
                    if (h.normal.y < 0.7f) continue;   // parede/rampa muito inclinada não serve para ficar em pé
                    if (Livre(h.point)) { achado = h.point; return true; }
                }
            return false;
        }

        bool Livre(Vector3 pes)
        {
            int mascara = P.camadasSolidas;
            float r = cc.radius * 0.95f;
            var a = pes + Vector3.up * (r + P.folgaChao); var b = pes + Vector3.up * Mathf.Max(r + P.folgaChao, cc.height - r);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, r, buf, mascara, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var o = buf[i];
                if (o == null || o == cc || o.transform.IsChildOf(transform)) continue;
                return false;
            }
            return !DentroDeMalha(pes + Vector3.up * (cc.height * 0.5f), mascara);
        }
    }
}
