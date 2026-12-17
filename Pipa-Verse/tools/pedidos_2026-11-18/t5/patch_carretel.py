# T5: edições pontuais nos arquivos do carretel na mão / vitrine / loja / equipamento. Uso: python patch_carretel.py <pasta Scripts>
import sys, os
D = sys.argv[1]
so = sys.argv[2:] or ["CarretelNaMao.cs", "VitrinePrevia.cs", "JogoCenasLoja.cs", "JogoEquipamento.cs", "JogoDemo.cs"]

def abrir(nome):
    for raiz, _, arqs in os.walk(D):
        if nome in arqs: return os.path.join(raiz, nome)
    return os.path.join(D, nome)

def editar(nome, trocas):
    if nome not in so: return
    p = abrir(nome); s = open(p, encoding="utf-8").read()
    for a, b in trocas:
        assert s.count(a) == 1, (nome, a[:90], s.count(a))
        s = s.replace(a, b)
    open(p, "w", encoding="utf-8").write(s); print("ok", p)

# ---------------------------------------------------------------- CarretelNaMao: o carretel do nível equipado na mão
editar("CarretelNaMao.cs", [
    ('''        const float FrenteTambor = 0.2472f, AlturaTambor = 0.8671f, RaioTambor = 0.036f, QuadrosVolta = 18f;''',
     '''        const float FrenteTambor = 0.2472f, AlturaTambor = 0.8671f, QuadrosVolta = 18f;
        /// <summary>Raio de onde a linha sai: o tambor da carretilha (36 mm) ou a linha enrolada no recipiente caseiro (T5).</summary>
        float RaioTambor = 0.036f;

        // ---- 18/11/2026 (T5, Eduardo: "esses carretéis ninguém usa, botar latinha, garrafa PET"): o carretel na mão é o do nível
        // equipado. Níveis 1–3 = latinha, garrafa PET, lata de leite no MESMO cabo e manivela da carretilha (Demo.CarreteisQuebrada),
        // então a pose (mão esquerda no eixo, direita na manivela/linha) é a mesma; 4+ = a carretilha de sempre.
        Transform caseiro;
        int nivelNaMao = -1, nivelLinhaNaMao = -1;
        static readonly float[] RaioLinhaCaseiro = { 0f, 0.0375f, 0.0495f, 0.0525f };

        /// <summary>Troca o carretel na mão pelo do nível (e tinge a linha enrolada pelo nível da linha instalada).</summary>
        public void UsarCarretel(int nivel, int nivelLinha)
        {
            if (manivela == null || (nivel == nivelNaMao && nivelLinha == nivelLinhaNaMao)) return;
            nivelNaMao = nivel; nivelLinhaNaMao = nivelLinha;
            if (caseiro != null) Destroy(caseiro.gameObject);
            caseiro = null;
            var g = Demo.CarreteisQuebrada.Criar(nivel, true);
            if (g != null)
            {
                caseiro = g.transform;
                caseiro.SetParent(manivela, false);
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Demo.CarreteisQuebrada.TingirLinha(g, nivelLinha);
            }
            var mr = manivela.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = g == null;
            RaioTambor = g != null ? RaioLinhaCaseiro[Mathf.Clamp(nivel, 1, 3)] : 0.036f;
        }'''),
])

# ---------------------------------------------------------------- VitrinePrevia: ícone/vitrine do carretel e da linha
editar("VitrinePrevia.cs", [
    ('''                case "linha":
                    // 19/10/2026: carretel sem linha, com o miolo (aprovado no Blender); 21/10 (T19): com linha instalada, o carretel com a linha
                    if (it.eqTipo == "carretel" && it.linhaNivel <= 0) g = CriarCarretelVazio();''',
     '''                case "linha":
                    // 18/11/2026 (T5): níveis 1–3 = latinha, garrafa PET, lata de leite (CarreteisQuebrada); a linha à venda aparece enrolada
                    // na latinha, na cor do nível. Carretel à venda vem sem linha; o do jogador, com a linha instalada.
                    {
                        int nc = it.eqTipo == "carretel" ? it.nivel : 1;
                        g = CarreteisQuebrada.Criar(nc, it.eqTipo != "carretel" || it.linhaNivel > 0);
                        if (g != null) { CarreteisQuebrada.TingirLinha(g, it.eqTipo == "carretel" ? it.linhaNivel : it.nivel); break; }
                    }
                    // 19/10/2026: carretel sem linha, com o miolo (aprovado no Blender); 21/10 (T19): com linha instalada, o carretel com a linha
                    if (it.eqTipo == "carretel" && it.linhaNivel <= 0) g = CriarCarretelVazio();'''),
])

# ---------------------------------------------------------------- JogoCenasLoja: o carretel nas mãos do avatar na loja
editar("JogoCenasLoja.cs", [
    ('''            if (corpo == null) return;
            int n = Mathf.Clamp(it.nivel - 1, 0, Acabamentos.Length - 1);''',
     '''            if (corpo == null) return;
            // 18/11/2026 (T5): níveis 1–3 = latinha, garrafa PET, lata de leite no mesmo cabo e manivela (mesmo referencial da malha):
            // o recipiente entra no lugar do tambor e a pose aprovada continua a mesma. A linha à venda aparece na latinha.
            int nivelCar = it.eqTipo == "carretel" ? it.nivel : 1;
            var caseiro = Demo.CarreteisQuebrada.Criar(nivelCar, it.eqTipo != "carretel" || it.linhaNivel > 0);
            if (caseiro != null)
            {
                caseiro.transform.SetParent(corpo.transform, false);
                corpo.enabled = false;
                if (linha != null) linha.enabled = false;
                Demo.CarreteisQuebrada.TingirLinha(caseiro, it.eqTipo == "carretel" ? it.linhaNivel : it.nivel);
                return;
            }
            int n = Mathf.Clamp(it.nivel - 1, 0, Acabamentos.Length - 1);'''),
])

# ---------------------------------------------------------------- JogoEquipamento: carretel equipado na mão do jogador
editar("JogoEquipamento.cs", [
    ('''            pipa.AcabamentoPecas(arm, cab);
        }''',
     '''            pipa.AcabamentoPecas(arm, cab);
            // 18/11/2026 (T5): o carretel na mão é o do nível equipado (latinha, garrafa PET, lata de leite ou carretilha)
            var carEq = Equip.CarretelEquipado(eq);
            jogador?.personagem?.carretel?.UsarCarretel(carEq != null ? carEq.nivel : 1, Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1);
        }'''),
])

# ---------------------------------------------------------------- JogoDemo: o colecionável de carretel nível 2 é a garrafa PET
editar("JogoDemo.cs", [
    ('''ColetarEquip("col_carretel", "Carretel nível 2 com linha de 60 m",''',
     '''ColetarEquip("col_carretel", "Garrafa PET nível 2 com linha de 60 m",'''),   # 18/11 (T5)
])
