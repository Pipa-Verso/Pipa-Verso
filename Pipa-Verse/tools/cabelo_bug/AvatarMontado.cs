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

        /// <summary>Vaga do corpo de uma categoria de roupa (20/10/2026): "cima", "baixo", "inteira" (vestido) ou a própria categoria.</summary>
        public static string Vaga(string categoria) =>
            categoria is "Shirt" or "Hoodie" or "Jacket" ? "cima" :
            categoria is "Pants" or "Shorts" or "Skirt" ? "baixo" :
            categoria == "Dress" ? "inteira" : categoria ?? "";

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
            criados.Clear(); papeis.Clear();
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

            int camada = gameObject.layer;
            foreach (var p in lista)
            {
                var partes = masc && p.partesMasculino.Count > 0 ? p.partesMasculino : p.partes;
                for (int ip = 0; ip < partes.Count; ip++)
                {
                    var parte = partes[ip];
                    if (parte.malha == null) continue;
                    var malha = p.tipo == TipoPeca.Base ? Recortar(p.id, partes, ip, escondidos) : parte.malha;
                    if (malha == null) continue; // a parte inteira ficou escondida (ex.: regata debaixo da camisa)
                    var go = new GameObject(p.name + "_" + ip) { layer = camada };
                    go.transform.SetParent(modelo, false);
                    var r = go.AddComponent<SkinnedMeshRenderer>();
                    r.sharedMesh = malha;
                    r.sharedMaterial = parte.material;
                    r.bones = parte.ossos.Select(n => n != null && ossos.TryGetValue(n, out var b) ? b : null).ToArray();
                    r.rootBone = parte.ossoRaiz != null && ossos.TryGetValue(parte.ossoRaiz, out var rb) ? rb : null;
                    r.updateWhenOffscreen = false;
                    var papel = parte.papel;
                    if (p.tipo == TipoPeca.Barba && papel == "cabelo") papel = "barba";
                    papeis[r] = papel;
                    if (modoChapeu == 1 && p.tipo == TipoPeca.Cabelo)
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

        static Mesh Recortar(string id, List<ParteMalha> partes, int ip, HashSet<int> escondidos)
        {
            var origem = partes[ip].malha;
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
        public void AplicarCorpo()
        {
            foreach (var kv in repouso) if (kv.Key) { kv.Key.localPosition = kv.Value.p; kv.Key.localScale = kv.Value.s; }
            var cat = CatalogoAvatar.Instancia;
            var preset = string.IsNullOrEmpty(tamanho) ? null : cat.corpos.FirstOrDefault(c => c.genero == genero && c.tamanho == tamanho);
            if (preset != null)
                foreach (var a in preset.ossos)
                    if (ossos.TryGetValue(a.osso, out var t) && t && repouso.ContainsKey(t)) { t.localPosition = repouso[t].p + a.posicao; t.localScale = a.escala; }
            foreach (var kv in atributos)
            {
                var at = cat.atributos.FirstOrDefault(x => x.id == kv.Key);
                if (at == null || Mathf.Approximately(kv.Value, 0f)) continue;
                var lista = kv.Value < 0 ? at.menos : at.mais; float peso = Mathf.Abs(Mathf.Clamp(kv.Value, -1f, 1f));
                foreach (var a in lista)
                    if (ossos.TryGetValue(a.osso, out var t) && t)
                    {
                        float w = peso * (OssosRosto.Any(k => a.osso.EndsWith(k)) ? realceRosto : 1f);
                        t.localPosition += a.posicao * w; t.localScale += a.escala * w;
                    }
            }
            foreach (var kv in orbitas)
                if (kv.Key) kv.Key.localRotation = Quaternion.AngleAxis(olhoInclina, kv.Value.eixo) * kv.Value.r;
        }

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
}
