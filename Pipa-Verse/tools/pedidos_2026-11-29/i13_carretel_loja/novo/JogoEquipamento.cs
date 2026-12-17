using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Equipamento de pipa no jogo (16/10/2026, Bíblia Mestra P1/P2): a pipa voa com o conjunto equipado
    /// (alcance = metros da linha), não sai sem linha acima de 30 m ou com conjunto incompatível, a linha perde 10%
    /// ao perder a disputa, a pipa cortada não recolhida em 5 minutos vai para a loja, e a casa do jogador (G131)
    /// guarda o estoque.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>A pipa do jogador foi cortada e está caída esperando recuperação.</summary>
        bool pipaCaida;
        /// <summary>Quando a pipa foi cortada (Time.time).</summary>
        float pipaCaidaDesde;
        /// <summary>P1: após cinco minutos desde a queda, a pipa não recolhida segue para a loja.</summary>
        const float PIPA_PARA_LOJA_S = 300f;

        /// <summary>Casa do jogador na Vila do Alto (16/10/2026: G131, vizinha da G125 do Digo; a G129 é a oficina).</summary>
        const string CASA_JOGADOR = "Casa_G131", PORTA_CASA_JOGADOR = "Casa_G131_Porta_03";
        /// <summary>Portão da garagem na fachada nova da G131 (vão x −40,82…−38,55, face da parede em z 54,85), pelo lado da rua.</summary>
        static readonly Vector3 PORTAO_CASA_FORA = new Vector3(-39.69f, 0.3f, 55.4f);

        void ConfigurarEquipamento()
        {
            inventario.emBatalha = () => rival != null;
            ConfigurarVida();
            // bicicletaria (JogoBike): retirada grátis da bike largada e cores novas aplicadas na hora
            // 03/11/2026 (Eduardo: "opção de recuperar a bike, pago uma taxinha e retira"): retirada paga (JogoRecuperarBike)
            inventario.retirarBike = () => RecuperarBikePaga(false, out var m) ? (true, m) : (false, m);
            inventario.bikeLargada = () => BikeParaRecuperar() != null;
            var mudou = inventario.aoMudarEquipamento;
            inventario.aoMudarEquipamento = () =>
            {
                mudou?.Invoke();
                if (minhaBike != null) AplicarVisualBike(minhaBike.gameObject, estado.bike);
                if (meuSkate != null) AplicarVisualSkate(meuSkate.gameObject, estado.skate);
            };
            // loja de skate (JogoSkate, 17/10/2026): retirada grátis do skate largado
            inventario.retirarSkate = () => RetirarSkate(out var m) ? (true, m) : (false, m);
            inventario.skateLargado = SkateLargado;
            // 16/10/2026: a casa tem interior de verdade (Interiores/Interior_casa: garagem + quarto com o baú, aprovado no Blender);
            // a fachada nova da G131 (aprovada) tem o portão da garagem na parte oeste: entra-se pela garagem, como se vê por dentro
            casaEntrar = Interativos.Criar("casa_entrar", PORTAO_CASA_FORA, "entrar em casa (garagem)", 1.8f, () =>
            {
                if (tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
                // bike deixada na frente do portão vai junto para a garagem (Bíblia P1: a casa tem garagem para guardar a bicicleta)
                var b = BikePertoDoPortao();
                if (b != null) { estado.bike.onde = "garagem"; estado.Salvar(); }
                EntrarInterior("casa");
                if (b != null) GuardarBikeNaGaragem(b);
            });
            // a bike do jogador (JogoBike) começa onde o save diz: na garagem, na rua ou na frente da bicicletaria
            estado.itens.RemoveAll(i => i.StartsWith(BIKE_GARAGEM));   // lote 2 guardava qualquer BMX pelo nome
            CriarMinhaBike();
            ConfigurarRecuperarBike();
            CriarMeuSkate();
            ConfigurarLojasRodas();   // 6 lojas e 3 pistas no mapa/GPS + balcões (JogoLojasRodas, 17/10/2026)
            // a casa segura aparece no mapa (P1). 03/11/2026 (Eduardo: "a casa fica fugindo"): ancorada no portão — o Espalhar
            // empurrava o ícone para longe da bike guardada, do skate e da seta do jogador, e ele mudava de lugar ao se aproximar
            gps?.Marcador(MARCA_CASA, "Minha casa", "ponto", PORTAO_CASA_FORA, MARCA_CASA, fixoNoAro: true, ancorado: true);
        }

        // ------------------------------------------------------------ bike na garagem (16/10/2026)
        const string BIKE_GARAGEM = "bike_garagem:";
        Interativo casaEntrar, casaSairComBike;
        static readonly Vector3 CasaVagaBike = new Vector3(2.9f, 0f, -1.8f);           // no meio das faixas amarelas (z −0,95…−2,65), de frente para o portão
        static readonly Vector3 CasaEntradaAPe = new Vector3(3.7f, 0.02f, -0.55f);       // quem entra a pé fica ao lado da vaga (fora das faixas)

        /// <summary>A bike do jogador parada na frente do portão (a garagem guarda só a dele; as BMX públicas ficam na rua).</summary>
        Bicicleta BikePertoDoPortao()
        {
            if (minhaBike == null || minhaBike.Montada || estado.bike.onde == "garagem") return null;
            var d = minhaBike.transform.position - PORTAO_CASA_FORA; d.y = 0f;
            return d.magnitude < 3.5f ? minhaBike : null;
        }

        Bicicleta BikeGuardada() => estado.bike.onde == "garagem" ? minhaBike : null;

        Transform SalaCasa() { var r = GameObject.Find("Interiores"); return r != null ? r.transform.Find("Interior_casa") : null; }

        void GuardarBikeNaGaragem(Bicicleta b)
        {
            var sala = SalaCasa(); if (sala == null) return;
            b.transform.SetPositionAndRotation(sala.TransformPoint(CasaVagaBike), Tri.Rot(Tri.YawDe(sala.right)) * Quaternion.Euler(0f, 0f, Bicicleta.INCLINACAO_PARADA));
        }

        /// <summary>Rótulo do portão por fora conforme a bike (chamado a cada quadro pelo AtualizarPipaCaida).</summary>
        void AtualizarCasa()
        {
            AtualizarVida();
            AtualizarMinhaBike();
            AtualizarMeuSkate();
            AtualizarMarcadoresRodas();
            if (casaEntrar != null) casaEntrar.rotulo = BikePertoDoPortao() != null ? "guardar a bike e entrar (garagem)" : "entrar em casa (garagem)";
            if (casaSairComBike != null) casaSairComBike.ativo = BikeGuardada() != null;
        }

        // ------------------------------------------------------------ bike e skate no mapa (03/11/2026)
        /// <summary>Ids dos marcadores do mapa (os mesmos que JogoBike/JogoSkate criam) e o ícone certo do skate (Resources/IconesMapa/skate).</summary>
        const string MARCA_CASA = "minha_casa", MARCA_BIKE = "minha_bike", MARCA_SKATE = "meu_skate", ICONE_SKATE = "skate";
        /// <summary>Até esta distância (m) do jogador, empurrando/carregando, a bike/o skate é "o que está na mão" e o ícone some.</summary>
        const float NA_MAO_M = 2.5f;

        /// <summary>
        /// 03/11/2026 (Eduardo, itens 18 e 14b: "olha as bicicletas, não existe essas bicicletas aqui"; "quando eu deixo a bike num
        /// lugar precisa de um ícone no mapa"). JogoBike/JogoSkate só movem os marcadores; aqui decide-se quando eles aparecem:
        /// · "Minha bike" só aparece LARGADA (na rua/na bicicletaria): montada, empurrada ou guardada na garagem some — guardada, o
        ///   marcador ia para o portão de casa e parecia uma bike na calçada; longe, fica preso no aro do minimapa (fixoNoAro).
        /// · "Meu skate" usava o ícone da bike (a 2ª "bike" fantasma); agora tem o ícone de skate e some montado, na mão ou em casa.
        /// </summary>
        void AtualizarMarcadoresRodas()
        {
            if (gps == null) return;
            var pj = jogador != null ? jogador.transform.position : Vector3.zero;
            bool bikeVisivel = minhaBike != null && !minhaBike.Montada && estado.bike.onde != "garagem"
                && !(empurrarBike != null && empurrarBike.Ocupado && DistPlana(minhaBike.transform.position - pj) < NA_MAO_M);
            gps.MostrarMarcador(MARCA_BIKE, bikeVisivel);
            gps.FixarNoAro(MARCA_BIKE, bikeVisivel);
            if (meuSkate != null) gps.TrocarIcone(MARCA_SKATE, ICONE_SKATE);
            bool skateVisivel = meuSkate != null && !meuSkate.Montado && estado.skate.onde != "casa"
                && !(carregarSkate != null && carregarSkate.Ocupado && DistPlana(meuSkate.transform.position - pj) < NA_MAO_M);
            gps.MostrarMarcador(MARCA_SKATE, skateVisivel);
        }

        static float DistPlana(Vector3 d) { d.y = 0f; return d.magnitude; }

        void SairComBike()
        {
            var b = BikeGuardada();
            SairInterior();
            if (b != null) StartCoroutine(DepoisDaTransicao(() =>
            {
                b.Estacionar(new Vector3(PORTAO_CASA_FORA.x + 0.9f, 0.16f, 56.6f), Tri.YawDe(Vector3.forward));
                var p = b.transform.position;
                estado.bike.onde = "rua"; estado.bike.x = p.x; estado.bike.y = p.y; estado.bike.z = p.z; estado.bike.yaw = Tri.YawDe(Vector3.forward);
                ultimaPosSalva = p; estado.Salvar();
            }));
        }

        System.Collections.IEnumerator DepoisDaTransicao(System.Action a)
        {
            yield return null;
            while (emTransicao) yield return null;
            a();
        }

        // ------------------------------------------------------------ casa por dentro (Interior_casa)
        // Pontos no referencial da sala (Unity = (−x, z, −y) do Blender; origem = canto do piso do quarto).
        // Garagem: Blender x −4,44…−0,12; quarto: x 0…3,2; porta entre os dois em x = 0, y 0,35…1,20.
        static readonly Vector3 CasaPortao = new Vector3(4.05f, 0.3f, -1.8f);          // portão de enrolar (sair)
        static readonly Vector3 CasaPortaLadoGaragem = new Vector3(0.5f, 0.3f, -0.78f);
        static readonly Vector3 CasaPortaLadoQuarto = new Vector3(-0.5f, 0.3f, -0.78f);
        static readonly Vector3 CasaChegaGaragem = new Vector3(1.0f, 0.02f, -0.78f);
        static readonly Vector3 CasaChegaQuarto = new Vector3(-1.0f, 0.02f, -0.95f);
        static readonly Vector3 CasaBau = new Vector3(-1.27f, 0.3f, -0.75f);            // na frente do baú (Blender 1,27; 0,25)

        /// <summary>Interativos da casa: baú, porta garagem↔quarto (pelos dois lados) e portão para a rua.</summary>
        void PrepararCasa(Transform sala)
        {
            Vector3 P(Vector3 local) => sala.TransformPoint(local);
            AbaixarBrilhoLampadas(sala);   // o vidro da lâmpada vem do Blender com brilho forte e estoura a tela
            LigarEspelhos(sala);           // o espelho do quarto reflete (16/10/2026)
            Interativos.Criar("casa_bau", P(CasaBau), "abrir o baú da casa", 1.1f, () =>
            {
                if (inventario.Aberto) return;
                entrada.SoltarMouse();
                inventario.Abrir("bau");
            });
            Interativos.Criar("casa_porta_garagem", P(CasaPortaLadoGaragem), "entrar no quarto", 0.9f,
                () => StartCoroutine(Transicao(() => PorNaCasa(P(CasaChegaQuarto), new Vector3(-0.55f, 0f, -1f).normalized))));   // olhando a cama e a janela
            Interativos.Criar("casa_porta_quarto", P(CasaPortaLadoQuarto), "ir para a garagem", 0.9f,
                () => StartCoroutine(Transicao(() => PorNaCasa(P(CasaChegaGaragem), Vector3.right))));
            Interativos.Criar("casa_portao", P(CasaPortao), "sair para a rua", 1.4f, SairInterior);
            // do lado de quem chega pela entrada: fica mais perto que a bike, então o E é "sair com a bike" e não "montar"
            casaSairComBike = Interativos.Criar("casa_sair_bike", P(CasaVagaBike + new Vector3(0.25f, 0f, 0.75f)), "sair com a bike", 1.3f, SairComBike);
            casaSairComBike.ativo = BikeGuardada() != null;
            var e = sala.Find("entrada"); if (e != null) e.localPosition = CasaEntradaAPe;   // a vaga da bike fica livre
            PrepararGuardaRoupaCasa(sala);   // 03/11/2026: "E trocar de roupa" / "E mudar o visual no espelho" (JogoGuardaRoupa.cs)
        }

        void PorNaCasa(Vector3 pos, Vector3 olhar)
        {
            jogador.Teleportar(pos);
            jogador.Virar(Tri.YawDe(olhar));   // o Jogador gira pelo facing dele (só a rotação do transform era desfeita no quadro seguinte)
            rig.yaw = Mathf.Atan2(olhar.x, -olhar.z);
            rig.distancia = 1.8f;   // cômodos pequenos: câmera um pouco mais perto que nas lojas
            rig.pitch = -0.12f;     // um pouco para baixo: antes (0,2) a câmera mostrava mais teto que quarto
        }

        /// <summary>Cor, alcance, resistência e rabiola da pipa equipada.</summary>
        void AplicarPipaEquipada()
        {
            var eq = estado.equip;
            var p = Equip.PipaEquipada(eq);
            var skin = p != null && !string.IsNullOrEmpty(p.skin) ? Catalogo.De(p.skin) : null;
            // 18/10/2026: material da vela (papel · plástico · tecido) vem da skin e fica gravado na pipa (ItemEq.material)
            var material = skin != null ? skin.material : MaterialPipa.Papel;
            if (p != null) p.material = material;
            pipa.SetMaterial(material);
            pipa.SetCor(skin != null ? skin.cor : Color.white);
            Equip.Atributos(eq, out var alcance, out var resistencia, out var estabilidade, out var nivelRabiola);
            pipa.maxLine = Mathf.Max(1f, alcance);
            pipa.lineStrength = resistencia;
            pipa.stability = estabilidade;
            pipa.tail = true;
            if (nivelRabiola >= 2) pipa.CoresRabiola(new Color(1f, 0.82f, 0.25f), new Color(0.2f, 0.55f, 0.95f));
            else pipa.CoresRabiola(new Color(0.96f, 0.95f, 0.92f), new Color(0.9f, 0.22f, 0.27f));
            if (skin != null && !string.IsNullOrEmpty(skin.modeloRef))
            {
                // 28/10/2026: skin de pipa-modelo (uma das 49 aprovadas) troca a pipa inteira; a cauda é a dela, com física (CaudaFisica)
                string ch = "ref:" + skin.modeloRef;
                if (ch != pipaModeloAplicado) { pipa.TrocarModeloRef(skin.modeloRef); pipaModeloAplicado = ch; }
                pipa.tail = false;
                pipa.lift = 1.3f; pipa.multResposta = 1f;
                pipa.ComprimentoRabiola(21);
            }
            else AplicarPipaConstruida(p, skin != null ? skin.cor : (Color?)null, skin != null ? skin.CorBaixo : (Color?)null);
            // 19/10/2026: o nível da armação e do cabresto aparece na pipa (o mesmo acabamento da loja)
            int arm = 0, cab = 0;
            if (p != null) foreach (var c in Equip.ComponentesDe(eq, p)) { if (c.tipo == "armacao") arm = c.nivel; else if (c.tipo == "cabresto") cab = c.nivel; }
            pipa.AcabamentoPecas(arm, cab);
            // 18/11/2026 (T5): o carretel na mão é o do nível equipado (latinha, garrafa PET, lata de leite ou carretilha)
            var carEq = Equip.CarretelEquipado(eq);
            jogador?.personagem?.carretel?.UsarCarretel(carEq != null ? carEq.nivel : 1, Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1);
            jogador?.personagem?.carretel?.UsarCor(CoresCarretel.Equipada(eq));   // 29/11/2026 (item 13): a cor comprada na Reelo Pipas
        }

        string pipaModeloAplicado = "";
        /// <summary>
        /// 17/10/2026 (missão 2.2): pipa feita pelo jogador — formato e vareta (modelo), cores das folhas, rabiola e imperfeições.
        /// As escolhas mudam um pouco o voo (proposta aprovada): a quadrada com mais força, vareta fina responde mais
        /// rápido e a grossa aguenta mais; rabiola longa estabiliza e a curta deixa a pipa mais solta. Tudo continua no nível do item.
        /// </summary>
        void AplicarPipaConstruida(ItemEq p, Color? corSkin, Color? corSkinBaixo = null)
        {
            string modelo = p != null && p.Construida ? PipaRealista.Modelo(p.formato, p.vareta) : PipaRealista.PADRAO;   // 11/11: raia (3 varetas)
            var imp = p != null && p.Construida ? p.imperf : null;
            string simb = p != null && p.Construida ? p.simbolo : "";
            string chave = modelo + (imp != null ? $"|{imp.assimetria:0.0000}|{imp.rugas:0.000}|{imp.cola:0.000}" : "") + "|" + simb;
            Color cima = corSkin ?? Color.white, baixo = corSkinBaixo ?? cima;
            if (p != null && p.Construida && corSkin == null)
            {
                ColorUtility.TryParseHtmlString(p.corCima, out cima);
                if (!ColorUtility.TryParseHtmlString(p.corBaixo, out baixo)) baixo = cima;
            }
            if (chave != pipaModeloAplicado) { pipa.TrocarModelo(modelo, imp, cima, baixo, simb); pipaModeloAplicado = chave; }
            pipa.SetCores(cima, baixo);
            pipa.lift = 1.3f; pipa.multResposta = 1f;
            if (p == null || !p.Construida) { pipa.ComprimentoRabiola(21); return; }
            if (ColorUtility.TryParseHtmlString(p.corRabA, out var ra) && ColorUtility.TryParseHtmlString(p.corRabB, out var rb)) pipa.CoresRabiola(ra, rb);
            pipa.ComprimentoRabiola(p.rabiola == "curta" ? 14 : p.rabiola == "longa" ? 30 : 21);
            float est = 1f, forca = 1f, resp = 1f, res = 1f;
            if (PipaRealista.NormalizarFormato(p.formato) == "quadrada") forca *= 1.08f;   // 11/11/2026: só a quadrada
            if (p.vareta == "fina") resp *= 1.08f; else res *= 1.08f;
            if (p.rabiola == "longa") est *= 1.06f; else if (p.rabiola == "curta") { est *= 0.94f; resp *= 1.05f; }
            pipa.stability *= est;
            pipa.lift = 1.3f * forca;
            pipa.multResposta = resp;
            pipa.lineStrength *= res;
        }

        /// <summary>Cor da pipa equipada (skin ou branca), para a pipa na mão dentro da loja.</summary>
        Color CorPipaEquipada()
        {
            var p = Equip.PipaEquipada(estado.equip);
            var skin = p != null && !string.IsNullOrEmpty(p.skin) ? Catalogo.De(p.skin) : null;
            return skin != null ? skin.cor : Color.white;
        }

        /// <summary>Confere o conjunto antes de soltar; o motivo aparece na tela.</summary>
        bool PodeSoltarPipa()
        {
            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return true;
            hud.Toast(motivo, "neutro", 3f);
            return false;
        }

        /// <summary>Cortaram a pipa do jogador: fim da disputa (desgaste único de 10%) e começa a contar a queda.</summary>
        void AoCortaremMinhaPipa()
        {
            Equip.DesgastarLinhaFimBatalha(estado.equip);
            estado.Salvar();
            pipaCaida = true;
            pipaCaidaDesde = Time.time;
            AplicarPipaEquipada();
        }

        /// <summary>
        /// 30/10/2026 (Eduardo: "se pegar a pipa ou a linha no poste elas devem ficar grudadas no poste e nos fios e o jogador perde a
        /// pipa"): a pipa ficou pendurada no poste/fio (Pipa.AoEnroscar) e não dá para buscar. Como a cortada que ninguém buscou, ela
        /// sai da bag e vai para a loja (onde pode ser recuperada).
        /// </summary>
        void AoEnroscarMinhaPipa()
        {
            pipaCaida = false;
            // 03/11/2026 (Eduardo: "ele não pode simplesmente perder a pipa"): enroscou no poste -> "E resgatar a pipa" no pé do
            // poste (JogoAparar.EnroscouNoPoste); só se não houver poste por perto ela vai para a loja como antes
            if (!EnroscouNoPoste())
            {
                Equip.MandarParaLoja(estado.equip, Equip.PipaEquipada(estado.equip));
                estado.Salvar();
                hud.Toast("Sua pipa enroscou no fio e ficou lá! Você perdeu a pipa (ela foi para a loja).", "ruim", 4f);
            }
            AplicarPipaEquipada();
            jogador.personagem?.Tocar("frustrado");
        }

        void AtualizarPipaCaida()
        {
            AtualizarCasa();
            if (!pipaCaida) return;
            if (pipa.state == EstadoPipa.Guardada || pipa.Active) { pipaCaida = false; return; }   // recolheu a tempo
            if (Time.time - pipaCaidaDesde < PIPA_PARA_LOJA_S) return;
            pipaCaida = false;
            Equip.MandarParaLoja(estado.equip, Equip.PipaEquipada(estado.equip));
            pipa.Sumir();
            estado.Salvar();
            AplicarPipaEquipada();
            hud.Toast("Sua pipa já está disponível na loja. Vá recuperá-la!", "neutro", 4f);
        }

        /// <summary>Colecionável que vira equipamento (níveis 1–4 por atividades, Bíblia P1).</summary>
        void ColetarEquip(string flag, string nome, System.Action<EstadoEquipamento> criar)
        {
            estado.itens.Add(flag);
            criar(estado.equip);
            estado.Salvar();
            hud.Toast($"{nome} guardado na bag! (Enter)", "bom", 2.4f);
        }
    }
}
