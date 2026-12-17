using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse
{
    /// <summary>
    /// Plantas repetidas da cidade (arbustos e vincas da praça e do parque, monsteras, estrelícias e palmeirinhas das frentes de
    /// pedra da Vila) desenhadas por instância (05/11/2026, agente II): cada planta é só uma matriz, em vez de um objeto com 5 a 8
    /// filhos e um LODGroup. Mesmas malhas, mesmos materiais e as MESMAS trocas de nível do LODGroup original: a altura relativa
    /// na tela é calculada como o Unity faz (tamanho do LODGroup × escala ÷ (2 × distância × tan(fov/2)) × lodBias) e escolhe o
    /// nível; abaixo do último nível a planta some, como antes. Sombra só onde o renderizador original tinha; na qualidade
    /// Baixa/Média a regra dos objetos pequenos (&lt; 1,5 m sem sombra, JogoDemo.SombrasPequenas) vale igual.
    /// Nenhuma dessas plantas tinha colisor (atravessáveis), então nada de física muda.
    /// Dados: <see cref="Dados"/>, gerado por tools/agentes_2026-11-05/II_objetos/II_aplicar.cs a partir dos objetos da cena.
    /// Vale também no modo de edição (fotos da cena).
    /// </summary>
    [ExecuteAlways]
    public class PlantasInstanciadas : MonoBehaviour
    {
        /// <summary>Um renderizador do nível: malha, materiais (um por submalha), se faz sombra e onde fica dentro da planta.</summary>
        [System.Serializable]
        public class Parte
        {
            public Mesh Malha;
            public Material[] Materiais;
            public bool Sombra = true;
            /// <summary>Matriz da parte relativa à raiz da planta (filho do LODGroup; quase sempre identidade).</summary>
            public Matrix4x4 Local = Matrix4x4.identity;
        }

        /// <summary>Um nível do LODGroup original: aparece enquanto a altura relativa na tela for ≥ <see cref="Altura"/>.</summary>
        [System.Serializable]
        public class Nivel
        {
            public float Altura;
            public Parte[] Partes;
        }

        /// <summary>Um tipo de planta (um prefab ou uma malha repetida), com os níveis e o tamanho do LODGroup original.</summary>
        [System.Serializable]
        public class Tipo
        {
            public string Nome;
            public Nivel[] Niveis;
            /// <summary>LODGroup.size da primeira planta do tipo (só informação; cada planta traz o seu nos Dados).</summary>
            public float Tamanho = 1f;
            /// <summary>LODGroup.localReferencePoint da primeira planta do tipo (só informação).</summary>
            public Vector3 Referencia;
        }

        public Tipo[] Tipos;
        /// <summary>
        /// Por tipo: int n e, por planta, a matriz 4x4 da raiz no mundo (16 floats, linha a linha), o tamanho do LODGroup dela
        /// (1 float), o ponto de referência local (3 floats) e a altura de troca de cada nível (1 float por nível do tipo) — cada
        /// planta solta tinha o seu LODGroup com números próprios, e eles são mantidos um a um.
        /// </summary>
        public TextAsset Dados;
        public float TamanhoCelula = 40f;
        /// <summary>
        /// 07/11/2026 (agente QQ, b10): as plantas descem com a célula de 50 m (cena PERTO, todos os níveis) e a cena MÉDIO leva uma
        /// cópia só com o último nível, para as que ainda aparecem além de 50 m. Na cópia do médio isto é o endereço da cena perto da
        /// mesma célula: com ela carregada, o médio não desenha (a do perto desenha, nada aparece dobrado). Vazio = desenha sempre.
        /// </summary>
        public string cenaPerto;

        /// <summary>Medição: plantas carregadas e desenhadas na última câmera.</summary>
        public int Carregadas { get; private set; }
        public static int UltDesenhadas;

        /// <summary>
        /// 12/11/2026 (agente o12h, aprovado pelo Eduardo: "plantas mais leves, vale para todos os PCs"): nenhum nível com mais
        /// triângulos do que isto é desenhado; a planta usa o primeiro nível do próprio LODGroup que cabe (arbustos e vincas:
        /// LOD0 de 101–126 mil e LOD1 de 48–82 mil saem, fica o LOD2 de 9,5–13,6 mil, que ainda é a planta modelada de perto;
        /// o LOD3 é cartão de 8 tri e continua só de longe). A distância em que a planta some não muda. Tipos em que nenhum
        /// nível cabe ficam como estavam. No código (não nos dados) para valer em todos os PCs e nas cenas do streaming.
        /// </summary>
        public const int LimiteTriPorPlanta = 15000;
        /// <summary>Só para medir antes × depois no Play (tools/ue/rs/o12h_medir.cs): true = todos os níveis originais, como antes (sem o
        /// limite de triângulos e sem o low poly de Resources/PlantasLowPoly). No jogo fica false.</summary>
        public static bool ModoAntigo;
        /// <summary>Medição: triângulos das plantas no último quadro da câmera do jogo (passe principal e sombra), somando todas as cópias.</summary>
        public static long UltTriangulos, UltTriangulosSombra;
        /// <summary>Medição: plantas desenhadas no último quadro da câmera do jogo, somando todas as cópias.</summary>
        public static int UltDesenhadasJogo;
        static int quadroMedido = -1;
        int[] nivelMinimo;   // por tipo: primeiro nível com até LimiteTriPorPlanta triângulos
        long[][] triNivel;   // por tipo e nível: triângulos da planta inteira (todas as partes)
        long[][][] triParte; // por tipo, nível e parte: triângulos (medição)
        // 13/11/2026 (o12h, low poly aprovado pelo Eduardo): por tipo, a planta low poly que troca todos os níveis menos o último
        Parte[] lowParte; long[] lowTri; float[] lowDiag; List<Matrix4x4>[][] lowBalde;

        struct Inst { public Matrix4x4 m; public Vector3 refp; public float tam, esc; public int alt; }
        class Celula { public Bounds Limites; public List<Inst>[] PorTipo; }

        List<Celula> celulas;
        float[] alturas;   // alturas de troca de todas as plantas (Inst.alt = início)
        readonly Plane[] planos = new Plane[6];
        // listas por (tipo, nível, parte, sombra), reaproveitadas a cada câmera
        List<Matrix4x4>[][][][] baldes;
        float[][][] diagParte;   // diagonal do AABB local de cada parte (regra das sombras pequenas)
        readonly Matrix4x4[] lote = new Matrix4x4[1023];

        void OnEnable() { Carregar(); SemCopiaCpu(); RenderPipelineManager.beginCameraRendering += Desenhar; }

        /// <summary>
        /// 07/11/2026 (agente QQ, b10): as malhas das plantas vêm de .glb (o glTFast deixa toda malha legível: as Vincas tinham 5 MB de
        /// cópia na CPU cada). Aqui só se desenha por instância, ninguém lê vértice: no player a cópia da CPU sai (fica só na placa).
        /// </summary>
        void SemCopiaCpu()
        {
#if !UNITY_EDITOR
            if (Tipos == null) return;
            foreach (var tp in Tipos)
                if (tp?.Niveis != null)
                    foreach (var nv in tp.Niveis)
                        if (nv?.Partes != null)
                            foreach (var pt in nv.Partes)
                                if (pt?.Malha != null && pt.Malha.isReadable) pt.Malha.UploadMeshData(true);
            if (lowParte != null)
                foreach (var lp in lowParte)
                    if (lp?.Malha != null && lp.Malha.isReadable) lp.Malha.UploadMeshData(true);
#endif
        }
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Desenhar;

        /// <summary>Lê as matrizes e separa por célula; prepara as listas de desenho.</summary>
        public void Carregar()
        {
            celulas = new List<Celula>(); Carregadas = 0;
            if (Dados == null || Tipos == null || Tipos.Length == 0) return;
            int T = Tipos.Length;
            baldes = new List<Matrix4x4>[T][][][]; diagParte = new float[T][][];
            var limLocal = new Bounds[T];
            for (int t = 0; t < T; t++)
            {
                var tp = Tipos[t]; int nN = tp.Niveis?.Length ?? 0;
                baldes[t] = new List<Matrix4x4>[nN][][]; diagParte[t] = new float[nN][];
                bool tem = false;
                for (int l = 0; l < nN; l++)
                {
                    var ps = tp.Niveis[l].Partes ?? new Parte[0];
                    baldes[t][l] = new List<Matrix4x4>[ps.Length][]; diagParte[t][l] = new float[ps.Length];
                    for (int p = 0; p < ps.Length; p++)
                    {
                        baldes[t][l][p] = new[] { new List<Matrix4x4>(256), new List<Matrix4x4>(256) };
                        if (ps[p].Malha == null) continue;
                        var b = Transformar(ps[p].Local, ps[p].Malha.bounds);
                        diagParte[t][l][p] = b.size.magnitude;
                        if (!tem) { limLocal[t] = b; tem = true; } else limLocal[t].Encapsulate(b);
                    }
                }
                if (!tem) limLocal[t] = new Bounds(Vector3.zero, Vector3.one);
            }
            var mapa = new Dictionary<Vector2Int, Celula>();
            var by = Dados.bytes; int q = 0; var alt = new List<float>();
            for (int t = 0; t < T && q < by.Length; t++)
            {
                int n = System.BitConverter.ToInt32(by, q); q += 4;
                for (int i = 0; i < n; i++)
                {
                    var m = new Matrix4x4();
                    for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(by, q); q += 4; }
                    float tam = System.BitConverter.ToSingle(by, q); q += 4;
                    var rf = new Vector3(System.BitConverter.ToSingle(by, q), System.BitConverter.ToSingle(by, q + 4), System.BitConverter.ToSingle(by, q + 8)); q += 12;
                    int a0 = alt.Count, nN = Tipos[t].Niveis?.Length ?? 0;
                    for (int l = 0; l < nN; l++) { alt.Add(System.BitConverter.ToSingle(by, q)); q += 4; }
                    float esc = Mathf.Max(((Vector3)m.GetColumn(0)).magnitude, Mathf.Max(((Vector3)m.GetColumn(1)).magnitude, ((Vector3)m.GetColumn(2)).magnitude));
                    var inst = new Inst { m = m, refp = m.MultiplyPoint3x4(rf), tam = tam * esc, esc = esc, alt = a0 };
                    var pos = (Vector3)m.GetColumn(3);
                    var chave = new Vector2Int(Mathf.FloorToInt(pos.x / TamanhoCelula), Mathf.FloorToInt(pos.z / TamanhoCelula));
                    var bm = Transformar(m, limLocal[t]);
                    if (!mapa.TryGetValue(chave, out var c))
                    {
                        c = new Celula { PorTipo = new List<Inst>[T], Limites = bm };
                        for (int j = 0; j < T; j++) c.PorTipo[j] = new List<Inst>();
                        mapa[chave] = c;
                    }
                    c.PorTipo[t].Add(inst); c.Limites.Encapsulate(bm); Carregadas++;
                }
            }
            celulas.AddRange(mapa.Values);
            alturas = alt.ToArray();
            nivelMinimo = new int[T]; triNivel = new long[T][]; triParte = new long[T][][];
            for (int t = 0; t < T; t++)
            {
                int nN = Tipos[t].Niveis?.Length ?? 0; triNivel[t] = new long[nN];
                for (int l = 0; l < nN; l++)
                    foreach (var pt in Tipos[t].Niveis[l].Partes ?? new Parte[0])
                        if (pt?.Malha != null) for (int sm = 0; sm < pt.Malha.subMeshCount; sm++) triNivel[t][l] += (long)pt.Malha.GetIndexCount(sm) / 3;
                triParte[t] = new long[nN][];
                for (int l = 0; l < nN; l++)
                {
                    var ps = Tipos[t].Niveis[l].Partes ?? new Parte[0]; triParte[t][l] = new long[ps.Length];
                    for (int pp = 0; pp < ps.Length; pp++)
                        if (ps[pp]?.Malha != null) for (int sm = 0; sm < ps[pp].Malha.subMeshCount; sm++) triParte[t][l][pp] += (long)ps[pp].Malha.GetIndexCount(sm) / 3;
                }
                int min = 0; while (min < nN && triNivel[t][min] > LimiteTriPorPlanta) min++;
                nivelMinimo[t] = min < nN ? min : 0;
            }
            PrepararLowPoly();
        }

        /// <summary>
        /// Para cada tipo com low poly em Resources/PlantasLowPoly (mesmo nome) e com 2 níveis ou mais: a parte low poly, na mesma
        /// posição local da 1ª parte do nível 0, com a mesma regra de sombra dela.
        /// </summary>
        void PrepararLowPoly()
        {
            int T = Tipos.Length;
            lowParte = new Parte[T]; lowTri = new long[T]; lowDiag = new float[T]; lowBalde = new List<Matrix4x4>[T][];
            var lista = PlantasLowPolyLista.Atual; if (lista == null) return;
            for (int t = 0; t < T; t++)
            {
                var tp = Tipos[t]; int nN = tp.Niveis?.Length ?? 0;
                if (nN < 2) continue;   // cópia do "médio" (só o cartão): fica como está
                var it = lista.Achar(tp.Nome); if (it == null) continue;
                var p0 = tp.Niveis[0].Partes != null && tp.Niveis[0].Partes.Length > 0 ? tp.Niveis[0].Partes[0] : null;
                var lp = new Parte { Malha = it.Malha, Materiais = it.Materiais, Sombra = p0 == null || p0.Sombra, Local = p0 != null ? p0.Local : Matrix4x4.identity };
                lowParte[t] = lp;
                for (int sm = 0; sm < it.Malha.subMeshCount; sm++) lowTri[t] += (long)it.Malha.GetIndexCount(sm) / 3;
                lowDiag[t] = Transformar(lp.Local, it.Malha.bounds).size.magnitude;
                lowBalde[t] = new[] { new List<Matrix4x4>(256), new List<Matrix4x4>(256) };
            }
        }

        static Bounds Transformar(Matrix4x4 m, Bounds b)
        {
            var r = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            var e = b.extents;
            for (int k = 0; k < 8; k++)
                r.Encapsulate(m.MultiplyPoint3x4(b.center + new Vector3((k & 1) == 0 ? -e.x : e.x, (k & 2) == 0 ? -e.y : e.y, (k & 4) == 0 ? -e.z : e.z)));
            return r;
        }

        void Desenhar(ScriptableRenderContext ctx, Camera cam)
        {
            if (celulas == null || celulas.Count == 0 || baldes == null) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            if (!string.IsNullOrEmpty(cenaPerto) && PipaVerse.Mundo.StreamingSetores.SetorAtivo(cenaPerto)) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position;
            float bias = Mathf.Max(0.0001f, QualitySettings.lodBias);
            if (cam.cameraType == CameraType.Game) bias *= 1f - .2f * Mundo.CenarioAndroid.Gpu;
            // altura relativa = tam / (2 · d · tan(fov/2)) · bias  (ortográfica: tam / (2 · orthographicSize) · bias)
            float k = cam.orthographic ? bias / (2f * Mathf.Max(0.0001f, cam.orthographicSize)) : bias / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            bool pequenasSemSombra = PipaVerse.Mundo.StreamingSetores.Nivel <= 1;
            int T = Tipos.Length, desenhadas = 0; long tri = 0, triS = 0;
            bool leve = !ModoAntigo && nivelMinimo != null && nivelMinimo.Length == T;
            bool algum = false; var lim = new Bounds();
            foreach (var c in celulas)
            {
                if (!GeometryUtility.TestPlanesAABB(planos, c.Limites)) continue;
                if (!algum) { lim = c.Limites; algum = true; } else lim.Encapsulate(c.Limites);
                for (int t = 0; t < T; t++)
                {
                    var lista = c.PorTipo[t]; if (lista.Count == 0) continue;
                    var niveis = Tipos[t].Niveis; if (niveis == null || niveis.Length == 0) continue;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        var it = lista[i];
                        float h = cam.orthographic ? it.tam * k : it.tam * k / Mathf.Max(0.001f, Vector3.Distance(olho, it.refp));
                        int l = 0; while (l < niveis.Length && h < alturas[it.alt + l]) l++;
                        if (l >= niveis.Length) continue;   // menor que o último nível: some (como o LODGroup)
                        if (leve && lowParte != null && lowParte[t] != null && l < niveis.Length - 1)
                        {   // o12h 13/11: low poly no lugar de todos os níveis menos o cartão de longe
                            var lp = lowParte[t]; desenhadas++;
                            bool sb = lp.Sombra && !(pequenasSemSombra && lowDiag[t] * it.esc < 1.5f);
                            tri += lowTri[t]; if (sb) triS += lowTri[t];
                            lowBalde[t][sb ? 1 : 0].Add(lp.Local == Matrix4x4.identity ? it.m : it.m * lp.Local);
                            continue;
                        }
                        if (leve && l < nivelMinimo[t]) l = nivelMinimo[t];   // o12h: nível pesado demais -> o primeiro que cabe
                        var ps = niveis[l].Partes; desenhadas++;
                        for (int p = 0; p < ps.Length; p++)
                        {
                            bool sombra = ps[p].Sombra && !(pequenasSemSombra && diagParte[t][l][p] * it.esc < 1.5f);
                            long tp = triParte[t][l][p]; tri += tp; if (sombra) triS += tp;
                            baldes[t][l][p][sombra ? 1 : 0].Add(ps[p].Local == Matrix4x4.identity ? it.m : it.m * ps[p].Local);
                        }
                    }
                }
            }
            UltDesenhadas = desenhadas;
            if (cam.cameraType == CameraType.Game)
            {
                // várias cópias (uma por célula no streaming): soma as do mesmo quadro
                if (Time.frameCount != quadroMedido) { quadroMedido = Time.frameCount; UltTriangulos = 0; UltTriangulosSombra = 0; UltDesenhadasJogo = 0; }
                UltTriangulos += tri; UltTriangulosSombra += triS; UltDesenhadasJogo += desenhadas;
            }
            if (!algum) return;
            for (int t = 0; t < T; t++)
                for (int l = 0; l < baldes[t].Length; l++)
                    for (int p = 0; p < baldes[t][l].Length; p++)
                        for (int s = 0; s < 2; s++)
                        {
                            var b = baldes[t][l][p][s]; if (b.Count == 0) continue;
                            Enviar(cam, Tipos[t].Niveis[l].Partes[p], b, s == 1, lim);
                            b.Clear();
                        }
            if (lowBalde != null)
                for (int t = 0; t < T && t < lowBalde.Length; t++)
                    if (lowBalde[t] != null)
                        for (int s = 0; s < 2; s++)
                        {
                            var b = lowBalde[t][s]; if (b.Count == 0) continue;
                            Enviar(cam, lowParte[t], b, s == 1, lim);
                            b.Clear();
                        }
        }

        void Enviar(Camera cam, Parte pt, List<Matrix4x4> lista, bool sombra, Bounds lim)
        {
            var malha = pt.Malha; if (malha == null || pt.Materiais == null) return;
            for (int sm = 0; sm < malha.subMeshCount && sm < pt.Materiais.Length; sm++)
            {
                if (pt.Materiais[sm] == null) continue;
                var rp = new RenderParams(pt.Materiais[sm])
                {
                    camera = cam,
                    shadowCastingMode = ShadowCastingMode.Off,   // T04 (26/11): planta não projeta sombra
                    receiveShadows = true,
                    worldBounds = lim,
                    layer = gameObject.layer,
                };
                for (int ini = 0; ini < lista.Count; ini += lote.Length)
                {
                    int n = Mathf.Min(lote.Length, lista.Count - ini);
                    lista.CopyTo(ini, lote, 0, n);
                    Graphics.RenderMeshInstanced(rp, malha, sm, lote, n);
                }
            }
        }
    }
}
