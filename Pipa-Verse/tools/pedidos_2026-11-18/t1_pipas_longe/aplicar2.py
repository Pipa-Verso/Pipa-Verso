# T1 rodada 2: checagem de distância a cada PASSOS_DESCARGA passos (escalonada por criança), "presa" só na borda
import sys, io
p = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs"
t = io.open(p, encoding="utf-8-sig").read(); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
def tr(a, b):
    global t
    if t.count(a) != 1: sys.exit("ÂNCORA %d: %r" % (t.count(a), a[:70]))
    t = t.replace(a, b)
tr("""            public bool emCruz, serra;
""", """            public bool emCruz, serra;
            /// <summary>18/11/2026 (T1): passos até medir de novo a distância da vista (CuidarDescarga) e a última medida (m).</summary>
            public int passoDescarga; public float distVista;
""")
tr("""                var e = new Empinador { go = raiz, p = p, movel = mv, kite = kite, bot = bot, posto = pos, nome = nome, grupo = grupo };
""", """                var e = new Empinador { go = raiz, p = p, movel = mv, kite = kite, bot = bot, posto = pos, nome = nome, grupo = grupo,
                    passoDescarga = praca_.Count % PASSOS_DESCARGA };   // 18/11/2026 (T1): a medida da distância escalonada entre as crianças
""")
tr("""            if (!DescarregarLonge) { if (k.Descarregada) k.Descarregar(false); k.LinhaPx = Pipa.LINHA_PX; return false; }
            bool presa = emCorte || e.correndo || e.pegandoDur > 0f || k.EngateEm != null || k.Embolada
                         || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k);
            float d = DistanciaVista(e), entra = PipasRaioEntra;
""", """            if (!DescarregarLonge) { if (k.Descarregada) k.Descarregar(false); k.LinhaPx = Pipa.LINHA_PX; return false; }
            // a distância muda pouco entre passos: medida a cada PASSOS_DESCARGA (0,16 s; de bike ~2 m, bem dentro da histerese);
            // corte e perseguição são vistos na hora
            if (--e.passoDescarga > 0 && !emCorte && !e.correndo) return k.Descarregada;
            e.passoDescarga = PASSOS_DESCARGA;
            float d = e.distVista = DistanciaVista(e), entra = PipasRaioEntra;
            bool presa = d > entra - FAIXA_LINHA_PIPAS && (emCorte || e.correndo || e.pegandoDur > 0f || k.EngateEm != null || k.Embolada
                         || (pipaJogador != null && pipaJogador.EngateEm == k) || combate.Cruzada(k));
""")
tr("""        public const float FAIXA_LINHA_PIPAS = 40f;
""", """        public const float FAIXA_LINHA_PIPAS = 40f;
        /// <summary>18/11/2026 (T1): de quantos em quantos passos fixos a distância de cada pipa à vista é medida de novo.</summary>
        const int PASSOS_DESCARGA = 8;
""")
if crlf: t = t.replace("\n", "\r\n")
io.open(p, "w", encoding="utf-8-sig", newline="").write(t); print("ok")
