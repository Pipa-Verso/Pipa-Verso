using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Contato de verdade na luta (09/10/2026, Eduardo: "os golpes nem sequer estão acertando os NPCs e os golpes deles nem sequer
    /// acertam o corpo do jogador… quero idêntico ao GTA"). Antes o acerto era só "tem alguém a 1,1 m na frente": o punho parava no
    /// ar ou atravessava. Agora, como no GTA:
    ///  • MIRA: socos no rosto, chutes/teep/joelhada no tronco, no corpo de verdade de quem apanha (ossos do avatar Genies);
    ///  • PASSO ATÉ O ALVO: quem bate vira para o alvo e o corpo avança (ou recua) durante a preparação do golpe até a ponta medida
    ///    no esqueleto (<see cref="PoseCalculadaGenies.PontaDoGolpe"/>) chegar à superfície do alvo no quadro do impacto; nunca
    ///    entra no corpo do outro (centros a pelo menos <see cref="DIST_MIN"/>);
    ///  • ACERTO SÓ COM CONTATO: a ponta (nós dos dedos, pé, joelho) precisa encostar na cabeça ou no tronco perto do impacto.
    /// </summary>
    public static class CorpoLuta
    {
        /// <summary>Distância mínima entre os centros dos dois corpos (m): ombro com ombro, nunca um dentro do outro.</summary>
        public const float DIST_MIN = 0.46f;
        /// <summary>Quanto o passo pode avançar/recuar para encaixar o golpe (m).</summary>
        public const float PASSO_MAX = 1.05f, RECUO_MAX = 0.30f;   // investida: de até ~1,7 m o golpe ainda chega (o GTA também avança)
        /// <summary>Quadros antes/depois do impacto em que o contato vale.</summary>
        public const float JANELA_ANTES = 2f, JANELA_DEPOIS = 4f;
        const float RAIO_PUNHO = 0.05f;

        public static Animator Anim(Jogador j) => j != null && j.personagem != null ? j.personagem.Animator : null;

        public static Animator Anim(Morador m)
        {
            if (m == null) return null;
            var av = m.GetComponent<Avatares.AvatarJogador>();
            return av != null && av.Pronto ? av.AnimatorVisivel : null;
        }

        /// <summary>19/11/2026 (T21): o corpo está deitado (pescoço a menos de 30 cm acima do quadril).</summary>
        public static bool Deitado(Animator a)
        {
            if (a == null) return false;
            var q = a.GetBoneTransform(HumanBodyBones.Hips); var n = a.GetBoneTransform(HumanBodyBones.Neck);
            return q != null && n != null && n.position.y - q.position.y < 0.3f;
        }

        /// <summary>
        /// 19/11/2026 (T21): costela de quem está deitado (40 % do quadril ao pescoço) e o LADO do tronco virado para quem chuta
        /// (perpendicular ao corpo, no plano) — quem chuta fica ao lado do tronco, não em cima das pernas.
        /// </summary>
        public static Vector3 CentroDeitado(Animator a, Vector3 deOnde, out Vector3 lado)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips).position; var n = a.GetBoneTransform(HumanBodyBones.Neck).position;
            var c = Vector3.Lerp(q, n, 0.4f);
            var eixo = n - q; eixo.y = 0f; eixo = eixo.sqrMagnitude > 1e-4f ? eixo.normalized : Vector3.forward;
            var perp = new Vector3(-eixo.z, 0f, eixo.x);
            var d = deOnde - c; d.y = 0f;
            lado = Vector3.Dot(perp, d) >= 0f ? perp : -perp;
            return c;
        }

        public static bool EhChute(string clipe) => clipe == "pose_kb_circular" || clipe == "pose_kb_teep" || clipe == "pose_kb_joelhada" || clipe == "pose_kb_chute_chao" || clipe == "pose_kb_pisao_chao";

        /// <summary>Tamanho do corpo (1 = adulto de quadril a 0,9 m).</summary>
        static float Tamanho(Animator a, Vector3 chao)
        {
            var q = a.GetBoneTransform(HumanBodyBones.Hips);
            return q != null ? Mathf.Clamp((q.position.y - chao.y) / 0.9f, 0.55f, 1.3f) : 1f;
        }

        /// <summary>
        /// Ponto do corpo de quem apanha onde o golpe deve chegar, na altura em que a ponta do golpe passa ('alturaPonta', mundo):
        /// socos no rosto quando a mão chega lá; se quem bate é mais baixo, no queixo/peito (como numa briga de verdade); chutes,
        /// teep e joelhada na barriga/costela na altura do pé/joelho.
        /// </summary>
        public static Vector3 Mira(Animator vitima, Vector3 chaoVitima, string clipe, Vector3 deOnde, float alturaPonta)
        {
            float s = Tamanho(vitima, chaoVitima);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            var dir = deOnde - (qua != null ? qua.position : chaoVitima); dir.y = 0f; dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward;
            if (!EhChute(clipe) && cab != null)
            {
                var rosto = cab.position + Vector3.up * (0.05f * s);
                if (alturaPonta > rosto.y - 0.16f * s) return rosto + dir * (0.09f * s);        // alcança o rosto
            }
            if (qua == null || pes == null) return chaoVitima + Vector3.up * 1.1f * s + dir * 0.15f * s;
            // 19/11/2026 (T21): DEITADO (pescoço quase na altura do quadril): a costela mais perto, na lateral do tronco virada para quem chuta
            if (pes.position.y - qua.position.y < 0.3f)
            {
                var c = CentroDeitado(vitima, deOnde, out var lado);
                // 22/11/2026 (T23): o PISÃO desce de cima: a ponta do pé (RightToeBase, o osso mais à frente) passa 4 cm do meio do tronco,
                // e a sola (que vai do calcanhar à ponta) fica em cima do peito, não na beirada; o chute de bico vai na lateral (costela)
                if (clipe == "pose_kb_pisao_chao") return c - lado * 0.04f;
                return c + lado * 0.11f;
            }
            float y = Mathf.Clamp(alturaPonta, qua.position.y + 0.08f * s, pes.position.y - 0.04f * s);
            var eixo = Vector3.Lerp(qua.position, pes.position, Mathf.InverseLerp(qua.position.y, pes.position.y, y)); eixo.y = y;
            return eixo + dir * (0.15f * s);                                                    // superfície do tronco na altura da ponta
        }

        /// <summary>
        /// Deslocamento horizontal (m) que o corpo de quem bate precisa fazer para a ponta do golpe (local, referencial da animação
        /// virado por 'rot' a partir de 'p0') chegar em 'mira'. Limitado ao passo possível e à distância mínima entre os corpos.
        /// </summary>
        public static Vector3 Passo(Vector3 p0, Quaternion rot, Vector3 pontaLocal, Vector3 mira, Vector3 centroAlvo)
        {
            var ponta = p0 + rot * pontaLocal;
            var d = mira - ponta; d.y = 0f;
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            float av = Vector3.Dot(d, frente);
            var lado = d - frente * av;
            av = Mathf.Clamp(av, -RECUO_MAX, PASSO_MAX);
            if (lado.magnitude > 0.25f) lado = lado.normalized * 0.25f;
            var passo = frente * av + lado;
            // nunca dentro do outro corpo
            var depois = p0 + passo - centroAlvo; depois.y = 0f;
            if (depois.magnitude < DIST_MIN)
            {
                var ate = p0 - centroAlvo; ate.y = 0f;
                var sentido = ate.sqrMagnitude > 1e-4f ? ate.normalized : -frente;
                passo = centroAlvo + sentido * DIST_MIN - p0; passo.y = 0f;
            }
            return passo;
        }

        /// <summary>
        /// 22/11/2026 (T23, LEI "objetos são sólidos": pé na MALHA do outro a ≤ 8 mm, nada entra): golpe no chão (chute de bico/pisão)
        /// em quem está deitado. Grade no mundo (células de 1 cm, 2,6 m em volta do quadril) com a FAIXA de altura ocupada pela
        /// superfície da malha visível do corpo deitado em cada coluna (de baixo e de cima: o pé pode passar por baixo da lateral
        /// arredondada do tronco sem que isso conte como "dentro"). O pé do golpe (malha do sapato nos quadros do contato,
        /// <paramref name="pePorQuadro"/>, referencial da animação) avança pela frente do jogador (passos de 2 cm e depois 2,5 mm) até o
        /// último passo em que nenhum vértice fica a menos de <paramref name="margem"/> da faixa do corpo. Devolve false se o pé não
        /// alcança o corpo. A grade fica guardada por morador enquanto ele continua parado na mesma pose deitada.
        /// </summary>
        public static bool PassoNoChao(Animator vitima, Vector3 p0, Quaternion rot, System.Collections.Generic.List<Vector3>[] pePorQuadro, float margem, out Vector3 passo, out float folga)
        {
            passo = Vector3.zero; folga = float.PositiveInfinity;
            if (vitima == null || pePorQuadro == null || !MapaDeitado(vitima)) return false;
            var frente = rot * Vector3.forward; frente.y = 0f; frente.Normalize();
            // pé já girado uma vez só (antes: rot * l a cada passo, em cada vértice — 100 ms por golpe no editor, r14)
            int n = 0; foreach (var l in pePorQuadro) if (l != null) n += l.Count;
            if (pe == null || pe.Length < n) pe = new Vector3[n];
            n = 0; foreach (var l in pePorQuadro) if (l != null) foreach (var v in l) pe[n++] = rot * v;
            var centro = CentroDeitado(vitima, p0, out _);
            bool Livre(float s) { var dc = p0 + frente * s - centro; dc.y = 0f; return dc.magnitude >= DIST_MIN; }   // raiz a ≥ 0,46 m do tronco
            float sOk = -RECUO_MAX; bool bateu = false;
            for (float s = -RECUO_MAX; s <= PASSO_MAX + 1e-4f; s += 0.02f)
            {
                if (Penetra(p0 + frente * s, n, margem, out _)) { bateu = true; break; }
                if (!Livre(s)) break;
                sOk = s;
            }
            if (bateu) for (float s = sOk + 0.0025f; s < sOk + 0.02f; s += 0.0025f) { if (Penetra(p0 + frente * s, n, margem, out _) || !Livre(s)) break; sOk = s; }
            passo = frente * sOk;
            Penetra(p0 + passo, n, margem, out folga);
            return bateu;
        }

        const float CELULA = 0.01f;        // 1 cm
        const int NG = 260;                // 2,6 m de lado
        static readonly float[] gBaixo = new float[NG * NG], gCima = new float[NG * NG];
        static Vector3 gOrigem; static Vector3[] pe;
        static Animator mapaDe; static Vector3 mapaQuadril; static Quaternion mapaRotQuadril;
        /// <summary>22/11/2026 (T23): quantas vezes a grade foi medida de novo (para a prova do custo).</summary>
        public static int MapasMedidos;

        static int Indice(float x, float z)
        {
            int ix = Mathf.FloorToInt((x - gOrigem.x) / CELULA), iz = Mathf.FloorToInt((z - gOrigem.z) / CELULA);
            return ix < 0 || ix >= NG || iz < 0 || iz >= NG ? -1 : ix * NG + iz;
        }

        /// <summary>Grade da faixa de altura da superfície da malha visível de 'vitima' (guardada enquanto a pose deitada não muda).</summary>
        static bool MapaDeitado(Animator vitima)
        {
            var q = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (q == null) return false;
            if (mapaDe == vitima && (q.position - mapaQuadril).sqrMagnitude < 1e-4f && Quaternion.Angle(q.rotation, mapaRotQuadril) < 1f) return true;
            mapaDe = vitima; mapaQuadril = q.position; mapaRotQuadril = q.rotation; MapasMedidos++;
            gOrigem = q.position - new Vector3(NG * CELULA * 0.5f, 0f, NG * CELULA * 0.5f);
            for (int i = 0; i < gCima.Length; i++) { gCima[i] = float.NegativeInfinity; gBaixo[i] = float.PositiveInfinity; }
            var mesh = new Mesh();
            foreach (var smr in vitima.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (!smr.enabled || smr.sharedMesh == null || !smr.gameObject.activeInHierarchy) continue;
                smr.BakeMesh(mesh, true); var m = smr.transform.localToWorldMatrix; var v = mesh.vertices;
                var w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
                // a SUPERFÍCIE (triângulos amostrados a cada ≤ 1 cm), não só os vértices (prova r9: o pisão entrava 15 mm só com vértices)
                var tr = mesh.triangles;
                for (int i = 0; i < tr.Length; i += 3)
                {
                    Vector3 a = w[tr[i]], b = w[tr[i + 1]], c = w[tr[i + 2]];
                    float lado = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - b).sqrMagnitude, (a - c).sqrMagnitude));
                    int n = lado <= CELULA * CELULA ? 1 : Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(lado) / CELULA), 1, 40);
                    for (int iu = 0; iu <= n; iu++) for (int iv = 0; iv <= n - iu; iv++)
                    {
                        float fu = (float)iu / n, fv = (float)iv / n;
                        float x = a.x + (b.x - a.x) * fu + (c.x - a.x) * fv, z = a.z + (b.z - a.z) * fu + (c.z - a.z) * fv;
                        int k = Indice(x, z); if (k < 0) continue;
                        float y = a.y + (b.y - a.y) * fu + (c.y - a.y) * fv;
                        if (y > gCima[k]) gCima[k] = y;
                        if (y < gBaixo[k]) gBaixo[k] = y;
                    }
                }
            }
            Object.Destroy(mesh);
            return true;
        }

        /// <summary>Algum vértice do pé, com a raiz em 'raiz', fica dentro (ou a menos de 'margem') da faixa ocupada pelo corpo na coluna
        /// dele? Célula vazia (buraco entre amostras) usa as 4 vizinhas. 'folga' = menor distância vertical do pé à faixa do corpo.</summary>
        static bool Penetra(Vector3 raiz, int n, float margem, out float folga)
        {
            folga = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
            {
                var w = raiz + pe[i];
                int k = Indice(w.x, w.z); if (k < 0) continue;
                float cima = gCima[k], baixo = gBaixo[k];
                if (cima == float.NegativeInfinity)
                {
                    for (int d = 0; d < 4; d++)
                    {
                        int kk = d == 0 ? k + NG : d == 1 ? k - NG : d == 2 ? k + 1 : k - 1;
                        if (kk < 0 || kk >= gCima.Length || gCima[kk] == float.NegativeInfinity) continue;
                        if (gCima[kk] > cima) cima = gCima[kk];
                        if (gBaixo[kk] < baixo) baixo = gBaixo[kk];
                    }
                    if (cima == float.NegativeInfinity) continue;
                }
                float d0 = w.y > cima ? w.y - cima : w.y < baixo ? baixo - w.y : -1f;   // < 0 = dentro da faixa
                if (d0 < margem) return true;
                if (d0 < folga) folga = d0;
            }
            return false;
        }

        /// <summary>A ponta do golpe encosta no corpo de quem apanha (cabeça ou tronco)? Devolve o ponto de contato e a região.</summary>
        public static bool Contato(Vector3 ponta, Animator vitima, Vector3 chaoVitima, out Vector3 ponto, out string regiao)
        {
            ponto = ponta; regiao = null;
            if (vitima == null) return false;
            float s = Tamanho(vitima, chaoVitima);
            // 22/11/2026 (T23): DEITADO o quadril fica a ~0,1 m do chão e o Tamanho caía para 0,55 (raio do tronco de 9 cm) — o tamanho
            // do corpo deitado vem do comprimento quadril→pescoço (adulto ~0,5 m)
            if (Deitado(vitima)) s = Mathf.Clamp(Vector3.Distance(vitima.GetBoneTransform(HumanBodyBones.Hips).position, vitima.GetBoneTransform(HumanBodyBones.Neck).position) / 0.5f, 0.55f, 1.3f);
            var cab = vitima.GetBoneTransform(HumanBodyBones.Head);
            var pes = vitima.GetBoneTransform(HumanBodyBones.Neck);
            var qua = vitima.GetBoneTransform(HumanBodyBones.Hips);
            if (cab != null)
            {
                var c = cab.position + Vector3.up * (0.07f * s);
                if ((ponta - c).magnitude < 0.12f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.11f * s; regiao = "cabeca"; return true; }
            }
            if (qua != null && pes != null)
            {
                var a = qua.position + Vector3.up * (0.08f * s); var b = pes.position - Vector3.up * (0.04f * s);
                var ab = b - a; float u = Mathf.Clamp01(Vector3.Dot(ponta - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                var c = a + ab * u;
                if ((ponta - c).magnitude < 0.17f * s + RAIO_PUNHO) { ponto = c + (ponta - c).normalized * 0.15f * s; regiao = u > 0.55f ? "peito" : "barriga"; return true; }
            }
            return false;
        }
    }
}
