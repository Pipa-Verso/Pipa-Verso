# -*- coding: utf-8 -*-
"""P07 (23/11/2026): pipa de NPC presa no fio -> o NPC tira ESSA pipa de la e volta a empinar; limite duro; nao re-enroscar.
Edicoes pontuais (cada ancora tem que existir exatamente 1 vez). Copia datada de cada arquivo em antes/ antes de mexer.
SO RODAR COM A tools/.trava_unity NA MAO (grava em Assets) e fora do Play.
Uso: python aplicar.py [--seco]
"""
import os, sys, shutil, datetime

RAIZ = r"D:/Pipa Verse/Pipa-Verse"
S = RAIZ + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
SECO = "--seco" in sys.argv
CARIMBO = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

E = {}  # arquivo -> lista de (velho, novo)

def ed(arq, velho, novo):
    E.setdefault(arq, []).append((velho, novo))

# ---------------------------------------------------------------- Pipa.cs (3 linhas)
ed("Pipa.cs",
   "var presa = new Pipa(windField, CorVela, false) { owner = owner, leve = true, colideObstaculos = false, canCutLines = false, canBeCut = false };",
   "var presa = new Pipa(windField, CorVela, false) { owner = owner, leve = true, colideObstaculos = false, canCutLines = false, canBeCut = false, donoNpc = donoNpc };   // 23/11 (P07): donoNpc = o dono tira do fio")
ed("Pipa.cs",
   "for (int i = 0; i <= m; i++) linePts[i] = Sobra(P, 1f - i / (float)m);",
   "for (int i = 0; i <= m; i++) linePts[i] = SobraOuMao(P, i / (float)m);   // 23/11 (P07): o dono puxando = linha até a mão dele")
ed("Pipa.cs",
   "for (int i = 0; i < n; i++) linePts[i] = Sobra(position, i / (float)(n - 1));",
   "for (int i = 0; i < n; i++) linePts[i] = SobraDaPipaOuMao(i / (float)(n - 1));   // 23/11 (P07): o dono puxando = linha até a mão dele")

# ---------------------------------------------------------------- Rival.cs
ed("Rival.cs",
   '            kite.owner = "Rival";\n',
   '            kite.owner = "Rival";\n            kite.donoNpc = true;   // 23/11/2026 (P07): a enroscada dele é ele quem tira do fio\n')
ed("Rival.cs",
   """            // 30/10/2026: a pipa enroscou no poste/fio e ficou lá — ele lamenta um tempo antes de soltar outra
            if (!k.InWorld && Time.time - k.EnroscouEm < ESPERA_ENROSCOU)
            {
                if (model.Animacao != "frustrado") model.Tocar("frustrado");
                relaunchAt = timer + 1f;
                return;
            }
""",
   """            // 23/11/2026 (P07, Eduardo: "se um NPC deixa a pipa grudar no fio ele precisa tirar ela de lá e voltar a empinar a pipa"):
            // a pipa enroscou no poste/fio — ele tira ESSA pipa de lá (puxando a linha) e só depois empina de novo, longe daquele fio.
            // Antes (30/10): lamentava ESPERA_ENROSCOU s e soltava "outra" no mesmo lugar; a enroscada ficava e o maço no fio crescia.
            if (k.EnroscouEm > enroscouVisto)
            {
                enroscouVisto = k.EnroscouEm;
                Enroscos++;
                desenroscando = k.UltimaEnroscada;
                desenroscoT = 0f;
                ganchoAtual = desenroscando != null && desenroscando.PontoPreso.HasValue ? desenroscando.PontoPreso.Value : k.position;
                UltimoGancho = ganchoAtual;
            }
            if (desenroscando != null && !k.InWorld) { PassoDesenroscar(dt); return; }
            desenroscando = null;
""")
ed("Rival.cs",
   "                float dist = (target - k.position).magnitude;\n",
   "                if (EvitarFios && !contact) target = DesviarDoFio(target, k);   // 23/11/2026 (P07): vê o fio chegando e desvia\n                float dist = (target - k.position).magnitude;\n")
ed("Rival.cs",
   "        public void AoCortar(bool lost)\n",
   """        // ------------------------------------------------------------ 23/11/2026 (P07): tirar a pipa do fio e não voltar a prender
        /// <summary>A enroscada (a cópia pendurada no fio, <see cref="Pipa.UltimaEnroscada"/>) que ele está tirando de lá; nula = nenhuma.</summary>
        Pipa desenroscando;
        float desenroscoT, enroscouVisto = -999f, proximaGuarda, desvioFioAte = -1f;
        Vector3 ganchoAtual, desvioFio;
        /// <summary>Está tirando a pipa do fio (Missao: não descarrega nem para fora da tela).</summary>
        public bool Desenroscando => desenroscando != null;
        /// <summary>Já passou o lamento e está puxando a linha (EmpinarComoJogador: pose de recolher com o carretel).</summary>
        public bool PuxandoDoFio => desenroscando != null && desenroscoT >= LAMENTO;
        /// <summary>A enroscada que ele está puxando (medição/fotos).</summary>
        public Pipa PipaNoFio => desenroscando;
        /// <summary>Medição: quantas vezes a pipa dele prendeu no fio; quantas ele tirou de lá puxando (até a mão, ou soltou no
        /// caminho e caiu para ele buscar: SoltasCaindo); quantas sumiram do fio
        /// sem ele (desistiu em DESISTIR s, ou o limite/o réu do jogador tirou); quantas vezes desviou de um fio antes de encostar.</summary>
        public int Enroscos, Soltas, SoltasCaindo, Desistencias, TiradasPorFora, DesviosDeFio;
        /// <summary>Onde a pipa dele prendeu da última vez (no cabo/poste).</summary>
        public Vector3? UltimoGancho;
        /// <summary>A pipa voltou do fio: quem planeja o céu (Missao) escolhe um lugar longe daquele fio. Sem ninguém (rival do Jogo,
        /// desafio do Cap. 2), o lugar abre para o outro lado e sobe aqui mesmo (<see cref="AfastarDoGancho"/>).</summary>
        public System.Action<Rival, Vector3> AoSoltarDoFio;
        /// <summary>Só para a medição antes/depois: falso = sem o desvio do fio (como antes de 23/11).</summary>
        public static bool EvitarFios = true;
        /// <summary>Lamento (s) antes de puxar; puxada (m/s, no pico do ritmo); desiste (a cópia sai do fio) depois de DESISTIR s.</summary>
        const float LAMENTO = 1.2f, PUXAR_VEL = 4f, DESISTIR = 40f;
        /// <summary>Desvio: linha ou pipa a menos de MARGEM_FIO m de poste/cabo (conferido a cada GUARDA_CADA s) = a pipa vai
        /// DESVIO_M m para o lado oposto ao fio (e um pouco para cima) por DESVIO_DUR s.</summary>
        const float MARGEM_FIO = 1.5f, GUARDA_CADA = 0.25f, DESVIO_M = 6f, DESVIO_DUR = 3f;

        void PassoDesenroscar(float dt)
        {
            var presa = desenroscando;
            desenroscoT += dt;
            if (presa.Enroscada)
            {
                var para = presa.position - Position; para.y = 0f;
                if (!andando && para.sqrMagnitude > 0.01f) model.transform.rotation = Tri.Rot(Tri.YawDe(para));
                model.alvoOlhar = presa.position;
                if (desenroscoT < LAMENTO)
                {
                    if (model.Animacao != "frustrado") model.Tocar("frustrado");
                    return;
                }
                if (desenroscoT < DESISTIR)
                {
                    // puxadas no ritmo do braço (quem tira pipa do fio dá trancos, não puxa liso)
                    float ritmo = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(desenroscoT * 3.9f));
                    controls.pull = true;
                    var r = presa.PuxarPeloDono(hand, dt, PUXAR_VEL * ritmo);
                    if (r == Pipa.Puxada.Puxando)
                    {
                        if (!model.Ocupado && model.Animacao != "recolher") model.Tocar("recolher");
                        return;
                    }
                    if (r == Pipa.Puxada.Soltou)
                    {
                        // o caminho até a mão cruzava outro fio/poste/telhado: a pipa (a mesma) escapou da linha e cai solta;
                        // ele corre e pega no chão como a cortada (Missao.RecolherPipasCortadas / o Perdida → Pegar abaixo)
                        presa.SoltarDoFioPara(kite);
                        SoltasCaindo++;
                        desenroscando = null;
                        relaunchAt = timer + 2f;
                        if (AoSoltarDoFio != null) AoSoltarDoFio(this, ganchoAtual); else AfastarDoGancho(ganchoAtual);
                        return;
                    }
                    Soltas++;
                }
                else Desistencias++;
                presa.Resgatar();   // chegou na mão (ou desistiu): a cópia sai do fio; a pipa dele (k, a mesma) volta a voar
            }
            else TiradasPorFora++;
            desenroscando = null;
            phase = 0;
            relaunchAt = timer + 1.5f;
            if (!model.Ocupado) model.Tocar("idle");
            if (AoSoltarDoFio != null) AoSoltarDoFio(this, ganchoAtual);
            else AfastarDoGancho(ganchoAtual);
        }

        /// <summary>Sem quem planeje o céu: o lugar da pipa vai 8 m para o lado contrário ao fio em que prendeu e sobe 6 m.</summary>
        void AfastarDoGancho(Vector3 g)
        {
            var baseCeu = ancoraCeu ?? hand;
            var windDir = wind.DirecaoBase();
            var lado = Tri.Cruz(Vector3.up, windDir).normalized;
            float t = Mathf.Clamp01(Vector3.Dot(g - baseCeu, windDir) / Mathf.Max(1f, alcance));
            desvio += Vector3.Dot(g - baseCeu, lado) >= desvio * t ? -8f : 8f;
            altura = Mathf.Min(altura + 6f, Demo.EspacoPipas.ALTURA_MAX - 4f);
        }

        /// <summary>Quem empina de verdade vê o fio chegando: a linha (da mão à pipa) ou a pipa a menos de MARGEM_FIO m de um poste
        /// ou cabo (<see cref="ObstaculosPipa"/>, os mesmos em que ela prende) = a pipa sai para o lado oposto ao fio e sobe.</summary>
        Vector3 DesviarDoFio(Vector3 alvo, Pipa k)
        {
            if (timer >= proximaGuarda)
            {
                proximaGuarda = timer + GUARDA_CADA;
                var ab = k.position - hand; float L = ab.magnitude;
                if (L > 3f)
                {
                    var u = ab / L;
                    if (ObstaculosPipa.Toca(hand + u * 1.5f, k.position, MARGEM_FIO, out var pf, out _))
                    {
                        float t = Mathf.Clamp01(Vector3.Dot(pf - hand, u) / L);
                        var fora = hand + ab * t - pf;
                        fora -= u * Vector3.Dot(fora, u);
                        if (fora.sqrMagnitude < 1e-4f) fora = Vector3.up - u * u.y;
                        desvioFio = (fora.normalized + Vector3.up * 0.5f).normalized;
                        if (timer >= desvioFioAte) DesviosDeFio++;
                        desvioFioAte = timer + DESVIO_DUR;
                    }
                }
            }
            return timer < desvioFioAte ? alvo + desvioFio * DESVIO_M : alvo;
        }

        public void AoCortar(bool lost)
""")

# ---------------------------------------------------------------- EmpinarComoJogador.cs (carretel e pose de recolher puxando do fio)
ed("EmpinarComoJogador.cs",
   "carretel.Visivel(k.Active && (raizFixa != null || (av != null && av.Raiz != null)));",
   "carretel.Visivel((k.Active || bot.PuxandoDoFio) && (raizFixa != null || (av != null && av.Raiz != null)));   // 23/11 (P07): puxando a pipa do fio")
ed("EmpinarComoJogador.cs",
   "if (quer && !andando && k.state == EstadoPipa.Recolhendo && PoseCalculadaGenies.Quadros(CarretelNaMao.ClipeRecolher) > 1)",
   "if (quer && !andando && (k.state == EstadoPipa.Recolhendo || bot.PuxandoDoFio) && PoseCalculadaGenies.Quadros(CarretelNaMao.ClipeRecolher) > 1)   // 23/11 (P07): recolhe a linha da pipa presa")

# ---------------------------------------------------------------- PipasEnroscadas.cs (limite duro, abandonada, medição)
ed("PipasEnroscadas.cs",
   "        public const int MAXIMO = 40;\n",
   """        /// <summary>23/11/2026 (P07): era 40 (o maço da foto do Eduardo). Agora a de NPC só existe enquanto o dono a tira do fio
        /// (Rival.PassoDesenroscar, ~5–15 s), então 8 no total sobra: até MAXIMO_NPC de NPC + as do jogador esperando resgate.</summary>
        public const int MAXIMO = 8;
        /// <summary>23/11/2026 (P07): limite duro de pipas de NPC presas ao mesmo tempo; passou, a mais velha sai do fio (o dono vê
        /// e volta a empinar a mesma pipa).</summary>
        public const int MAXIMO_NPC = 4;
        /// <summary>23/11/2026 (P07): a de NPC que o dono não puxa há tanto (s) sai do fio (dono longe, na chuva, foi para casa).</summary>
        const float ABANDONADA = 45f;
        /// <summary>23/11/2026 (P07), medição: quantas ficaram presas desde o começo, o maior número ao mesmo tempo, quantas o
        /// limite tirou e quantas saíram abandonadas.</summary>
        public static int TotalPresas { get; private set; }
        public static int MaiorNumero { get; private set; }
        public static int TiradasPeloLimite { get; private set; }
        public static int TiradasAbandonadas { get; private set; }
        static readonly Unity.Profiling.ProfilerMarker PM = new Unity.Profiling.ProfilerMarker("PV.PipasEnroscadas");
""")
ed("PipasEnroscadas.cs",
   """            var l = instancia.presas;
            l.Add(p);
            while (l.Count > MAXIMO) { l[0].Destruir(); l.RemoveAt(0); }
""",
   """            var l = instancia.presas;
            p.PresaDesde = Time.time;
            l.Add(p);
            TotalPresas++;
            if (p.donoNpc)
            {
                // 23/11/2026 (P07): no máximo MAXIMO_NPC de NPC no fio: a mais velha sai (Resgatar; o dono vê e volta a empinar)
                int n = 0;
                for (int i = 0; i < l.Count; i++) if (l[i].donoNpc && l[i].Enroscada) n++;
                for (int i = 0; i < l.Count && n > MAXIMO_NPC; i++)
                    if (l[i] != p && l[i].donoNpc && l[i].Enroscada) { l[i].Resgatar(); n--; TiradasPeloLimite++; }
            }
            while (l.Count > MAXIMO) { l[0].Destruir(); l.RemoveAt(0); }
            if (l.Count > MaiorNumero) MaiorNumero = l.Count;
""")
ed("PipasEnroscadas.cs",
   """            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var cam = Camera.main;
            for (int i = presas.Count - 1; i >= 0; i--)
            {
                var p = presas[i];
                if (!p.Enroscada) { p.Destruir(); presas.RemoveAt(i); continue; }
""",
   """            using var _pm = PM.Auto();
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            var cam = Camera.main;
            for (int i = presas.Count - 1; i >= 0; i--)
            {
                var p = presas[i];
                // 23/11/2026 (P07): de NPC sem ninguém puxando há ABANDONADA s: sai do fio (nunca acumula)
                if (p.donoNpc && p.Enroscada && Time.time - Mathf.Max(p.PresaDesde, p.PuxadaEm) > ABANDONADA) { p.Resgatar(); TiradasAbandonadas++; }
                if (!p.Enroscada) { p.Destruir(); presas.RemoveAt(i); continue; }
""")

# ---------------------------------------------------------------- Demo/EspacoPipas.cs (lugar novo longe do fio em que prendeu)
ed("Demo/EspacoPipas.cs",
   "        public const float LINHA_NPC = 100f;\n",
   "        public const float LINHA_NPC = 100f;\n        /// <summary>23/11/2026 (P07): o lugar novo de quem tirou a pipa do fio fica com a linha (esticada e com barriga) a pelo\n        /// menos isto (m) do ponto em que ela prendeu.</summary>\n        public const float LONGE_DO_FIO_PRESO = 10f;\n")
ed("Demo/EspacoPipas.cs",
   "            Escolha r, int substituir, float msPorQuadro)",
   "            Escolha r, int substituir, float msPorQuadro, Vector3? evitar = null)")
ed("Demo/EspacoPipas.cs",
   "                if (!NaJanela(mao, alvo, aFavor)) continue;\n",
   "                if (!NaJanela(mao, alvo, aFavor)) continue;\n                if (evitar.HasValue && DistPontoCurva(evitar.Value, mao, alvo) < LONGE_DO_FIO_PRESO) continue;   // 23/11 (P07)\n")

# ---------------------------------------------------------------- Demo/Missao.cs
ed("Demo/Missao.cs",
   "                bot.esperarCeu = true;   // 30/10/2026: só solta a pipa quando o PlanejarCeu der o lugar dela (livre de poste e fio)\n",
   "                bot.esperarCeu = true;   // 30/10/2026: só solta a pipa quando o PlanejarCeu der o lugar dela (livre de poste e fio)\n                bot.AoSoltarDoFio = ReplanejarLongeDoFio;   // 23/11/2026 (P07): tirou a pipa do fio = lugar novo longe dele\n")
ed("Demo/Missao.cs",
   "            bool presa = d > entra - FAIXA_LINHA_PIPAS && (emCorte || e.correndo || e.pegandoDur > 0f || k.EngateEm != null || k.Embolada",
   "            bool presa = d > entra - FAIXA_LINHA_PIPAS && (emCorte || e.correndo || e.pegandoDur > 0f || e.bot.Desenroscando || k.EngateEm != null || k.Embolada")
ed("Demo/Missao.cs",
   "                if (PararForaDaTela && !cacando && !vitimaAgora && !e.correndo && camPassos != null",
   "                if (PararForaDaTela && !cacando && !vitimaAgora && !e.correndo && !e.bot.Desenroscando && camPassos != null")
ed("Demo/Missao.cs",
   "                destino = hit.position;\n",
   """                // 23/11/2026 (P07): passeando, a linha sai de outra mão; o lugar no céu foi conferido só da mão do posto. A linha da
                // mão nova até a pipa tem que continuar livre de poste e fio (com 1,5 m de passeio ela encostava no fio e prendia)
                if (e.kite.Active && EspacoPipas.FioNoCaminho(hit.position + Vector3.up * 1.3f, e.kite.position, 0.6f)) continue;
                destino = hit.position;
""")
ed("Demo/Missao.cs",
   "        void RetomarEmpinador(Empinador e)\n",
   """        // ------------------------------------------------------------ 23/11/2026 (P07): a pipa voltou do fio
        /// <summary>Quantas crianças ficaram sem lugar livre depois de tirar a pipa do fio (não empinam; medição).</summary>
        public int SemCeuDepoisDoFio { get; private set; }

        /// <summary>
        /// 23/11/2026 (P07): a criança tirou a pipa do fio (Rival.PassoDesenroscar). Antes de soltar de novo, um lugar novo no céu
        /// (EspacoPipas.EscolherAosPoucos, aos poucos, com a folga das vizinhas) com a linha a pelo menos LONGE_DO_FIO_PRESO m do
        /// ponto em que prendeu e livre de prédio, árvore, poste e fio. Sem lugar assim ela não solta (fica olhando): nunca o laço
        /// de prender no mesmo fio.
        /// </summary>
        void ReplanejarLongeDoFio(Rival bot, Vector3 gancho)
        {
            int i = praca_.FindIndex(x => x.bot == bot);
            if (i < 0 || i >= pipasNoCeu.Count) return;
            bot.esperarCeu = true;
            if (isActiveAndEnabled) StartCoroutine(ReplanejarLongeDoFioAosPoucos(i, gancho));
        }

        System.Collections.IEnumerator ReplanejarLongeDoFioAosPoucos(int i, Vector3 gancho)
        {
            var b = praca_[i].bot;
            var aFavor = vento.DirecaoBase();
            var mao = pipasNoCeu[i].mao;
            var r = new EspacoPipas.Escolha { alcance = b.alcance, altura = b.altura, desvio = b.desvio };
            var it = EspacoPipas.EscolherAosPoucos(mao, aFavor, pipasNoCeu, 977 * (i + 1) + 31 * b.Enroscos, r, i, MS_CEU_POR_QUADRO, gancho);
            while (it.MoveNext()) yield return null;
            var lugar = EspacoPipas.Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
            bool livre = r.folga >= 0f && EspacoPipas.CeuLivre(mao, lugar) && EspacoPipas.DistPontoCurva(gancho, mao, lugar) >= EspacoPipas.LONGE_DO_FIO_PRESO;
            if (livre) { b.alcance = r.alcance; b.altura = r.altura; b.desvio = r.desvio; b.fase = EspacoPipas.FaseOnda(lugar, aFavor); }
            else SemCeuDepoisDoFio++;
            b.esperarCeu = !livre;
        }

        void RetomarEmpinador(Empinador e)
""")

# ---------------------------------------------------------------- 23/11 22:55: medido na rodada "antes" — os 3 enroscos foram em CORTE
# (cortador caçando a linha da vítima pelo céu, sem olhar fio; e o corte seguia depois do enrosco, prendendo de novo no mesmo fio)
ed("Rival.cs",
   """                        hunting = Vector3.Distance(target, hand) < k.maxLine + 5f;
""",
   """                        hunting = Vector3.Distance(target, hand) < k.maxLine + 5f;
                        // 23/11/2026 (P07, medido: todo enrosco da rodada \"antes\" foi caçando): não caça por cima de poste/fio
                        if (hunting && EvitarFios && ObstaculosPipa.Toca(hand + (target - hand).normalized * 1.5f, target, MARGEM_FIO + 0.5f, out _, out _)) hunting = false;
""")
ed("Demo/Missao.cs",
   """            if (corte == null || corte.feito) return;
""",
   """            if (corte == null || corte.feito) return;
            // 23/11/2026 (P07): quem está tirando a pipa do fio sai do corte (o corte seguia e ele prendia de novo no mesmo fio)
            if ((corte.cortador != null && corte.cortador.bot.Desenroscando) || (corte.vitima != null && corte.vitima.bot.Desenroscando)) { FimCorte(); return; }
""")


def main():
    os.makedirs(ANTES, exist_ok=True)
    erros = []
    novos = {}
    for arq, lst in E.items():
        cam = S + arq
        txt = open(cam, encoding="utf-8-sig").read()
        bom = open(cam, "rb").read(3) == b"\xef\xbb\xbf"
        crlf = "\r\n" in txt
        t = txt.replace("\r\n", "\n")
        for velho, novo in lst:
            n = t.count(velho)
            if n != 1:
                erros.append(f"{arq}: ancora {n}x: {velho[:90]!r}")
                continue
            t = t.replace(velho, novo)
        if crlf:
            t = t.replace("\n", "\r\n")
        novos[arq] = (cam, t, bom)
    if erros:
        print("NADA GRAVADO. Erros:")
        print("\n".join(erros))
        sys.exit(1)
    for arq, (cam, t, bom) in novos.items():
        dst = os.path.join(ANTES, os.path.basename(arq).replace(".cs", f"_antes_{CARIMBO}.cs"))
        if not SECO:
            shutil.copy2(cam, dst)
            with open(cam, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f:
                f.write(t)
        print(("[seco] " if SECO else "") + f"ok {arq} ({len(E[arq])} edicoes) copia: {dst}")
    novo = S + "PipaDesenroscar.cs"
    if os.path.exists(novo):
        print("PipaDesenroscar.cs ja existe: nao sobrescrevo")
    elif not SECO:
        shutil.copy2(os.path.join(AQUI, "novo", "PipaDesenroscar.cs"), novo)
        print("novo: PipaDesenroscar.cs")
    else:
        print("[seco] novo: PipaDesenroscar.cs")


if __name__ == "__main__":
    main()
