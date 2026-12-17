# t17 rodada15 (16/11/2026) — base: aplicar_r14.py (não aplicado: o diagnóstico da sola não achou lugar). Agora em 3 partes:
#  A. SEMPRE: PesNoChao.Bloqueadas += cadeira_sentar/sentado/levantar, reacao_cambalear/cair/levantar — a comparação da rodada 14 (mesmo
#     lugar, NOVO × NOVO sem IK) mostrou o IK PIORANDO esses clipes (cadeira_sentar 79 → 0 mm dentro sem IK; cambalear 38 → 0;
#     cadeira_sentado 79 → 24; cadeira_levantar 79 → 26; cair 173 → 148; levantar 173 → 149): o IK segura o tornozelo na altura de pé
#     chapado com o pé de ponta (a ponta afunda) e puxa o corpo deitado. Como pegar_chao, que já estava bloqueado.
#  B. SEMPRE: PesNoChaoNpc — corrida com voo (abaixo, item 3).
#  C. SÓ com --sola <m> (diagnóstico T17_SOLA=REAL_CLIPE): ExtraSola no IK relativo e na pose calculada (itens 1 e 2 abaixo).
# --- texto da rodada 14:
# UMA correção de sola para tudo que vem do Blender + a corrida dos moradores. Edição mínima em 3 arquivos.
#  1. PesNoChao.cs: no IK relativo (andar_jogador) a subida do corpo deixa de depender do "aprender no plano" da rodada 12 (que não
#     corrigiu nada no Play: tornozelo no apoio continuou base + 0,058 m e a sola −19…−22 mm) e passa a ser FIXA e medida:
#       ExtraSola = sola do calçado do avatar no jogo (tornozeloE/D: osso do pé → vértice mais baixo da malha, calibrado parado; −4 mm da
#                   calibração) − SolaBlender (altura do tornozelo do clipe do Blender no apoio = a sola do calçado do Blender) + 1 mm
#     público, para a pose calculada usar. SolaBlender vem da prova da rodada 14 (TORNOZELO_APOIO_CLIPE); padrão 0,058 m (medido nas
#     rodadas 11 e 13: tornozelo no apoio = base + 0,058 m em todo apoio).
#  2. PoseCalculadaGenies.cs: a pose calculada (escada, golpes…) põe o quadril na altura do Blender → a mesma diferença de calçado
#     (sola −20…−24 mm na escada, rodada 13). Soma ExtraSola do PesNoChao do mesmo avatar ao quadril (2 linhas). O Skate continua
#     encostando a sola na lixa depois (IAjusteDepoisDaPose mede os ossos já posados).
#  3. PesNoChaoNpc.cs: o pé mais baixo era posto EXATAMENTE no chão em todo quadro — correndo, o voo some e a ponta arrasta no chão na
#     velocidade do corpo (prova da corrida com a pipa: 32–40 cm por apoio, med_correr: ponta presa a 0,1839 m andando 25 cm). Agora,
#     com o morador a mais de 2,5 m/s, vale a menor folga dos últimos 0,45 s (o apoio do ciclo): o pé de apoio fica no chão e o voo no
#     ar; a janela zera quando a base do morador sobe/desce > 3 cm (degrau) e abaixo de 2,5 m/s é como antes.
# Uso: python aplicar_r14.py [testar] [--sola 0.058] [--raiz <pasta Scripts>]
import sys, io, re
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
args = sys.argv[1:]
raiz = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
sola = None
if "--raiz" in args: i = args.index("--raiz"); raiz = args[i + 1]; del args[i:i + 2]
if "--sola" in args:
    i = args.index("--sola"); sola = args[i + 1]; del args[i:i + 2]
    assert re.fullmatch(r"0\.0[3-8]\d*", sola), "sola fora de 0,03–0,089 m: " + sola
modo = args[0] if args else "aplicar"
ED = {
"PesNoChao.cs": [
("""            "escalar_pular", "escalar_pendurado", "escalar_subir", "pegar_chao", "nadar", "boiar",
        };
""", """            "escalar_pular", "escalar_pendurado", "escalar_subir", "pegar_chao", "nadar", "boiar",
            // 16/11/2026 (t17 rodada15): o IK piorava estes (pé de ponta afundando, corpo deitado puxado) — medido NOVO × sem IK
            "cadeira_sentar", "cadeira_sentado", "cadeira_levantar", "reacao_cambalear", "reacao_cair", "reacao_levantar",
        };
"""),
("""                float cE = CorrRel(minRelE, tornozeloE), cD = CorrRel(minRelD, tornozeloD);
""", """                float cE = ExtraSola, cD = cE;   // 16/11/2026 (t17 rodada14): fixo e medido (o "aprender" da rodada 12 não corrigia)
"""),
("""        static float CorrRel(float minRel, float tornozelo) => float.IsNaN(minRel) ? 0f : Mathf.Clamp(tornozelo - minRel, 0f, 0.035f);
""", """        static float CorrRel(float minRel, float tornozelo) => float.IsNaN(minRel) ? 0f : Mathf.Clamp(tornozelo - minRel, 0f, 0.035f);

        /// <summary>16/11/2026 (t17 rodada14): altura do tornozelo dos clipes/poses do Blender no apoio (= sola do calçado do Blender), medida
        /// no Play com o IK desligado (prova da sola da rodada 14).</summary>
        public static float SolaBlender = @SOLA@f;
        /// <summary>16/11/2026 (t17 rodada14): quanto o corpo sobe para a sola do calçado DESTE avatar encostar onde a do Blender encostava
        /// (+1 mm): sola medida na malha (tornozeloE/D, −4 mm da calibração) − <see cref="SolaBlender"/>. Usado no IK relativo e na pose
        /// calculada (PoseCalculadaGenies). 0…4 cm.</summary>
        public float ExtraSola => Mathf.Clamp((tornozeloE + tornozeloD) * 0.5f - (calibrado ? 0.004f : 0f) + 0.001f - SolaBlender, 0f, 0.04f);
"""),
],
"PoseCalculadaGenies.cs": [
("""                if (c.alvo[0] != null) c.alvo[0].position = Vector3.Lerp(p1, p2, m2);
""", """                if (c.alvo[0] != null) c.alvo[0].position = Vector3.Lerp(p1, p2, m2) + Vector3.up * SolaExtra();   // 16/11 t17 r14
"""),
("""            if (c.alvo[0] != null) c.alvo[0].position = O + R * quadril;
""", """            if (c.alvo[0] != null) c.alvo[0].position = O + R * quadril + Vector3.up * SolaExtra();   // 16/11 t17 r14: calçado do jogo
"""),
("""        public void Configurar(IFontePose j, Transform raizGenies)
""", """        PesNoChao pesSola;
        /// <summary>16/11/2026 (t17 rodada14): a pose do Blender pisa com o calçado do Blender; o do avatar do jogo é mais fundo — sobe o
        /// quadril o <see cref="PesNoChao.ExtraSola"/> do PesNoChao deste avatar (0 se não houver).</summary>
        float SolaExtra() { if (pesSola == null && raiz != null) pesSola = raiz.GetComponent<PesNoChao>(); return pesSola != null ? pesSola.ExtraSola : 0f; }

        public void Configurar(IFontePose j, Transform raizGenies)
"""),
],
"Avatar/PesNoChaoNpc.cs": [
("""        float ajuste;
""", """        float ajuste;
        // 16/11/2026 (t17 rodada14): folgas recentes do pé mais baixo (correndo: o apoio do ciclo, não o quadro)
        readonly float[] janF = new float[96], janT = new float[96]; int janN, janI; Vector3 baseAnt; bool temBaseAnt;
"""),
("""            if (f == float.MaxValue) { Elevar(); return; }
""", """            if (f == float.MaxValue) { Elevar(); return; }
            f = FolgaDoCiclo(f);
"""),
("""        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
""", """        /// <summary>
        /// 16/11/2026 (t17 rodada14, prova da corrida com a pipa: ponta do pé arrastando 32–40 cm por apoio): correndo há fase de voo; pôr
        /// o pé mais baixo no chão em TODO quadro tirava o voo e arrastava a ponta na velocidade do corpo. Acima de 2,5 m/s vale a menor
        /// folga dos últimos 0,45 s (o apoio do ciclo); a janela zera quando a base sobe/desce mais de 3 cm (degrau). Abaixo: como antes.
        /// </summary>
        float FolgaDoCiclo(float f)
        {
            var b = transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float v = temBaseAnt ? new Vector2(b.x - baseAnt.x, b.z - baseAnt.z).magnitude / dt : 0f;
            bool degrau = temBaseAnt && Mathf.Abs(b.y - baseAnt.y) > 0.03f;
            baseAnt = b; temBaseAnt = true;
            if (v < 2.5f || degrau) { janN = 0; return f; }
            janF[janI] = f; janT[janI] = Time.time; janI = (janI + 1) % janF.Length; if (janN < janF.Length) janN++;
            float m = f;
            for (int k = 0; k < janN; k++) if (Time.time - janT[k] <= 0.45f && janF[k] < m) m = janF[k];
            return m;
        }

        /// <summary>m acima da base do morador a partir dos quais um móvel (banco, mesa, lixeira) deixa de valer como chão.</summary>
"""),
],
}
# sem --sola: tira as edições da sola (as que têm ExtraSola/SolaExtra)
if sola is None:
    for arq in list(ED): ED[arq] = [(a, b) for a, b in ED[arq] if "ExtraSola" not in b and "SolaExtra" not in b]
    ED = {k: v for k, v in ED.items() if v}
    sola = "0.058"
textos = {}
ok_all = True; ja_all = True
for arq, T in ED.items():
    p = raiz + "/" + arq
    s = io.open(p, encoding="utf-8", newline="").read(); textos[arq] = s
    crlf = "\r\n" in s
    n = (lambda x: x.replace("\n", "\r\n")) if crlf else (lambda x: x)
    T2 = [(n(a), n(b.replace("@SOLA@", sola))) for a, b in T]
    ED[arq] = T2
    falta = [i for i, (a, b) in enumerate(T2) if s.count(a) != 1]
    ja = all(s.count(b) >= 1 for a, b in T2) and ("t17 rodada15" in s or "t17 rodada14" in s)
    print(f"{arq}: {'JA_APLICADO' if ja else ('TEXTO_OK' if not falta else 'TEXTO_MUDOU trechos %s' % falta)}")
    ok_all = ok_all and not falta; ja_all = ja_all and ja
if modo == "testar": sys.exit(0 if ok_all and not ja_all else 3)
if ja_all: print("já aplicado"); sys.exit(0)
if not ok_all: print("TEXTO_MUDOU — nada feito"); sys.exit(3)
for arq, T in ED.items():
    s = textos[arq]
    for a, b in T: s = s.replace(a, b)
    io.open(raiz + "/" + arq, "w", encoding="utf-8", newline="").write(s)
print(f"aplicado (SolaBlender = {sola} m) em: " + ", ".join(ED))
