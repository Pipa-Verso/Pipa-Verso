# 17/10/2026: peças com desempenho (Pedalar, Skate), visual completo da bike (JogoBike), estado do skate (EstadoDemo),
# fiação das lojas (JogoEquipamento) e prévia 3D do skate (VitrinePrevia). Python comum; lê de backup/, grava em Scripts/.
import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))

def abrir(n):
    return io.open("backup/" + n, encoding="utf-8").read()

def gravar(caminho, s):
    os.makedirs(os.path.dirname(caminho), exist_ok=True)
    io.open(caminho, "w", encoding="utf-8").write(s)

def troca(s, a, b):
    assert s.count(a) == 1, (s.count(a), a[:120])
    return s.replace(a, b)

# ---------------------------------------------------------------- EstadoDemo: skate do jogador
s = abrir("EstadoDemo.cs")
s = troca(s, '''        public EstadoBike bike = new EstadoBike();''', '''        public EstadoBike bike = new EstadoBike();
        /// <summary>Skate do jogador: manobras, peças, estampa/cores e onde ele está (17/10/2026, LojaSkate.cs).</summary>
        public EstadoSkate skate = new EstadoSkate();''')
s = troca(s, '''                e.bike ??= new EstadoBike();''', '''                e.bike ??= new EstadoBike();
                e.skate ??= new EstadoSkate();
                Bike.Normalizar(e.bike); SkateLoja.Normalizar(e.skate);   // saves de antes das peças (17/10/2026)''')
s = troca(s, '''equip = n.equip; bike = n.bike;''', '''equip = n.equip; bike = n.bike; skate = n.skate;''')
gravar("Scripts/Demo/EstadoDemo.cs", s)

# ---------------------------------------------------------------- Pedalar: rodas, selim, coroa e guidão da bike do jogador
s = abrir("Pedalar.cs")
s = troca(s, '''        [System.NonSerialized] public bool pular;''', '''        [System.NonSerialized] public bool pular;
        /// <summary>
        /// 17/10/2026 (Reelo Bikes): multiplicador da peça instalada na bike montada ("rodas", "selim", "coroa", "guidao",
        /// "manoplas", "pedais"); o Jogo responde 1 para as BMX públicas e o nível comprado para a bike do jogador.
        /// </summary>
        public static System.Func<Bicicleta, string, float> MultPeca;
        float Mp(string id) => MultPeca != null && bike != null ? MultPeca(bike, id) : 1f;''')
s = troca(s, '''            float alvo = descendo ? 0f : fr > 0.1f ? (rp ? velRapida : velNormal) : fr < -0.1f ? (v > 0.05f ? 0f : -velRe) : 0f;
            float taxa = descendo ? freia : fr > 0.1f ? acelera : fr < -0.1f ? freia : solta;''',
'''            float alvo = descendo ? 0f : fr > 0.1f ? (rp ? velRapida * Mp("rodas") : velNormal * Mp("selim")) : fr < -0.1f ? (v > 0.05f ? 0f : -velRe) : 0f;
            float taxa = descendo ? freia : fr > 0.1f ? acelera * Mp("coroa") : fr < -0.1f ? freia : solta;''')
s = troca(s, '''            float esterco = kmh <= 50f ? Mathf.Lerp(20f, 5f, kmh / 50f) : Mathf.Lerp(5f, 1f, Mathf.Clamp01((kmh - 50f) / 50f));''',
'''            float esterco = (kmh <= 50f ? Mathf.Lerp(20f, 5f, kmh / 50f) : Mathf.Lerp(5f, 1f, Mathf.Clamp01((kmh - 50f) / 50f))) * Mp("guidao");''')
gravar("Scripts/Pedalar.cs", s)

# ---------------------------------------------------------------- Skate: rolamentos, shape, rodas e trucks do skate do jogador
s = abrir("Skate.cs")
s = troca(s, '''        Skateboard board; Fase fase;''', '''        Skateboard board; Fase fase;
        /// <summary>
        /// 17/10/2026 (Reelo Skate): multiplicador da peça instalada no skate montado ("shape", "rolamentos", "rodas", "trucks",
        /// "lixa"); o Jogo responde 1 para os skates públicos e o nível comprado para o skate do jogador.
        /// </summary>
        public static System.Func<Skateboard, string, float> MultPeca;
        float Mp(string id) => MultPeca != null && board != null ? MultPeca(board, id) : 1f;
        float VelMaxRemada => VEL_MAX_REMADA * Mp("rolamentos");''')
s = troca(s, '''                if (anim == Anim.Remar && PeEmpurrando && v < VEL_MAX_REMADA)''', '''                if (anim == Anim.Remar && PeEmpurrando && v < VelMaxRemada)''')
s = troca(s, '''                    v = Mathf.Min(VEL_MAX_REMADA, v + REMADA_PE''', '''                    v = Mathf.Min(VelMaxRemada, v + REMADA_PE''')
s = troca(s, '''                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad));''',
'''                float delta = Mathf.Atan(Mathf.Tan(Mathf.Abs(inclina) * Mathf.Deg2Rad) * Mathf.Sin(KINGPIN * Mathf.Deg2Rad)) * Mp("trucks");''')
s = troca(s, '''                omega = Mathf.Min(omega, ADERENCIA_G * g / Mathf.Max(Mathf.Abs(v), 0.5f));''',
'''                omega = Mathf.Min(omega, ADERENCIA_G * Mp("rodas") * g / Mathf.Max(Mathf.Abs(v), 0.5f));''')
s = troca(s, '''                float forca = Mathf.Sqrt(2f * g * ALTURA_OLLIE);''', '''                float forca = Mathf.Sqrt(2f * g * ALTURA_OLLIE * Mp("shape"));''')
s = troca(s, '''                    else if (!noAr && rp && !desc && v < VEL_MAX_REMADA) Trocar(Anim.RemarEntra);''',
'''                    else if (!noAr && rp && !desc && v < VelMaxRemada) Trocar(Anim.RemarEntra);''')
s = troca(s, '''                    if (passou && !(rp && !desc && v < VEL_MAX_REMADA)) Trocar(Anim.RemarSai);''',
'''                    if (passou && !(rp && !desc && v < VelMaxRemada)) Trocar(Anim.RemarSai);''')
gravar("Scripts/Skate.cs", s)

# ---------------------------------------------------------------- JogoBike: visual completo (guidão, selim, manoplas, pegs) e lojas mais perto
s = abrir("JogoBike.cs")
s = troca(s, '''            AplicarVisualBike(minhaBike.gameObject, b.corQuadro, b.corPneu);
        }''', '''            AplicarVisualBike(minhaBike.gameObject, b);
            Pedalar.MultPeca = (bk, id) => bk == minhaBike ? Bike.Mult(estado.bike, id) : 1f;   // peças só na bike do jogador
        }

        /// <summary>Visual completo da bike do jogador (cores, peças coloridas e pegs só depois de comprados).</summary>
        public static void AplicarVisualBike(GameObject bike, EstadoBike b)
        {
            Bike.Normalizar(b);
            AplicarVisualBike(bike, $"{b.corQuadro}|{b.corPneu}|{b.corGuidao}|{b.corSelim}|{b.corManoplas}|{(Bike.TemPegs(b) ? "1" : "0")}");
        }

        /// <summary>
        /// Visual pela string da loja: quadro|pneu|guidão|selim|manoplas|pegs ("1" = com pegs). Faltando campos (prévia antiga
        /// quadro|pneu), guidão/selim/manoplas ficam de fábrica e os pegs aparecem.
        /// </summary>
        public static void AplicarVisualBike(GameObject bike, string visual)
        {
            var c = (visual ?? "").Split('|');
            string Campo(int i) => c.Length > i ? c[i] : "";
            AplicarVisualBike(bike, Campo(0), Campo(1));
            var bloco = new MaterialPropertyBlock();
            bool pegs = c.Length <= 5 || Campo(5) == "1";
            foreach (var r in bike.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                if (n.StartsWith("Peg")) { r.enabled = pegs; continue; }
                var op = n.StartsWith("Bars") ? Bike.Quadro(Campo(2)) : n.StartsWith("Seat") ? Bike.Quadro(Campo(3)) : n.StartsWith("Grip") ? Bike.Quadro(Campo(4)) : null;
                bool parte = n.StartsWith("Bars") || n.StartsWith("Seat") || n.StartsWith("Grip");
                if (!parte) continue;
                r.GetPropertyBlock(bloco, 0);
                if (op == null) { if (!n.StartsWith("Bars")) { bloco.Clear(); r.SetPropertyBlock(bloco, 0); } continue; }
                bloco.Clear();
                // selim e manoplas usam o atlas escuro da BMX: colorido, vai a textura clareada (igual ao pneu)
                if (!n.StartsWith("Bars"))
                {
                    if (pneuClaro == null) pneuClaro = Resources.Load<Texture2D>("Bike/bike_pneu_claro");
                    if (pneuClaro != null) bloco.SetTexture("_BaseMap", pneuClaro);
                }
                bloco.SetColor("_BaseColor", op.cor);
                if (op.id == "cromado") { bloco.SetFloat("_Metallic", 1f); bloco.SetFloat("_Smoothness", 0.9f); }
                r.SetPropertyBlock(bloco, 0);
            }
        }''')
s = troca(s, '''        /// <summary>Calçada em frente à bicicletaria: onde a bike retirada fica (definido junto com o prédio da bicicletaria).</summary>
        Vector3 PontoRetiradaBike() => bicicletariaFora + new Vector3(1.2f, 0f, 1.6f);
        /// <summary>Porta da bicicletaria pelo lado da rua (prédio a confirmar com o Eduardo).</summary>
        Vector3 bicicletariaFora = new Vector3(-39.69f, 0.16f, 58.5f);''',
'''        /// <summary>
        /// Calçada em frente à Reelo Bikes mais perto da bike (17/10/2026: 6 lojas, Bikes e Skate em Vila Reelo, Laje Nova e
        /// Centro; cada loja tem um marcador "loja_bikes_*" em Pontos, com a frente virada para a rua). Sem marcador: o ponto antigo.
        /// </summary>
        Vector3 PontoRetiradaBike() => PontoLoja("loja_bikes_", minhaBike != null ? minhaBike.transform.position : bicicletariaFora, bicicletariaFora);
        /// <summary>Ponto provisório de antes das lojas (perto da casa do jogador).</summary>
        Vector3 bicicletariaFora = new Vector3(-39.69f, 0.16f, 58.5f);

        /// <summary>Calçada da loja (prefixo do marcador) mais perto de 'de': 1,6 m à frente da porta e 1,2 m para o lado.</summary>
        static Vector3 PontoLoja(string prefixo, Vector3 de, Vector3 senao)
        {
            var pontos = GameObject.Find("Pontos");
            Transform melhor = null; float dm = float.PositiveInfinity;
            if (pontos != null)
                foreach (Transform t in pontos.transform)
                {
                    if (!t.name.StartsWith(prefixo)) continue;
                    float d = (t.position - de).sqrMagnitude;
                    if (d < dm) { dm = d; melhor = t; }
                }
            if (melhor == null) return senao + new Vector3(1.2f, 0f, 1.6f);
            return melhor.position + melhor.forward * 1.6f + melhor.right * 1.2f;
        }''')
s = troca(s, '''            var d = minhaBike.transform.position - PontoRetiradaBike(); d.y = 0f;
            if (d.magnitude < 15f) { msg = "Sua bike já está aqui na frente."; return false; }''',
'''            var aqui = PontoLoja("loja_bikes_", jogador.transform.position, bicicletariaFora);   // a loja onde o jogador está
            var d = minhaBike.transform.position - aqui; d.y = 0f;
            if (d.magnitude < 15f) { msg = "Sua bike já está aqui na frente."; return false; }''')
s = troca(s, '''            minhaBike.Estacionar(PontoRetiradaBike(), yaw);
            b.onde = "bicicletaria"; b.yaw = yaw;''', '''            minhaBike.Estacionar(aqui, yaw);
            b.onde = "bicicletaria"; b.yaw = yaw; b.x = aqui.x; b.y = aqui.y; b.z = aqui.z;''')
s = troca(s, '''                case "bicicletaria": minhaBike.Estacionar(PontoRetiradaBike(), b.yaw); break;''',
'''                case "bicicletaria": minhaBike.Estacionar(b.x != 0f || b.z != 0f ? new Vector3(b.x, b.y, b.z) : PontoRetiradaBike(), b.yaw); break;''')
s = troca(s, '''            var d = minhaBike.transform.position - PontoRetiradaBike(); d.y = 0f;
            return d.magnitude >= 15f;''', '''            var d = minhaBike.transform.position - PontoLoja("loja_bikes_", jogador.transform.position, bicicletariaFora); d.y = 0f;
            return d.magnitude >= 15f;''')
gravar("Scripts/JogoBike.cs", s)

# ---------------------------------------------------------------- JogoEquipamento: fiação das duas lojas
s = abrir("JogoEquipamento.cs")
s = troca(s, '''            inventario.aoMudarEquipamento = () => { mudou?.Invoke(); if (minhaBike != null) AplicarVisualBike(minhaBike.gameObject, estado.bike.corQuadro, estado.bike.corPneu); };''',
'''            inventario.aoMudarEquipamento = () =>
            {
                mudou?.Invoke();
                if (minhaBike != null) AplicarVisualBike(minhaBike.gameObject, estado.bike);
                if (meuSkate != null) AplicarVisualSkate(meuSkate.gameObject, estado.skate);
            };
            // loja de skate (JogoSkate, 17/10/2026): retirada grátis do skate largado
            inventario.retirarSkate = () => RetirarSkate(out var m) ? (true, m) : (false, m);
            inventario.skateLargado = SkateLargado;''')
s = troca(s, '''            CriarMinhaBike();''', '''            CriarMinhaBike();
            CriarMeuSkate();''')
gravar("Scripts/JogoEquipamento.cs", s)

# ---------------------------------------------------------------- VitrinePrevia: bike com o visual completo e skate
s = abrir("VitrinePrevia.cs")
s = troca(s, '''                case "bike":
                    g = CriarBike(it);
                    break;''', '''                case "bike":
                    g = CriarBike(it);
                    break;
                case "skate":
                    g = CriarSkate(it);
                    break;''')
s = troca(s, '''            var cores = (it.eqTipo ?? "").Split('|');
            PipaVerse.Jogo.AplicarVisualBike(g, cores.Length > 0 ? cores[0] : "", cores.Length > 1 ? cores[1] : "");
            return g;
        }''', '''            PipaVerse.Jogo.AplicarVisualBike(g, it.eqTipo ?? "");
            return g;
        }

        /// <summary>Loja de skate: cópia do skate do jogador com a estampa/cores do cartão (eqTipo = "estampa|rodas|trucks|lixa").</summary>
        static GameObject CriarSkate(Catalogo.Item it)
        {
            var orig = GameObject.Find(PipaVerse.Jogo.NOME_SKATE_JOGADOR) ?? GameObject.Find("Skate_BMX_Azul_inicio");
            if (orig == null) return null;
            var g = Instantiate(orig);
            g.SetActive(false);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 35f, 0f));
            g.SetActive(true);
            PipaVerse.Jogo.AplicarVisualSkate(g, it.eqTipo ?? "");
            return g;
        }''')
gravar("Scripts/Demo/VitrinePrevia.cs", s)
print("ok")
