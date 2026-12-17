using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P09, Eduardo: "nada pode ficar flutuando; o mundo do jogo precisa ter uma física geral e tudo deve obedecer ela").
    /// A FÍSICA ÚNICA DE APOIO NO CHÃO de quem anda no mundo (pessoas e bichos). Antes cada sistema achava o chão de um jeito:
    ///  • bichos da mata (capivara, quati, tatu, gambá, onça) e o cachorro da missão: SÓ a altura do NavMesh, sem raio nenhum;
    ///  • cães de rua: raio de 0,6 m acima a 0,8 m abaixo — chão mais longe que isso (NavMesh velho, colisor do setor ainda não
    ///    carregado) e o raio errava e o cão ficava na altura do NavMesh;
    ///  • gatos e galinhas: raio de 0,5 m acima a 0,7 m abaixo, e SÓ andando — parado, nunca mais conferiam o chão;
    ///  • moradores: raio por pé (PesNoChaoNpc), este sim no chão real.
    /// Aqui fica a regra que todos usam: o chão é o primeiro colisor do CENÁRIO (<see cref="Mascara"/>: sem moradores, jogador, pipa,
    /// panorama, malha só da câmera e corpo físico do GTA4, sem gatilhos e sem o próprio corpo) logo abaixo do ponto, procurado de
    /// <see cref="ACIMA"/> m acima até <see cref="ALCANCE"/> m abaixo. O NavMesh serve para o CAMINHO; a altura vem sempre daqui.
    /// Quem está no ar cai com a gravidade (<see cref="GRAVIDADE"/>) até encostar; quem está abaixo do chão sobe na hora.
    /// </summary>
    public static class ChaoMundo
    {
        /// <summary>Camada do corpo físico do GTA4 (CorpoAtivo): não é chão.</summary>
        public const int CamadaCorpoFisico = 13;
        /// <summary>O que é chão: o cenário sem o corpo físico (mesma máscara do PesNoChaoNpc desde 19/11).</summary>
        public static readonly int Mascara = Tri.MascaraCenario & ~(1 << CamadaCorpoFisico);
        /// <summary>m acima do ponto de onde o raio parte (degrau, meio-fio, chão que subiu desde o NavMesh).</summary>
        public static float ACIMA = 1.0f;
        /// <summary>m abaixo do ponto até onde o raio procura (NavMesh velho, ponto de nascimento antigo).</summary>
        public static float ALCANCE = 40f;
        /// <summary>m/s² — a mesma do Physics do projeto.</summary>
        public static float GRAVIDADE = 9.81f;
        /// <summary>m: tolerância do apoio (LEI: pé/pata na malha a ≤ 8 mm).</summary>
        public const float TOLERANCIA = 0.008f;
        /// <summary>° máximos que o corpo de um quadrúpede inclina com a rampa (o resto a pata mais baixa resolve).</summary>
        public static float INCLINACAO_MAX = 30f;   // 24/11 (P09): 20° deixava a pata de baixo no ar no morro da mata (quati a 6–10 cm)
        /// <summary>m que quem está apoiado desce colado ao chão num quadro (rampa, meio-fio); acima disso cai pela gravidade.</summary>
        public static float DESCIDA_COLADA = 0.25f;

        static readonly RaycastHit[] hits = new RaycastHit[12];

        /// <summary>Contadores (censo P09): raios feitos e raios sem chão nenhum embaixo (colisor do setor ainda não carregado).</summary>
        public static int Raios, SemChao;

        /// <summary>
        /// Chão real embaixo de <paramref name="p"/>: o colisor mais alto do cenário entre p + <see cref="ACIMA"/> e p − <see cref="ALCANCE"/>,
        /// ignorando o corpo de <paramref name="dono"/> (e filhos). false = nenhum colisor carregado ali.
        /// </summary>
        public static bool Medir(Vector3 p, Transform dono, out float y, out Vector3 normal, out Collider col, float acima = -1f)
        {
            if (acima < 0f) acima = ACIMA;
            Raios++;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * acima, Vector3.down, hits, acima + ALCANCE, Mascara, QueryTriggerInteraction.Ignore);
            float melhor = float.NegativeInfinity; y = p.y; normal = Vector3.up; col = null;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (dono != null && h.collider.transform.IsChildOf(dono)) continue;
                if (h.point.y > melhor) { melhor = h.point.y; y = h.point.y; normal = h.normal; col = h.collider; }
            }
            if (col == null) { SemChao++; return false; }
            return true;
        }

        public static bool Medir(Vector3 p, Transform dono, out float y) => Medir(p, dono, out y, out _, out _);

        /// <summary>
        /// Um passo da física de apoio: <paramref name="y"/> (altura atual do corpo) e <paramref name="vy"/> (velocidade vertical) vão para
        /// o chão <paramref name="chao"/>. No ar cai com a gravidade; encostou, para; abaixo do chão (degrau que subiu) sobe na hora.
        /// </summary>
        public static void Passo(ref float y, ref float vy, float chao, float dt)
        {
            // apoiado (vy = 0) descendo rampa/degrau até DESCIDA_COLADA: acompanha o chão sem pulo (senão a pata fica uns mm no ar
            // a cada quadro de descida); mais que isso é queda de verdade e vai pela gravidade
            if (vy == 0f && y > chao && y - chao <= DESCIDA_COLADA) { y = chao; return; }
            if (y > chao + TOLERANCIA)
            {
                vy -= GRAVIDADE * dt;
                y += vy * dt;
                if (y <= chao) { y = chao; vy = 0f; }
            }
            else { y = chao; vy = 0f; }
        }

        static Mesh assada;

        /// <summary>
        /// 24/11/2026 (P09, 2ª volta — censo: empinadores e moradores com a sola do calçado 1,5 cm DENTRO do chão, sempre): a sola de cada
        /// osso de apoio (pé, dedos; patas) medida na MALHA vestida, uma vez: osso.y − vértice mais baixo entre os que ficam mais perto
        /// DESTE osso do que dos outros de <paramref name="ossos"/> (o outro pé não entra) e a até <paramref name="raio"/> m dele no plano.
        /// Devolve NaN no osso sem vértice. Custo: um BakeMesh por malha visível (chamar só na calibração, não por quadro).
        /// </summary>
        public static float[] SolaNaMalha(Transform[] ossos, Transform corpo, float raio)
        {
            var sola = new float[ossos.Length]; var minY = new float[ossos.Length];
            for (int i = 0; i < ossos.Length; i++) { sola[i] = float.NaN; minY[i] = float.MaxValue; }
            if (corpo == null) return sola;
            if (assada == null) assada = new Mesh();
            float r2 = raio * raio;
            foreach (var smr in corpo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr == null || smr.sharedMesh == null || !smr.enabled || !smr.gameObject.activeInHierarchy) continue;
                if (smr.forceRenderingOff || smr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                smr.BakeMesh(assada, true);
                var v = assada.vertices; var M = smr.transform.localToWorldMatrix;
                for (int k = 0; k < v.Length; k++)
                {
                    var w = M.MultiplyPoint3x4(v[k]);
                    int perto = -1; float d = float.MaxValue;
                    for (int i = 0; i < ossos.Length; i++)
                    {
                        if (ossos[i] == null) continue;
                        float d2 = (w - ossos[i].position).sqrMagnitude;
                        if (d2 < d) { d = d2; perto = i; }
                    }
                    if (perto < 0) continue;
                    var b = ossos[perto].position; float dx = w.x - b.x, dz = w.z - b.z;
                    if (dx * dx + dz * dz <= r2 && w.y <= b.y + 0.01f && w.y < minY[perto]) minY[perto] = w.y;
                }
            }
            for (int i = 0; i < ossos.Length; i++) if (ossos[i] != null && minY[i] < float.MaxValue) sola[i] = Mathf.Max(0f, ossos[i].position.y - minY[i]);
            return sola;
        }

        /// <summary>Normal limitada a <see cref="INCLINACAO_MAX"/>° da vertical.</summary>
        public static Vector3 Limitar(Vector3 normal)
        {
            if (Vector3.Angle(normal, Vector3.up) <= INCLINACAO_MAX) return normal;
            return Vector3.RotateTowards(Vector3.up, normal, INCLINACAO_MAX * Mathf.Deg2Rad, 0f);
        }
    }
}
