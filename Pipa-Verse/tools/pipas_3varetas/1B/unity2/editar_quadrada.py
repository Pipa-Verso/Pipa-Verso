# 11/11/2026 (agente 1B): troca a raia hexagonal pela QUADRADA brasileira de 3 varetas nas cópias unity2/Scripts (base = Assets atual,
# guardado em antes2). Mantém o fim de linha de cada arquivo.
import sys
D = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/unity2/Scripts/"
def ed(arq, pares):
    raw = open(D + arq, "rb").read(); crlf = b"\r\n" in raw
    s = raw.decode("utf-8").replace("\r\n", "\n")
    for a, b in pares:
        c = s.count(a); assert c == 1, (arq, a[:80], c); s = s.replace(a, b)
    if crlf: s = s.replace("\n", "\r\n")
    open(D + arq, "wb").write(s.encode("utf-8"))

ed("PipaRealista.cs", [
 ('''    /// rabiola com textura neutra, tingidos aqui pela cor da pipa (_BaseColor). 11/11/2026: formato só a raia (3 varetas; as de
    /// 2 varetas foram apagadas) × vareta fina/grossa; Pipa_&lt;formato&gt;_&lt;vareta&gt;_Montagem = a pipa por etapa na bancada.''',
  '''    /// rabiola com textura neutra, tingidos aqui pela cor da pipa (_BaseColor). 11/11/2026 (Eduardo): formato só a QUADRADA brasileira
    /// de 3 varetas (vertical passando acima da seda + 2 travessas; triângulo aberto no alto) × vareta fina/grossa; a clássica, a
    /// comprida e a raia hexagonal foram apagadas. Pipa_&lt;formato&gt;_&lt;vareta&gt;_Montagem = a pipa por etapa na bancada.'''),
 ('''    /// da antiga pipa de 2 varetas em escala 1 (a raia, na mesma escala, é 3 % mais alta); quem chama escala o Corpo.''',
  '''    /// da antiga pipa de 2 varetas em escala 1 (a quadrada, na mesma escala, vai 11 % mais alto: a ponta da vareta); quem chama escala o Corpo.'''),
 ('''        // a clássica e a comprida (losango, vertical + 1 travessa = 2 varetas) foram APAGADAS; a pipa de sempre é a raia (hexágono,
        // vertical + 2 diagonais arqueadas = 3 varetas). Saves/escolhas antigas com "classica"/"comprida" viram a raia (Normalizar).
        public static readonly string[] Formatos = { "raia" };
        /// <summary>A pipa padrão (sem formato escolhido): raia de 3 varetas, bambu fino.</summary>
        public const string PADRAO = "raia_fina";
        /// <summary>Formato antigo (2 varetas, apagado) ou vazio → "raia"; um formato que existe fica.</summary>
        public static string NormalizarFormato(string formato) => Array.IndexOf(Formatos, formato) >= 0 ? formato : "raia";''',
  '''        // a clássica e a comprida (losango, 2 varetas) foram APAGADAS. 11/11/2026 (Eduardo: "são as que têm uns 70% dela de seda, aí o
        // resto é aberto mostrando a vareta na vertical e a linha que sustenta a armação [...] Fica somente o formato que eu acabei de
        // falar"): a raia hexagonal também saiu; a pipa de sempre é a QUADRADA (pentágono de seda + triângulo aberto no alto).
        public static readonly string[] Formatos = { "quadrada" };
        /// <summary>A pipa padrão (sem formato escolhido): quadrada de 3 varetas, bambu fino.</summary>
        public const string PADRAO = "quadrada_fina";
        /// <summary>Formato que não existe mais (ou vazio) → "quadrada"; um formato que existe fica.</summary>
        public static string NormalizarFormato(string formato) => Array.IndexOf(Formatos, formato) >= 0 ? formato : "quadrada";'''),
 ('''        /// <summary>"&lt;formato&gt;_&lt;vareta&gt;" (vazio = raia fina; formato de 2 varetas antigo = raia).</summary>''',
  '''        /// <summary>"&lt;formato&gt;_&lt;vareta&gt;" (vazio ou formato que saiu = quadrada).</summary>'''),
 ('''        static Material seda, vareta, linha, sacola, sedaRasgada;''', '''        static Material seda, sedaQuadrada, vareta, linha, sacola, sedaRasgada;'''),
 ('''            seda = Resources.Load<Material>("PipaRealista/mat/Pipa_seda");''',
  '''            seda = Resources.Load<Material>("PipaRealista/mat/Pipa_seda");                       // o PLANADOR usa esta (intocado)
            sedaQuadrada = Resources.Load<Material>("PipaRealista/mat/Pipa_seda_quadrada");     // 11/11: sombra das 3 varetas da quadrada
            if (sedaQuadrada == null) sedaQuadrada = seda;'''),
 ('''            sedaRasgada = Resources.Load<Material>("PipaRealista/mat/Pipa_seda_rasgada");''',
  '''            sedaRasgada = Resources.Load<Material>("PipaRealista/mat/Pipa_seda_rasgada_quadrada");'''),
 ('''        /// <summary>Formato ("raia") a partir do modelo "&lt;formato&gt;_&lt;vareta&gt;" (vazio ou antigo = raia).</summary>''',
  '''        /// <summary>Formato ("quadrada") a partir do modelo "&lt;formato&gt;_&lt;vareta&gt;" (vazio ou antigo = quadrada).</summary>'''),
 ('''        // daqui segue "classica"; as pipas montadas por Construir/Tingir passam o formato normalizado (raia).''',
  '''        // daqui segue "classica"; as pipas montadas por Construir/Tingir passam o formato normalizado (quadrada).'''),
 ('''            if (tipo == MaterialPipa.Papel) return Seda(c);
            Carregar();
            if (string.IsNullOrEmpty(formato)) formato = "classica";''',
  '''            if (tipo == MaterialPipa.Papel) return Seda(c, formato);
            Carregar();
            if (string.IsNullOrEmpty(formato)) formato = "classica";'''),
 ('''        /// <summary>Material do papel de seda na cor pedida (compartilhado entre as pipas da mesma cor).</summary>
        public static Material Seda(Color c)
        {
            Carregar();
            var k = (Color32)c;
            if (sedas.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(seda) { name = "Pipa_seda_" + ColorUtility.ToHtmlStringRGB(c) };''',
  '''        /// <summary>
        /// Material do papel de seda na cor pedida (compartilhado entre as pipas da mesma cor e formato). <paramref name="formato"/>
        /// "quadrada" = textura com a sombra das 3 varetas da quadrada; qualquer outro (o planador chama sem formato) = a de sempre.
        /// </summary>
        public static Material Seda(Color c, string formato = null)
        {
            Carregar();
            bool quad = formato == "quadrada";
            var k = (Color32)c; if (quad) k.a = 254;                                  // chave separada da seda de sempre
            if (sedas.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(quad ? sedaQuadrada : seda) { name = (quad ? "Pipa_seda_quadrada_" : "Pipa_seda_") + ColorUtility.ToHtmlStringRGB(c) };'''),
 ('''(vazio = raia fina)''', '''(vazio = quadrada fina)'''),
 ('''            var mats = new Dictionary<string, Material> { { "cima", Seda(cima) }, { "baixo", Seda(baixo) }, { "vareta", vareta }, { "linha", linha } };''',
  '''            var mats = new Dictionary<string, Material> { { "cima", Seda(cima, FormatoDe(modelo)) }, { "baixo", Seda(baixo, FormatoDe(modelo)) }, { "vareta", vareta }, { "linha", linha } };'''),
 ('''        /// <summary>A pipa rasgada (encomenda do conserto, missão 2.1), verde e branca, com a rabiola: modelo de perto só.</summary>
        public static GameObject Rasgada()
        {
            Carregar();
            var pf = Resources.Load<GameObject>("PipaRealista/Pipa_Rasgada");''',
  '''        /// <summary>A pipa rasgada (encomenda do conserto, missão 2.1), verde e branca, com a rabiola: modelo de perto só.
        /// 11/11/2026: a quadrada de 3 varetas rasgada (Pipa_quadrada_Rasgada.glb, aprovada pelo Eduardo).</summary>
        public static GameObject Rasgada()
        {
            Carregar();
            var pf = Resources.Load<GameObject>("PipaRealista/Pipa_quadrada_Rasgada");'''),
 ('''                if (n.StartsWith("PipaC_rasgada_seda")) mr.sharedMaterial = sedaRasgada;''',
  '''                if (n.StartsWith("PipaC_rasgada")) mr.sharedMaterial = sedaRasgada;'''),
])
ed("JogoCapitulo2Construcao.cs", [
 ('''        // 11/11/2026 (Eduardo): as pipas de 2 varetas (clássica e comprida) saíram do jogo; só a raia (3 varetas)
        static readonly Dictionary<string, float> AlturaFormato = new Dictionary<string, float> { { "raia", 0.64f } };''',
  '''        // 11/11/2026 (Eduardo): só a quadrada de 3 varetas (a clássica, a comprida e a raia hexagonal saíram)
        static readonly Dictionary<string, float> AlturaFormato = new Dictionary<string, float> { { "quadrada", 0.69f } };'''),
 ('''? h : 0.64f;''', '''? h : 0.69f;'''),
 ('''                // 11/11/2026 (Eduardo: pipa de 3 varetas é a da vida real): o formato é sempre a raia — sem a pergunta''',
  '''                // 11/11/2026 (Eduardo: pipa de 3 varetas é a da vida real): o formato é sempre a quadrada — sem a pergunta'''),
 ('''            // 11/11/2026: vazio ou formato antigo de 2 varetas (save de antes) → raia''',
  '''            // 11/11/2026: vazio ou formato que saiu (save de antes) → quadrada'''),
 ('''            int nVaretas = f == "raia" ? 3 : 2, nPontas = f == "raia" ? 6 : 4;''',
  '''            // quadrada: vertical + 2 travessas; a linha passa nas 6 pontas (as 4 das travessas, o bico e a ponta de cima da vertical)
            int nVaretas = f == "quadrada" || f == "raia" ? 3 : 2, nPontas = f == "quadrada" || f == "raia" ? 6 : 4;'''),
 ('''nVaretas == 3 ? "amarrar as três varetas no meio" : "amarrar as varetas em cruz"''',
  '''f == "quadrada" ? "amarrar as travessas na vertical" : nVaretas == 3 ? "amarrar as três varetas no meio" : "amarrar as varetas em cruz"'''),
])
ed("JogoCapitulo2Corre.cs", [('''? a : 0.64f;''', '''? a : 0.69f;''')])
ed("JogoCapitulo2Assinatura.cs", [
 ('''        /// <summary>Altura do cruzamento no mapa do papel (onde a folha de cima encontra a de baixo). 11/11/2026: só a raia (3 varetas).</summary>
        static float VCruz(string formato) => 0.32f / 0.66f;''',
  '''        /// <summary>Altura da emenda no mapa do papel (onde a folha de cima encontra a de baixo: a travessa de baixo da quadrada).</summary>
        static float VCruz(string formato) => 0.177f / 0.71f;'''),
])
ed("SimboloPipa.cs", [
 ('''        /// (3 varetas); modelo vazio ou de 2 varetas antigo = raia (<see cref="PipaRealista.Normalizar"/>).</summary>
        public static Vector2 Mapa(string modelo) => new Vector2(0.54f, 0.66f);''',
  '''        /// (11/11: só a quadrada de 3 varetas — largura 0,52 e ponta da vareta 0,69).</summary>
        public static Vector2 Mapa(string modelo) => new Vector2(0.54f, 0.71f);'''),
])
ed("JogoEquipamento.cs", [
 ('''As escolhas mudam um pouco o voo (proposta aprovada): raia com mais força,''', '''As escolhas mudam um pouco o voo (proposta aprovada): a quadrada com mais força,'''),
 ('''            if (PipaRealista.NormalizarFormato(p.formato) == "raia") forca *= 1.08f;   // 11/11/2026: só a raia (a comprida, de 2 varetas, saiu)''',
  '''            if (PipaRealista.NormalizarFormato(p.formato) == "quadrada") forca *= 1.08f;   // 11/11/2026: só a quadrada'''),
])
ed("Historia/Equipamento.cs", [
 ('''Vazio = a pipa padrão (raia fina, cor da skin).''', '''Vazio = a pipa padrão (quadrada fina, cor da skin).'''),
 ('''        /// <summary>raia (11/11/2026: só a de 3 varetas; "classica"/"comprida" de saves antigos viram "raia" ao carregar)</summary>''',
  '''        /// <summary>quadrada (11/11/2026: só a quadrada de 3 varetas)</summary>'''),
])
# save: o Eduardo mandou ignorar (saves de desenvolvimento) — sai a migração
ed("Demo/EstadoDemo.cs", [('''                if (MigrarPipas3Varetas(e)) migrar = true;   // 11/11/2026: pipas de 2 varetas → raia (3 varetas)\n''', '')])
s = open(D + "Demo/EstadoDemo.cs", "rb").read().decode("utf-8"); crlf = "\r\n" in s; s = s.replace("\r\n", "\n")
i = s.index("        /// <summary>11/11/2026: skin de losango de 2 varetas"); j = s.index("        public void MigrarEquipamento()")
s = s[:i] + s[j:]
if crlf: s = s.replace("\n", "\r\n")
open(D + "Demo/EstadoDemo.cs", "wb").write(s.encode("utf-8"))
# pipas de cenário: rabiola em todas ("coloca rabiola em todas"); as que não tinham ganham uma curta (30 %)
ed("PipaDecorativa.cs", [
 ('''            var g = PipaRealista.Construir(cima, baixo, comRabiola, coresRabiola, escalaRabiola, material: material);''',
  '''            // 11/11/2026 (Eduardo: "coloca rabiola em todas"): toda pipa de cenário tem rabiola; a que não tinha ganha uma curta
            var g = PipaRealista.Construir(cima, baixo, true, coresRabiola, comRabiola ? escalaRabiola : 0.3f, material: material);'''),
])
print("ok")
