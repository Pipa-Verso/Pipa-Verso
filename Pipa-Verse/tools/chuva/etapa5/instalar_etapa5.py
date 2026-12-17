# Chuva ETAPA 5 (pipa e vento). Edições por ÂNCORA nos arquivos ATUAIS (outra sessão mexe no ConfigChuva hoje):
#   python instalar_etapa5.py --gerar     -> aplica nas CÓPIAS em tools/chuva/etapa5/Assets (para compilar fora); NÃO toca em Assets
#   python instalar_etapa5.py --instalar  -> backup em tools/chuva/backup/etapa5_<hora>/ e aplica no projeto (só com o "pode")
# Tudo ou nada: se qualquer âncora faltar, nada é gravado.
import os, sys, shutil, datetime

RAIZ = r"D:/Pipa Verse/Pipa-Verse"
PROJ = RAIZ + "/PipaVerse-Unity63"
AQUI = RAIZ + "/tools/chuva/etapa5"
S = "Assets/PipaVerse/Scripts/"

CONFIG_BLOCO = '''        [Header("Pipa e vento (etapa 5)")]
        [Tooltip("Chuva acima disto conta como chovendo para a pipa: pipa de papel não sai e a que está no ar começa a molhar.")]
        [Range(0, 1)] public float limiarChuvaPipa = 0.12f;
        [Tooltip("Vento × isto na chuva (no limiar da tempestade). Garoa fica no meio do caminho entre 1 e isto.")]
        public float ventoChuva = 1.3f;
        [Tooltip("Vento × isto na tempestade cheia (chuva 1).")]
        public float ventoTempestade = 1.75f;
        [Tooltip("Somado às rajadas do vento (base 0,25) na chuva / na tempestade: o vento fica mais instável (força e direção).")]
        [Range(0, 0.6f)] public float rajadasChuva = 0.2f;
        [Range(0, 0.6f)] public float rajadasTempestade = 0.45f;
        [Tooltip("Tranco de vento: até +isto da velocidade no pico (chuva / tempestade).")]
        [Range(0, 1)] public float trancoChuva = 0.25f;
        [Range(0, 1)] public float trancoTempestade = 0.55f;
        [Tooltip("Segundos reais entre um tranco e outro (mín.–máx.).")]
        public Vector2 intervaloTranco = new Vector2(6f, 16f);
        [Tooltip("Duração do tranco em segundos reais (sobe e desce).")]
        public Vector2 duracaoTranco = new Vector2(1.5f, 3.5f);
        [Tooltip("Força de cada tranco, sorteada (fração do máximo acima).")]
        public Vector2 forcaTranco = new Vector2(0.5f, 1f);
        [Tooltip("Segundos reais para o vento acompanhar a chuva (subir quando começa, acalmar quando para).")]
        public float transicaoVento = 20f;
        [Tooltip("Pipa de papel: segundos de chuva cheia (1) até encharcar. Na garoa demora mais (divide pela intensidade).")]
        public float tempoEncharcarPapel = 8f;
        [Tooltip("Pipa de papel: segundos sem chuva para secar de todo.")]
        public float tempoSecarPapel = 90f;
        [Tooltip("Pipa de papel encharcada: fração da sustentação que sobra (0 = nenhuma).")]
        [Range(0, 1)] public float sustentacaoPapelEncharcado = 0.08f;
        [Tooltip("Pipa de papel encharcada: peso da água, em fração da massa da pipa.")]
        public float pesoAguaPapel = 0.8f;
        [Tooltip("Aviso de queda quando a pipa de papel cai com pelo menos isto de água.")]
        [Range(0, 1)] public float molhadoParaAvisoQueda = 0.4f;
        [Tooltip("Pipa impermeável: quanto o brilho (smoothness) da vela sobe molhada (0 = sem brilho).")]
        [Range(0, 0.5f)] public float brilhoMolhado = 0.2f;
        [Tooltip("Pipa impermeável: segundos para molhar / secar o brilho.")]
        public float tempoMolharVela = 4f;
        public float tempoSecarVela = 30f;
        [Tooltip("Segundos que cada aviso de pipa na chuva fica na tela.")]
        public float duracaoAviso = 4.5f;
        [TextArea] public string avisoNaoSobe = "Tá chovendo: pipa de papel não sobe. Na chuva, só pipa impermeável (plástico ou tecido) da Reelo Pipas.";
        [TextArea] public string avisoMolhando = "Começou a chover! A pipa de papel tá molhando e vai cair. Recolhe a linha (F). Na chuva, só pipa impermeável da Reelo Pipas.";
        [TextArea] public string avisoCaiu = "A pipa de papel encharcou e caiu. Recolhe (F) e passa na Reelo Pipas para comprar uma impermeável.";

'''

EDICOES = {
    S + "Vento.cs": [
        ("        public float rajadas = 0.25f;\n",
         "        public float rajadas = 0.25f;\n"
         "        /// <summary>19/10/2026 (chuva, etapa 5): multiplica a velocidade (chuva, tempestade e trancos). 1 = sem chuva. Quem escreve é o Jogo (JogoPipaChuva).</summary>\n"
         "        public float multChuva = 1f;\n"
         "        /// <summary>19/10/2026 (chuva, etapa 5): somado às rajadas (vento mais instável na chuva). 0 = sem chuva.</summary>\n"
         "        public float rajadasChuva = 0f;\n", 1),
        ("            float gust = 1f + rajadas * (0.6f * Mathf.Sin(t * 0.7f + px * 0.02f) + 0.4f * Mathf.Sin(t * 1.9f + pos.z * 0.03f));\n"
         "            float angle = direcao * Mathf.Deg2Rad + rajadas * 0.5f * Mathf.Sin(t * 0.37f + pos.y * 0.05f);\n"
         "            float s = velocidade * heightFactor * gust;\n",
         "            float r = rajadas + rajadasChuva;   // chuva: mais rajado (etapa 5)\n"
         "            float gust = 1f + r * (0.6f * Mathf.Sin(t * 0.7f + px * 0.02f) + 0.4f * Mathf.Sin(t * 1.9f + pos.z * 0.03f));\n"
         "            float angle = direcao * Mathf.Deg2Rad + r * 0.5f * Mathf.Sin(t * 0.37f + pos.y * 0.05f);\n"
         "            float s = velocidade * multChuva * heightFactor * gust;\n", 1),
        ("            v.y = rajadas * velocidade * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);\n",
         "            v.y = r * velocidade * multChuva * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);\n", 1),
    ],
    S + "Pipa.cs": [
        ("        public float multResposta = 1f;\n",
         "        public float multResposta = 1f;\n"
         "        /// <summary>19/10/2026 (chuva, etapa 5): fração da sustentação que sobra (1 = seca; papel encharcado perde quase toda). Quem escreve é o JogoPipaChuva.</summary>\n"
         "        public float sustentacao = 1f;\n"
         "        /// <summary>19/10/2026 (chuva, etapa 5): água no papel (kg): pesa e dá inércia. 0 = seca.</summary>\n"
         "        public float massaAgua = 0f;\n"
         "        float MassaTotal => mass + Mathf.Max(0f, massaAgua);\n", 1),
        ("new Vector3(0f, -GRAVIDADE * mass, 0f)", "new Vector3(0f, -GRAVIDADE * MassaTotal, 0f)", 2),
        ("velocity += force * (dt / mass);", "velocity += force * (dt / MassaTotal);", 2),
        ("            force += up2 * (lift * area * q * power * (0.25f + 0.75f * tautNow0));\n",
         "            force += up2 * (lift * sustentacao * area * q * power * (0.25f + 0.75f * tautNow0));\n", 1),
        ("                    tensionNow = (mass * excess) / dt;\n",
         "                    tensionNow = (MassaTotal * excess) / dt;\n", 1),
        ("        // ------------------------------------------------------------ visuais\n",
         "        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável\n"
         "        static readonly int idSmoothness = Shader.PropertyToID(\"_Smoothness\");\n"
         "        MaterialPropertyBlock blocoMolhado;\n"
         "        Transform malhaMolhada; MaterialPipa matMolhado; float umidadeAplicada;\n"
         "        readonly System.Collections.Generic.List<MeshRenderer> velasMolhadas = new System.Collections.Generic.List<MeshRenderer>();\n"
         "\n"
         "        /// <summary>\n"
         "        /// 19/10/2026 (chuva, etapa 5): vela molhada = só mais brilho (smoothness da própria vela + <paramref name=\"brilho\"/> × umidade),\n"
         "        /// por MaterialPropertyBlock nas folhas (\"Vela\") desta pipa; a forma e o material compartilhado não mudam. 0 = seca (tira o bloco).\n"
         "        /// </summary>\n"
         "        public void Molhar(float umidade, float brilho)\n"
         "        {\n"
         "            umidade = Mathf.Clamp01(umidade);\n"
         "            bool trocou = malhaMolhada != kiteMesh || matMolhado != MaterialAtual;\n"
         "            if (!trocou && Mathf.Abs(umidade - umidadeAplicada) < 0.01f && (umidade > 0f || umidadeAplicada <= 0f)) return;\n"
         "            if (trocou)\n"
         "            {\n"
         "                malhaMolhada = kiteMesh; matMolhado = MaterialAtual; velasMolhadas.Clear();\n"
         "                foreach (var mr in kiteMesh.GetComponentsInChildren<MeshRenderer>(true)) if (mr.name == \"Vela\") velasMolhadas.Add(mr);\n"
         "            }\n"
         "            umidadeAplicada = umidade;\n"
         "            if (blocoMolhado == null) blocoMolhado = new MaterialPropertyBlock();\n"
         "            foreach (var mr in velasMolhadas)\n"
         "            {\n"
         "                if (mr == null) continue;\n"
         "                var m = mr.sharedMaterial;\n"
         "                if (umidade <= 0f || m == null || !m.HasProperty(idSmoothness)) { mr.SetPropertyBlock(null); continue; }\n"
         "                blocoMolhado.Clear();\n"
         "                blocoMolhado.SetFloat(idSmoothness, Mathf.Min(1f, m.GetFloat(idSmoothness) + brilho * umidade));\n"
         "                mr.SetPropertyBlock(blocoMolhado);\n"
         "            }\n"
         "        }\n"
         "\n"
         "        // ------------------------------------------------------------ visuais\n", 1),
    ],
    S + "Jogo.cs": [
        ("            accumulator += dt;\n            int steps = 0;\n",
         "            AtualizarPipaChuva(dt);   // chuva etapa 5: vento da chuva e pipa de papel molhando (JogoPipaChuva)\n"
         "            accumulator += dt;\n            int steps = 0;\n", 1),
    ],
    S + "JogoEquipamento.cs": [
        ("            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return true;\n",
         "            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return PodeSoltarNaChuva();   // chuva etapa 5: papel não sai chovendo\n", 1),
    ],
    S + "GTA4/Mundo/ConfigChuva.cs": [
        ("        static ConfigChuva padrao;\n", CONFIG_BLOCO + "        static ConfigChuva padrao;\n", 1),
    ],
}
NOVOS = [S + "JogoPipaChuva.cs"]


def editar(texto, pares, nome):
    crlf = "\r\n" in texto
    for a, b, n in pares:
        if crlf: a, b = a.replace("\n", "\r\n"), b.replace("\n", "\r\n")
        achou = texto.count(a)
        if achou != n: raise SystemExit(f"ÂNCORA não bate em {nome}: esperado {n}, achou {achou}: {a[:90]!r}")
        texto = texto.replace(a, b)
    return texto


def ler(p):
    with open(p, encoding="utf-8", newline="") as f: return f.read()


def gravar(p, s):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", encoding="utf-8", newline="") as f: f.write(s)


def main():
    modo = sys.argv[1] if len(sys.argv) > 1 else "--gerar"
    if modo not in ("--gerar", "--instalar"): raise SystemExit("uso: --gerar | --instalar")
    for rel in NOVOS:
        if os.path.exists(os.path.join(PROJ, rel)): raise SystemExit(f"já existe no projeto: {rel} (instalado antes?)")
    # 1) calcula tudo antes de gravar qualquer coisa
    saida = {}
    for rel, pares in EDICOES.items():
        orig = ler(os.path.join(PROJ, rel))
        if any(m in orig for m in ("(chuva, etapa 5)", "chuva etapa 5", "Pipa e vento (etapa 5)")):
            raise SystemExit(f"{rel} já tem a etapa 5 (instalado antes?)")
        saida[rel] = editar(orig, pares, rel)
    novos = {rel: ler(os.path.join(AQUI, "novos", rel)) for rel in NOVOS}
    if modo == "--gerar":
        for rel, s in {**saida, **novos}.items(): gravar(os.path.join(AQUI, rel), s)
        print("gerado em", AQUI, "/Assets:", len(saida), "editados +", len(novos), "novo(s)")
        return
    # 2) instalar: backup dos originais e grava
    bk = RAIZ + "/tools/chuva/backup/etapa5_" + datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
    for rel in saida:
        d = os.path.join(bk, rel); os.makedirs(os.path.dirname(d), exist_ok=True)
        shutil.copy2(os.path.join(PROJ, rel), d)
    for rel, s in {**saida, **novos}.items(): gravar(os.path.join(PROJ, rel), s)
    print("instalado; backup em", bk, "| novo(s):", ", ".join(NOVOS), "(para desfazer: copiar o backup de volta e apagar o(s) novo(s))")


main()
