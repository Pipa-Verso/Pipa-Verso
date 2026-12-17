using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Bike do jogador (16/10/2026, Bíblia Mestra P1 "Bicicleta inicial…", "Casa segura e garagem"; P2 "recuperação gratuita"):
    /// todo jogador tem uma BMX básica gratuita, que começa na garagem da casa (G131), aparece no mapa, guarda as cores
    /// escolhidas na bicicletaria e, largada pela cidade, pode ser retirada de graça na bicicletaria (sem criar outra cópia).
    /// As BMX públicas do mapa continuam onde estão; a garagem guarda só a bike do jogador.
    /// </summary>
    public partial class Jogo
    {
        public const string NOME_BIKE_JOGADOR = "BMX_do_jogador";
        Bicicleta minhaBike;
        static Texture2D pneuClaro;
        Vector3 ultimaPosSalva;

        /// <summary>Cria a bike do jogador (cópia da BMX azul do mapa) no lugar gravado no save.</summary>
        void CriarMinhaBike()
        {
            var b = estado.bike;
            var modelo = GameObject.Find("BMX_Azul_inicio") ?? GameObject.Find("BMX_Lilas_campinho");
            if (modelo == null) return;
            var go = Instantiate(modelo, modelo.transform.parent);
            go.name = NOME_BIKE_JOGADOR;
            minhaBike = go.GetComponent<Bicicleta>();
            if (!b.criada) { b.criada = true; b.onde = "garagem"; estado.Salvar(); }
            switch (b.onde)
            {
                case "garagem": GuardarBikeNaGaragem(minhaBike); break;
                case "bicicletaria": minhaBike.Estacionar(b.x != 0f || b.z != 0f ? new Vector3(b.x, b.y, b.z) : PontoRetiradaBike(), b.yaw); break;
                default: minhaBike.Estacionar(new Vector3(b.x, b.y, b.z), b.yaw); break;
            }
            ultimaPosSalva = minhaBike.transform.position;
            AplicarVisualBike(minhaBike.gameObject, b);
            Pedalar.MultPeca = (bk, id) => bk == minhaBike ? Bike.Mult(estado.bike, id) : 1f;   // peças só na bike do jogador
        }

        /// <summary>Visual completo da bike do jogador (cores, peças coloridas e pegs só depois de comprados).</summary>
        public static void AplicarVisualBike(GameObject bike, EstadoBike b)
        {
            Bike.Normalizar(b);
            AplicarVisualBike(bike, $"{b.corQuadro}|{b.corPneu}|{b.corGuidao}|{b.corSelim}|{b.corManoplas}|{(Bike.TemPegs(b) ? "1" : "0")}|{Niveis(b.pecas)}");
        }

        /// <summary>Nível de cada peça (na ordem de Bike.Pecas / SkateLoja.Pecas), um dígito por peça: "0120300".</summary>
        public static string Niveis(System.Collections.Generic.List<int> pecas, int trocar = -1, int nivel = 0)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < pecas.Count; i++) sb.Append(Mathf.Clamp(i == trocar ? nivel : pecas[i], 0, 9));
            return sb.ToString();
        }

        /// <summary>
        /// 19/10/2026 (aprovado pelo Eduardo): acabamento da peça pelo nível — Padrão = de fábrica, Street = grafite fosco,
        /// Pro = cromado, Lendário = dourado. Vale na loja e na bike/skate do jogador; a cor escolhida pelo jogador vence.
        /// </summary>
        public static readonly (Color cor, float metal, float liso)[] Acabamentos =
        {
            (Color.white, 0f, 0f),
            (new Color(0.30f, 0.31f, 0.33f), 0.35f, 0.40f),
            (new Color(0.86f, 0.87f, 0.90f), 1f, 0.90f),
            (new Color(1f, 0.76f, 0.26f), 1f, 0.85f),
        };

        /// <summary>Pinta a submalha com o acabamento do nível (mantém a textura já posta; 'textura' troca o atlas escuro por um claro; 'forca' &lt; 1 só tinge).</summary>
        public static void Acabar(Renderer r, int sub, int nivel, MaterialPropertyBlock bloco, Texture2D textura = null, float forca = 1f, float brilho = 1f)
        {
            if (nivel <= 0 || nivel >= Acabamentos.Length) return;
            var a = Acabamentos[nivel];
            r.GetPropertyBlock(bloco, sub);
            if (textura != null) bloco.SetTexture("_BaseMap", textura);
            bloco.SetColor("_BaseColor", Color.Lerp(Color.white, a.cor, forca) * brilho);   // brilho > 1: textura cinza (lixa) que escureceria o tom
            bloco.SetFloat("_Metallic", a.metal * forca);
            bloco.SetFloat("_Smoothness", Mathf.Lerp(0.3f, a.liso, forca));
            r.SetPropertyBlock(bloco, sub);
        }

        static int Nivel(string niveis, int i) => niveis != null && i < niveis.Length && char.IsDigit(niveis[i]) ? niveis[i] - '0' : 0;

        /// <summary>
        /// Visual pela string da loja: quadro|pneu|guidão|selim|manoplas|pegs ("1" = com pegs)|níveis das peças. Faltando campos (prévia antiga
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
            // 19/10/2026: acabamento das peças pelo nível (campo 6, ordem de Bike.Pecas: rodas, coroa, guidão, selim, manoplas, pedais, pegs)
            string niveis = Campo(6);
            if (string.IsNullOrEmpty(niveis)) return;
            var pneuCor = Bike.Pneu(Campo(1));
            bool pneuEscolhido = pneuCor != null && pneuCor.id != "preto";
            if (pneuClaro == null) pneuClaro = Resources.Load<Texture2D>("Bike/bike_pneu_claro");
            foreach (var r in bike.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                int peca = n.StartsWith("Front Wheel") || n.StartsWith("Back Wheel") || n.StartsWith("Hear hub") ? 0
                    : n.StartsWith("Dental wheel") || n.StartsWith("Crankset") || n.StartsWith("Chain") ? 1
                    : n.StartsWith("Bars") || n.StartsWith("Stem") ? 2
                    : n.StartsWith("Seat") || n.StartsWith("Iron Bar") ? 3
                    : n.StartsWith("Grip") ? 4
                    : n.StartsWith("Pedal") ? 5
                    : n.StartsWith("Peg") ? 6 : -1;
                if (peca < 0) continue;
                // a cor escolhida pelo jogador vence o acabamento
                if (peca == 0 && pneuEscolhido && !n.StartsWith("Hear hub")) continue;
                if (n.StartsWith("Bars") && Bike.Quadro(Campo(2)) != null) continue;
                if (n.StartsWith("Seat") && Bike.Quadro(Campo(3)) != null) continue;
                if (n.StartsWith("Grip") && Bike.Quadro(Campo(4)) != null) continue;
                bool clarear = n.StartsWith("Front Wheel") || n.StartsWith("Back Wheel") || n.StartsWith("Seat") || n.StartsWith("Grip");   // atlas quase preto não aceita tinta
                bool semCor = !clarear && !n.StartsWith("Bars");   // peças sem cor própria: começam limpas (o nível pode ter mudado)
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    if (semCor) { r.GetPropertyBlock(bloco, i); bloco.Clear(); r.SetPropertyBlock(bloco, i); }
                    Acabar(r, i, Nivel(niveis, peca), bloco, clarear ? pneuClaro : null);
                }
            }
        }

        /// <summary>
        /// Cores da bike (prévia grátis ou cor confirmada): o quadro é o material colorido da BMX (BMX_Blue/Red/Lilac/Black)
        /// e o pneu é o BMX_Tire; colorido, o pneu usa a textura clareada (o atlas original é quase preto e não aceita tinta).
        /// </summary>
        public static void AplicarVisualBike(GameObject bike, string corQuadro, string corPneu)
        {
            var q = Bike.Quadro(corQuadro);
            var p = Bike.Pneu(corPneu);
            var bloco = new MaterialPropertyBlock();
            foreach (var r in bike.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    bool quadro = n == "BMX_Blue" || n == "BMX_Red" || n == "BMX_Lilac" || n == "BMX_Black";
                    bool pneu = n == "BMX_Tire";
                    if (!quadro && !pneu) continue;
                    r.GetPropertyBlock(bloco, i);
                    bloco.Clear();
                    if (quadro && q != null)
                    {
                        bloco.SetColor("_BaseColor", q.cor);
                        if (q.id == "cromado") { bloco.SetFloat("_Metallic", 1f); bloco.SetFloat("_Smoothness", 0.9f); }
                    }
                    if (pneu && p != null && p.id != "preto")
                    {
                        if (pneuClaro == null) pneuClaro = Resources.Load<Texture2D>("Bike/bike_pneu_claro");
                        if (pneuClaro != null) bloco.SetTexture("_BaseMap", pneuClaro);
                        bloco.SetColor("_BaseColor", p.cor);
                    }
                    r.SetPropertyBlock(bloco, i);
                }
            }
        }

        /// <summary>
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
        }

        /// <summary>Retirada gratuita da bike largada pela cidade (P1/P2): a mesma bike, com as mesmas cores.</summary>
        public bool RetirarBike(out string msg)
        {
            var b = estado.bike;
            if (minhaBike == null) { msg = "Sua bike não foi encontrada."; return false; }
            if (b.onde == "garagem") { msg = "Sua bike está guardada na garagem de casa."; return false; }
            if (minhaBike.Montada) { msg = "Você está em cima dela."; return false; }
            var aqui = PontoLoja("loja_bikes_", jogador.transform.position, bicicletariaFora);   // a loja onde o jogador está
            var d = minhaBike.transform.position - aqui; d.y = 0f;
            if (d.magnitude < 15f) { msg = "Sua bike já está aqui na frente."; return false; }
            float yaw = Tri.YawDe(Vector3.forward);
            minhaBike.Estacionar(aqui, yaw);
            b.onde = "bicicletaria"; b.yaw = yaw; b.x = aqui.x; b.y = aqui.y; b.z = aqui.z;
            ultimaPosSalva = minhaBike.transform.position;
            estado.Salvar();
            msg = "Sua bike está na frente da bicicletaria, do jeito que estava.";
            return true;
        }

        /// <summary>A bike está na rua, longe da bicicletaria e sem ninguém em cima: dá para retirar de graça.</summary>
        bool BikeLargada()
        {
            if (minhaBike == null || minhaBike.Montada || estado.bike.onde == "garagem") return false;
            var d = minhaBike.transform.position - PontoLoja("loja_bikes_", jogador.transform.position, bicicletariaFora); d.y = 0f;
            return d.magnitude >= 15f;
        }

        /// <summary>A cada quadro: guarda onde a bike do jogador ficou e mantém o marcador do mapa.</summary>
        void AtualizarMinhaBike()
        {
            if (minhaBike == null) return;
            var b = estado.bike;
            var pos = minhaBike.transform.position;
            // guardada, o marcador fica na casa (a garagem por dentro fica fora do mapa)
            gps?.Marcador("minha_bike", "Minha bike", "pessoa", b.onde == "garagem" ? PORTAO_CASA_FORA : pos, "minha_bike");
            if (minhaBike.Montada) { if (b.onde != "rua") { b.onde = "rua"; } return; }
            if ((pos - ultimaPosSalva).sqrMagnitude < 1f) return;
            ultimaPosSalva = pos;
            if (b.onde == "garagem")
            {
                var sala = SalaCasa();   // guardada: a posição é a vaga — só sai da garagem se foi parar longe dela
                if (sala == null || (pos - sala.TransformPoint(CasaVagaBike)).magnitude < 10f) return;
            }
            b.onde = "rua"; b.x = pos.x; b.y = pos.y; b.z = pos.z; b.yaw = Tri.YawDe(minhaBike.transform.forward);
            estado.Salvar();
        }
    }
}
