using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// Avatar montado pelo catálogo próprio (13/10/2026, substitui o ManagedAvatar do Genies). Guarda a ficha (peças, cores,
    /// tipo de corpo, traços) e remonta as peças no MESMO esqueleto quando algo muda — o Animator e as animações do jogo
    /// continuam presos aos mesmos ossos. Tudo local: nada de SDK nem internet.
    /// </summary>
    public class AvatarMontado : MonoBehaviour
    {
        public readonly List<string> pecas = new List<string>();
        /// <summary>Usa a qualidade baixa (moradores/motoristas, como no Genies); o jogador usa a alta.</summary>
        public bool baixo;
        /// <summary>Catálogo das peças (alta ou baixa). Corpo, traços e paletas vêm sempre do catálogo principal.</summary>
        CatalogoAvatar CatPecas => baixo && CatalogoAvatar.Baixo != null ? CatalogoAvatar.Baixo : CatalogoAvatar.Instancia;
        /// <summary>Catálogo das peças deste avatar (alta ou baixa) — o esqueleto da forma do corpo vem dele.</summary>
        public CatalogoAvatar CatalogoPecas => CatPecas;
        /// <summary>Forma física do gênero (29/10/2026, menino/menina aprovados pelo Eduardo, ver <see cref="FormaCorpo"/>).</summary>
        public FormaCorpo.Tipo Forma => FormaCorpo.De(this);
        public string genero = "Female";
        /// <summary>Skinny/Medium/Heavy; vazio = corpo padrão do Genies (as fichas salvas nunca guardaram o tamanho).</summary>
        public string tamanho = "";
        public readonly Dictionary<string, float> atributos = new Dictionary<string, float>();
        public readonly Dictionary<string, Color> cores = new Dictionary<string, Color>();
        /// <summary>Rosto próprio (16/10/2026, personagens da história, aprovado pelo Eduardo): traços do rosto ×realce,
        /// inclinação do olho (graus) e cara de repouso lida pela <see cref="Avatares.ExpressaoFacial"/>.</summary>
        public float realceRosto = 1f, olhoInclina;
        public readonly Dictionary<string, float> jeito = new Dictionary<string, float>();
        static readonly string[] OssosRosto = { "BrowBind", "EyeSocketBind", "JawBind", "MouthBind", "MouthInnerBind", "NoseBind" };
        // rotação de repouso e eixo de inclinação (no espaço do pai) das órbitas dos olhos
        readonly Dictionary<Transform, (Quaternion r, Vector3 eixo)> orbitas = new Dictionary<Transform, (Quaternion, Vector3)>();
        /// <summary>Papel de cada renderer: pele, olhoE, olhoD, boca, cabelo, barba, sobrancelha, cilios, roupa.</summary>
        public readonly Dictionary<Renderer, string> papeis = new Dictionary<Renderer, string>();
        /// <summary>03/11/2026: peça do catálogo de cada renderer desta montagem (conferência cabelo x chapéu).</summary>
        public readonly Dictionary<Renderer, PecaAvatar> pecaDe = new Dictionary<Renderer, PecaAvatar>();

        /// <summary>Corpo masculino (peça de forma masculina na ficha).</summary>
        public bool Masculino => pecas.Contains(MontadorAvatar.IdMasculino);

        readonly Dictionary<Transform, (Vector3 p, Vector3 s)> repouso = new Dictionary<Transform, (Vector3, Vector3)>();
        readonly Dictionary<string, Transform> ossos = new Dictionary<string, Transform>();
        readonly List<GameObject> criados = new List<GameObject>();   // renderers e ossos extras desta montagem
        Transform modelo;

        /// <summary>Cabelo que o Genies põe no lugar quando o chapéu pede (hair-0026-buzz).</summary>
        public const string IdCabeloBuzz = "WardrobeGear/recAYdVfFO04gdDyR";
        /// <summary>Blendshape que achata o cabelo debaixo do chapéu (medido no Genies, catalogo_chapeus.cs).</summary>
        public const string ChaveCabeloSobChapeu = "hair_geo_blendShape";

        // malhas do corpo base com triângulos retirados, reaproveitadas entre avatares com as mesmas roupas
        static readonly Dictionary<string, Mesh> recortadas = new Dictionary<string, Mesh>();

        /// <summary>04/11/2026 (agente F, memória): ao sair da cidade as malhas recortadas (cópias) são destruídas e os caches zerados.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => PipaVerse.CargaCidade.AoSair("AvatarMontado", SoltarCaches);

        /// <summary>Destrói as cópias recortadas e zera os caches estáticos (a cidade saiu: nenhum avatar vivo).</summary>
        public static void SoltarCaches()
        {
            // 11/12/2026 (item 2): a recortada que o avatar do jogador (vivo no quarto) ainda veste fica — destruída, o corpo sumia
            var vivas = Application.isPlaying ? EmUsoVivo.Malhas() : new HashSet<Mesh>();
            var ficam = recortadas.Where(kv => kv.Value != null && vivas.Contains(kv.Value)).ToList();
            if (Application.isPlaying) foreach (var m in recortadas.Values) if (m != null && !vivas.Contains(m)) Destroy(m);
            recortadas.Clear();
            foreach (var kv in ficam) recortadas[kv.Key] = kv.Value;
            mascarasLoja.Clear();
            mascarasCima.Clear();
            centrosCranio.Clear();
            CabeloSobChapeu.Soltar();
        }

        /// <summary>Guarda a pose de repouso do esqueleto padrão (chamado uma vez, logo depois de instanciar).</summary>
        public void Iniciar()
        {
            ossos.Clear(); repouso.Clear();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (!ossos.ContainsKey(t.name)) ossos[t.name] = t;
                repouso[t] = (t.localPosition, t.localScale);
            }
            orbitas.Clear();
            if (ossos.TryGetValue("Head", out var cab))
                foreach (var nome in new[] { "LeftEyeSocketBind", "RightEyeSocketBind" })
                    if (ossos.TryGetValue(nome, out var t) && t.parent)
                    {
                        var fora = Vector3.Project(t.position - cab.position, transform.right).normalized;
                        orbitas[t] = (t.localRotation, Quaternion.Inverse(t.parent.rotation) * Vector3.Cross(fora, transform.up));
                    }
            modelo = transform.Find("Model");
            if (modelo == null) { modelo = new GameObject("Model").transform; modelo.SetParent(transform, false); }
        }

        /// <summary>Ficha atual no formato das fichas Genies (para salvar o jogador).</summary>
        public string Ficha() => MontadorAvatar.Escrever(pecas, cores, atributos, genero, tamanho, realceRosto, olhoInclina, jeito);

        /// <summary>A peça está vestida.</summary>
        public bool Vestida(string id) => pecas.Contains(id) || pecas.Any(p => p.EndsWith("/" + id));

        /// <summary>Veste uma peça do catálogo (tira a da mesma categoria; cabelo/barba: uma de cada).</summary>
        public bool Vestir(string id)
        {
            var cat = CatalogoAvatar.Instancia; var e = cat.Entrada(id);
            if (e == null) return false;
            pecas.RemoveAll(p =>
            {
                var o = cat.Entrada(p);
                // 20/10/2026: roupa sai pela VAGA, não só pela categoria (camisa x moletom x jaqueta ocupam o tronco; calça x
                // bermuda x saia as pernas; vestido os dois) — antes um moletom entrava por cima da camisa
                return o != null && o.tipo == e.tipo && o.tipo != TipoPeca.Base && (o.tipo != TipoPeca.Roupa || Conflitam(o.categoria, e.categoria));
            });
            pecas.Add(e.id);
            Remontar();
            return true;
        }

        /// <summary>
        /// Vaga do corpo de uma categoria de roupa (20/10/2026): "cima", "baixo", "inteira" (vestido) ou a própria categoria.
        /// 31/10/2026 (roupas das meninas): Luvas (luvas e munhequeiras), Meias (meião e polainas) e Cinto têm vaga própria —
        /// convivem com camiseta, calça/saia, vestido e calçado; só tiram outra peça da mesma vaga.
        /// </summary>
        public static string Vaga(string categoria) =>
            categoria is "Shirt" or "Hoodie" or "Jacket" ? "cima" :
            categoria is "Pants" or "Shorts" or "Skirt" ? "baixo" :
            categoria == "Dress" ? "inteira" :
            categoria == "Luvas" ? "maos" :
            categoria == "Meias" ? "meias" :
            categoria == "Cinto" ? "cinto" : categoria ?? "";

        /// <summary>Duas categorias de roupa disputam o mesmo lugar do corpo (o vestido disputa com cima e com baixo).</summary>
        public static bool Conflitam(string a, string b)
        {
            string va = Vaga(a), vb = Vaga(b);
            if (va == vb) return true;
            return (va == "inteira" && (vb == "cima" || vb == "baixo")) || (vb == "inteira" && (va == "cima" || va == "baixo"));
        }

        // 20/10/2026: vagas tomadas por roupa de FORA do catálogo (roupas da loja, RoupasGenies). As peças do catálogo
        // dessas vagas ficam na ficha, mas não são montadas (nem recortam a pele).
        bool ocultaCima, ocultaBaixo;

        /// <summary>
        /// Esconde (ou mostra de volta) as roupas do catálogo de cima/baixo porque outra roupa ocupa a vaga (20/10/2026).
        /// Só remonta se mudou; a máscara de pele é refeita do zero para a combinação nova.
        /// </summary>
        public void OcultarVagas(bool cima, bool baixo)
        {
            if (cima == ocultaCima && baixo == ocultaBaixo) return;
            ocultaCima = cima; ocultaBaixo = baixo;
            Remontar();
        }

        // 20/10/2026 (T4, "roupas uma por cima da outra" na Reelo Wear, medido no Play): a peça da loja escondia a do catálogo,
        // mas o CORPO BASE continuava inteiro debaixo dela — a regata e a cueca pretas do corpo base (partes "roupa" 7 e 8)
        // e a pele atravessavam a blusa/calça da loja (a mancha preta no peito e nas coxas, pintas de pele no tecido).
        // As peças do catálogo trazem o recorte pronto (escondeBase); as da loja não. Agora o recorte é medido na malha:
        // triângulo do corpo base (pele/roupa de baixo) que fica DEBAIXO do tecido da peça da loja sai, como no catálogo.
        static readonly HashSet<int> Vazio = new HashSet<int>();
        HashSet<int> sobCima = Vazio, sobBaixo = Vazio;
        // recorte por (peça da loja, corpo base, tamanho) — medido uma vez, reaproveitado
        static readonly Dictionary<string, HashSet<int>> mascarasLoja = new Dictionary<string, HashSet<int>>();

        /// <summary>
        /// Roupas de FORA do catálogo (loja, RoupasGenies) ocupando as vagas (20/10/2026, T4): esconde as peças do catálogo
        /// dessas vagas E recorta o corpo base debaixo do tecido delas. <paramref name="cima"/>/<paramref name="baixo"/> são
        /// os objetos já vestidos (null = vaga livre); <paramref name="inteira"/> = a de cima é vestido. Uma remontagem só.
        /// </summary>
        public void VagasDeFora(GameObject cima, GameObject baixo, bool inteira)
        {
            bool oc = cima != null, ob = baixo != null || (inteira && cima != null);
            var mc = Mascara(cima); var mb = Mascara(baixo);
            if (oc == ocultaCima && ob == ocultaBaixo && mc.SetEquals(sobCima) && mb.SetEquals(sobBaixo)) return;
            ocultaCima = oc; ocultaBaixo = ob; sobCima = mc; sobBaixo = mb;
            Remontar();
        }

        /// <summary>
        /// Triângulos do corpo base (chave parte*1000000+triângulo, como escondeBase) que ficam sob o tecido da roupa:
        /// o raio que sai dele para fora (normal) acerta o tecido virado para o mesmo lado entre 2,5 cm atrás e 6 mm à frente (corpo atravessando o tecido). Mede corpo e roupa na mesma pose (mesmos ossos), então vale para qualquer tipo de corpo.
        /// </summary>
        HashSet<int> Mascara(GameObject roupa)
        {
            if (roupa == null) return Vazio;
            if (modelo == null) Iniciar();
            bool masc = Masculino;
            var cat = CatPecas;
            var basePeca = cat.Peca(masc ? MontadorAvatar.IdMasculino : MontadorAvatar.IdBaseFeminina);
            if (basePeca == null) return Vazio;
            var chave = roupa.name + "|" + basePeca.id + "|" + masc + "|" + tamanho + "|" + baixo;
            if (mascarasLoja.TryGetValue(chave, out var pronta)) return pronta;
            var relogio = System.Diagnostics.Stopwatch.StartNew();

            // tecido da roupa no mundo: triângulos numa grade de 4 cm (pelo centro de cada triângulo)
            const float C = 0.04f;
            var grade = new Dictionary<Vector3Int, List<int>>();
            var tv = new List<Vector3>();   // 3 vértices por triângulo
            var tn = new List<Vector3>();   // normal de cada triângulo pelas normais dos vértices (o FBX pode vir com a ordem invertida)
            var tmp = new Mesh();
            foreach (var smr in roupa.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                smr.BakeMesh(tmp, true);
                var m = smr.transform.localToWorldMatrix;
                var v0 = tmp.vertices; var t0 = tmp.triangles; var n0 = tmp.normals;
                if (n0.Length != v0.Length) continue;
                for (int i = 0; i < t0.Length; i += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(v0[t0[i]]), b = m.MultiplyPoint3x4(v0[t0[i + 1]]), c = m.MultiplyPoint3x4(v0[t0[i + 2]]);
                    var k = Vector3Int.FloorToInt((a + b + c) / 3f / C);
                    if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>();
                    l.Add(tv.Count); tv.Add(a); tv.Add(b); tv.Add(c);
                    tn.Add(m.MultiplyVector(n0[t0[i]] + n0[t0[i + 1]] + n0[t0[i + 2]]).normalized);
                }
            }
            var res = new HashSet<int>();
            if (tv.Count == 0) { DestroyImmediate(tmp); return res; }

            // corpo base ORIGINAL (sem recorte) na pose atual, num renderer temporário com os mesmos ossos
            var partes = masc && basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
            var go = new GameObject("medir_corpo_base") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(modelo, false);
            var r = go.AddComponent<SkinnedMeshRenderer>(); r.enabled = false;
            var pelesV = new List<Vector3[]>(); var pelesT = new List<int[]>(); var pelesIp = new List<int>();
            for (int ip = 0; ip < partes.Count; ip++)
            {
                var parte = partes[ip];
                if (parte.malha == null || (parte.papel != "pele" && parte.papel != "roupa")) continue;
                r.bones = parte.ossos.Select(n => n != null && ossos.TryGetValue(n, out var b) ? b : null).ToArray();
                r.sharedMesh = FormaCorpo.Malha(parte.malha, r.bones, Forma, cat);
                r.rootBone = parte.ossoRaiz != null && ossos.TryGetValue(parte.ossoRaiz, out var rb) ? rb : null;
                r.BakeMesh(tmp, true);
                var m = go.transform.localToWorldMatrix;
                var v = tmp.vertices; var tri = parte.malha.triangles;
                bool roupaDeBaixo = parte.papel == "roupa";
                // 06/12/2026 (item 6, manchas na camisa na bike): a pele vai para a medida da pele coberta (com folga e
                // borda, mais abaixo); aqui só a regata/cueca do corpo base
                if (!roupaDeBaixo)
                {
                    var vm = new Vector3[v.Length];
                    for (int i = 0; i < v.Length; i++) vm[i] = m.MultiplyPoint3x4(v[i]);
                    pelesV.Add(vm); pelesT.Add(tri); pelesIp.Add(ip);
                    continue;
                }
                int nt = tri.Length / 3, cobertos = 0;
                var atravessa = new List<int>();
                for (int t = 0; t < nt; t++)
                {
                    Vector3 a = m.MultiplyPoint3x4(v[tri[t * 3]]), b = m.MultiplyPoint3x4(v[tri[t * 3 + 1]]), c = m.MultiplyPoint3x4(v[tri[t * 3 + 2]]);
                    var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) continue; n.Normalize();
                    var centro = (a + b + c) / 3f;
                    if (Debaixo(centro, n, grade, tv, tn, C, 0.006f, 0.004f)) atravessa.Add(ip * 1000000 + t);
                    if (roupaDeBaixo && Debaixo(centro, n, grade, tv, tn, C, 0.025f, 0.05f)) cobertos++;
                }
                // regata/cueca do corpo base (camada própria, com pele inteira por baixo — medido 20/10): se a peça da loja
                // cobre ao menos 1/4 dela, ela sai INTEIRA (como as peças do catálogo fazem); senão só o que atravessa o tecido
                if (roupaDeBaixo && cobertos * 4 >= nt) { for (int t = 0; t < nt; t++) res.Add(ip * 1000000 + t); }
                else res.UnionWith(atravessa);
            }
            DestroyImmediate(go);
            DestroyImmediate(tmp);
            int pele = PeleCoberta(pelesV, pelesT, pelesIp, grade, tv, tn, C, AjustesPeleSobRoupa.Atual, res);
            mascarasLoja[chave] = res;
            Debug.Log($"[Roupa] pele escondida={pele} tris peça={roupa.name} (loja; corpo base total {res.Count} tris, {relogio.ElapsedMilliseconds} ms)");
            return res;
        }

        // ------------------------------------------------------------------ pele coberta pela roupa de cima (06/12/2026)
        // Item 6 do Eduardo (manchas na camisa andando de bike). O recorte gravado nas peças (escondeBase) e o da loja só
        // tiravam a pele que JÁ atravessava o tecido parado (janela de 6 mm dentro / 4 mm fora). A pele que ficava 0,5–3 cm
        // debaixo do tecido continuava inteira; na pose da bike (tronco a ~30°, braços esticados para o guidão, ombro para a
        // frente) pele e tecido têm pesos diferentes e a distância cai a zero nas costas e na manga: a pele fura o tecido.
        // Agora sai TODA pele que tem tecido da peça de cima por fora (até AjustesPeleSobRoupa.fora), menos uma borda de
        // AjustesPeleSobRoupa.borda junto da pele descoberta (pescoço, punhos, cintura), para nunca abrir buraco na gola,
        // no punho nem na barra. Vale para qualquer pose porque não há mais pele debaixo do tecido para furar.
        static readonly Dictionary<string, HashSet<int>> mascarasCima = new Dictionary<string, HashSet<int>>();

        /// <summary>
        /// Triângulos de pele (chave parte*1000000+triângulo) cobertos pelo tecido (grade/tv/tn como em <see cref="Mascara"/>):
        /// o raio pela normal acerta tecido virado para o mesmo lado entre <c>dentro</c> m para dentro e <c>fora</c> m para fora,
        /// e nenhum vértice do triângulo está a menos de <c>borda</c> m de pele descoberta. Soma em <paramref name="res"/> e
        /// devolve quantos triângulos de pele entraram.
        /// </summary>
        static int PeleCoberta(List<Vector3[]> pelesV, List<int[]> pelesT, List<int> pelesIp, Dictionary<Vector3Int, List<int>> grade,
                               List<Vector3> tv, List<Vector3> tn, float C, AjustesPeleSobRoupa aj, HashSet<int> res)
        {
            if (aj == null || !aj.ativo || tv.Count == 0 || pelesV.Count == 0) return 0;
            float borda = Mathf.Max(0.015f, aj.borda), dentro = Mathf.Max(0f, aj.dentro), fora = Mathf.Max(0.015f, aj.fora);
            var cobertos = new List<bool[]>();
            // pele descoberta (vértice com algum triângulo fora do tecido), numa grade do tamanho da borda
            var desc = new Dictionary<Vector3Int, List<Vector3>>();
            for (int k = 0; k < pelesV.Count; k++)
            {
                var v = pelesV[k]; var tri = pelesT[k]; int nt = tri.Length / 3;
                var cob = new bool[nt]; var descV = new bool[v.Length];
                for (int t = 0; t < nt; t++)
                {
                    Vector3 a = v[tri[t * 3]], b = v[tri[t * 3 + 1]], c = v[tri[t * 3 + 2]];
                    var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-14f) continue; n.Normalize();
                    cob[t] = Debaixo((a + b + c) / 3f, n, grade, tv, tn, C, dentro, fora);
                    if (!cob[t]) { descV[tri[t * 3]] = true; descV[tri[t * 3 + 1]] = true; descV[tri[t * 3 + 2]] = true; }
                }
                cobertos.Add(cob);
                for (int i = 0; i < v.Length; i++)
                    if (descV[i])
                    {
                        var g = Vector3Int.FloorToInt(v[i] / borda);
                        if (!desc.TryGetValue(g, out var l)) desc[g] = l = new List<Vector3>();
                        l.Add(v[i]);
                    }
            }
            float b2 = borda * borda; int n0 = res.Count;
            bool PertoDaBorda(Vector3 p)
            {
                var g = Vector3Int.FloorToInt(p / borda);
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                            if (desc.TryGetValue(new Vector3Int(g.x + x, g.y + y, g.z + z), out var l))
                                foreach (var q in l) if ((q - p).sqrMagnitude < b2) return true;
                return false;
            }
            for (int k = 0; k < pelesV.Count; k++)
            {
                var v = pelesV[k]; var tri = pelesT[k]; var cob = cobertos[k];
                for (int t = 0; t < cob.Length; t++)
                    if (cob[t] && !PertoDaBorda(v[tri[t * 3]]) && !PertoDaBorda(v[tri[t * 3 + 1]]) && !PertoDaBorda(v[tri[t * 3 + 2]]))
                        res.Add(pelesIp[k] * 1000000 + t);
            }
            return res.Count - n0;
        }

        /// <summary>
        /// Pele do corpo base coberta por uma peça de cima/vestido DO CATÁLOGO (06/12/2026, item 6): mede as malhas da peça e a
        /// pele (com a forma do menino/menina) assadas nos mesmos ossos, na pose atual, e devolve os triângulos de pele a
        /// esconder (<see cref="PeleCoberta"/>). Medido uma vez por peça/corpo e reaproveitado.
        /// </summary>
        HashSet<int> MascaraCima(PecaAvatar peca, PecaAvatar basePeca, bool masc, CatalogoAvatar cat)
        {
            var aj = AjustesPeleSobRoupa.Atual;
            if (peca == null || basePeca == null || aj == null || !aj.ativo) return Vazio;
            var forma = Forma;
            var chave = peca.id + "|" + basePeca.id + "|" + masc + "|" + forma + "|" + tamanho + "|" + baixo;
            if (mascarasCima.TryGetValue(chave, out var pronta)) return pronta;
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            const float C = 0.04f;
            var grade = new Dictionary<Vector3Int, List<int>>();
            var tv = new List<Vector3>(); var tn = new List<Vector3>();
            var tmp = new Mesh();
            var go = new GameObject("medir_pele_sob_cima") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(modelo, false);
            var r = go.AddComponent<SkinnedMeshRenderer>(); r.enabled = false;
            var res = new HashSet<int>();
            try
            {
                foreach (var parte in PartesDe(peca, masc))
                {
                    if (parte.malha == null) continue;
                    r.bones = OssosDe(parte);
                    r.sharedMesh = FormaCorpo.Malha(parte.malha, r.bones, forma, cat);
                    r.rootBone = parte.ossoRaiz != null && ossos.TryGetValue(parte.ossoRaiz, out var rb) ? rb : null;
                    r.BakeMesh(tmp, true);
                    var m = go.transform.localToWorldMatrix;
                    var v0 = tmp.vertices; var n0 = tmp.normals; var t0 = r.sharedMesh.triangles;
                    if (n0.Length != v0.Length) continue;
                    for (int i = 0; i < t0.Length; i += 3)
                    {
                        Vector3 a = m.MultiplyPoint3x4(v0[t0[i]]), b = m.MultiplyPoint3x4(v0[t0[i + 1]]), c = m.MultiplyPoint3x4(v0[t0[i + 2]]);
                        var k = Vector3Int.FloorToInt((a + b + c) / 3f / C);
                        if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>();
                        l.Add(tv.Count); tv.Add(a); tv.Add(b); tv.Add(c);
                        tn.Add(m.MultiplyVector(n0[t0[i]] + n0[t0[i + 1]] + n0[t0[i + 2]]).normalized);
                    }
                }
                var pelesV = new List<Vector3[]>(); var pelesT = new List<int[]>(); var pelesIp = new List<int>();
                var partes = PartesDe(basePeca, masc);
                for (int ip = 0; ip < partes.Count; ip++)
                {
                    var parte = partes[ip];
                    if (parte.malha == null || parte.papel != "pele") continue;
                    r.bones = OssosDe(parte);
                    r.sharedMesh = FormaCorpo.Malha(parte.malha, r.bones, forma, cat);
                    r.rootBone = parte.ossoRaiz != null && ossos.TryGetValue(parte.ossoRaiz, out var rb) ? rb : null;
                    r.BakeMesh(tmp, true);
                    var m = go.transform.localToWorldMatrix;
                    var v = tmp.vertices; var vm = new Vector3[v.Length];
                    for (int i = 0; i < v.Length; i++) vm[i] = m.MultiplyPoint3x4(v[i]);
                    pelesV.Add(vm); pelesT.Add(parte.malha.triangles); pelesIp.Add(ip);
                }
                int n = PeleCoberta(pelesV, pelesT, pelesIp, grade, tv, tn, C, aj, res);
                Debug.Log($"[Roupa] pele escondida={n} tris peça={peca.nome} ({peca.id}, {(masc ? "masc" : "fem")}{(baixo ? ", baixa" : "")}, {relogio.ElapsedMilliseconds} ms)");
            }
            finally { DestroyImmediate(go); DestroyImmediate(tmp); }
            mascarasCima[chave] = res;
            return res;
        }

        /// <summary>
        /// O raio que sai do triângulo do corpo para fora (pela normal), de DENTRO (2,5 cm) para dentro até FORA para fora, bate no tecido: o corpo/regata ATRAVESSA (ou encosta n)o tecido e sai.
        /// O que fica bem por baixo do tecido não sai (não aparece mesmo): sem buracos na barra da saia, punho e gola, e a
        /// regata que sobra debaixo de uma blusa curta continua inteira (nada serrilhado).
        /// </summary>
        static bool Debaixo(Vector3 c, Vector3 n, Dictionary<Vector3Int, List<int>> grade, List<Vector3> tv, List<Vector3> tn, float C, float DENTRO, float FORA)
        {
            var o = c - n * DENTRO; float len = DENTRO + FORA;
            var fim = c + n * FORA;
            var lo = Vector3Int.FloorToInt((Vector3.Min(o, fim) - Vector3.one * 0.03f) / C);
            var hi = Vector3Int.FloorToInt((Vector3.Max(o, fim) + Vector3.one * 0.03f) / C);
            for (int x = lo.x; x <= hi.x; x++) for (int y = lo.y; y <= hi.y; y++) for (int z = lo.z; z <= hi.z; z++)
                        if (grade.TryGetValue(new Vector3Int(x, y, z), out var l))
                            foreach (var i in l)
                            {
                                // Möller–Trumbore, dos dois lados do tecido
                                Vector3 e1 = tv[i + 1] - tv[i], e2 = tv[i + 2] - tv[i];
                                var p = Vector3.Cross(n, e2); float det = Vector3.Dot(e1, p);
                                if (det > -1e-10f && det < 1e-10f) continue;
                                // só tecido virado para o mesmo lado do corpo (o lado do tronco não cobre a parte de dentro do braço)
                                if (Vector3.Dot(tn[i / 3], n) < 0.3f) continue;
                                float inv = 1f / det; var s = o - tv[i];
                                float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) continue;
                                var q = Vector3.Cross(s, e1);
                                float w = Vector3.Dot(n, q) * inv; if (w < 0f || u + w > 1f) continue;
                                float d = Vector3.Dot(e2, q) * inv;
                                if (d >= 0f && d <= len) return true;
                            }
            return false;
        }

        // 20/10/2026 (Eduardo: "quando o avatar colocar a toalha ele tira a camiseta ou blusa"): na barbearia a peça de cima
        // sai enquanto a capa está vestida (a capa gravada no Blender não atravessa mais moletom/jaqueta). A ficha não muda.
        bool semCima;

        /// <summary>Tira (ou veste de volta) a camiseta/moletom/jaqueta do catálogo sem mexer na ficha (capa da barbearia).</summary>
        public void TirarCima(bool tirar)
        {
            if (tirar == semCima) return;
            semCima = tirar;
            Remontar();
        }

        bool Oculta(string id)
        {
            if (!ocultaCima && !ocultaBaixo && !semCima) return false;
            var e = CatalogoAvatar.Instancia?.Entrada(id);
            if (e == null || e.tipo != TipoPeca.Roupa) return false;
            var v = Vaga(e.categoria);
            return (v == "cima" && (ocultaCima || semCima)) || (v == "baixo" && ocultaBaixo) || (v == "inteira" && (ocultaCima || ocultaBaixo));
        }

        /// <summary>Tira uma peça.</summary>
        public bool Tirar(string id)
        {
            var e = CatalogoAvatar.Instancia.Entrada(id);
            int n = pecas.RemoveAll(p => p == id || (e != null && p == e.id));
            if (n > 0) Remontar();
            return n > 0;
        }

        /// <summary>Tira todas as peças de um tipo (ex.: barba).</summary>
        public void TirarTipo(TipoPeca tipo)
        {
            var cat = CatalogoAvatar.Instancia;
            if (pecas.RemoveAll(p => cat.Entrada(p)?.tipo == tipo) > 0) Remontar();
        }

        /// <summary>Gênero e tamanho do corpo (Male/Female/Androgynous x Skinny/Medium/Heavy).</summary>
        public void DefinirCorpo(string novoGenero, string novoTamanho)
        {
            bool masc = novoGenero == "Male";
            bool trocaForma = masc != Masculino;
            genero = novoGenero; tamanho = novoTamanho ?? "";
            if (trocaForma)
            {
                pecas.Remove(MontadorAvatar.IdMasculino);
                if (masc) pecas.Add(MontadorAvatar.IdMasculino);
                Remontar();
            }
            else AplicarCorpo();
        }

        /// <summary>Um traço do rosto/corpo (-1 a 1).</summary>
        public void DefinirAtributo(string id, float valor) { atributos[id] = Mathf.Clamp(valor, -1f, 1f); AplicarCorpo(); }

        /// <summary>Uma cor da ficha (ex.: "unified-skin", "gear-hairBase").</summary>
        public void DefinirCor(string chave, Color cor) { cores[chave] = cor; AplicarCores(); }

        /// <summary>Refaz as peças sobre o esqueleto (mesmo Animator), depois corpo e cores.</summary>
        public void Remontar(List<string> faltando = null)
        {
            if (modelo == null) Iniciar();
            // 20/10/2026 (Eduardo: "os cabelos estão bugando quando trocamos de cabelo ou de roupa"): os ossos extras desta
            // montagem (mechas CenterHead0Dyn0/RightHair0Dyn1..., capuz, saia) só eram destruídos no FIM do quadro e
            // continuavam no dicionário "ossos" — a limpeza de nulos logo abaixo não os via. A peça nova (cabelo com os
            // mesmos nomes de osso, mas outra pose de repouso) não ganhava ossos novos e era presa aos velhos, que morriam
            // no fim do quadro: mechas sem osso, cabelo quebrado até a remontagem seguinte (por isso "em alguns momentos",
            // uma troca sim, outra não). Agora os ossos que saem são tirados do dicionário e da hierarquia na hora.
            foreach (var g in criados)
            {
                if (!g) continue;
                var t = g.transform;
                if (ossos.TryGetValue(g.name, out var o) && o == t) ossos.Remove(g.name);
                repouso.Remove(t);
            }
            foreach (var g in criados)
                if (g)
                {
                    g.SetActive(false);
                    g.transform.SetParent(null, false);   // some já das buscas por nome (RoupasGenies, Vestuario...)
                    if (Application.isPlaying) Destroy(g); else DestroyImmediate(g);
                }
            criados.Clear(); papeis.Clear(); pecaDe.Clear();
            foreach (var k in ossos.Keys.Where(k => ossos[k] == null).ToList()) ossos.Remove(k);

            var cat = CatPecas;
            bool masc = Masculino;
            var lista = new List<PecaAvatar>();
            foreach (var id in pecas)
            {
                if (masc && id == MontadorAvatar.IdBaseFeminina) continue;   // a base masculina já é o corpo inteiro
                if (id.StartsWith("AvatarEyes/")) continue;                  // olhos vêm com o corpo base
                if (Oculta(id)) continue;                                     // 20/10/2026: vaga ocupada pela roupa da loja
                var p = cat.Peca(id);
                if (p == null && cat != CatalogoAvatar.Instancia && CatalogoAvatar.Instancia.Peca(id) != null) faltando?.Add(id + " (só na qualidade alta)");
                if (p != null) { if (!lista.Contains(p)) lista.Add(p); } else faltando?.Add(id);
            }
            if (!lista.Any(p => p.tipo == TipoPeca.Base)) { var b = cat.Peca(masc ? MontadorAvatar.IdMasculino : MontadorAvatar.IdBaseFeminina); if (b != null) lista.Insert(0, b); }
            // regra cabelo x chapéu do Genies: chapéu "Fallback" troca o cabelo pelo buzz; "Blendshape" achata o cabelo (mais abaixo)
            int modoChapeu = lista.Count == 0 ? 0 : lista.Max(p => p.modoCabeloChapeu);
            if (modoChapeu == 2)
            {
                var buzz = cat.Peca(IdCabeloBuzz);
                int i = lista.FindIndex(p => p.tipo == TipoPeca.Cabelo);
                if (i >= 0 && buzz != null) lista[i] = buzz;
            }

            // ossos extras (saia, capuz, mechas...), em ordem de dependência
            var extras = lista.SelectMany(p => p.ossosExtras).Where(o => !ossos.ContainsKey(o.nome)).ToList();
            for (int volta = 0; volta < 10 && extras.Count > 0; volta++)
                for (int i = extras.Count - 1; i >= 0; i--)
                {
                    var o = extras[i];
                    if (ossos.ContainsKey(o.nome)) { extras.RemoveAt(i); continue; }
                    if (!ossos.TryGetValue(o.pai ?? "", out var pai)) continue;
                    var t = new GameObject(o.nome).transform;
                    t.SetParent(pai, false);
                    t.localPosition = o.posicao; t.localRotation = o.rotacao; t.localScale = o.escala;
                    ossos[o.nome] = t; repouso[t] = (o.posicao, o.escala); criados.Add(t.gameObject); extras.RemoveAt(i);
                }

            var escondidos = new HashSet<int>();
            foreach (var p in lista)
                if (p.tipo != TipoPeca.Base)
                    foreach (var k in masc && p.partesMasculino.Count > 0 ? p.escondeBaseMasculino : p.escondeBase) escondidos.Add(k);
            // 06/12/2026 (item 6): pele coberta pela peça de cima/vestido do catálogo sai inteira (com borda), em qualquer pose
            var baseLista = lista.FirstOrDefault(x => x.tipo == TipoPeca.Base);
            foreach (var p in lista)
                if (p.tipo == TipoPeca.Roupa && (Vaga(p.categoria) == "cima" || Vaga(p.categoria) == "inteira"))
                    escondidos.UnionWith(MascaraCima(p, baseLista, masc, cat));
            // 20/10/2026 (T4): corpo base debaixo das roupas da loja (a de cima sai junto na capa da barbearia: o recorte também)
            if (ocultaCima && !semCima) escondidos.UnionWith(sobCima);
            if (ocultaBaixo) escondidos.UnionWith(sobBaixo);
            EsconderRoupaDoCorpoBase(lista, masc, escondidos);

            int camada = gameObject.layer;
            var forma = Forma;
            // 03/11/2026: cabelo x chapéu pela regra do catálogo (categoria, não peça por peça): todo chapéu tem a casca medida
            // na malha e o cabelo é encaixado por dentro dela; o achatamento do Genies vale para o modo 1 da peça OU para chapéu
            // que cobre o alto da cabeça (antes chapéu de aba/bucket/capacete vinham com modo 0 e o cabelo atravessava)
            var regra = CatalogoAvatar.Instancia != null ? CatalogoAvatar.Instancia.cabeloChapeu : null;
            var casca = MedirCascaChapeu(lista, masc, cat, regra);
            bool achatar = modoChapeu == 1 || (casca != null && casca.cobertura >= regra.coberturaAchatar);
            foreach (var p in lista)
            {
                var partes = masc && p.partesMasculino.Count > 0 ? p.partesMasculino : p.partes;
                for (int ip = 0; ip < partes.Count; ip++)
                {
                    var parte = partes[ip];
                    if (parte.malha == null) continue;
                    var bones = parte.ossos.Select(n => n != null && ossos.TryGetValue(n, out var b) ? b : null).ToArray();
                    // 29/10/2026: forma do menino/menina antes do recorte (a mesma conta no corpo e em toda roupa)
                    var formada = FormaCorpo.Malha(parte.malha, bones, forma, cat);
                    var malha = p.tipo == TipoPeca.Base ? Recortar(formada, ip, escondidos) : formada;
                    if (malha == null) continue; // a parte inteira ficou escondida (ex.: regata debaixo da camisa)
                    // 03/11/2026: nenhum fio atravessa o chapéu (achatado pelo blendshape, quando há, e encaixado na casca)
                    if (casca != null && p.tipo == TipoPeca.Cabelo) malha = CabeloSobChapeu.Encaixar(malha, casca, achatar, regra.folga);
                    var go = new GameObject(p.name + "_" + ip) { layer = camada };
                    go.transform.SetParent(modelo, false);
                    var r = go.AddComponent<SkinnedMeshRenderer>();
                    r.sharedMesh = malha;
                    r.sharedMaterial = parte.material;
                    r.bones = bones;
                    r.rootBone = parte.ossoRaiz != null && ossos.TryGetValue(parte.ossoRaiz, out var rb) ? rb : null;
                    r.updateWhenOffscreen = false;
                    var papel = parte.papel;
                    if (p.tipo == TipoPeca.Barba && papel == "cabelo") papel = "barba";
                    papeis[r] = papel;
                    pecaDe[r] = p;
                    // sem a regra (desligada no catálogo) continua o achatamento do Genies pelo blendshape; com ela a cópia
                    // encaixada já traz o achatamento nos vértices e não tem mais o blendshape (índice -1)
                    if (achatar && p.tipo == TipoPeca.Cabelo)
                    {
                        int bs = malha.GetBlendShapeIndex(ChaveCabeloSobChapeu);
                        if (bs >= 0) r.SetBlendShapeWeight(bs, 100f);
                    }
                    criados.Add(go);
                }
            }
            AplicarCorpo();
            AplicarCores();
            Remontado?.Invoke();
        }

        /// <summary>Chamado depois de cada remontagem (scripts que guardam renderers devem reler).</summary>
        public event System.Action Remontado;

        // ------------------------------------------------------------------ cabelo x chapéu (03/11/2026)
        static readonly Dictionary<string, Vector3?> centrosCranio = new Dictionary<string, Vector3?>();

        static List<ParteMalha> PartesDe(PecaAvatar p, bool masc) => masc && p.partesMasculino.Count > 0 ? p.partesMasculino : p.partes;

        Transform[] OssosDe(ParteMalha parte) =>
            parte.ossos.Select(n => n != null && ossos.TryGetValue(n, out var b) ? b : null).ToArray();

        /// <summary>
        /// Casca dos chapéus da montagem (peças das categorias da <see cref="RegraCabeloChapeu"/>) no espaço do corpo, vista do
        /// centro do crânio medido na pele do corpo base — as mesmas malhas (com a forma do menino/menina) que vão para a tela.
        /// Null = sem chapéu, sem cabelo ou regra desligada.
        /// </summary>
        CabeloSobChapeu.Casca MedirCascaChapeu(List<PecaAvatar> lista, bool masc, CatalogoAvatar cat, RegraCabeloChapeu regra)
        {
            if (regra == null || !regra.ativo || !lista.Any(p => p.tipo == TipoPeca.Cabelo)) return null;
            var chapeus = lista.Where(p => regra.EhChapeu(p)).ToList();
            if (chapeus.Count == 0) return null;
            var forma = Forma;
            var pele = new List<Mesh>();
            var basePeca = lista.FirstOrDefault(p => p.tipo == TipoPeca.Base);
            if (basePeca != null)
                foreach (var parte in PartesDe(basePeca, masc))
                    if (parte.malha != null && parte.papel == "pele") pele.Add(FormaCorpo.Malha(parte.malha, OssosDe(parte), forma, cat));
            var malhas = new List<Mesh>();
            foreach (var c in chapeus)
                foreach (var parte in PartesDe(c, masc))
                    if (parte.malha != null) malhas.Add(FormaCorpo.Malha(parte.malha, OssosDe(parte), forma, cat));
            if (pele.Count == 0 || malhas.Count == 0) return null;
            var chavePele = string.Join(",", pele.Select(m => m.GetInstanceID())) + "|" + regra.faixaCranio.ToString("0.000");
            if (!centrosCranio.TryGetValue(chavePele, out var centro)) centrosCranio[chavePele] = centro = CabeloSobChapeu.CentroCranio(pele, null, regra.faixaCranio);
            if (centro == null) return null;
            var chave = chavePele + "|" + string.Join(",", malhas.Select(m => m.GetInstanceID()));
            return CabeloSobChapeu.Medir(malhas, null, centro.Value, chave);
        }

        /// <summary>
        /// 03/11/2026 — conferência da Lei (nenhuma malha atravessa outra), no Play e na pose ATUAL: assa (BakeMesh) o cabelo,
        /// o chapéu e a pele desta montagem, mede a casca do chapéu a partir do centro do crânio e conta os vértices do cabelo
        /// que passam da superfície interna do chapéu mais <paramref name="tolerancia"/> (m). 0 = nenhum fio atravessa.
        /// Sem chapéu ou sem cabelo devolve 0 (<paramref name="totalCabelo"/> = vértices de cabelo medidos).
        /// </summary>
        public int CabeloAtravessandoChapeu(float tolerancia, out int totalCabelo)
        {
            totalCabelo = 0;
            var regra = CatalogoAvatar.Instancia != null ? CatalogoAvatar.Instancia.cabeloChapeu : null;
            // espaço do avatar em metros (posição e giro da raiz, sem escala): "para cima" é o do avatar
            var L = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            var pele = new List<Mesh>(); var mp = new List<Matrix4x4>();
            var chapeu = new List<Mesh>(); var mc = new List<Matrix4x4>();
            var cabelo = new List<Vector3>();
            var tmp = new List<Mesh>();
            foreach (var kv in pecaDe)
            {
                var r = kv.Key as SkinnedMeshRenderer;
                if (r == null || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
                var p = kv.Value;
                bool ehPele = p.tipo == TipoPeca.Base && papeis.TryGetValue(r, out var papel) && papel == "pele";
                bool ehChapeu = regra != null ? regra.EhChapeu(p) : p.categoria == "Hat";
                bool ehCabelo = p.tipo == TipoPeca.Cabelo;
                if (!ehPele && !ehChapeu && !ehCabelo) continue;
                var m = new Mesh(); tmp.Add(m);
                r.BakeMesh(m, true);
                var mat = L * r.transform.localToWorldMatrix;
                if (ehPele) { pele.Add(m); mp.Add(mat); }
                else if (ehChapeu) { chapeu.Add(m); mc.Add(mat); }
                else foreach (var v in m.vertices) cabelo.Add(mat.MultiplyPoint3x4(v));
            }
            int fora = 0;
            totalCabelo = cabelo.Count;
            if (chapeu.Count > 0 && cabelo.Count > 0)
            {
                var centro = CabeloSobChapeu.CentroCranio(pele, mp, regra != null ? regra.faixaCranio : 0.10f);
                if (centro != null)
                    fora = CabeloSobChapeu.ContarAtravessando(CabeloSobChapeu.Medir(chapeu, mc, centro.Value), cabelo, tolerancia);
            }
            foreach (var m in tmp) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            return fora;
        }

        /// <summary>
        /// 03/11/2026 — conferência de TODOS os chapéus do catálogo (categorias da regra, inclusive os só da loja) neste avatar:
        /// veste cada um (com o cabelo atual, ou cada cabelo do catálogo se <paramref name="todosCabelos"/>), conta os vértices
        /// atravessando (<see cref="CabeloAtravessandoChapeu"/>) e volta a ficha como estava. Devolve o relatório (também no Console).
        /// </summary>
        public string MedirTodosChapeus(bool todosCabelos = false, float tolerancia = 0.001f)
        {
            var cat = CatalogoAvatar.Instancia; var regra = cat.cabeloChapeu;
            var antes = new List<string>(pecas);
            var chapeus = cat.entradas.Where(e => regra.EhChapeu(e)).ToList();
            var cabelos = todosCabelos
                ? cat.entradas.Where(e => e != null && e.tipo == TipoPeca.Cabelo && e.categoria == "Hair").Select(e => e.id).ToList()
                : new List<string> { pecas.FirstOrDefault(p => cat.Entrada(p)?.tipo == TipoPeca.Cabelo) };
            var sb = new System.Text.StringBuilder();
            int falhas = 0, testes = 0;
            foreach (var cab in cabelos)
            {
                foreach (var ch in chapeus)
                {
                    pecas.Clear(); pecas.AddRange(antes);
                    if (cab != null) Vestir(cab);
                    Vestir(ch.id);
                    int n = CabeloAtravessandoChapeu(tolerancia, out int total);
                    testes++;
                    if (n > 0) falhas++;
                    if (n > 0 || !todosCabelos)
                        sb.AppendLine($"{(n > 0 ? "FALHA" : "ok")}  chapéu {ch.nome} ({ch.id}) × cabelo {cat.Entrada(cab)?.nome ?? "(nenhum)"}: {n} de {total} vértices atravessando");
                }
                if (todosCabelos) CabeloSobChapeu.DescartarSemUso();   // as cópias de cada cabelo não acumulam na memória
            }
            pecas.Clear(); pecas.AddRange(antes);
            Remontar();
            var rel = $"CABELO×CHAPÉU: {testes} combinações, {falhas} com fio atravessando (tolerância {tolerancia * 1000f:0.#} mm)\n" + sb;
            Debug.Log(rel);
            return rel;
        }

        /// <summary>Atalho no Inspector (Play): confere todos os chapéus com o cabelo atual.</summary>
        [ContextMenu("Conferir cabelo × chapéus (cabelo atual)")]
        void ConferirChapeusCabeloAtual() => MedirTodosChapeus(false);

        /// <summary>Atalho no Inspector (Play): confere todos os chapéus × todos os cabelos do catálogo (demora alguns segundos).</summary>
        [ContextMenu("Conferir cabelo × chapéus (todos os cabelos)")]
        void ConferirChapeusTodosCabelos() => MedirTodosChapeus(true);

        /// <summary>
        /// 11/11/2026 (Eduardo, print do guarda-roupa: o shorts preto do corpo atravessava a calça jeans): vestir roupa do
        /// catálogo numa vaga TIRA a roupa do corpo base dessa vaga, inteira — calça/bermuda/shorts/saia tiram o shorts preto,
        /// camiseta/moletom/jaqueta tiram a regata preta, vestido tira os dois. Antes isso dependia do recorte gravado em cada
        /// peça (escondeBase): 74 peças (ex.: "dark blue jeans" e "chill jacket" sem recorte nenhum, calças/bermudas Reelo Wear
        /// com só ~2/3 do shorts) deixavam a camada preta aparecer. Regra por categoria, para toda peça e todo corpo base: das
        /// partes de papel "roupa" do corpo base, a mais baixa é o shorts e a mais alta a regata (centro da malha). A pele não
        /// muda (continua o recorte da peça).
        /// </summary>
        static void EsconderRoupaDoCorpoBase(List<PecaAvatar> lista, bool masc, HashSet<int> escondidos)
        {
            var basePeca = lista.FirstOrDefault(p => p.tipo == TipoPeca.Base);
            if (basePeca == null) return;
            bool cima = false, baixo = false;
            foreach (var p in lista)
            {
                if (p.tipo != TipoPeca.Roupa) continue;
                var v = Vaga(p.categoria);
                if (v == "cima" || v == "inteira") cima = true;
                if (v == "baixo" || v == "inteira") baixo = true;
            }
            if (!cima && !baixo) return;
            var partes = PartesDe(basePeca, masc);
            int ipBaixo = -1, ipCima = -1; float yBaixo = float.MaxValue, yCima = float.MinValue; int n = 0;
            for (int ip = 0; ip < partes.Count; ip++)
            {
                var parte = partes[ip];
                if (parte.malha == null || parte.papel != "roupa") continue;
                n++;
                float y = parte.malha.bounds.center.y;
                if (y < yBaixo) { yBaixo = y; ipBaixo = ip; }
                if (y > yCima) { yCima = y; ipCima = ip; }
            }
            if (n < 2 || ipBaixo == ipCima) return;   // corpo sem as duas camadas (regata + shorts): nada a decidir
            void Toda(int ip)
            {
                var m = partes[ip].malha; long ni = 0;
                for (int s = 0; s < m.subMeshCount; s++) ni += m.GetIndexCount(s);   // sem alocar a lista de triângulos
                int nt = (int)(ni / 3);
                for (int t = 0; t < nt; t++) escondidos.Add(ip * 1000000 + t);
            }
            if (baixo) Toda(ipBaixo);
            if (cima) Toda(ipCima);
        }

        static Mesh Recortar(Mesh origem, int ip, HashSet<int> escondidos)
        {
            int baseK = ip * 1000000;
            var tri = origem.triangles;
            int n = tri.Length / 3, fora = 0;
            for (int t = 0; t < n; t++) if (escondidos.Contains(baseK + t)) fora++;
            if (fora == 0) return origem;
            if (fora == n) return null;
            var chave = origem.GetInstanceID() + "#" + string.Join(",", escondidos.Where(k => k >= baseK && k < baseK + 1000000).OrderBy(k => k));
            if (recortadas.TryGetValue(chave, out var pronta) && pronta != null) return pronta;
            var nova = Instantiate(origem);
            nova.name = origem.name + "_recorte";
            var resto = new List<int>((n - fora) * 3);
            for (int t = 0; t < n; t++)
                if (!escondidos.Contains(baseK + t)) { resto.Add(tri[t * 3]); resto.Add(tri[t * 3 + 1]); resto.Add(tri[t * 3 + 2]); }
            nova.SetTriangles(resto, 0, false);
            recortadas[chave] = nova;
            return nova;
        }

        /// <summary>Tipo de corpo + traços, sobre a pose de repouso (como o SkeletonModifier do Genies).</summary>
        /// <remarks>T5 (12/12/2026, Eduardo: "ta bugando quando tento arrumar ali ele fica vibrando"): antes, cada chamada (uma por
        /// movimento do controle no espelho) zerava TODA Transform ao repouso, inclusive a raiz do avatar (posição/escala dela são do
        /// jogador/morador: a sonda t5 mediu a raiz subindo 2 cm durante o arraste e o quadril compensando 2 cm, com volta em degrau ao
        /// soltar) e o quadril, que o Animator reescreve no mesmo quadro. Agora os valores finais são calculados à parte e gravados uma
        /// vez; a raiz não é tocada; a posição do quadril só é gravada quando nenhuma animação a escreve.
        /// O resultado final dos ossos depois do Animator e do <see cref="FormaCorpoOssosLote"/> é o mesmo de antes.</remarks>
        public void AplicarCorpo()
        {
            var pos = new Dictionary<Transform, Vector3>(); var esc = new Dictionary<Transform, Vector3>();
            foreach (var kv in repouso) if (kv.Key && kv.Key != transform) { pos[kv.Key] = kv.Value.p; esc[kv.Key] = kv.Value.s; }
            void Garantir(Transform t) { if (!pos.ContainsKey(t)) { pos[t] = t.localPosition; esc[t] = t.localScale; } }
            var cat = CatalogoAvatar.Instancia;
            var preset = string.IsNullOrEmpty(tamanho) ? null : cat.corpos.FirstOrDefault(c => c.genero == genero && c.tamanho == tamanho);
            if (preset != null)
                foreach (var a in preset.ossos)
                    if (ossos.TryGetValue(a.osso, out var t) && t && t != transform && repouso.ContainsKey(t)) { pos[t] = repouso[t].p + a.posicao; esc[t] = a.escala; }
            // 29/10/2026: juntas na forma do menino/menina (ombro largo/estreito, dedos da mão maior/menor, pé) — ver FormaCorpo
            var deltas = FormaCorpo.DeltasLocais(Forma, CatPecas);
            if (deltas != null)
                foreach (var kv in deltas)
                    if (ossos.TryGetValue(kv.Key, out var t) && t && t != transform && repouso.ContainsKey(t)) pos[t] += kv.Value;
            foreach (var kv in atributos)
            {
                var at = cat.atributos.FirstOrDefault(x => x.id == kv.Key);
                if (at == null || Mathf.Approximately(kv.Value, 0f)) continue;
                var lista = kv.Value < 0 ? at.menos : at.mais; float peso = Mathf.Abs(Mathf.Clamp(kv.Value, -1f, 1f));
                foreach (var a in lista)
                    if (ossos.TryGetValue(a.osso, out var t) && t && t != transform)
                    {
                        Garantir(t);
                        float w = peso * (OssosRosto.Any(k => a.osso.EndsWith(k)) ? realceRosto : 1f);
                        pos[t] += a.posicao * w; esc[t] += a.escala * w;
                    }
            }
            // o quadril: a animação reescreve a posição dele em todo quadro (sonda t5: gravado 0,769, o Animator devolve 0,723 no mesmo
            // quadro). Com animação ligada ele não é gravado — o valor de repouso ficava valendo no meio do quadro para quem lê antes.
            Transform quadril = null;
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isActiveAndEnabled && anim.isHuman && (anim.runtimeAnimatorController != null || anim.hasBoundPlayables))
                quadril = anim.GetBoneTransform(HumanBodyBones.Hips);
            foreach (var kv in pos)
                if (kv.Key != quadril && kv.Key.localPosition != kv.Value) kv.Key.localPosition = kv.Value;
            foreach (var kv in esc)
                if (kv.Key.localScale != kv.Value) kv.Key.localScale = kv.Value;
            foreach (var kv in orbitas)
                if (kv.Key) kv.Key.localRotation = Quaternion.AngleAxis(olhoInclina, kv.Value.eixo) * kv.Value.r;
            // o Animator humanoide devolve os ossos à posição do Avatar: as juntas da forma são repostas depois dele
            var fixos = GetComponent<FormaCorpoOssos>();
            if (deltas != null || fixos != null)
            {
                var lt = new List<Transform>(); var lp = new List<Vector3>();
                if (deltas != null)
                    foreach (var kv in deltas)
                        if (kv.Key != "Hips" && kv.Value.sqrMagnitude > 1e-8f && ossos.TryGetValue(kv.Key, out var t) && t && pos.TryGetValue(t, out var p)) { lt.Add(t); lp.Add(p); }
                if (fixos == null && lt.Count > 0) fixos = gameObject.AddComponent<FormaCorpoOssos>();
                if (fixos != null) fixos.Definir(lt, lp);
            }
            CorpoAplicado?.Invoke();
        }

        /// <summary>
        /// 13/12/2026 (T5, Ombros): chamado depois de cada AplicarCorpo (traço do espelho, Aleatório, ficha). O SemPenetracao refaz o
        /// perfil do corpo com isto — antes ele guardava o corpo da primeira medida e abria o braço contra um tronco que não existia mais.
        /// </summary>
        public event System.Action CorpoAplicado;

        // chave da ficha -> (papel da parte, propriedades do shader) — medido em 13/10/2026 (catalogo_cores.cs)
        static readonly Dictionary<string, (string papel, string[] props)> MapaCores = new Dictionary<string, (string, string[])>
        {
            ["unified-skin"] = ("pele", new[] { "_SkinColor" }),
            ["unified-freckles"] = ("pele", new[] { "_FrecklesColor" }),
            ["unified-blushAll"] = ("pele", new[] { "_BlushColor1", "_BlushColor2", "_BlushColor3" }),
            ["unified-lipstickAll"] = ("pele", new[] { "_LipstickColor1", "_LipstickColor2", "_LipstickColor3" }),
            ["unified-eyeshadowAll"] = ("pele", new[] { "_EyeshadowColor1", "_EyeshadowColor2", "_EyeshadowColor3" }),
            ["unified-faceGemsAll"] = ("pele", new[] { "_FaceGemsColor1", "_FaceGemsColor2", "_FaceGemsColor3" }),
            ["unified-leftEyeSclera"] = ("olhoE", new[] { "_ScleraColor" }), ["unified-rightEyeSclera"] = ("olhoD", new[] { "_ScleraColor" }),
            ["unified-leftEyeRing"] = ("olhoE", new[] { "_RingColor" }), ["unified-rightEyeRing"] = ("olhoD", new[] { "_RingColor" }),
            ["unified-leftEyeIrisMain"] = ("olhoE", new[] { "_IrisMainColor" }), ["unified-rightEyeIrisMain"] = ("olhoD", new[] { "_IrisMainColor" }),
            ["unified-leftEyeIrisCenter"] = ("olhoE", new[] { "_IrisCenterColor" }), ["unified-rightEyeIrisCenter"] = ("olhoD", new[] { "_IrisCenterColor" }),
            ["unified-leftEyePupil"] = ("olhoE", new[] { "_PupilColor" }), ["unified-rightEyePupil"] = ("olhoD", new[] { "_PupilColor" }),
            ["gear-hairBase"] = ("cabelo", new[] { "_ColorBase" }), ["gear-hairR"] = ("cabelo", new[] { "_ColorR" }),
            ["gear-hairG"] = ("cabelo", new[] { "_ColorG" }), ["gear-hairB"] = ("cabelo", new[] { "_ColorB" }),
            ["gear-facialHairBase"] = ("barba", new[] { "_ColorBase" }), ["gear-facialHairR"] = ("barba", new[] { "_ColorR" }),
            ["gear-facialHairG"] = ("barba", new[] { "_ColorG" }), ["gear-facialHairB"] = ("barba", new[] { "_ColorB" }),
            ["gear-eyebrowsBase"] = ("sobrancelha", new[] { "_ColorBase" }), ["gear-eyebrowsR"] = ("sobrancelha", new[] { "_Color_R" }),
            ["gear-eyebrowsG"] = ("sobrancelha", new[] { "_Color_G" }), ["gear-eyebrowsB"] = ("sobrancelha", new[] { "_Color_B" }),
            ["gear-eyelashesBase"] = ("cilios", new[] { "_ColorBase" }), ["gear-eyelashesR"] = ("cilios", new[] { "_Color_R" }),
            ["gear-eyelashesG"] = ("cilios", new[] { "_Color_G" }), ["gear-eyelashesB"] = ("cilios", new[] { "_Color_B" }),
        };

        /// <summary>Aplica as cores guardadas (valores iguais aos da ficha Genies; o shader recebe a cor como está).</summary>
        public void AplicarCores()
        {
            foreach (var kv in papeis)
            {
                var r = kv.Key; if (r == null) continue;
                Material inst = null;
                foreach (var c in cores)
                {
                    if (!MapaCores.TryGetValue(c.Key, out var alvo) || alvo.papel != kv.Value) continue;
                    if (inst == null) inst = r.material;   // cópia própria deste avatar
                    foreach (var p in alvo.props) if (inst.HasProperty(p)) inst.SetColor(p, c.Value);
                }
            }
        }
    }

    /// <summary>
    /// 06/12/2026 (item 6, manchas na camisa na bike): quanto da pele debaixo da roupa de cima o <see cref="AvatarMontado"/>
    /// esconde. Lido de Resources/AvatarProprio/pele_sob_roupa.json (JsonUtility); sem o arquivo valem os padrões abaixo.
    /// </summary>
    [System.Serializable]
    public class AjustesPeleSobRoupa
    {
        /// <summary>Liga a medida (desligado = só o escondeBase gravado na peça, como antes).</summary>
        public bool ativo = true;
        /// <summary>Tecido até esta distância (m) para DENTRO da pele também cobre (pele que já atravessa).</summary>
        public float dentro = 0.006f;
        /// <summary>Tecido até esta distância (m) por FORA da pele = pele coberta (mínimo 1,5 cm).</summary>
        public float fora = 0.05f;
        /// <summary>Pele a menos disso (m) de pele descoberta fica (gola, punho, barra; mínimo 1,5 cm).</summary>
        public float borda = 0.02f;

        static AjustesPeleSobRoupa atual;
        /// <summary>Ajustes em uso (lidos uma vez).</summary>
        public static AjustesPeleSobRoupa Atual
        {
            get
            {
                if (atual != null) return atual;
                atual = new AjustesPeleSobRoupa();
                var txt = Resources.Load<TextAsset>("AvatarProprio/pele_sob_roupa");
                if (txt != null)
                {
                    try { JsonUtility.FromJsonOverwrite(txt.text, atual); }
                    catch (System.Exception e) { Debug.LogWarning("[Roupa] pele_sob_roupa.json inválido: " + e.Message); }
                }
                return atual;
            }
        }
    }
}
