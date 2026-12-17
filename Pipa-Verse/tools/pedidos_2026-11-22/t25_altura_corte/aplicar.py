# T25 (22/11/2026): aplica as edições pontuais (trecho exato -> novo) nos arquivos do disco. Idempotente: pula o que já está aplicado.
# Uso: python aplicar.py   (rodar com tools/.trava_codigo e tools/.trava_unity pegas, fora do Play)
import io, os, shutil, sys

RAIZ = sys.argv[1] if len(sys.argv) > 1 else r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
AQUI = os.path.dirname(os.path.abspath(__file__))
falhas = []

def patch(rel, pares):
    p = os.path.join(RAIZ, rel)
    with io.open(p, "r", encoding="utf-8-sig", newline="") as f: txt = f.read()
    tinha_bom = open(p, "rb").read(3) == b"\xef\xbb\xbf"
    orig = txt
    nl = "\r\n" if "\r\n" in txt else "\n"
    for marca, velho, novo in pares:
        velho = velho.replace("\r\n", "\n").replace("\n", nl); novo = novo.replace("\r\n", "\n").replace("\n", nl)
        if marca in txt: print("  já aplicado:", rel, "|", marca[:50]); continue
        n = txt.count(velho)
        if n != 1: falhas.append(f"{rel}: trecho encontrado {n}x: {velho[:70]!r}"); continue
        txt = txt.replace(velho, novo)
    if txt != orig:
        with io.open(p, "w", encoding="utf-8-sig" if tinha_bom else "utf-8", newline="") as f: f.write(txt)
        print("gravado:", rel)

NL = "\r\n" if b"\r\n" in open(os.path.join(RAIZ, "Scripts/CombateLinha.cs"), "rb").read() else "\n"
def L(s):  # normaliza a quebra de linha do trecho para a do arquivo
    return s.replace("\r\n", "\n").replace("\n", NL)

# ------------------------------------------------------------------ AjustesCorteLinha.cs
patch("Scripts/AjustesCorteLinha.cs", [(
    "difAlturaCorte",
    L("""        public float tempoMaxCruzadoDesafioSerrar = 20f;
"""),
    L("""        public float tempoMaxCruzadoDesafioSerrar = 20f;

        // ---------------------------------------------------------------- 22/11/2026 (T25): altura do corte e metros sobre as pipas
        /// <summary>22/11/2026 (T25, Eduardo: "uma pipa só pode cortar a outra se tiver na mesma altura, ou uns 5 metros de distância
        /// só"): diferença máxima (m) na VERTICAL entre as duas PIPAS para uma linha cortar a outra. Mais que isto as linhas só se
        /// roçam, engatam e soltam (sem corte, sem desgaste). ≤ 0 = sem limite (como antes de 22/11).</summary>
        public float difAlturaCorte = 5f;
        /// <summary>22/11/2026 (T25): rótulo "48 m" (metros de linha soltos) em cima de cada pipa no céu (<see cref="UI.MetrosPipa"/>).</summary>
        public bool rotuloMetros = true;
        /// <summary>22/11/2026 (T25): além desta distância (m) da câmera o rótulo some; esmaece nos últimos <see cref="rotuloEsmaecer"/> m.</summary>
        public float rotuloDistMax = 160f;
        public float rotuloEsmaecer = 40f;
        /// <summary>22/11/2026 (T25): no máximo tantos rótulos ao mesmo tempo (os das pipas mais perto da câmera).</summary>
        public int rotuloMax = 16;
"""))])

# ------------------------------------------------------------------ ajustes_corte_linha.json
pj = os.path.join(RAIZ, "Resources/ajustes_corte_linha.json")
tj = io.open(pj, encoding="utf-8", newline="").read()
if "difAlturaCorte" not in tj:
    velho = '    "tempoMaxCruzadoDesafioSerrar": 20.0,'
    if tj.count(velho) != 1: falhas.append("json: trecho não achado")
    else:
        nl = "\r\n" if "\r\n" in tj else "\n"
        tj = tj.replace(velho, velho + nl + '    "difAlturaCorte": 5.0,' + nl + '    "rotuloMetros": true,' + nl
                        + '    "rotuloDistMax": 160.0,' + nl + '    "rotuloEsmaecer": 40.0,' + nl + '    "rotuloMax": 16,')
        io.open(pj, "w", encoding="utf-8", newline="").write(tj); print("gravado: ajustes_corte_linha.json")

# ------------------------------------------------------------------ CombateLinha.cs
patch("Scripts/CombateLinha.cs", [
 ("22/11/2026 (T25, Eduardo: \"Em cima de cada pipa",
  L("""    /// </para>
    /// </summary>
    public class CombateLinha
"""),
  L("""    /// </para>
    /// <para>
    /// 22/11/2026 (T25, Eduardo: "Em cima de cada pipa tem que ter a quantos metros ela tá de linha… aí uma pipa só pode cortar a
    /// outra se tiver na mesma altura, ou uns 5 metros de distância só"): todo corte (desgaste, cruzamento preso, forçado) exige as
    /// duas PIPAS a no máximo <see cref="AjustesCorteLinha.difAlturaCorte"/> m uma da outra na vertical (<see cref="MesmaAltura"/>).
    /// Mais longe as linhas só se roçam, engatam e soltam, como o par sem corte; um cruzamento preso cujas pipas se afastam além
    /// disso solta sem corte (<see cref="SaidasAltura"/>). O som e o resto do corte justo não mudam.
    /// </para>
    /// </summary>
    public class CombateLinha
""")),
 ("public bool MesmaAltura(Pipa a, Pipa b)",
  L("""        static bool Cruzavel(Pipa a, Pipa b) => (a.canCutLines && b.canBeCut) || (b.canCutLines && a.canBeCut) || (a.canBeCut && b.canBeCut);
"""),
  L("""        bool Cruzavel(Pipa a, Pipa b) => MesmaAltura(a, b) && ((a.canCutLines && b.canBeCut) || (b.canCutLines && a.canBeCut) || (a.canBeCut && b.canBeCut));

        /// <summary>22/11/2026 (T25): diferença de altura (m) entre as duas PIPAS (não entre as linhas).</summary>
        public static float DifAltura(Pipa a, Pipa b) => Mathf.Abs(a.position.y - b.position.y);
        /// <summary>22/11/2026 (T25): as duas pipas estão na mesma altura (até <see cref="AjustesCorteLinha.difAlturaCorte"/> m): só assim
        /// uma linha corta a outra. Limite ≤ 0 = sem limite.</summary>
        public bool MesmaAltura(Pipa a, Pipa b) { float lim = Aj.difAlturaCorte; return lim <= 0f || DifAltura(a, b) <= lim; }
        /// <summary>22/11/2026 (T25): cruzamentos presos que soltaram sem corte porque as pipas saíram da mesma altura. Diagnóstico/teste.</summary>
        public int SaidasAltura { get; private set; }
        /// <summary>22/11/2026 (T25): o par saiu da mesma altura: as linhas se soltam sem corte (o par volta a só se roçar).</summary>
        void SoltarPorAltura(Cruz c)
        {
            if (c.baixo.EngateEm == c.top) c.baixo.SoltarEngate();
            TirarCruz(c);
            SaidasAltura++;
        }
""")),
 ("if (!MesmaAltura(top, baixo)) topPode = baixoPode = false;",
  L("""            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            if (!topPode && !baixoPode) { eventos.Add(new Evento { corte = false }); return; }
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha = topPode && (!baixoPode || sTop >= sBaixo);
            var w = topGanha ? top : baixo; var l = topGanha ? baixo : top;
            float fW = topGanha ? fTop : fBaixo, fL = topGanha ? fBaixo : fTop;
            if (!PodeSerrar(w))"""),
  L("""            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            if (!MesmaAltura(top, baixo)) topPode = baixoPode = false;   // 22/11/2026 (T25): alturas diferentes = só se roçam
            if (!topPode && !baixoPode) { eventos.Add(new Evento { corte = false }); return; }
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha = topPode && (!baixoPode || sTop >= sBaixo);
            var w = topGanha ? top : baixo; var l = topGanha ? baixo : top;
            float fW = topGanha ? fTop : fBaixo, fL = topGanha ? fBaixo : fTop;
            if (!PodeSerrar(w))""")),
 ("if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); return; }",
  L("""            var top = c.top; var baixo = c.baixo;
            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha;"""),
  L("""            var top = c.top; var baixo = c.baixo;
            if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); return; }   // 22/11/2026 (T25): só corta na mesma altura
            bool topPode = top.canCutLines && baixo.canBeCut, baixoPode = baixo.canCutLines && top.canBeCut;
            float sTop = Forca(top, true), sBaixo = Forca(baixo, false);
            bool topGanha;""")),
 ("if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); continue; }",
  L("""                c.t += dt;
                bool recolhendo"""),
  L("""                // 22/11/2026 (T25): as pipas saíram da mesma altura: solta sem corte (nada de cortar quem está 10 m acima)
                if (!MesmaAltura(top, baixo)) { SoltarPorAltura(c); continue; }
                c.t += dt;
                bool recolhendo""")),
])

# ------------------------------------------------------------------ Pipa.cs: lista pública das pipas (só leitura)
patch("Scripts/Pipa.cs", [(
  "public static System.Collections.Generic.IReadOnlyList<Pipa> Todas",
  L("""        static readonly System.Collections.Generic.List<Pipa> ComLinha = new System.Collections.Generic.List<Pipa>();
"""),
  L("""        static readonly System.Collections.Generic.List<Pipa> ComLinha = new System.Collections.Generic.List<Pipa>();
        /// <summary>22/11/2026 (T25): todas as pipas que existem (jogador, rivais, empinadores, enroscadas), só leitura: o
        /// <see cref="UI.MetrosPipa"/> põe os metros de linha em cima das que estão no céu.</summary>
        public static System.Collections.Generic.IReadOnlyList<Pipa> Todas => ComLinha;
"""))])

# ------------------------------------------------------------------ Rival.cs: a caça fica na mesma altura da pipa alvo
patch("Scripts/Rival.cs", [(
  "T25): só corta na mesma altura",
  L("""                        target.y -= 0.12f * Mathf.Max(0f, playerKite.position.y - playerHand.y);
"""),
  L("""                        // 22/11/2026 (T25): só corta na mesma altura (AjustesCorteLinha.difAlturaCorte): a caça desce no máximo metade
                        // disso abaixo da pipa alvo (antes 12 % da altura: a 45 m ficava 5,4 m abaixo e a criança nunca mais cortaria)
                        float desce = 0.12f * Mathf.Max(0f, playerKite.position.y - playerHand.y);
                        float limAlt = AjustesCorteLinha.Atual.difAlturaCorte;
                        if (limAlt > 0f) desce = Mathf.Min(desce, limAlt * 0.5f);
                        target.y -= desce;
"""))])

# ------------------------------------------------------------------ Missao.cs: corte roteirizado entre crianças só na mesma altura
patch("Scripts/Demo/Missao.cs", [(
  "combateCorte.MesmaAltura(pc, pv)",
  L("""            if (!cortou && corte.t > 14f) { var onde = CombateLinha.PontoEntre(pc, pv); pv.Cortar(); cortou = true; PipaVerse.Audio.SomLinhaCortando.Tocar(onde, false); }
            if (!cortou) return;
"""),
  L("""            // 22/11/2026 (T25): a linha só cede se as duas pipas estão na mesma altura (AjustesCorteLinha.difAlturaCorte); sem
            // chegar à mesma altura em 40 s, o corte desiste (o cortador volta ao jeito da turma)
            if (!cortou && corte.t > 14f && combateCorte.MesmaAltura(pc, pv)) { var onde = CombateLinha.PontoEntre(pc, pv); pv.Cortar(); cortou = true; PipaVerse.Audio.SomLinhaCortando.Tocar(onde, false); }
            if (!cortou && corte.t > 40f) { FimCorte(); return; }
            if (!cortou) return;
"""))])

# ------------------------------------------------------------------ JogoCapitulo2Desafio.cs: a dica da rodada 2 fala da altura
patch("Scripts/JogoCapitulo2Desafio.cs", [(
  "na mesma altura da pipa dele",
  'hud.Toast("Cruze a linha na do Bruninho e segure o clique esquerdo para serrar", "neutro", 4f);',
  'hud.Toast("Cruze a linha na do Bruninho, na mesma altura da pipa dele, e segure o clique esquerdo para serrar", "neutro", 5f);'
)])

# ------------------------------------------------------------------ Jogo.cs: liga os rótulos de metros
patch("Scripts/Jogo.cs", [
 ("UI.MetrosPipa metrosPipa;",
  L("""        RotulosMundo rotulos;
"""),
  L("""        RotulosMundo rotulos;
        UI.MetrosPipa metrosPipa;   // 22/11/2026 (T25): "48 m" em cima de cada pipa no céu
""")),
 ("metrosPipa = gameObject.AddComponent<UI.MetrosPipa>();",
  L("""            rotulos.Configurar(hud.canvas);
"""),
  L("""            rotulos.Configurar(hud.canvas);
            metrosPipa = gameObject.AddComponent<UI.MetrosPipa>();
            metrosPipa.Configurar(hud.canvas);
""")),
 ("metrosPipa.Atualizar(rig.camera",
  L("""            rotulos.Atualizar(rig.camera, jogador.Posicao);
"""),
  L("""            rotulos.Atualizar(rig.camera, jogador.Posicao);
            if (metrosPipa != null) metrosPipa.Atualizar(rig.camera, pipa, marcadores);   // 22/11/2026 (T25)
""")),
])

# ------------------------------------------------------------------ arquivo novo
dst = os.path.join(RAIZ, "Scripts/UI/MetrosPipa.cs")
src = os.path.join(AQUI, "novo", "MetrosPipa.cs")
if not os.path.exists(dst) or open(dst, "rb").read() != open(src, "rb").read():
    shutil.copyfile(src, dst); print("gravado: Scripts/UI/MetrosPipa.cs")

if falhas:
    print("FALHAS:"); [print(" -", f) for f in falhas]; sys.exit(1)
print("OK")
