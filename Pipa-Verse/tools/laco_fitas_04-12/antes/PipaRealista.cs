using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Imperfeições que ficam na pipa feita à mão (missão 2.2 "Mede direito", Bíblia: "pequenas imperfeições permanecem").
    /// Gravadas no item da pipa; aparecem na própria malha.
    /// </summary>
    [Serializable]
    public class ImperfeicoesPipa
    {
        /// <summary>Medida/corte fora: −0,04..0,04 → um lado da vareta de través mais comprido (o cruzamento fica fora do meio).</summary>
        public float assimetria;
        /// <summary>Papel mal alinhado ao colar: 0..1 → rugas a mais numa das folhas.</summary>
        public float rugas;
        /// <summary>Cola passada do ponto: 0..1 → mancha de cola seca no papel, perto da vareta.</summary>
        public float cola;
        public bool Nenhuma => Mathf.Abs(assimetria) < 1e-4f && rugas < 1e-3f && cola < 1e-3f;
    }

    /// <summary>
    /// 17/10/2026: pipa REALISTA aprovada pelo Eduardo (Blender: cenarios/pipa_realista, tools/historia/cap2/pipa) em TODO lugar
    /// que tem pipa (jogador, Digo, empinadores, loja, vitrine/ícones, mandado...). Modelos em Resources/PipaRealista:
    /// Pipa_&lt;formato&gt;_&lt;vareta&gt;_LOD0 (de perto), _LOD1 e _LOD2 (longe no céu) — a mesma pipa e as mesmas texturas; papel e
    /// rabiola com textura neutra, tingidos aqui pela cor da pipa (_BaseColor). 11/11/2026 (Eduardo): formato só a QUADRADA brasileira
    /// de 3 varetas (vertical passando acima da seda + 2 travessas; triângulo aberto no alto) × vareta fina/grossa; a clássica, a
    /// comprida e a raia hexagonal foram apagadas. Pipa_&lt;formato&gt;_&lt;vareta&gt;_Montagem = a pipa por etapa na bancada.
    /// Os glb vêm sem material (só a malha): cada peça é reconhecida pelo nome do objeto (Papel = folha de cima, Papel_1 = de baixo,
    /// Armacao/Cruz = varetas, Armacao_1/Cruz_1 = linha, Rabiola = linha, Rabiola_1..3 = tiras).
    /// Eixos do modelo: bico em +Y, frente (lado do cabresto) em +Z, ponta de baixo em y = 0,006.
    /// O "Corpo" devolvido segue o padrão antigo de <see cref="Pipa.ConstruirMalha"/>: ponta de baixo em −0,45 e 1 m entre as pontas
    /// da antiga pipa de 2 varetas em escala 1 (a quadrada, na mesma escala, vai 11 % mais alto: a ponta da vareta); quem chama escala o Corpo.
    /// </summary>
    public static class PipaRealista
    {
        // 05/11/2026 (agente H, RAM do menu depois do reinício): medido na build de 05/11 (memoria_menu_2), o menu leve depois de
        // voltar da cidade ainda tinha 871 MB alocados pela Unity (o 1º menu: 135) — 415 texturas (206 MB) e 1186 malhas (153 MB),
        // quase todas de pipas, carros e materiais guardados em dicionários estáticos (o UnloadUnusedAssets não solta o que um
        // estático segura). Ao sair da cidade este cache é zerado; na próxima carga ele se refaz sozinho (carga preguiçosa).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("PipaRealista", Soltar);

        /// <summary>
        /// Zera os caches de malhas e materiais das pipas. Materiais feitos aqui (<c>new Material</c>: sedas por cor, velas
        /// impermeáveis e de vitrine) são destruídos; os de Resources (bases) e as malhas dos modelos só perdem a referência; as cópias
        /// de malha guardadas em <c>folhaCima</c> ficam sem dono e o <c>UnloadUnusedAssets</c> do menu as joga fora.
        /// </summary>
        public static void Soltar()
        {
            if (Application.isPlaying)
            {
                foreach (var m in sedas.Values) if (m != null) UnityEngine.Object.Destroy(m);
                foreach (var m in velasImperm.Values) if (m != null) UnityEngine.Object.Destroy(m);
                foreach (var m in velasVitrine.Values) if (m != null) UnityEngine.Object.Destroy(m);
            }
            sedas.Clear(); velasImperm.Clear(); velasVitrine.Clear(); basesImperm.Clear();
            modelos.Clear(); montagens.Clear(); folhaCima.Clear();
        }

        const float ALTURA = 0.608f, PONTA = 0.006f;   // escala de sempre (altura entre as pontas da antiga de 2 varetas), no modelo
        /// <summary>Quanto a seda/sacola brilham na própria cor (são translúcidas: contra o sol a cor acende).</summary>
        const float BRILHO_SEDA = 0.22f, BRILHO_SACOLA = 0.12f;
        // 11/11/2026 (Eduardo: "remova as pipas simples de 2 varetas [...] as que mais são usadas na vida real são as de 3 varetas"):
        // a clássica e a comprida (losango, 2 varetas) foram APAGADAS. 11/11/2026 (Eduardo: "são as que têm uns 70% dela de seda, aí o
        // resto é aberto mostrando a vareta na vertical e a linha que sustenta a armação [...] Fica somente o formato que eu acabei de
        // falar"): a raia hexagonal também saiu; a pipa de sempre é a QUADRADA (pentágono de seda + triângulo aberto no alto).
        public static readonly string[] Formatos = { "quadrada" };
        /// <summary>A pipa padrão (sem formato escolhido): quadrada de 3 varetas, bambu fino.</summary>
        public const string PADRAO = "quadrada_fina";
        /// <summary>Formato que não existe mais (ou vazio) → "quadrada"; um formato que existe fica.</summary>
        public static string NormalizarFormato(string formato) => Array.IndexOf(Formatos, formato) >= 0 ? formato : "quadrada";
        /// <summary>Modelo "&lt;formato&gt;_&lt;vareta&gt;" válido: vazio = <see cref="PADRAO"/>; formato de 2 varetas antigo → raia da mesma vareta.</summary>
        public static string Normalizar(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return PADRAO;
            int i = modelo.IndexOf('_');
            string f = i > 0 ? modelo.Substring(0, i) : modelo, v = i > 0 ? modelo.Substring(i + 1) : "fina";
            if (Array.IndexOf(Varetas, v) < 0) v = "fina";
            return NormalizarFormato(f) + "_" + v;
        }
        public static readonly string[] Varetas = { "fina", "grossa" };
        static readonly Dictionary<string, List<(Mesh malha, string chave)>[]> modelos = new Dictionary<string, List<(Mesh, string)>[]>();
        static readonly Dictionary<string, List<(string parte, Mesh malha, string chave)>> montagens = new Dictionary<string, List<(string, Mesh, string)>>();
        static Material seda, sedaQuadrada, vareta, linha, sacola, sedaRasgada;
        static readonly Dictionary<Color32, Material> sedas = new Dictionary<Color32, Material>();
        /// <summary>Malhas da folha de cima (o Tingir separa as duas folhas por aqui).</summary>
        static readonly HashSet<Mesh> folhaCima = new HashSet<Mesh>();
        static Mesh tira;
        static bool carregado;

        static void Carregar()
        {
            if (carregado) return;
            carregado = true;
            seda = Resources.Load<Material>("PipaRealista/mat/Pipa_seda");                       // o PLANADOR usa esta (intocado)
            sedaQuadrada = Resources.Load<Material>("PipaRealista/mat/Pipa_seda_quadrada");     // 11/11: sombra das 3 varetas da quadrada
            if (sedaQuadrada == null) sedaQuadrada = seda;
            vareta = Resources.Load<Material>("PipaRealista/mat/Pipa_vareta");
            linha = Resources.Load<Material>("PipaRealista/mat/Pipa_linha");
            sacola = Resources.Load<Material>("PipaRealista/mat/Pipa_sacola");
            sedaRasgada = Resources.Load<Material>("PipaRealista/mat/Pipa_seda_rasgada_quadrada");
            var t = Resources.Load<GameObject>("PipaRealista/Pipa_Tira");
            if (t != null)
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.name.StartsWith("Pipa_rabiola")) tira = mf.sharedMesh;
                }
        }

        /// <summary>"&lt;formato&gt;_&lt;vareta&gt;" (vazio ou formato que saiu = quadrada).</summary>
        public static string Modelo(string formato, string varetaTipo)
        {
            if (string.IsNullOrEmpty(varetaTipo)) varetaTipo = "fina";
            return Normalizar(NormalizarFormato(formato) + "_" + varetaTipo);
        }

        /// <summary>Qual peça é: cima, baixo, vareta, linha, rab0..rab2.</summary>
        static string Chave(string obj, string mat)
        {
            if (!string.IsNullOrEmpty(mat))
            {
                if (mat.StartsWith("Pipa_seda_cima")) return "cima";
                if (mat.StartsWith("Pipa_seda_baixo")) return "baixo";
                if (mat.StartsWith("Pipa_vareta")) return "vareta";
                if (mat.StartsWith("Pipa_linha")) return "linha";
                if (mat.StartsWith("Pipa_rabiola")) return "rab" + (char.IsDigit(mat[mat.Length - 1]) ? mat[mat.Length - 1] - '0' : 0);
            }
            int i = obj.LastIndexOf('_'); int n = 0;
            string b = obj;
            if (i > 0 && int.TryParse(obj.Substring(i + 1), out n)) b = obj.Substring(0, i); else n = 0;
            switch (b)
            {
                case "Papel": return n == 0 ? "cima" : "baixo";
                case "Armacao": case "Cruz": return n == 0 ? "vareta" : "linha";
                case "Soltas": return "vareta";
                case "Cabresto": return "linha";
                case "Rabiola": return n == 0 ? "linha" : "rab" + Mathf.Clamp(n - 1, 0, 2);
            }
            return "linha";
        }

        static List<(Mesh, string)>[] Lods(string modelo)
        {
            Carregar();
            modelo = Normalizar(modelo);
            if (modelos.TryGetValue(modelo, out var l)) return l;
            l = new List<(Mesh, string)>[3];
            for (int k = 0; k < 3; k++)
            {
                l[k] = new List<(Mesh, string)>();
                string nome = $"PipaRealista/Pipa_{modelo}_LOD{k}";
                var pf = Resources.Load<GameObject>(nome);
                if (pf == null) { Debug.LogError("[PipaRealista] falta Resources/" + nome); continue; }
                foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    string c = Chave(mf.name, mr != null && mr.sharedMaterial != null ? mr.sharedMaterial.name : "");
                    if (c == "cima") folhaCima.Add(mf.sharedMesh);
                    l[k].Add((mf.sharedMesh, c));
                }
            }
            modelos[modelo] = l;
            return l;
        }

        /// <summary>Material das varetas de bambu (compartilhado).</summary>
        public static Material Vareta { get { Carregar(); return vareta; } }

        // ------------------------------------------------------------------ 18/10/2026: velas impermeáveis (plástico / tecido)
        /// <summary>Quanto o plástico e o tecido acendem na própria cor contra o sol (translúcidos).</summary>
        const float BRILHO_PLASTICO = 0.05f, BRILHO_TECIDO = 0.08f;   // 18/10: plástico com 0,16 estourava (amarela sob a luz do teto)
        static readonly Dictionary<string, Material> basesImperm = new Dictionary<string, Material>();
        static readonly Dictionary<string, Material> velasImperm = new Dictionary<string, Material>();

        /// <summary>Formato ("quadrada") a partir do modelo "&lt;formato&gt;_&lt;vareta&gt;" (vazio ou antigo = quadrada).</summary>
        public static string FormatoDe(string modelo)
        {
            var n = Normalizar(modelo);
            return n.Substring(0, n.IndexOf('_'));
        }

        /// <summary>
        /// Material da vela na cor pedida: papel de seda (<see cref="Seda"/>), plástico liso (URP Lit transparente, liso e brilhante,
        /// fita adesiva na borda) ou tecido de guarda-chuva (trama fina no detalhe, bainha e costuras, acetinado). As texturas de
        /// borda são do formato (a linha da armação muda de lugar). Compartilhado entre as pipas iguais.
        /// </summary>
        // 11/11/2026 (ordem do Eduardo): o PLANADOR continua EXATAMENTE como era — ele chama Vela sem formato e usa as texturas de
        // borda da antiga pipa de 2 varetas (Impermeavel/mat/Pipa_plastico_classica e Pipa_tecido_classica). Por isso o padrão
        // daqui segue "classica"; as pipas montadas por Construir/Tingir passam o formato normalizado (quadrada).
        public static Material Vela(MaterialPipa tipo, Color c, string formato = "classica")
        {
            if (tipo == MaterialPipa.Papel) return Seda(c, formato);
            Carregar();
            if (string.IsNullOrEmpty(formato)) formato = "classica";
            string nb = (tipo == MaterialPipa.Plastico ? "Pipa_plastico_" : "Pipa_tecido_") + formato;
            string k = nb + "_" + ColorUtility.ToHtmlStringRGB(c);
            if (velasImperm.TryGetValue(k, out var m) && m != null) return m;
            if (!basesImperm.TryGetValue(nb, out var b) || b == null)
            {
                b = Resources.Load<Material>("PipaRealista/Impermeavel/mat/" + nb);
                if (b == null) { Debug.LogError("[PipaRealista] falta Resources/PipaRealista/Impermeavel/mat/" + nb); return Seda(c); }
                basesImperm[nb] = b;
            }
            m = new Material(b) { name = k };
            var cor = c;
            if (tipo == MaterialPipa.Plastico)
            {
                // plástico colorido deixa ver um pouco (varetas atrás); o fumê (cinza) é bem mais transparente.
                // No URP o fundo aparece sem tingir (não há transmissão colorida): alfa alto para a cor do plástico ficar forte
                Color.RGBToHSV(c, out _, out float sat, out _);
                cor.a = sat < 0.15f ? 0.88f : 0.94f;   // 18/10: "as pipas não podem sair desbotadas" (Eduardo)
            }
            else cor.a = 1f;
            m.SetColor("_BaseColor", cor);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", (Color)(new Vector4(c.r, c.g, c.b, 1f) * (tipo == MaterialPipa.Plastico ? BRILHO_PLASTICO : BRILHO_TECIDO)));
            velasImperm[k] = m;
            return m;
        }

        static readonly Dictionary<string, Material> velasVitrine = new Dictionary<string, Material>();
        /// <summary>
        /// 18/10/2026 (Eduardo: "as pipas não podem sair desbotadas"): vela para ícone/prévia/mão na loja. O plástico vira OPACO
        /// (mesma cor cheia, brilho, normal e fita), porque transparente sobre o fundo claro do cartão a cor saía lavada (vermelho
        /// virava salmão). Papel e tecido: o mesmo de <see cref="Vela"/>.
        /// </summary>
        public static Material VelaVitrine(MaterialPipa tipo, Color c, string formato = "classica")
        {
            var m0 = Vela(tipo, c, formato);
            if (tipo != MaterialPipa.Plastico) return m0;
            if (velasVitrine.TryGetValue(m0.name, out var m) && m != null) return m;
            m = new Material(m0) { name = m0.name + "_vitrine" };
            var cor = c; cor.a = 1f; m.SetColor("_BaseColor", cor);
            m.SetFloat("_Surface", 0f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 1f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 0f); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 0f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHAMODULATE_ON");
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetShaderPassEnabled("DepthOnly", true); m.SetShaderPassEnabled("ShadowCaster", true);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            velasVitrine[m0.name] = m;
            return m;
        }

        /// <summary>
        /// Material do papel de seda na cor pedida (compartilhado entre as pipas da mesma cor e formato). <paramref name="formato"/>
        /// "quadrada" = textura com a sombra das 3 varetas da quadrada; qualquer outro (o planador chama sem formato) = a de sempre.
        /// </summary>
        public static Material Seda(Color c, string formato = null)
        {
            Carregar();
            bool quad = formato == "quadrada";
            var k = (Color32)c; if (quad) k.a = 254;                                  // chave separada da seda de sempre
            if (sedas.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(quad ? sedaQuadrada : seda) { name = (quad ? "Pipa_seda_quadrada_" : "Pipa_seda_") + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * BRILHO_SEDA);   // seda translúcida brilha na cor contra o sol
            sedas[k] = m;
            return m;
        }

        /// <summary>Material novo de tira de sacola (rabiola) na cor pedida; quem recebe pode trocar a cor depois (_BaseColor).</summary>
        public static Material MaterialTira(Color c)
        {
            Carregar();
            var m = new Material(sacola) { name = "Pipa_sacola_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * BRILHO_SACOLA);
            return m;
        }

        /// <summary>Uma tira de sacola franzida no nó (13 cm no modelo), atravessada em X, ao longo da linha em Y.</summary>
        public static Mesh MalhaTira() { Carregar(); return tira; }

        /// <summary>
        /// Monta a pipa (LOD0/1/2 com LODGroup). <paramref name="cima"/>/<paramref name="baixo"/> = cores das duas folhas de seda.
        /// Com <paramref name="comRabiola"/> põe também a rabiola parada do modelo (pipa exposta, pendurada); a pipa que voa usa a
        /// rabiola com física da classe <see cref="Rabiola"/>. <paramref name="escalaRabiola"/> encolhe a rabiola parada (presa na
        /// ponta de baixo), para a pipa exposta na parede não arrastar 2 m de rabiola no chão.
        /// <paramref name="modelo"/> = "&lt;formato&gt;_&lt;vareta&gt;" (vazio = quadrada fina); <paramref name="imp"/> = imperfeições da pipa feita à mão.
        /// </summary>
        public static GameObject Construir(Color cima, Color baixo, bool comRabiola = false, Color[] coresRabiola = null, float escalaRabiola = 1f,
                                           string modelo = null, ImperfeicoesPipa imp = null, string simbolo = null,
                                           MaterialPipa material = MaterialPipa.Papel, bool vitrine = false)
        {
            Carregar();
            modelo = Normalizar(modelo);
            var lods = Lods(modelo);
            var g = new GameObject("Corpo") { layer = Tri.CamadaPipa };
            var mod = new GameObject("Modelo") { layer = Tri.CamadaPipa };
            mod.transform.SetParent(g.transform, false);
            float s = 1f / ALTURA;
            mod.transform.localScale = Vector3.one * s;
            mod.transform.localPosition = new Vector3(0f, -0.45f - PONTA * s, 0f);
            var mCima = vitrine ? VelaVitrine(material, cima, FormatoDe(modelo)) : Vela(material, cima, FormatoDe(modelo));
            var mBaixo = vitrine ? VelaVitrine(material, baixo, FormatoDe(modelo)) : Vela(material, baixo, FormatoDe(modelo));
            // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): a rabiola parada do modelo vira a de FITAS (RabiolaFitas, pendurada
            // na ponta de baixo, mesmo comprimento). 03/12/2026 (Eduardo: "exclui essa merda desses laços"): as tiras/laços antigos
            // nunca são desenhados; sem o modelo de fitas legível a pipa fica sem rabiola e o log avisa.
            bool fitas = comRabiola && RabiolaFitas.Disponivel;
            if (comRabiola && !fitas) Debug.LogError("[Rabiola] pipa sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)");
            float compRab = 0f;
            var lodsGrupo = new LOD[3];
            // 20/10/2026 (desempenho): no céu a pipa ocupa 3–8% da tela e ficava no LOD1 (19 mil triângulos × centenas de pipas);
            // o LOD2 (3,6 mil) entra abaixo de 8%; o corte continua em 0,2% como antes (as pipas no céu são a cara do jogo)
            float[] tela = { 0.25f, 0.08f, 0.002f };
            for (int l = 0; l < 3; l++)
            {
                var nivel = new GameObject("LOD" + l) { layer = Tri.CamadaPipa };
                nivel.transform.SetParent(mod.transform, false);
                var rs = new List<Renderer>();
                foreach (var (malha0, chave) in lods[l])
                {
                    var malha = malha0;
                    Material m;
                    string nome;
                    if (chave == "cima") { m = mCima; nome = "Vela"; }
                    else if (chave == "baixo") { m = mBaixo; nome = "Vela"; }
                    else if (chave == "vareta") { m = vareta; nome = "Varetas"; }
                    else if (chave.StartsWith("rab"))
                    {
                        if (fitas) compRab = Mathf.Max(compRab, PONTA - malha.bounds.min.y);   // 26/11 (T05): só a medida
                        continue;   // 03/12/2026: as tiras antigas nunca entram
                    }
                    else
                    {
                        // linha: a da armação/cabresto sempre; a da rabiola só com a rabiola parada (a malha da rabiola desce a 2 m)
                        if (fitas && malha.bounds.min.y < -0.5f) compRab = Mathf.Max(compRab, PONTA - malha.bounds.min.y);
                        if (malha.bounds.min.y < -0.5f) continue;   // 03/12/2026: a linha da rabiola antiga nunca entra (as fitas trazem a delas)
                        m = linha; nome = "Linha";
                    }
                    if (imp != null && !imp.Nenhuma && nome != "Rabiola" && malha.bounds.min.y > -0.5f) malha = Deformar(malha, chave, imp);
                    var o = new GameObject(nome) { layer = Tri.CamadaPipa };
                    o.transform.SetParent(nivel.transform, false);
                    if (nome == "Rabiola" || (nome == "Linha" && malha.bounds.min.y < -0.5f)) o.transform.localScale = Vector3.one * escalaRabiola;
                    o.AddComponent<MeshFilter>().sharedMesh = malha;
                    var mr = o.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = m;
                    rs.Add(mr);
                }
                // a mancha de cola só de perto (some no LOD1)
                if (l == 0 && imp != null && imp.cola > 0.01f)
                {
                    var c = ManchaCola(nivel.transform, lods[0], imp, cima, baixo);
                    if (c != null) rs.Add(c);
                }
                // de longe a sombra de uma pipa no céu não aparece no chão: só o LOD0 projeta sombra
                if (l > 0) foreach (var rr in rs) if (rr != null) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lodsGrupo[l] = new LOD(tela[l], rs.ToArray());
            }
            if (fitas)
            {
                // presa na ponta de baixo (y = PONTA no modelo); escalaRabiola encolhe só o comprimento (as fitas ficam do tamanho real);
                // o objeto se chama "Rabiola" como as tiras (PipaDecorativa.AjustarRabiola acha e encurta pela escala)
                var cor = coresRabiola != null && coresRabiola.Length > 0 ? coresRabiola[0] : cima;
                var cor2 = coresRabiola != null && coresRabiola.Length > 1 ? coresRabiola[1] : cor;
                var rf = RabiolaFitas.Criar(mod.transform, cor, 9f);
                if (rf != null)
                {
                    rf.gameObject.layer = Tri.CamadaPipa;
                    rf.transform.localPosition = new Vector3(0f, PONTA, 0f);
                    rf.transform.localScale = Vector3.one * escalaRabiola;
                    rf.Cores(cor, cor2);
                    rf.Pendurada(compRab > 0.05f ? compRab : 2f);
                    var rr = rf.GetComponent<Renderer>();
                    for (int l = 0; l < 3; l++)
                    {
                        var lista = new List<Renderer>(lodsGrupo[l].renderers) { rr };
                        lodsGrupo[l].renderers = lista.ToArray();
                    }
                }
            }
            var lg = g.AddComponent<LODGroup>();
            lg.SetLODs(lodsGrupo);
            lg.RecalculateBounds();
            if (!string.IsNullOrEmpty(simbolo)) SimboloPipa.Aplicar(g, simbolo, modelo);   // missão 2.3: recortes de seda colados
            return g;
        }

        /// <summary>
        /// A pipa na bancada (missão 2.2), em tamanho real e nos eixos do modelo: filhos Soltas (varetas cortadas, deitadas lado a lado),
        /// Cruz (amarradas, ainda retas), Armacao (com a linha: a de través arqueia), Papel, Cabresto e Rabiola. Quem chama liga a etapa.
        /// </summary>
        public static GameObject Montagem(string modelo, Color cima, Color baixo, Color[] coresRabiola, ImperfeicoesPipa imp, string simbolo = null)
        {
            Carregar();
            modelo = Normalizar(modelo);
            if (!montagens.TryGetValue(modelo, out var partes))
            {
                partes = new List<(string, Mesh, string)>();
                var pf = Resources.Load<GameObject>($"PipaRealista/Pipa_{modelo}_Montagem");
                if (pf == null) { Debug.LogError($"[PipaRealista] falta Resources/PipaRealista/Pipa_{modelo}_Montagem"); return null; }
                foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true))
                {
                    int i = mf.name.LastIndexOf('_');
                    string parte = i > 0 && int.TryParse(mf.name.Substring(i + 1), out _) ? mf.name.Substring(0, i) : mf.name;
                    string c = Chave(mf.name, "");
                    if (c == "cima") folhaCima.Add(mf.sharedMesh);
                    partes.Add((parte, mf.sharedMesh, c));
                }
                montagens[modelo] = partes;
            }
            var g = new GameObject("Pipa_montagem");
            var mats = new Dictionary<string, Material> { { "cima", Seda(cima, FormatoDe(modelo)) }, { "baixo", Seda(baixo, FormatoDe(modelo)) }, { "vareta", vareta }, { "linha", linha } };
            var raizes = new Dictionary<string, Transform>();
            bool temRab = false; var bRab = new Bounds();
            foreach (var (parte, malha0, chave) in partes)
            {
                if (!raizes.TryGetValue(parte, out var r)) { r = new GameObject(parte).transform; r.SetParent(g.transform, false); raizes[parte] = r; }
                var malha = malha0;
                // 03/12/2026 (Eduardo: "exclui essa merda desses laços"): a rabiola da bancada é a de FITAS; as tiras antigas não entram
                if (parte == "Rabiola") { if (!temRab) { bRab = malha0.bounds; temRab = true; } else bRab.Encapsulate(malha0.bounds); continue; }
                // a assimetria nasce no corte: as varetas soltas já saem com ela (deitadas, o eixo delas é o X do modelo)
                if (imp != null && !imp.Nenhuma && parte != "Rabiola") malha = Deformar(malha, chave, imp);
                var o = new GameObject(chave == "cima" || chave == "baixo" ? "Vela" : chave);
                o.transform.SetParent(r, false);
                o.AddComponent<MeshFilter>().sharedMesh = malha;
                o.AddComponent<MeshRenderer>().sharedMaterial = mats[chave];
            }
            if (temRab && raizes.TryGetValue("Rabiola", out var raizRab))
            {
                var cor = coresRabiola != null && coresRabiola.Length > 0 ? coresRabiola[0] : Color.white;
                var cor2 = coresRabiola != null && coresRabiola.Length > 1 ? coresRabiola[1] : cor;
                float comp = Mathf.Max(0.3f, bRab.size.y);
                var rf = RabiolaFitas.Criar(raizRab, cor, comp);
                if (rf != null)
                {
                    rf.transform.localPosition = new Vector3(bRab.center.x, bRab.max.y, bRab.center.z);
                    rf.Cores(cor, cor2);
                    rf.Pendurada(comp);
                }
                else Debug.LogError("[Rabiola] bancada sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)");
            }
            if (imp != null && imp.cola > 0.01f && raizes.TryGetValue("Papel", out var pap))
            {
                var lista = new List<(Mesh, string)>();
                foreach (var (parte, malha, chave) in partes) if (parte == "Papel") lista.Add((malha, chave));
                ManchaCola(pap, lista, imp, cima, baixo);
            }
            if (!string.IsNullOrEmpty(simbolo)) SimboloPipa.Aplicar(g, simbolo, modelo);
            return g;
        }

        // ------------------------------------------------------------------ imperfeições na malha
        /// <summary>Cópia da malha com as imperfeições (assimetria em X; rugas a mais na folha de cima).</summary>
        static Mesh Deformar(Mesh orig, string chave, ImperfeicoesPipa imp)
        {
            var m = UnityEngine.Object.Instantiate(orig);
            m.name = orig.name + "_feita_a_mao";
            var v = m.vertices;
            float a = imp.assimetria;
            float r = chave == "cima" ? imp.rugas : 0f;
            var b = orig.bounds;
            // rugas: papel colado fora do alinhamento — vincos tortos subindo para a frente (+Z) num canto da folha (nunca para trás:
            // atrás estão as varetas e a linha)
            float cx = b.center.x + b.extents.x * 0.45f, cy = b.min.y + b.size.y * 0.35f;
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i];
                if (Mathf.Abs(a) > 1e-5f) p.x *= 1f + a * Mathf.Sign(p.x);
                if (r > 0f)
                {
                    float d2 = ((p.x - cx) * (p.x - cx) + (p.y - cy) * (p.y - cy)) / (0.07f * 0.07f);
                    float onda = 0.5f + 0.5f * Mathf.Sin((p.x * 0.82f + p.y * 0.57f) * 150f + Mathf.Sin(p.y * 40f) * 1.5f);
                    p.z += r * 0.0028f * Mathf.Exp(-d2) * onda * onda;
                }
                v[i] = p;
            }
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            if (folhaCima.Contains(orig)) folhaCima.Add(m);
            return m;
        }

        /// <summary>Mancha de cola seca no papel (mais escura e lisa), colada na superfície da folha ao lado da vareta do meio.</summary>
        static Renderer ManchaCola(Transform pai, List<(Mesh malha, string chave)> pecas, ImperfeicoesPipa imp, Color cima, Color baixo)
        {
            Mesh folha = null;
            foreach (var (malha, chave) in pecas) if (chave == "baixo") { folha = malha; break; }
            if (folha == null) return null;
            var vs = folha.vertices;
            var b = folha.bounds;
            // na folha de baixo, 2 cm ao lado da vareta vertical, um terço abaixo do cruzamento
            float x0 = 0.018f * (1f + imp.assimetria), y0 = b.max.y - b.size.y * 0.32f;
            float raio = 0.008f + 0.014f * Mathf.Clamp01(imp.cola);
            const int NA = 18, NR = 5;
            var pts = new List<Vector3>(); var tri = new List<int>(); var uv = new List<Vector2>();
            // altura do papel em cada ponto da mancha: vértice mais perto da folha (só os da frente)
            float Z(float x, float y)
            {
                float melhor = 9f, z = 0f;
                for (int i = 0; i < vs.Length; i++)
                {
                    float dx = vs[i].x - x, dy = vs[i].y - y; float d = dx * dx + dy * dy;
                    if (d < melhor || (Mathf.Abs(d - melhor) < 1e-7f && vs[i].z > z)) { melhor = d; z = vs[i].z; }
                }
                return z;
            }
            pts.Add(new Vector3(x0, y0, Z(x0, y0) + 0.0005f)); uv.Add(new Vector2(0.4f, 0.3f));
            for (int k = 1; k <= NR; k++)
                for (int a = 0; a < NA; a++)
                {
                    float ang = a * Mathf.PI * 2f / NA;
                    // contorno irregular (cola escorrida para baixo)
                    float rr = raio * k / NR * (1f + 0.22f * Mathf.Sin(ang * 3f + 1.1f) + 0.12f * Mathf.Sin(ang * 7f)) * (Mathf.Sin(ang) < 0f ? 1.25f : 1f);
                    float x = x0 + Mathf.Cos(ang) * rr * 0.8f, y = y0 + Mathf.Sin(ang) * rr;
                    pts.Add(new Vector3(x, y, Z(x, y) + 0.0005f)); uv.Add(new Vector2(0.4f + (x - x0) * 3f, 0.3f + (y - y0) * 3f));
                }
            for (int a = 0; a < NA; a++) tri.AddRange(new[] { 0, 1 + (a + 1) % NA, 1 + a });
            for (int k = 1; k < NR; k++)
                for (int a = 0; a < NA; a++)
                {
                    int i0 = 1 + (k - 1) * NA + a, i1 = 1 + (k - 1) * NA + (a + 1) % NA, j0 = i0 + NA, j1 = i1 + NA;
                    tri.AddRange(new[] { i0, i1, j0, i1, j1, j0 });
                }
            var m = new Mesh { name = "mancha_cola" };
            m.SetVertices(pts); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            var n = m.normals; for (int i = 0; i < n.Length; i++) if (n[i].z < 0f) n[i] = -n[i];   // de frente para fora
            m.normals = n;
            // o lado das faces: a frente da pipa é +Z
            var t = m.triangles;
            if (Vector3.Cross(pts[t[1]] - pts[t[0]], pts[t[2]] - pts[t[0]]).z < 0f)
                for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            m.triangles = t;
            m.RecalculateTangents(); m.RecalculateBounds();
            var o = new GameObject("Cola") { layer = Tri.CamadaPipa };
            o.transform.SetParent(pai, false);
            o.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = o.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialCola(baixo);
            return mr;
        }

        static Material MaterialCola(Color papel)
        {
            var m = new Material(Seda(papel)) { name = "Pipa_cola" };
            // cola seca na seda: só um pouco mais escura (o papel fica menos translúcido) e mais lisa, com brilho
            var c = papel * 0.9f; c.a = 1f;
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", c * BRILHO_SEDA * 0.8f);
            m.SetFloat("_Smoothness", 0.5f);
            return m;
        }

        /// <summary>Troca a cor (e o material: papel, plástico ou tecido) das folhas de uma pipa montada por <see cref="Construir"/> ou <see cref="Montagem"/>.</summary>
        public static void Tingir(GameObject corpo, Color cima, Color baixo, MaterialPipa material = MaterialPipa.Papel, string modelo = null)
        {
            if (corpo == null) return;
            var mC = Vela(material, cima, FormatoDe(modelo)); var mB = Vela(material, baixo, FormatoDe(modelo));
            foreach (var mf in corpo.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mf.name == "Cola") { mr.sharedMaterial = MaterialCola(baixo); continue; }
                if (mf.name != "Vela") continue;
                mr.sharedMaterial = folhaCima.Contains(mf.sharedMesh) ? mC : mB;
            }
        }

        /// <summary>A pipa rasgada (encomenda do conserto, missão 2.1), verde e branca, com a rabiola: modelo de perto só.
        /// 11/11/2026: a quadrada de 3 varetas rasgada (Pipa_quadrada_Rasgada.glb, aprovada pelo Eduardo).</summary>
        public static GameObject Rasgada()
        {
            Carregar();
            var pf = Resources.Load<GameObject>("PipaRealista/Pipa_quadrada_Rasgada");
            if (pf == null) return null;
            var g = UnityEngine.Object.Instantiate(pf);
            g.name = "Pipa_rasgada";
            bool temSacola = false; var bSacola = new Bounds();
            foreach (var mr in g.GetComponentsInChildren<MeshRenderer>(true))
            {
                var n = mr.sharedMaterial != null ? mr.sharedMaterial.name : "";
                if (n.StartsWith("PipaC_rasgada")) mr.sharedMaterial = sedaRasgada;
                else if (n.StartsWith("Pipa_vareta")) mr.sharedMaterial = vareta;
                else if (n.StartsWith("Pipa_linha")) mr.sharedMaterial = linha;
                else if (n.StartsWith("Pipa_sacola"))
                {
                    // 03/12/2026 (Eduardo: "exclui essa merda desses laços"): as tiras de sacola do modelo nunca aparecem; no lugar,
                    // a rabiola de FITAS verde e branca pendurada de onde elas começavam, do mesmo comprimento
                    if (!temSacola) { bSacola = mr.bounds; temSacola = true; } else bSacola.Encapsulate(mr.bounds);
                    mr.enabled = false;
                }
            }
            if (temSacola)
            {
                float comp = Mathf.Max(0.3f, bSacola.size.y);
                var rf = RabiolaFitas.Criar(g.transform, new Color(0.12f, 0.58f, 0.22f), comp);
                if (rf != null)
                {
                    rf.transform.position = new Vector3(bSacola.center.x, bSacola.max.y, bSacola.center.z);
                    rf.Cores(new Color(0.12f, 0.58f, 0.22f), new Color(0.95f, 0.95f, 0.95f));
                    rf.Pendurada(comp);
                }
                else Debug.LogError("[Rabiola] pipa rasgada sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)");
            }
            return g;
        }
    }
}
