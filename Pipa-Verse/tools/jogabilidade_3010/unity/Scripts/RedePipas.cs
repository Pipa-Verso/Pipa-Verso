using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 30/10/2026 (Eduardo: "As pipas também devem colidir com os postes e não atravessá-los. Se a pipa ou a linha pegar no poste,
    /// elas ficam grudadas no poste e nos fios e o jogador perde a pipa. O mesmo vale para as pipas dos NPCs."):
    /// postes e fios da cidade como obstáculos da pipa e da linha, e as pipas que ficaram presas neles.
    ///
    /// O que é poste e fio na cena (lido do ReeloCity.unity em 30/10/2026):
    /// • Postes: filhos "Poste_*", "PosteEnergia_LN_*", "*_poste_*" de ReeloCityBairros e dos bairros (com MeshCollider) e
    ///   RedeEletrica/RE_Postes/Poste_RE_* (cápsula de 0,2 m). Pivô no pé; vira um eixo vertical do pé ao topo da malha.
    /// • Fios (sem colisor): Bairro_Vila/Vila_Fiacao/Fios_*, Bairro_LajeNova/Fios_LN_*, RedeEletrica/RE_Fiacao/* e RE_Ramais/*. Cada vão
    ///   é uma malha: vira uma linha de 8 trechos pelo meio do feixe de cabos com o raio do feixe (como o EspacoPipas faz); malha não
    ///   legível vira um trecho reto pela caixa (a diagonal que tem poste nas duas pontas).
    /// Tudo numa grade de CELULA m com a altura máxima de cada célula: trecho de linha acima dela nem testa. A leitura é feita aos
    /// poucos (FONTES_POR_PASSO objetos por passo fixo) na primeira vez.
    ///
    /// Testes (um passo fixo, depois de todas as pipas andarem): a pipa (o caminho do último teste até agora, raio RAIO_PIPA) e a linha
    /// (8 trechos, folga FOLGA_LINHA) contra postes e fios. A pipa do jogador é testada todo passo; as dos NPCs 1 vez a cada
    /// CADENCIA_NPC passos (o caminho da pipa é contínuo, nada passa entre dois testes). Bater no poste pela física da pipa
    /// (<see cref="Pipa"/>.Colidir) também prende (<see cref="EhPoste"/>).
    /// Presa: <see cref="Pipa.PrenderNaRede"/> + uma cópia pendurada aqui, com a linha enrolada no ponto do contato e o resto caído;
    /// no máximo MAX_PENDURADAS no mundo (a mais antiga some). Classe estática (não é MonoBehaviour).
    /// </summary>
    public static class RedePipas
    {
        /// <summary>Pipas penduradas no mundo ao mesmo tempo (a mais antiga some quando chega outra).</summary>
        public const int MAX_PENDURADAS = 20;
        const float CELULA = 16f;
        /// <summary>Raio (m) do poste para a linha e a pipa.</summary>
        const float RAIO_POSTE = 0.22f;
        /// <summary>Raio do feixe de cabos (m): mínimo (ramal, um cabo só) e máximo (MT + BT + telecom no mesmo vão).</summary>
        const float RAIO_FIO_MIN = 0.08f, RAIO_FIO_MAX = 1.2f;
        /// <summary>Folga (m) da linha da pipa e raio (m) da pipa (1,3 m de altura) no teste contra poste/fio.</summary>
        const float FOLGA_LINHA = 0.03f, RAIO_PIPA = 0.5f;
        /// <summary>Logo depois de soltar (s) a linha ainda não prende (a pipa sai da mão).</summary>
        const float CARENCIA = 0.6f;
        /// <summary>Pipa de NPC testada 1 vez a cada N passos fixos.</summary>
        const int CADENCIA_NPC = 3;
        /// <summary>Objetos (postes/vãos) lidos por passo fixo na primeira vez.</summary>
        const int FONTES_POR_PASSO = 40;
        /// <summary>Corda (m) da pipa pendurada até o nó: presa pela linha no fio, ou batendo direto no poste/fio.</summary>
        const float CORDA_LINHA = 1.8f, CORDA_PIPA = 0.7f;
        /// <summary>Arrasto do vento na pipa pendurada (1/s) e distância (m) além da qual a pendurada parada não é mais calculada.</summary>
        const float ARRASTO_PENDURADA = 0.8f, LONGE = 220f;
        /// <summary>Do centro da pipa até a ponta de baixo (0,45 × 1,3 m da pipa), de onde sai a rabiola.</summary>
        const float CENTRO_ATE_CAUDA = 0.585f;

        // pastas da cena (a partir de ReeloCityBairros) com postes e com fios
        static readonly string[] PAIS_POSTES = { "", "Bairro_Arena/Mobiliario", "Bairro_Centro", "Bairro_Praca", "Bairro_Praca/Praca_redonda",
            "Bairro_Vila/Vila_Rua", "Bairro_Vila/Oficina_Quintal_G125", "Bairro_LajeNova", "Bairro_Parque", "RedeEletrica/RE_Postes" };
        static readonly string[] PAIS_FIOS = { "Bairro_Vila/Vila_Fiacao", "Bairro_LajeNova", "RedeEletrica/RE_Fiacao", "RedeEletrica/RE_Ramais" };
        static readonly string[] PREFIXO_FIOS = { "Fios_", "Fios_LN_", "", "" };

        struct Item { public Vector3 a, b; public float raio; public bool poste; }
        struct Fonte { public Transform t; public bool poste; }

        static Item[] itens = new Item[0];
        static int nItens;
        static readonly List<Fonte> fontes = new List<Fonte>();
        static readonly List<Vector2> postesXZ = new List<Vector2>();
        static int lido, etapa, passo;
        static GameObject raizCidade;
        static float tentarDeNovo;
        static int[] celIni, celQtd, celLista;
        static float[] celTopo;
        static int nx, nz;
        static float gx0, gz0, celula = CELULA, topoGeral = float.NegativeInfinity;
        static readonly Vector3[] pts = new Vector3[9];
        // leitura das malhas dos fios
        const int FATIAS = 8;
        static readonly List<Vector3> verts = new List<Vector3>(), vertsMalha = new List<Vector3>();
        static readonly Vector3[] soma = new Vector3[FATIAS], meio = new Vector3[FATIAS];
        static readonly int[] cont = new int[FATIAS], fatiaMeio = new int[FATIAS];
        /// <summary>Vértices lidos por malha de fio (amostra).</summary>
        const int VERTS_POR_MALHA = 400;

        /// <summary>Leitura dos postes/fios terminada.</summary>
        public static bool Pronta => etapa == 2;
        /// <summary>Postes e trechos de fio lidos (medição/testes).</summary>
        public static int Postes { get; private set; }
        public static int TrechosFio { get; private set; }
        /// <summary>Pipas presas desde o começo (do jogador e dos NPCs) e o que pegou na última ("linha × fio", "pipa × poste"…).</summary>
        public static int PresasJogador, PresasNpc;
        public static string UltimoMotivo = "";

        // ------------------------------------------------------------------ o que é poste (colisor batido pela pipa)
        static readonly Dictionary<int, bool> ehPoste = new Dictionary<int, bool>();

        /// <summary>O colisor é de poste (ou torre da linha de transmissão)? Pelo nome dele e de até 3 pais; guardado por colisor.</summary>
        public static bool EhPoste(Collider c)
        {
            if (c == null) return false;
            int id = c.GetInstanceID();
            if (ehPoste.TryGetValue(id, out bool sim)) return sim;
            var t = c.transform;
            for (int i = 0; i < 4 && t != null && !sim; i++, t = t.parent) sim = NomeDeRede(t.name);
            ehPoste[id] = sim;
            return sim;
        }

        static bool NomeDePoste(string n) =>
            (n.StartsWith("Poste", System.StringComparison.Ordinal) && !n.StartsWith("Poster", System.StringComparison.Ordinal)
             && !n.StartsWith("Postes", System.StringComparison.Ordinal))
            || n.IndexOf("_poste_", System.StringComparison.OrdinalIgnoreCase) >= 0;

        static bool NomeDeRede(string n) =>
            (n.StartsWith("Poste", System.StringComparison.Ordinal) && !n.StartsWith("Poster", System.StringComparison.Ordinal))
            || n.IndexOf("_poste_", System.StringComparison.OrdinalIgnoreCase) >= 0
            || n == "RE_Postes" || n == "RE_Linha_Transmissao";

        // ------------------------------------------------------------------ passo fixo
        /// <summary>Um passo fixo: chamar uma vez por passo, depois de todas as pipas andarem (Jogo.PassoFixo).</summary>
        public static void Passo(float dt)
        {
            if (!Preparar()) return;
            if (nItens == 0) return;
            passo++;
            var todas = Pipa.Todas;
            for (int i = 0; i < todas.Count; i++)
            {
                var k = todas[i];
                if (k.Destruida) continue;
                bool ativa = k.Active;
                bool solta = k.state == EstadoPipa.Cortada && !k.Embolada;   // cortada indo com o vento também prende no fio
                if (!ativa && !solta) { k.temPosRede = false; continue; }
                if (!k.ehDoJogador && (passo + k.Id) % CADENCIA_NPC != 0) continue;
                var de = k.temPosRede ? k.posRede : k.position;
                if ((k.position - de).sqrMagnitude > 900f) de = k.position;   // pulou mais de 30 m: teleporte, não movimento
                k.posRede = k.position; k.temPosRede = true;
                // a pipa (o caminho desde o último teste)
                if (Testar(de, k.position, RAIO_PIPA, out int qual, out var ponto))
                {
                    Prender(k, qual, ponto, false, k.Ancora - ponto, "pipa × ");
                    continue;
                }
                if (!ativa || Time.time - k.LancadaEm < CARENCIA) continue;
                // a linha (da mão até a pipa)
                int n = k.PontosLinhaAgora(pts);
                for (int s = 0; s + 1 < n; s++)
                {
                    if (!Testar(pts[s], pts[s + 1], FOLGA_LINHA, out qual, out ponto)) continue;
                    Prender(k, qual, ponto, true, pts[0] - ponto, "linha × ");
                    break;
                }
            }
        }

        static void Prender(Pipa k, int qual, Vector3 ponto, bool pelaLinha, Vector3 paraMao, string oQue)
        {
            var it = itens[qual];
            var eixo = it.b - it.a;
            eixo = eixo.sqrMagnitude > 1e-6f ? eixo.normalized : Vector3.up;
            UltimoMotivo = oQue + (it.poste ? "poste" : "fio");
            k.PrenderNaRede(ponto, eixo, pelaLinha, paraMao);   // conta em PresasJogador/PresasNpc
        }

        /// <summary>O segmento p–q (engrossado de <paramref name="folga"/>) pega em algum poste/fio? O primeiro contato a partir de p.</summary>
        static bool Testar(Vector3 p, Vector3 q, float folga, out int qual, out Vector3 ponto)
        {
            qual = -1; ponto = default;
            float yMin = Mathf.Min(p.y, q.y) - folga;
            if (yMin > topoGeral) return false;
            float m = folga + RAIO_FIO_MAX;
            float xa = Mathf.Min(p.x, q.x) - m, xb = Mathf.Max(p.x, q.x) + m, za = Mathf.Min(p.z, q.z) - m, zb = Mathf.Max(p.z, q.z) + m;
            if (xb < gx0 || za > gz0 + nz * celula || zb < gz0 || xa > gx0 + nx * celula) return false;
            int x0 = Cel(xa - gx0, nx), x1 = Cel(xb - gx0, nx), z0 = Cel(za - gz0, nz), z1 = Cel(zb - gz0, nz);
            float melhor = float.MaxValue;
            Vector3 noEixo = default, naLinha = default;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int c = z * nx + x;
                    if (celQtd[c] == 0 || celTopo[c] < yMin) continue;
                    for (int k = celIni[c], fim = celIni[c] + celQtd[c]; k < fim; k++)
                    {
                        int idx = celLista[k];
                        var it = itens[idx];
                        if (Mathf.Max(it.a.y, it.b.y) + it.raio < yMin) continue;
                        float d = ColisaoLinhas.DistanciaSegmentos(p, q, it.a, it.b, out float s, out float t);
                        if (d >= it.raio + folga || s >= melhor) continue;
                        melhor = s; qual = idx;
                        naLinha = p + (q - p) * s;
                        noEixo = it.a + (it.b - it.a) * t;
                    }
                }
            if (qual < 0) return false;
            if (itens[qual].poste)
            {
                // no poste: o nó fica na superfície, do lado de onde a linha/pipa veio
                var fora = naLinha - noEixo; fora.y = 0f;
                ponto = noEixo + (fora.sqrMagnitude > 1e-6f ? fora.normalized : Vector3.forward) * itens[qual].raio;
            }
            else ponto = noEixo;
            return true;
        }

        static int Cel(float v, int n) => Mathf.Clamp(Mathf.FloorToInt(v / celula), 0, n - 1);

        // ------------------------------------------------------------------ leitura da cena (aos poucos, na primeira vez)
        static bool Preparar()
        {
            if (etapa == 2)
            {
                if (raizCidade != null) return true;
                // a cidade saiu (cena descarregada) ou ainda não existia: lê de novo (sem cidade, tenta a cada 5 s)
                if (nItens == 0 && Time.time < tentarDeNovo) return true;
                etapa = 0;
            }
            if (etapa == 0)
            {
                Listar();
                etapa = 1;
                if (raizCidade == null) tentarDeNovo = Time.time + 5f;
            }
            int feitos = 0;
            while (lido < fontes.Count && feitos < FONTES_POR_PASSO)
            {
                var f = fontes[lido++];
                feitos++;
                if (f.t == null) continue;
                if (f.poste) LerPoste(f.t); else LerFio(f.t);
            }
            if (lido < fontes.Count) return false;
            MontarGrade();
            fontes.Clear();
            etapa = 2;
            if (nItens > 0) Debug.Log($"[RedePipas] {Postes} postes e {TrechosFio} trechos de fio lidos (grade {nx}×{nz} de {celula:0} m, topo {topoGeral:0.0} m)");
            return true;
        }

        static void Listar()
        {
            fontes.Clear(); postesXZ.Clear(); lido = 0; nItens = 0; Postes = 0; TrechosFio = 0;
            nx = nz = 0; topoGeral = float.NegativeInfinity;
            raizCidade = GameObject.Find("ReeloCityBairros");
            if (raizCidade == null) return;
            var r = raizCidade.transform;
            foreach (var caminho in PAIS_POSTES)
            {
                var pai = caminho.Length == 0 ? r : r.Find(caminho);
                if (pai == null) continue;
                bool todos = caminho.EndsWith("RE_Postes", System.StringComparison.Ordinal);
                for (int i = 0; i < pai.childCount; i++)
                {
                    var c = pai.GetChild(i);
                    if (todos || NomeDePoste(c.name)) fontes.Add(new Fonte { t = c, poste = true });
                }
            }
            // os fios depois dos postes (a caixa de fio sem malha legível procura poste nas pontas)
            for (int k = 0; k < PAIS_FIOS.Length; k++)
            {
                var pai = r.Find(PAIS_FIOS[k]);
                if (pai == null) continue;
                string pre = PREFIXO_FIOS[k];
                for (int i = 0; i < pai.childCount; i++)
                {
                    var c = pai.GetChild(i);
                    if (pre.Length == 0 || c.name.StartsWith(pre, System.StringComparison.Ordinal)) fontes.Add(new Fonte { t = c, poste = false });
                }
            }
        }

        static void Adicionar(Item it)
        {
            if (nItens == itens.Length) System.Array.Resize(ref itens, Mathf.Max(256, itens.Length * 2));
            itens[nItens++] = it;
        }

        static bool Caixa(Transform t, out Bounds b)
        {
            b = default; bool tem = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer || r is ParticleSystemRenderer) continue;
                if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
            }
            return tem;
        }

        static void LerPoste(Transform t)
        {
            if (!Caixa(t, out var b)) return;
            if (b.size.y < 2f) return;   // baixo demais para ser poste
            var p = t.position;
            if (p.x < b.min.x - 0.5f || p.x > b.max.x + 0.5f || p.z < b.min.z - 0.5f || p.z > b.max.z + 0.5f) p = b.center;   // pivô fora do poste
            Adicionar(new Item { a = new Vector3(p.x, b.min.y, p.z), b = new Vector3(p.x, b.max.y, p.z), raio = RAIO_POSTE, poste = true });
            postesXZ.Add(new Vector2(p.x, p.z));
            Postes++;
        }

        static void LerFio(Transform t)
        {
            verts.Clear();
            bool legivel = true, tem = false;
            Bounds b = default;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var malha = mf.sharedMesh;
                if (malha == null) continue;
                var mr = mf.GetComponent<Renderer>();
                if (mr != null) { if (!tem) { b = mr.bounds; tem = true; } else b.Encapsulate(mr.bounds); }
                if (!malha.isReadable) { legivel = false; continue; }
                malha.GetVertices(vertsMalha);
                var M = mf.transform.localToWorldMatrix;
                int passoV = Mathf.Max(1, vertsMalha.Count / VERTS_POR_MALHA);   // amostra: o feixe é o mesmo com menos vértices
                for (int i = 0; i < vertsMalha.Count; i += passoV) verts.Add(M.MultiplyPoint3x4(vertsMalha[i]));
            }
            if (legivel && verts.Count >= 2) FioPorVertices();
            else if (tem) FioPorCaixa(b);
        }

        /// <summary>Linha pelo meio do feixe de cabos (8 fatias ao longo do vão) com o raio do feixe.</summary>
        static void FioPorVertices()
        {
            int nv = verts.Count;
            Vector3 dir = Vector3.right; float melhor = -1f, p0 = 0f, p1 = 0f;
            for (int k = 0; k < 16; k++)
            {
                float ang = k * Mathf.PI / 16f;
                var dd = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                float a = float.MaxValue, c = float.MinValue;
                for (int i = 0; i < nv; i++) { float q = Vector3.Dot(verts[i], dd); if (q < a) a = q; if (q > c) c = q; }
                if (c - a > melhor) { melhor = c - a; dir = dd; p0 = a; p1 = c; }
            }
            if (melhor < 0.5f) return;
            System.Array.Clear(soma, 0, FATIAS); System.Array.Clear(cont, 0, FATIAS);
            for (int i = 0; i < nv; i++)
            {
                int f = Mathf.Clamp((int)((Vector3.Dot(verts[i], dir) - p0) / (p1 - p0) * FATIAS), 0, FATIAS - 1);
                soma[f] += verts[i]; cont[f]++;
            }
            int nm = 0;
            for (int f = 0; f < FATIAS; f++) { fatiaMeio[f] = nm; if (cont[f] > 0) meio[nm++] = soma[f] / cont[f]; }
            if (nm < 2) return;
            // as pontas vão até o fim do vão (o meio da primeira/última fatia fica ~2 m para dentro)
            meio[0] += dir * (p0 - Vector3.Dot(meio[0], dir));
            meio[nm - 1] += dir * (p1 - Vector3.Dot(meio[nm - 1], dir));
            // raio do feixe: o vértice mais longe da linha do meio (só os 2 trechos vizinhos da fatia dele)
            float raio = 0f;
            for (int i = 0; i < nv; i++)
            {
                int f = Mathf.Clamp((int)((Vector3.Dot(verts[i], dir) - p0) / (p1 - p0) * FATIAS), 0, FATIAS - 1);
                int mi = Mathf.Clamp(fatiaMeio[f], 0, nm - 1);
                float dm = float.MaxValue;
                for (int s = Mathf.Max(0, mi - 1); s <= Mathf.Min(mi, nm - 2); s++)
                    dm = Mathf.Min(dm, ColisaoLinhas.DistanciaSegmentos(verts[i], verts[i], meio[s], meio[s + 1], out _, out _));
                if (dm < float.MaxValue && dm > raio) raio = dm;
            }
            raio = Mathf.Clamp(raio, RAIO_FIO_MIN, RAIO_FIO_MAX);
            for (int s = 0; s + 1 < nm; s++) { Adicionar(new Item { a = meio[s], b = meio[s + 1], raio = raio, poste = false }); TrechosFio++; }
        }

        /// <summary>Malha não legível: um trecho reto pela caixa do vão (a diagonal com poste perto das duas pontas).</summary>
        static void FioPorCaixa(Bounds b)
        {
            var e = b.extents; float y = b.center.y;
            if (Mathf.Max(e.x, e.z) < 0.25f) return;
            Vector3 a, c;
            if (e.x >= e.z * 3f) { a = new Vector3(b.min.x, y, b.center.z); c = new Vector3(b.max.x, y, b.center.z); }
            else if (e.z >= e.x * 3f) { a = new Vector3(b.center.x, y, b.min.z); c = new Vector3(b.center.x, y, b.max.z); }
            else
            {
                float d1 = PosteMaisPerto(b.min.x, b.min.z) + PosteMaisPerto(b.max.x, b.max.z);
                float d2 = PosteMaisPerto(b.min.x, b.max.z) + PosteMaisPerto(b.max.x, b.min.z);
                if (d1 <= d2) { a = new Vector3(b.min.x, y, b.min.z); c = new Vector3(b.max.x, y, b.max.z); }
                else { a = new Vector3(b.min.x, y, b.max.z); c = new Vector3(b.max.x, y, b.min.z); }
            }
            Adicionar(new Item { a = a, b = c, raio = Mathf.Clamp(e.y + 0.1f, RAIO_FIO_MIN, RAIO_FIO_MAX), poste = false });
            TrechosFio++;
        }

        static float PosteMaisPerto(float x, float z)
        {
            float m = float.MaxValue;
            for (int i = 0; i < postesXZ.Count; i++)
            {
                float dx = postesXZ[i].x - x, dz = postesXZ[i].y - z, d = dx * dx + dz * dz;
                if (d < m) m = d;
            }
            return m == float.MaxValue ? 1e6f : Mathf.Sqrt(m);
        }

        static void MontarGrade()
        {
            nx = nz = 0; topoGeral = float.NegativeInfinity;
            if (nItens == 0) return;
            float xa = float.MaxValue, xb = float.MinValue, za = float.MaxValue, zb = float.MinValue;
            for (int i = 0; i < nItens; i++)
            {
                var it = itens[i];
                xa = Mathf.Min(xa, Mathf.Min(it.a.x, it.b.x) - it.raio); xb = Mathf.Max(xb, Mathf.Max(it.a.x, it.b.x) + it.raio);
                za = Mathf.Min(za, Mathf.Min(it.a.z, it.b.z) - it.raio); zb = Mathf.Max(zb, Mathf.Max(it.a.z, it.b.z) + it.raio);
            }
            celula = CELULA;
            do
            {
                nx = Mathf.FloorToInt((xb - xa) / celula) + 1; nz = Mathf.FloorToInt((zb - za) / celula) + 1;
                if ((long)nx * nz <= 400000) break;
                celula *= 2f;
            } while (true);
            gx0 = xa; gz0 = za;
            int nc = nx * nz;
            celQtd = new int[nc]; celIni = new int[nc]; celTopo = new float[nc];
            for (int c = 0; c < nc; c++) celTopo[c] = float.NegativeInfinity;
            int total = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    int acc = 0;
                    for (int c = 0; c < nc; c++) { celIni[c] = acc; acc += celQtd[c]; celQtd[c] = 0; }
                    celLista = new int[total];
                }
                for (int i = 0; i < nItens; i++)
                {
                    var it = itens[i];
                    float topo = Mathf.Max(it.a.y, it.b.y) + it.raio;
                    int x0 = Cel(Mathf.Min(it.a.x, it.b.x) - it.raio - gx0, nx), x1 = Cel(Mathf.Max(it.a.x, it.b.x) + it.raio - gx0, nx);
                    int z0 = Cel(Mathf.Min(it.a.z, it.b.z) - it.raio - gz0, nz), z1 = Cel(Mathf.Max(it.a.z, it.b.z) + it.raio - gz0, nz);
                    for (int z = z0; z <= z1; z++)
                        for (int x = x0; x <= x1; x++)
                        {
                            int c = z * nx + x;
                            if (pass == 0) { celQtd[c]++; total++; if (topo > celTopo[c]) celTopo[c] = topo; }
                            else celLista[celIni[c] + celQtd[c]++] = i;
                        }
                    if (pass == 0 && topo > topoGeral) topoGeral = topo;
                }
            }
        }

        /// <summary>Testes: o poste (<paramref name="poste"/>) ou trecho de fio mais perto de <paramref name="de"/> (eixo a–b e raio).</summary>
        public static bool MaisPerto(Vector3 de, bool poste, out Vector3 a, out Vector3 b, out float raio)
        {
            a = b = default; raio = 0f;
            float m = float.MaxValue; int qual = -1;
            for (int i = 0; i < nItens; i++)
            {
                if (itens[i].poste != poste) continue;
                float d = ColisaoLinhas.DistanciaSegmentos(de, de, itens[i].a, itens[i].b, out _, out _);
                if (d < m) { m = d; qual = i; }
            }
            if (qual < 0) return false;
            a = itens[qual].a; b = itens[qual].b; raio = itens[qual].raio;
            return true;
        }

        // ------------------------------------------------------------------ pipas penduradas
        sealed class Pendurada
        {
            public GameObject raiz;
            public Transform corpo;
            public LineRenderer linha;
            public Material mat;
            public Rabiola rabiola;
            public Vento vento;
            public Vector3 no, eixo, p, v, paraMao;
            public float corda, cordaAlvo, t, fase;
        }
        static readonly List<Pendurada> penduradas = new List<Pendurada>();
        const int PONTOS_PENDURADA = 28;
        static readonly Vector3[] ptsPend = new Vector3[PONTOS_PENDURADA];
        static readonly HashSet<Material> apagar = new HashSet<Material>();

        /// <summary>Pipas penduradas no mundo agora.</summary>
        public static int Penduradas => penduradas.Count;
        /// <summary>Onde está a pendurada mais nova (testes).</summary>
        public static Vector3 UltimaPendurada => penduradas.Count > 0 ? penduradas[penduradas.Count - 1].p : Vector3.zero;

        /// <summary>
        /// Cópia da pipa <paramref name="k"/> (corpo <paramref name="corpoOriginal"/>, a rabiola de laços se ela tem) pendurada no nó
        /// <paramref name="no"/>: cai até a corda de pendurada (a linha vai enrolando) e fica balançando no vento; a linha fica enrolada no
        /// fio/poste e o resto, que arrebentou, caído para o lado da mão.
        /// </summary>
        public static void Pendurar(Pipa k, GameObject corpoOriginal, Vector3 no, Vector3 eixo, bool pelaLinha, Vector3 paraMao)
        {
            if (k == null || corpoOriginal == null) return;
            while (penduradas.Count >= MAX_PENDURADAS) Remover(0);
            var raiz = new GameObject("PipaPresaNaRede") { layer = Tri.CamadaPipa };
            var corpo = Object.Instantiate(corpoOriginal, raiz.transform, false);
            corpo.name = "Corpo";
            corpo.SetActive(true);
            var fis = PipasModelos.Fisica(corpo);
            if (fis != null) fis.vento = k.VentoPipa;   // a cauda do modelo balança no vento
            var lo = new GameObject("Linha") { layer = Tri.CamadaPipa };
            lo.transform.SetParent(raiz.transform, false);
            var lr = lo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = PONTOS_PENDURADA;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            Material mat = null;
            var orig = k.Linha;
            if (orig != null && orig.sharedMaterial != null)
            {
                mat = new Material(orig.sharedMaterial);   // cópia: a linha do dono pode mudar de cor depois
                lr.sharedMaterial = mat;
                lr.startColor = orig.startColor; lr.endColor = orig.endColor;
                lr.widthMultiplier = Mathf.Clamp(orig.widthMultiplier, 0.01f, 0.02f);
            }
            Rabiola rab = null;
            if (k.tail)
            {
                rab = new Rabiola(raiz.transform, k.VentoPipa);
                rab.Cores(k.CorRabiolaA, k.CorRabiolaB);
                rab.Reset(k.position);
            }
            var pm = paraMao; pm.y = 0f;
            pm = pm.sqrMagnitude > 1e-4f ? pm.normalized : Vector3.forward;
            var pd = new Pendurada
            {
                raiz = raiz, corpo = corpo.transform, linha = lr, mat = mat, rabiola = rab, vento = k.VentoPipa,
                no = no, eixo = eixo.sqrMagnitude > 1e-6f ? eixo.normalized : Vector3.up, p = k.position, v = k.velocity * 0.3f, paraMao = pm,
                corda = Mathf.Max(0.3f, Vector3.Distance(k.position, no)), cordaAlvo = pelaLinha ? CORDA_LINHA : CORDA_PIPA,
                fase = (k.Id * 0.61803f) % 1f * 6.28f,
            };
            penduradas.Add(pd);
            Atualizar(pd, 0f);
        }

        /// <summary>Por quadro (Jogo.Update): as penduradas caem até a corda e balançam; longe e paradas, não são calculadas.</summary>
        public static void AtualizarPenduradas(float dt)
        {
            if (penduradas.Count == 0) return;
            var cam = Camera.main;
            var olho = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = penduradas.Count - 1; i >= 0; i--)
            {
                var pd = penduradas[i];
                if (pd.raiz == null) { penduradas.RemoveAt(i); continue; }   // cena descarregada
                if (pd.t > 6f && cam != null && (pd.p - olho).sqrMagnitude > LONGE * LONGE) continue;
                Atualizar(pd, dt);
            }
        }

        static void Atualizar(Pendurada pd, float dt)
        {
            float h = Mathf.Min(dt, 1f / 30f);
            if (h > 0f)
            {
                var w = pd.vento != null ? pd.vento.Amostra(pd.p) : Vector3.zero;
                pd.v += (Vector3.down * 9.81f + (w - pd.v) * ARRASTO_PENDURADA) * h;
                pd.v *= 1f - 0.8f * h;
                pd.p += pd.v * h;
                pd.corda = Mathf.MoveTowards(pd.corda, pd.cordaAlvo, 8f * h);   // a linha vai enrolando no fio
                var r = pd.p - pd.no;
                float L = r.magnitude;
                if (L > pd.corda && L > 1e-5f)
                {
                    r /= L;
                    pd.p = pd.no + r * pd.corda;
                    float rad = Vector3.Dot(pd.v, r);
                    if (rad > 0f) pd.v -= r * rad;
                }
                pd.t += h;
            }
            // presa pelo cabresto: o bico fica para o lado do nó, a vela de frente para o vento, tremulando
            var paraNo = pd.no - pd.p;
            if (paraNo.sqrMagnitude < 1e-6f) paraNo = Vector3.up;
            paraNo.Normalize();
            var nose = paraNo;
            var wv = pd.vento != null ? pd.vento.Amostra(pd.p) : Vector3.forward;
            var face = wv - nose * Vector3.Dot(wv, nose);
            if (face.sqrMagnitude < 1e-4f) face = Vector3.Cross(nose, pd.eixo);
            if (face.sqrMagnitude < 1e-6f) face = Vector3.Cross(nose, Vector3.right);
            face.Normalize();
            var rot = Quaternion.AngleAxis(Mathf.Sin(pd.t * 1.7f + pd.fase) * 25f, nose) * Quaternion.LookRotation(face, nose);
            pd.corpo.SetPositionAndRotation(pd.p, rot);
            // linha: da pipa até o nó, enrolada no fio/poste, e o resto caído para o lado da mão
            int i = 0;
            for (; i < 10; i++)
            {
                float t = i / 9f;
                var q = Vector3.Lerp(pd.p, pd.no, t);
                q.y -= 0.05f * pd.corda * 4f * t * (1f - t);
                ptsPend[i] = q;
            }
            for (int j = 1; i < 20; i++, j++) ptsPend[i] = Pipa.Enrolada(pd.no, pd.eixo, j);
            var balanco = pd.eixo * (Mathf.Sin(pd.t * 1.3f + pd.fase) * 0.08f);
            for (int j = 1; i < PONTOS_PENDURADA; i++, j++)
            {
                float x = j * 0.4f;
                ptsPend[i] = pd.no + pd.paraMao * x + Vector3.down * (0.25f * x * x) + balanco * j;
            }
            pd.linha.SetPositions(ptsPend);
            if (pd.rabiola != null) pd.rabiola.Update(h > 0f ? h : 1f / 60f, pd.p - nose * CENTRO_ATE_CAUDA);
        }

        /// <summary>Tira a pendurada <paramref name="i"/> do mundo (com os materiais que só ela usava).</summary>
        static void Remover(int i)
        {
            var pd = penduradas[i];
            penduradas.RemoveAt(i);
            if (pd.mat != null) Object.Destroy(pd.mat);
            if (pd.raiz == null) return;
            var rab = pd.raiz.transform.Find("Rabiola");
            if (rab != null)
            {
                foreach (var r in rab.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterial;
                    if (m != null && apagar.Add(m)) Object.Destroy(m);   // laços e linha da rabiola: materiais criados por ela
                }
                apagar.Clear();
            }
            Object.Destroy(pd.raiz);
        }

        /// <summary>Tira as <paramref name="n"/> penduradas mais novas (testes: só as que o teste criou).</summary>
        public static void RemoverMaisNovas(int n)
        {
            for (int i = 0; i < n && penduradas.Count > 0; i++) Remover(penduradas.Count - 1);
        }
    }
}
