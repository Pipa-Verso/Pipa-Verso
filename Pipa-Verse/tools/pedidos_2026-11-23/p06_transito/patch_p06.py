# P06 (23/11/2026): edições pontuais no TrafegoCidade.cs (aplicar sobre o arquivo do disco, relido na hora).
# Uso: python patch_p06.py <TrafegoCidade.cs>   — falha se alguma âncora não existir exatamente 1 vez.
import sys, io

TROCAS = [
 ("        public int Quantidade = 200;",
  "        // 23/11/2026 (P06, Eduardo pela 5ª vez: \"engarrafamento enorme\" perto da Arena; regra dele: NO MÁXIMO 6 carros no campo de visão,\n"
  "        // trânsito fluido, nada de carro surgindo à toa): 200 → 28 carros na cidade (a densidade de 200/60 enchia a vista de dezenas de\n"
  "        // carros). O teto de 6 na vista é garantido quadro a quadro pelo OrcamentoVistaCarros.\n"
  "        public int Quantidade = 28;"),
 ("        public int alvoPerto = 60;",
  "        public int alvoPerto = 14;   // 23/11/2026 (P06): 60 → 14 no anel de ANEL_MAX m (o Reciclar trazia 60 carros para perto do jogador)"),
 ("if (Demo.MenuInicial.MaquinaFraca) { Quantidade = Mathf.Min(Quantidade, 90); alvoPerto = Mathf.Min(alvoPerto, 30); }",
  "if (Demo.MenuInicial.MaquinaFraca) { Quantidade = Mathf.Min(Quantidade, 20); alvoPerto = Mathf.Min(alvoPerto, 10); }   // 23/11 (P06): 90/30 → 20/10"),
 ("if (PipaVerse.Mundo.OrcamentoVideo.Minimo) { Quantidade = Mathf.Min(Quantidade, 30); alvoPerto = Mathf.Min(alvoPerto, 12); }",
  "if (PipaVerse.Mundo.OrcamentoVideo.Minimo) { Quantidade = Mathf.Min(Quantidade, 12); alvoPerto = Mathf.Min(alvoPerto, 8); }   // 23/11 (P06): 30/12 → 12/8"),
 ("RECICLAR_TRAVADO = 25f,",
  "RECICLAR_TRAVADO = 20f,"),   # 23/11 (P06): parado 20 s fora da vista sem espera legítima já sai (antes 25 s)
 ("            return parado > 90f || !EsperaLegitima();",
  "            return true;   // 23/11/2026 (P06): parado há RECICLAR_TRAVADO (20 s) ou mais, por qualquer motivo, sai quando estiver fora da vista (antes: 25 s sem espera legítima ou 90 s)"),
 ("        void Awake() { Instancia = this; montando = true; tMontar = Time.realtimeSinceStartup; EstacionadosArrumados = false; }",
  "        void Awake()\n"
  "        {\n"
  "            Instancia = this; montando = true; tMontar = Time.realtimeSinceStartup; EstacionadosArrumados = false;\n"
  "            gameObject.AddComponent<OrcamentoVistaCarros>();   // 23/11/2026 (P06): no máximo 6 carros no campo de visão, nada surge à vista\n"
  "        }"),
 ("        public float MeioComprimento => meioComprimento;",
  "        public float MeioComprimento => meioComprimento;\n"
  "        public float MeiaLargura => meiaLargura;"),
 # carros sólidos SEMPRE (LEI do Eduardo: nada entra em nada). Antes, fora do quadro da câmera ou a mais de 120 m, um carro passava por
 # dentro do outro ("regra original") e o jogador, ao virar a câmera, via os dois um dentro do outro (foto de 23/11).
 ("                    if (ver || o.Visivel()) { if (pelo > 0f || (pelo == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; } }\n"
  "                    else if (GetInstanceID() < o.GetInstanceID()) { lim = 0f; limQuem = o; }                     // fora da vista: regra original\n",
  "                    // 23/11/2026 (P06): a mesma regra na vista e fora dela (fora, o de id maior passava por dentro do outro)\n"
  "                    if (pelo > 0f || (pelo == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; }\n"),
 ("                    if (ver || o.Visivel()) { if (frente > 0f || (frente == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; } }\n"
  "                    else if (GetInstanceID() < o.GetInstanceID()) { lim = 0f; limQuem = o; }                      // fora da vista: regra original\n",
  "                    if (frente > 0f || (frente == 0f && GetInstanceID() < o.GetInstanceID())) { lim = 0f; limQuem = o; }   // 23/11 (P06): sempre\n"),
 ("                if (!sempre && !Visivel() && !o.Visivel()) continue;\n",
  "                // 23/11/2026 (P06): sólido em todo lugar — antes, fora da vista, \"regra original\" (entrava no outro)\n"),
 ("            float antes = longe ? 0f : PiorContato(out _);",
  "            float antes = PiorContato(out _);   // 23/11/2026 (P06): a conferência da pose real vale também longe/fora da vista"),
 ("            if (!longe && (ds != 0f || desvio != desvioA) && PiorContato(out var com) > Mathf.Max(0.02f, antes + 1e-3f))",
  "            if ((ds != 0f || desvio != desvioA) && PiorContato(out var com) > Mathf.Max(0.02f, antes + 1e-3f))"),
 ("                if (!Visivel() && !o.Visivel()) continue;\n                pior = sob; com = o;",
  "                pior = sob; com = o;   // 23/11/2026 (P06): vale fora da vista também"),
 # v3 (Play final 1: Chevette x Sedan94 encostados 1,8 cm — a caixa lógica fica em pos e o colisor tem o centro deslocado):
 # folga de segurança na trava carro x carro: +0,15 m de cada lado e +0,30 m na frente/atrás de cada carro.
 ("                float antes = Sobrepoe(c0, f0, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);\n"
  "                float depois = Sobrepoe(c1, f1, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);",
  "                // 23/11/2026 (P06 v3): com folga de segurança (FOLGA_LADO/FOLGA_PONTA) — nunca encosta no colisor do outro\n"
  "                float antes = Sobrepoe(c0, f0, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);\n"
  "                float depois = Sobrepoe(c1, f1, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);"),
 ("                float sob = Sobrepoe(c0, f0, meiaLargura, meioComprimento, co, fo, o.meiaLargura, o.meioComprimento);",
  "                float sob = Sobrepoe(c0, f0, meiaLargura + FOLGA_LADO, meioComprimento + FOLGA_PONTA, co, fo, o.meiaLargura + FOLGA_LADO, o.meioComprimento + FOLGA_PONTA);   // P06 v3"),
 ("        static float Sobrepoe(Vector2 ca, Vector2 fa, float wa, float la, Vector2 cb, Vector2 fb, float wb, float lb)",
  "        /// <summary>23/11/2026 (P06 v3): folga de segurança (m) somada à meia-largura e ao meio-comprimento de cada carro na trava carro x carro.</summary>\n"
  "        const float FOLGA_LADO = 0.15f, FOLGA_PONTA = 0.3f;\n"
  "        static float Sobrepoe(Vector2 ca, Vector2 fa, float wa, float la, Vector2 cb, Vector2 fb, float wb, float lb)"),
]

def main(p):
    s = io.open(p, encoding="utf-8-sig", newline="").read()
    bom = io.open(p, "rb").read(3) == b"\xef\xbb\xbf"
    crlf = "\r\n" in s
    if crlf: s = s.replace("\r\n", "\n")
    for a, b in TROCAS:
        n = s.count(a)
        if n != 1: sys.exit(f"ÂNCORA com {n} ocorrências: {a[:90]!r}")
        s = s.replace(a, b)
    if crlf: s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print(f"ok: {len(TROCAS)} trocas em {p}")

main(sys.argv[1])
