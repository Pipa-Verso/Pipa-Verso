import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()
def rep(a, b, n=1):
    global s
    c = s.count(a)
    assert c == n, (a[:80], c)
    s = s.replace(a, b)

rep('''        public static readonly string[] Formatos = { "classica", "comprida", "raia" };''', '''        // 11/11/2026 (Eduardo: "remova as pipas simples de 2 varetas [...] as que mais são usadas na vida real são as de 3 varetas"):
        // a clássica e a comprida (losango, vertical + 1 travessa = 2 varetas) foram APAGADAS; a pipa de sempre é a raia (hexágono,
        // vertical + 2 diagonais arqueadas = 3 varetas). Saves/escolhas antigas com "classica"/"comprida" viram a raia (Normalizar).
        public static readonly string[] Formatos = { "raia" };
        /// <summary>A pipa padrão (sem formato escolhido): raia de 3 varetas, bambu fino.</summary>
        public const string PADRAO = "raia_fina";
        /// <summary>Formato antigo (2 varetas, apagado) ou vazio → "raia"; um formato que existe fica.</summary>
        public static string NormalizarFormato(string formato) => Array.IndexOf(Formatos, formato) >= 0 ? formato : "raia";
        /// <summary>Modelo "&lt;formato&gt;_&lt;vareta&gt;" válido: vazio = <see cref="PADRAO"/>; formato de 2 varetas antigo → raia da mesma vareta.</summary>
        public static string Normalizar(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return PADRAO;
            int i = modelo.IndexOf('_');
            string f = i > 0 ? modelo.Substring(0, i) : modelo, v = i > 0 ? modelo.Substring(i + 1) : "fina";
            if (Array.IndexOf(Varetas, v) < 0) v = "fina";
            return NormalizarFormato(f) + "_" + v;
        }''')
rep('''        /// <summary>"classica_fina" (ou vazio) = a pipa aprovada; senão "&lt;formato&gt;_&lt;vareta&gt;".</summary>
        public static string Modelo(string formato, string varetaTipo)
        {
            if (string.IsNullOrEmpty(formato)) formato = "classica";
            if (string.IsNullOrEmpty(varetaTipo)) varetaTipo = "fina";
            return formato + "_" + varetaTipo;
        }''', '''        /// <summary>"&lt;formato&gt;_&lt;vareta&gt;" (vazio = raia fina; formato de 2 varetas antigo = raia).</summary>
        public static string Modelo(string formato, string varetaTipo)
        {
            if (string.IsNullOrEmpty(varetaTipo)) varetaTipo = "fina";
            return Normalizar(NormalizarFormato(formato) + "_" + varetaTipo);
        }''')
rep('''            Carregar();
            if (modelos.TryGetValue(modelo, out var l)) return l;''', '''            Carregar();
            modelo = Normalizar(modelo);
            if (modelos.TryGetValue(modelo, out var l)) return l;''')
rep('''                string nome = modelo == "classica_fina" ? "PipaRealista/Pipa_LOD" + k : $"PipaRealista/Pipa_{modelo}_LOD{k}";''', '''                string nome = $"PipaRealista/Pipa_{modelo}_LOD{k}";''')
rep('''        /// <summary>Formato ("classica", "comprida", "raia") a partir do modelo "&lt;formato&gt;_&lt;vareta&gt;".</summary>
        public static string FormatoDe(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return "classica";
            int i = modelo.IndexOf('_');
            var f = i > 0 ? modelo.Substring(0, i) : modelo;
            return Array.IndexOf(Formatos, f) >= 0 ? f : "classica";
        }''', '''        /// <summary>Formato ("raia") a partir do modelo "&lt;formato&gt;_&lt;vareta&gt;" (vazio ou antigo = raia).</summary>
        public static string FormatoDe(string modelo)
        {
            var n = Normalizar(modelo);
            return n.Substring(0, n.IndexOf('_'));
        }

        /// <summary>
        /// Texturas de borda da pipa do PLANADOR (Planador.cs): a malha dele (Resources/pipa_planador.json, animação aprovada em 05/10)
        /// ainda tem o contorno e o UV da antiga pipa de 2 varetas; só ela usa Impermeavel/mat/Pipa_plastico_planador e
        /// Pipa_tecido_planador. Sai quando o planador ganhar a raia (modelo novo, precisa da aprovação do Eduardo).
        /// </summary>
        public const string FORMATO_PLANADOR = "planador";''')
rep('''        public static Material Vela(MaterialPipa tipo, Color c, string formato = "classica")
        {
            if (tipo == MaterialPipa.Papel) return Seda(c);
            Carregar();
            if (string.IsNullOrEmpty(formato)) formato = "classica";''', '''        public static Material Vela(MaterialPipa tipo, Color c, string formato = null)
        {
            if (tipo == MaterialPipa.Papel) return Seda(c);
            Carregar();
            if (formato != FORMATO_PLANADOR) formato = NormalizarFormato(formato);''')
rep('''        public static Material VelaVitrine(MaterialPipa tipo, Color c, string formato = "classica")''', '''        public static Material VelaVitrine(MaterialPipa tipo, Color c, string formato = null)''')
rep('''            Carregar();
            if (string.IsNullOrEmpty(modelo)) modelo = "classica_fina";
            var lods = Lods(modelo);''', '''            Carregar();
            modelo = Normalizar(modelo);
            var lods = Lods(modelo);''')
rep('''            Carregar();
            if (!montagens.TryGetValue(modelo, out var partes))''', '''            Carregar();
            modelo = Normalizar(modelo);
            if (!montagens.TryGetValue(modelo, out var partes))''')
rep('''    /// Pipa_LOD0 (de perto, ~113 mil triângulos), Pipa_LOD1 (~19 mil) e Pipa_LOD2 (~3,6 mil, longe no céu) — a mesma pipa e
    /// as mesmas texturas; papel e rabiola com textura neutra, tingidos aqui pela cor da pipa (_BaseColor).
    /// Missão 2.2 (formatos aprovados em 17/10): Pipa_&lt;formato&gt;_&lt;vareta&gt;_LOD0/1/2 (classica, comprida, raia × fina, grossa;
    /// a clássica fina continua Pipa_LOD*) e Pipa_&lt;formato&gt;_&lt;vareta&gt;_Montagem (a pipa por etapa na bancada).''', '''    /// Pipa_&lt;formato&gt;_&lt;vareta&gt;_LOD0 (de perto), _LOD1 e _LOD2 (longe no céu) — a mesma pipa e as mesmas texturas; papel e
    /// rabiola com textura neutra, tingidos aqui pela cor da pipa (_BaseColor). 11/11/2026: formato só a raia (3 varetas; as de
    /// 2 varetas foram apagadas) × vareta fina/grossa; Pipa_&lt;formato&gt;_&lt;vareta&gt;_Montagem = a pipa por etapa na bancada.''')
rep('''    /// da clássica em escala 1 (os outros formatos na mesma escala: a comprida é mais alta, a raia um pouco); quem chama escala o Corpo.''', '''    /// da antiga pipa de 2 varetas em escala 1 (a raia, na mesma escala, é 3 % mais alta); quem chama escala o Corpo.''')
rep('''        const float ALTURA = 0.608f, PONTA = 0.006f;   // entre as pontas da linha da armação da clássica, no modelo''', '''        const float ALTURA = 0.608f, PONTA = 0.006f;   // escala de sempre (altura entre as pontas da antiga de 2 varetas), no modelo''')
rep('''(vazio = clássica fina)''', '''(vazio = raia fina)''')
open(p, 'w', encoding='utf-8').write(s)
print("ok")
