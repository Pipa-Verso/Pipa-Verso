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
        /// <summary>
        /// 11/12/2026 (Eduardo, item 1: "para entrar na casa hoje o prompt é 'E entrar em casa (garagem)' e ele entra pelo portão da
        /// garagem; o certo é entrar pela PORTA"): a porta da G131 (Casa_G131_Porta_03, vão x −35,05…−33,97, face em z 54,65 medida na
        /// cena), pelo lado da rua — o mesmo lugar onde o jogador sai do quarto (PortaCasaJogador).
        /// </summary>
        static readonly Vector3 PORTA_CASA_FORA = new Vector3(-34.51f, 0.3f, 55.4f);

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
            // 11/12/2026 (item 1): entra-se em casa pela PORTA (vai para o quarto); o portão da garagem fica só para guardar a bike
            casaEntrar = Interativos.Criar("casa_entrar", PORTA_CASA_FORA, "entrar em casa", 1.8f, () =>
            {
                if (tela != TelaDemo.Jogo || EmCena || emTransicao) return;
                if (!IrParaOQuarto()) hud.Toast("O quarto não está nesta versão do jogo.", "neutro", 2f);
            });
            casaGaragem = Interativos.Criar("casa_garagem", PORTAO_CASA_FORA, "guardar a bike (garagem)", 1.8f, () =>
            {
                if (tela != TelaDemo.Jogo || EmCena) return;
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
            // 02/12/2026 (Eduardo, item 4: "o quarto deve sempre estar acessível no jogo e com a marcação no mapa e no gps"): o mesmo
            // marcador (minimapa preso no aro, mapa grande, lista "Lugares" e rota do GPS), agora "Meu quarto" — entra-se pelo portão
            gps?.Marcador(MARCA_CASA, "Meu quarto", "ponto", PORTA_CASA_FORA, MARCA_CASA, fixoNoAro: true, ancorado: true);   // 11/12/2026 (item 1): na porta
        }

        // ------------------------------------------------------------ bike na garagem (16/10/2026)
        const string BIKE_GARAGEM = "bike_garagem:";
        Interativo casaEntrar, casaGaragem, casaSairComBike;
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
            if (casaGaragem != null) casaGaragem.ativo = BikePertoDoPortao() != null;   // 11/12/2026 (item 1): a garagem só guarda a bike; a pé, entra-se pela porta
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
            bool skateVisivel = meuSkate != null && !meuSkate.Montado && estado.skate.onde != "casa" && estado.skate.onde != "bag"   // 02/12/2026 (item 14): na bag não fica no mapa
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

        // ------------------------------------------------------------ casa por dentro (Interior_casa: só a garagem)
        // Pontos no referencial da sala (Unity = (−x, z, −y) do Blender; origem = canto do piso do antigo quarto).
        // Garagem: Blender x −4,44…−0,12; porta para o quarto em x = 0, y 0,35…1,20.
        // 02/12/2026 (item 4 + 5, opção (a)): o quarto que ficava do outro lado desta porta (x 0…3,2, com o baú antigo, o guarda-roupa
        // e a cama) foi APAGADO — o quarto do jogador é um só, o da cena Quarto (JogoQuartoDoJogador). A porta da garagem leva a ele.
        static readonly Vector3 CasaPortao = new Vector3(4.05f, 0.3f, -1.8f);          // portão de enrolar (sair)
        static readonly Vector3 CasaPortaLadoGaragem = new Vector3(0.5f, 0.3f, -0.78f);

        /// <summary>Interativos da garagem: porta para o quarto (troca para a cena do quarto), portão para a rua e sair com a bike.</summary>
        void PrepararCasa(Transform sala)
        {
            Vector3 P(Vector3 local) => sala.TransformPoint(local);
            AbaixarBrilhoLampadas(sala);   // o vidro da lâmpada vem do Blender com brilho forte e estoura a tela
            Interativos.Criar("casa_porta_garagem", P(CasaPortaLadoGaragem), "entrar no quarto", 0.9f, () =>
            {
                if (tela != TelaDemo.Jogo || emTransicao) return;
                if (!IrParaOQuarto()) hud.Toast("O quarto não está nesta versão do jogo.", "neutro", 2f);
            });
            Interativos.Criar("casa_portao", P(CasaPortao), "sair para a rua", 1.4f, SairInterior);
            // do lado de quem chega pela entrada: fica mais perto que a bike, então o E é "sair com a bike" e não "montar"
            casaSairComBike = Interativos.Criar("casa_sair_bike", P(CasaVagaBike + new Vector3(0.25f, 0f, 0.75f)), "sair com a bike", 1.3f, SairComBike);
            casaSairComBike.ativo = BikeGuardada() != null;
            var e = sala.Find("entrada"); if (e != null) e.localPosition = CasaEntradaAPe;   // a vaga da bike fica livre
            // 18/11/2026 (T14): as peças da garagem chegam com as cenas de setor perto (PecasDaSala): lâmpada sem estourar a tela
            PipaVerse.Mundo.PecasDaSala.AoLigar(sala, pecas => CasaNoSetor(sala, pecas));
        }

        /// <summary>Cor, alcance, resistência e rabiola da pipa equipada.</summary>
        void AplicarPipaEquipada()
        {
            // 02/12/2026 (item 07): a pipa caída ainda é a "pipa" do jogador: antes de vestir a nova (outra da bag, a grátis da loja),
            // a caída vira uma cópia no mapa com a aparência dela — senão a pipa caída trocaria de cara no chão
            if (caidaNaMao != null && (pipa.state == EstadoPipa.Cortada || pipa.state == EstadoPipa.Perdida)) LargarPipaCaida();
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
                // A pipa pode ser recriada (ex.: recarga da cena) mantendo este cache no JogoEquipamento.
                // Só a chave cacheada não prova que a instância atual já recebeu o modelo.
                if (ch != pipaModeloAplicado || pipa.ModeloAtual != ch) { pipa.TrocarModeloRef(skin.modeloRef); pipaModeloAplicado = ch; }
                pipa.tail = !PipasModelos.TemCauda(skin.modeloRef);   // 07/12/2026: o lote 2 não tem cauda própria: vai a rabiola de fitas (cores do nível da rabiola)
                pipa.lift = 1.3f; pipa.multResposta = 1f;
                pipa.ComprimentoRabiola(LacosRabiola(p));   // 11/12/2026 (item 3): tamanho comprado na loja
                FirmezaDaRabiola(p);   // 11/12/2026 (CQ do item 3): o tamanho vale também na pipa-modelo (a de cauda própria inclusive)
            }
            else AplicarPipaConstruida(p, skin != null ? skin.cor : (Color?)null, skin != null ? skin.CorBaixo : (Color?)null);
            // 19/10/2026: o nível da armação e do cabresto aparece na pipa (o mesmo acabamento da loja)
            int arm = 0, cab = 0;
            if (p != null) foreach (var c in Equip.ComponentesDe(eq, p)) { if (c.tipo == "armacao") arm = c.nivel; else if (c.tipo == "cabresto") cab = c.nivel; }
            pipa.AcabamentoPecas(arm, cab);
            // 18/11/2026 (T5): o carretel na mão é o do nível equipado (latinha, garrafa PET, lata de leite ou carretilha)
            var carEq = Equip.CarretelEquipado(eq);
            // 07/12/2026 (reformulação do combate, item 6): o nível da linha no carretel entra na conta do corte
            pipa.nivelLinha = Mathf.Clamp(Equip.LinhaNoCarretel(eq, carEq)?.nivel ?? 1, 1, 10);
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
            if (chave != pipaModeloAplicado || pipa.ModeloAtual != modelo) { pipa.TrocarModelo(modelo, imp, cima, baixo, simb); pipaModeloAplicado = chave; }
            pipa.SetCores(cima, baixo);
            pipa.lift = 1.3f; pipa.multResposta = 1f;
            if (p == null || !p.Construida) { pipa.ComprimentoRabiola(LacosRabiola(p)); FirmezaDaRabiola(p); return; }   // 11/12/2026 (item 3): tamanho comprado na loja
            if (ColorUtility.TryParseHtmlString(p.corRabA, out var ra) && ColorUtility.TryParseHtmlString(p.corRabB, out var rb)) pipa.CoresRabiola(ra, rb);
            pipa.ComprimentoRabiola(LacosRabiola(p));
            float est = 1f, forca = 1f, resp = 1f, res = 1f;
            if (PipaRealista.NormalizarFormato(p.formato) == "quadrada") forca *= 1.08f;   // 11/11/2026: só a quadrada
            if (p.vareta == "fina") resp *= 1.08f; else res *= 1.08f;
            if (p.rabiola == "longa") est *= 1.06f; else if (p.rabiola == "curta") { est *= 0.94f; resp *= 1.05f; }
            pipa.stability *= est;
            pipa.lift = 1.3f * forca;
            pipa.multResposta = resp;
            pipa.lineStrength *= res;
        }

        /// <summary>
        /// 11/12/2026 (CQ do item 3: "Aumentar não muda nada nas pipas-modelo que têm cauda própria"): o tamanho comprado muda o voo de
        /// toda pipa, como já mudava na feita à mão (<see cref="AplicarPipaConstruida"/>): longa = 6% mais firme no vento; curta = 6%
        /// menos firme e 5% mais solta.
        /// </summary>
        void FirmezaDaRabiola(ItemEq p)
        {
            if (p == null) return;
            if (p.rabiola == "longa") pipa.stability *= 1.06f;
            else if (p.rabiola == "curta") { pipa.stability *= 0.94f; pipa.multResposta *= 1.05f; }
        }

        /// <summary>11/12/2026 (item 3): laços da corrente da rabiola pelo tamanho da pipa (curta 14, média 21, longa 30).</summary>
        static int LacosRabiola(ItemEq p) => p == null ? 21 : p.rabiola == "curta" ? 14 : p.rabiola == "longa" ? 30 : 21;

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

        /// <summary>Cortaram a pipa do jogador: perde a linha do corte (60% do trecho até a pipa) e começa a contar a queda.</summary>
        void AoCortaremMinhaPipa()
        {
            CobrarPerdaDoCorte();
            estado.Salvar();
            // 02/12/2026 (item 07): no mundo livre vale a pipa caída no mapa (RegistrarPipaCaida); em missão/cena, como antes
            if (RegistrarPipaCaida()) return;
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
            AtualizarPipaCaidaNoMapa();   // 02/12/2026 (item 07): mundo livre
            AtualizarMarcasPoste();       // 11/12/2026 (item 18): pipa presa no fio sempre no mapa e no minimapa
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

        // ------------------------------------------------------------ 02/12/2026 (lote 02/12, item 07): pipa caída no mapa
        // Eduardo: "Precisa ter como eu ignorar minha pipa se ela for cortada, porque o jogo agora não tá deixando fazer mais nada se
        // não ir buscar ela ... tem a rota localização com um tempo pra poder ir buscar e se não for buscar ela deve ficar no mapa pra
        // qualquer um pegar ... se tiver com skin comprada a skin volta pro dono". Aprovado: (1) ignorar e seguir jogando (outra da bag,
        // a grátis da loja); (2) caída no mapa com rota e tempo; (3) acabou o tempo, qualquer um pega — fora do online, os empinadores.
        // Causa do "não deixa fazer nada": a pipa cortada continuava EQUIPADA e na bag (a loja recusava a grátis: "você já tem pipa na
        // bag") e o objeto da pipa do jogador continuava no mundo (Cortada/Perdida: o F não soltava outra). E no mundo livre (corte da
        // molecada, Missao) nem a regra antiga das 5 min rodava: só correr atrás dela.
        // Agora, no mundo livre: cortou = a pipa sai do equipamento na hora (Equip.MandarParaChao) e fica marcada no mapa com rota e
        // tempo (GPS "alvo que anda"). Equipar outra / pegar a grátis / F com outra pronta = a caída vira uma cópia no chão
        // (Pipa.LargarCaida, a mesma ideia da enroscada no poste) com "E  pegar a sua pipa" e marcador no mapa. Acabou o tempo: fica
        // no chão para qualquer um; com o jogador longe, um empinador pega — a skin comprada fica com o dono (Equip.LevadaDoChao);
        // pipa protegida (Rubis, nível 10, torneio, campanha) não fica com ninguém e volta ao dono.
        // No Modo Online o equipamento é do servidor: a mesma regra vai pelas rotas do Nakama (tools/online/servidor/modulo/src/
        // pipa_caida.ts): equip_pipa_caiu (cortou), equip_pipa_chao_pegar (o dono pega), pipa_chao_lista + pipa_chao_pegar_outro (as
        // caídas vencidas de OUTROS jogadores aparecem no mapa e qualquer um pega: o dono perde a pipa, a skin comprada fica com ele, e
        // quem pegou ganha a quadrada no nível grátis). No online quem pega são os jogadores (os empinadores só fora do online).

        /// <summary>Uma pipa cortada do jogador no mapa.</summary>
        class PipaCaida
        {
            public string uid, marca, nome;
            /// <summary>A caída largada no mapa (null = ainda é o objeto da pipa do jogador, caindo/no chão).</summary>
            public Pipa copia;
            public long fim;
            public Interativo pegar;
            public bool avisouFim, avisouMinuto, coletando;
            public EstadoPipa estadoAntes;
            /// <summary>Online: caída vencida de OUTRO jogador (id da conta dele); null = minha.</summary>
            public string outroDono;
        }

        readonly System.Collections.Generic.List<PipaCaida> caidas = new System.Collections.Generic.List<PipaCaida>();
        /// <summary>A caída que ainda é o objeto <c>pipa</c> do jogador (não foi largada).</summary>
        PipaCaida caidaNaMao;
        EstadoPipa caidaEstadoAntes;
        bool caidasRecriadas;
        const string MARCA_PIPA_CAIDA = "minha_pipa_caida_", ICONE_PIPA_CAIDA = "conserto_pipa";
        /// <summary>02/12/2026 (item 07): depois do tempo, um empinador só pega a caída com o jogador a mais disto (m): nada some na frente dele.</summary>
        const float CAIDA_NPC_LONGE = 60f;
        /// <summary>02/12/2026 (item 07): alcance (m) do "E  pegar a sua pipa" na caída largada.</summary>
        const float CAIDA_PEGAR_M = 2.5f;

        static long AgoraUtc => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        /// <summary>Online: de quanto em quanto (s) o jogo pergunta ao servidor pelas caídas vencidas de outros jogadores.</summary>
        const float CAIDAS_OUTROS_S = 30f;
        float caidasOutrosT = 5f;

        /// <summary>Online: manda a mudança da pipa caída ao servidor e copia a resposta (equip) para o estado; a recusa vira aviso.</summary>
        void CaidaNoServidor(string rota, Newtonsoft.Json.Linq.JObject pedido, System.Action<Newtonsoft.Json.Linq.JToken> depois = null)
        {
            if (!ModoJogo.Online) return;
            var origem = estado;
            var conta = PipaVerse.Online.OnlineJogo.Conta;
            var titular = conta.Cliente.Sessao?.userId;
            pedido["pedidoId"] = "";   // o LojaServidor põe um pedidoId (o mesmo pedido não se aplica duas vezes)
            PipaVerse.Online.LojaServidor.Chamar(rota, pedido, r =>
            {
                if (this == null || estado == null || estado != origem || !ModoJogo.Online ||
                    PipaVerse.Online.OnlineJogo.Conta != conta || conta.Cliente.Sessao?.userId != titular) return;
                PipaVerse.Online.LojaServidor.Aplicar(estado, r);
                estado.Salvar();
                depois?.Invoke(r);
            }, falha => { if (hud != null) hud.Toast(falha, "neutro", 3.5f); });
        }

        /// <summary>
        /// Cortaram a pipa do jogador no mundo livre: ela sai do equipamento (o jogador já pode equipar outra ou pegar a grátis) e passa a
        /// ser a pipa caída, com rota e tempo. Devolve falso fora do mundo livre (missão/cena: vale a regra de antes).
        /// </summary>
        bool RegistrarPipaCaida()
        {
            if (caidaNaMao != null) return true;
            if (estado == null || pipa == null || !MundoLivrePerseguicao) return false;
            if (pipa.state != EstadoPipa.Cortada && pipa.state != EstadoPipa.Perdida) return false;
            var item = Equip.PipaEquipada(estado.equip);
            if (item == null) return false;
            long fim = AgoraUtc + Equip.ChaoSegundos;
            var p = pipa.position;
            Equip.MandarParaChao(estado.equip, item, p.x, p.y, p.z, fim);
            estado.Salvar();
            if (ModoJogo.Online)
                SincronizarQueda(item.uid, p, pipa.corteId == perdaCobradaId && pipa.corteId > 0 ? pipa.PerdaCorte : 0f);
            caidaNaMao = new PipaCaida { uid = item.uid, marca = MARCA_PIPA_CAIDA + item.uid, nome = item.nome, fim = fim, estadoAntes = pipa.state };
            caidas.Add(caidaNaMao);
            hud.Toast($"Cortaram sua pipa! Ela está marcada no mapa: {Equip.ChaoSegundos / 60} min para ir buscar. Ou equipe outra na bag (Enter) " +
                      "ou pegue a grátis na Reelo Pipas e siga jogando.", "ruim", 5f);
            return true;
        }

        /// <summary>F longe da pipa caída: com outra pipa pronta para subir, a caída fica no mapa e a outra sobe; senão, explica o que fazer.</summary>
        void IgnorarPipaCaidaNoF()
        {
            if (caidaNaMao == null || empinando || (pipa.state != EstadoPipa.Cortada && pipa.state != EstadoPipa.Perdida) || PertoDaPipa()) return;
            if (Equip.PodeEmpinar(estado.equip, out _)) { LargarPipaCaida(); return; }
            hud.Toast("Sua pipa caída está marcada no mapa. Para soltar outra agora, equipe uma pipa na bag (Enter) ou pegue a grátis na Reelo Pipas.", "neutro", 4f);
        }

        /// <summary>A caída deixa de ser a pipa do jogador: vira uma cópia no mapa (ou, na mão de um ladrão, ele foge com ela).</summary>
        void LargarPipaCaida()
        {
            var c = caidaNaMao; if (c == null) return;
            var pp = PerseguicaoPipas.Instancia;
            if (pp != null && pp.ComAlguem) { pp.SumirComPipa(); return; }   // nas mãos/boca de alguém: a regra do ladrão (PipaLevadaPeloLadrao)
            caidaNaMao = null;
            gps?.PararDeSeguir();
            c.copia = pipa.LargarCaida();
            if (c.copia == null) { RemoverCaida(c); return; }
            c.estadoAntes = c.copia.state;
        }

        void SincronizarQueda(string uid, Vector3 pos, float perda)
        {
            var pedido = new Newtonsoft.Json.Linq.JObject {
                ["uid"] = uid, ["x"] = pos.x, ["y"] = pos.y, ["z"] = pos.z,
                ["perdaMm"] = Mathf.RoundToInt(perda * 1000f)
            };
            var origem = estado;
            var conta = PipaVerse.Online.OnlineJogo.Conta;
            var titular = conta.Cliente.Sessao?.userId;
            int abandono = 0;
            bool confirmada = false;
            void EnviarAbandono()
            {
                if (!confirmada || abandono <= 0 || !ModoJogo.Online || estado != origem ||
                    PipaVerse.Online.OnlineJogo.Conta != conta || conta.Cliente.Sessao?.userId != titular) return;
                CaidaNoServidor("equip_linha_abandonar", new Newtonsoft.Json.Linq.JObject {
                    ["quedaId"] = (string)pedido["pedidoId"], ["metrosMm"] = abandono
                });
                abandono = 0;
            }
            // A resposta da queda pode chegar depois de o jogador largar a linha.
            if (pipa.TemTrechoMao && pipa.aoAbandonarTrecho != null)
                pipa.aoAbandonarTrecho = metros =>
                {
                    abandono = Mathf.RoundToInt(metros * 1000f);
                    EnviarAbandono();
                };
            CaidaNoServidor("equip_pipa_caiu", pedido, r =>
            {
                confirmada = true;
                EnviarAbandono();
            });
        }

        int perdaCobradaId;
        /// <summary>
        /// 07/12/2026 (reformulação do combate, item 8): cobra da linha instalada a perda do último corte da pipa do jogador UMA vez
        /// (pelo <see cref="Pipa.corteId"/>), venha o corte de onde vier (rival, molecada do Missao, desafio). Devolve se cobrou agora.
        /// </summary>
        bool CobrarPerdaDoCorte()
        {
            if (pipa == null || estado == null || pipa.corteId == 0 || pipa.corteId == perdaCobradaId) return false;
            perdaCobradaId = pipa.corteId;
            float saiu = Equip.PerderLinha(estado.equip, pipa.PerdaCorte);
            var origem = estado;
            var linha = Equip.LinhaNoCarretel(origem.equip, Equip.CarretelEquipado(origem.equip));
            if (pipa.TemTrechoMao && linha != null && !RodaSemPerdaDeCorte)
                pipa.aoAbandonarTrecho = metros =>
                {
                    if (estado != origem || RodaSemPerdaDeCorte) return;
                    if (Equip.PerderTrecho(Equip.De(origem.equip, linha.uid), metros) > 0f) origem.Salvar();
                };
            Debug.Log($"[PerdaLinha] corte={pipa.corteId} trecho={pipa.TrechoCortado:0.0} m perda={pipa.PerdaCorte:0.0} m saiu={saiu:0.0} m");
            return true;
        }

        /// <summary>A pipa caída que o ladrão levou (PipaLevadaPeloLadrao): o item dela, e ela sai da lista.</summary>
        ItemEq TirarCaidaDoLadrao()
        {
            var c = caidaNaMao; if (c == null) return null;
            caidaNaMao = null;
            RemoverCaida(c);
            return estado != null ? Equip.De(estado.equip, c.uid) : null;
        }

        void AtualizarPipaCaidaNoMapa()
        {
            if (estado == null || pipa == null) return;
            if (!caidasRecriadas && tela == TelaDemo.Jogo) { caidasRecriadas = true; RecriarPipasNoChao(); }
            // corte da molecada no mundo livre (Missao) e qualquer outro corte que não passou pelo AoCortaremMinhaPipa
            // 09/12/2026: no relô e nas missões da roda da Vila (Otávio) o corte/enrosco não cobra linha nem vira pipa caída
            // no mapa: o jogador relança ali mesmo (JogoRodaVila.RodaSemPerdaDeCorte)
            if (pipa.state == EstadoPipa.Cortada && caidaEstadoAntes != EstadoPipa.Cortada && !RodaSemPerdaDeCorte) { if (CobrarPerdaDoCorte()) estado.Salvar(); if (caidaNaMao == null) RegistrarPipaCaida(); }
            caidaEstadoAntes = pipa.state;
            var pj = jogador != null ? jogador.Posicao : pipa.position;
            long agora = AgoraUtc;

            var m = caidaNaMao;
            if (m != null)
            {
                if (pipa.state != EstadoPipa.Cortada && pipa.state != EstadoPipa.Perdida) { caidaNaMao = null; DevolverCaida(m, false); }   // pegou (F / E do resgate) ou voltou a voar
                else
                {
                    GuardarPosicao(m, pipa.position);
                    var pp = PerseguicaoPipas.Instancia;
                    if (pp == null || !pp.ComAlguem) gps?.Seguir(agora < m.fim ? $"Sua pipa {Relogio(m.fim - agora)}" : "Sua pipa (qualquer um pega)", ICONE_PIPA_CAIDA, pipa.position);
                    AvisosDoTempo(m, agora);
                    if (agora >= m.fim && DistPlana(pipa.position - pj) > CAIDA_NPC_LONGE) LargarPipaCaida();
                }
            }

            for (int i = caidas.Count - 1; i >= 0; i--)
            {
                var c = caidas[i];
                if (c.copia == null) continue;
                if (c.outroDono == null) { var it = Equip.De(estado.equip, c.uid); if (it == null || it.local != "chao") { RemoverCaida(c); continue; } }   // pegou / outro levou
                // continua a queda (PassoCortada) e pousa dentro da cidade, num chão alcançável a pé (item 05: PousoNaCidade), como a do jogador
                c.copia.Update(Time.deltaTime, c.copia.position, null);
                c.estadoAntes = c.copia.state;
                var pos = c.copia.position;
                GuardarPosicao(c, pos);
                if (gps != null)
                {
                    gps.Marcador(c.marca, c.outroDono != null ? "Pipa caída (qualquer um pega)" : agora < c.fim ? "Minha pipa caída" : "Minha pipa caída (qualquer um pega)",
                                 "ponto", pos, c.marca, fixoNoAro: c.outroDono == null);
                    gps.TrocarIcone(c.marca, ICONE_PIPA_CAIDA);
                }
                if (c.copia.state == EstadoPipa.Perdida)
                {
                    var alvo = pos + Vector3.up * 0.05f;
                    if (c.pegar == null) { var cc = c; c.pegar = Interativos.Criar("pegar_pipa_caida_" + c.uid, alvo, c.outroDono != null ? "pegar a pipa caída" : "pegar a sua pipa", CAIDA_PEGAR_M, () => PegarCaida(cc)); }
                    else if ((c.pegar.transform.position - alvo).sqrMagnitude > 0.25f) c.pegar.transform.position = alvo;
                }
                if (c.outroDono != null) continue;
                AvisosDoTempo(c, agora);
                // fora do online, os empinadores pegam; no online, outro jogador (pipa_chao_pegar_outro) — o dono ainda pode pegar a dele
                if (!ModoJogo.Online && agora >= c.fim && DistPlana(pos - pj) > CAIDA_NPC_LONGE) LevadaPorEmpinador(c);
            }
            if (ModoJogo.Online && tela == TelaDemo.Jogo && (caidasOutrosT -= Time.deltaTime) <= 0f) { caidasOutrosT = CAIDAS_OUTROS_S; PedirCaidasDosOutros(); }
        }

        /// <summary>Online: as caídas vencidas de outros jogadores entram no mapa (deitadas no chão, "E  pegar a pipa caída").</summary>
        void PedirCaidasDosOutros()
        {
            if (!PipaVerse.Online.OnlineJogo.Conta.Logado) return;
            PipaVerse.Online.LojaServidor.Chamar("pipa_chao_lista", new Newtonsoft.Json.Linq.JObject(), r =>
            {
                if (estado == null || !(r?["pipas"] is Newtonsoft.Json.Linq.JArray l)) return;
                var vistas = new System.Collections.Generic.HashSet<string>();
                foreach (var o in l)
                {
                    string dono = (string)o["dono"], uid = (string)o["uid"];
                    if (string.IsNullOrEmpty(dono) || string.IsNullOrEmpty(uid)) continue;
                    string marca = MARCA_PIPA_CAIDA + dono + "_" + uid;
                    vistas.Add(marca);
                    if (caidas.Exists(x => x.marca == marca)) continue;
                    var pos = new Vector3((float?)o["x"] ?? 0f, (float?)o["y"] ?? 0f, (float?)o["z"] ?? 0f);
                    caidas.Add(new PipaCaida { uid = uid, outroDono = dono, marca = marca, nome = (string)o["nome"] ?? "Pipa", fim = 0, estadoAntes = EstadoPipa.Perdida,
                                               copia = Pipa.PousarCaida(vento, Color.white, MaterialPipa.Papel, pos) });
                }
                foreach (var c in caidas.FindAll(x => x.outroDono != null && !vistas.Contains(x.marca))) RemoverCaida(c);   // outro jogador já pegou / o dono buscou
            }, _ => { }, leitura: true);
        }

        static string Relogio(long s) { s = System.Math.Max(0, s); return $"{s / 60}:{s % 60:00}"; }

        void GuardarPosicao(PipaCaida c, Vector3 p)
        {
            if (c.outroDono != null) return;
            var it = Equip.De(estado.equip, c.uid);
            if (it != null && it.local == "chao") { it.chaoX = p.x; it.chaoY = p.y; it.chaoZ = p.z; }
        }

        void AvisosDoTempo(PipaCaida c, long agora)
        {
            if (!c.avisouMinuto && agora < c.fim && c.fim - agora <= 60) { c.avisouMinuto = true; hud.Toast("Falta 1 minuto para a sua pipa caída ficar para qualquer um. Ela está marcada no mapa.", "neutro", 3.5f); }
            if (!c.avisouFim && agora >= c.fim) { c.avisouFim = true; hud.Toast("Acabou o tempo: a sua pipa caída agora fica no mapa para qualquer um pegar.", "ruim", 3.5f); }
        }

        void ColetarOnline(PipaCaida c, bool avisar)
        {
            if (!ModoJogo.Online || c.coletando || !caidas.Contains(c)) return;
            var origem = estado;
            var conta = PipaVerse.Online.OnlineJogo.Conta;
            var titular = conta.Cliente.Sessao?.userId;
            bool Atual() => this != null && ModoJogo.Online && estado == origem &&
                PipaVerse.Online.OnlineJogo.Conta == conta && conta.Cliente.Sessao?.userId == titular;
            var pedido = new Newtonsoft.Json.Linq.JObject { ["pedidoId"] = "", ["uid"] = c.uid };
            if (c.outroDono != null) pedido["dono"] = c.outroDono;
            c.coletando = true;
            void Falha(string mensagem)
            {
                c.coletando = false;
                if (!Atual()) return;
                if (hud != null) hud.Toast(mensagem, "neutro", 3.5f);
                // Se a pipa da mao ja foi guardada, restaurar a interacao no chao.
                if (c.outroDono == null && c.copia == null && caidas.Contains(c))
                {
                    RemoverCaida(c);
                    RecriarPipasNoChao();
                }
            }
            PipaVerse.Online.LojaServidor.Chamar(c.outroDono == null ? "equip_pipa_chao_pegar" : "pipa_chao_pegar_outro", pedido, r =>
            {
                c.coletando = false;
                if (!Atual()) return;
                if (!(r?["equip"] is Newtonsoft.Json.Linq.JObject))
                {
                    Falha("Nao foi possivel confirmar a coleta.");
                    return;
                }
                PipaVerse.Online.LojaServidor.Aplicar(estado, r);
                estado.Salvar();
                if (caidas.Contains(c)) RemoverCaida(c);
                if (c.outroDono == null && pipa != null && pipa.state == EstadoPipa.Guardada) AplicarPipaEquipada();
                var msg = c.outroDono != null ? (string)r["mensagem"] :
                    (string)r["destino"] == "bau" ? Equip.MsgMochilaCheia : "Pipa recuperada!";
                if (hud != null && (avisar || (string)r["destino"] == "bau") && !string.IsNullOrEmpty(msg))
                    hud.Toast(msg, "bom", 3.5f);
            }, Falha);
        }

        /// <summary>"E  pegar a sua pipa" na caída largada.</summary>
        void PegarCaida(PipaCaida c)
        {
            if (!caidas.Contains(c)) return;
            if (c.outroDono != null) { ColetarOnline(c, true); return; }
            DevolverCaida(c, true);
        }

        /// <summary>A caída volta ao dono (pegou do chão; ou protegida, que ninguém leva).</summary>
        void DevolverCaida(PipaCaida c, bool avisar, string porque = null)
        {
            if (ModoJogo.Online) { ColetarOnline(c, avisar); return; }
            string msg = "Pipa recuperada!";
            {
                var it = Equip.De(estado.equip, c.uid);
                if (it != null && it.local == "chao" && Equip.PegarDoChao(estado.equip, it, out var destino, out _))
                {
                    estado.Salvar();
                    msg = destino == "bau" ? $"{it.nome} recuperada. {Equip.MsgMochilaCheia}"
                        : Equip.PipaEquipada(estado.equip) == it ? $"{it.nome} recuperada e equipada." : $"{it.nome} recuperada e de volta na bag.";
                    if (destino == "bau") avisar = true;
                }
            }
            RemoverCaida(c);
            if (pipa.state == EstadoPipa.Guardada) AplicarPipaEquipada();   // volta para a mão com a aparência da equipada
            if (avisar) hud.Toast(porque != null ? porque + " " + msg : msg, "bom", 3.5f);
        }

        /// <summary>Acabou o tempo e o jogador está longe: um empinador pega a caída. A skin comprada fica com o dono.</summary>
        void LevadaPorEmpinador(PipaCaida c)
        {
            if (!caidas.Contains(c)) return;
            string quem = missao != null ? missao.EmpinadorPerto(c.copia != null ? c.copia.position : Vector3.zero, 150f) : null;
            quem = string.IsNullOrEmpty(quem) ? "Um empinador da rua" : quem;
            {
                var it = Equip.De(estado.equip, c.uid);
                if (it == null || it.local != "chao") { RemoverCaida(c); return; }
                if (!Equip.PodeSerLevada(estado.equip, it)) { DevolverCaida(c, true, $"{quem} achou a sua pipa caída, mas ela é protegida:"); return; }
                string skin = Equip.LevadaDoChao(estado.equip, it);
                estado.Salvar();
                var s = skin != "" ? Catalogo.De(skin) : null;
                hud.Toast(skin != "" ? $"{quem} pegou a sua pipa caída. A skin {(s != null ? s.nome : skin)} é sua e continua na sua coleção."
                                     : $"{quem} pegou a sua pipa caída.", "ruim", 4.5f);
            }
            RemoverCaida(c);
        }

        /// <summary>Tira a caída do mapa: cópia, "E  pegar", marcador e rota.</summary>
        void RemoverCaida(PipaCaida c)
        {
            if (c == null) return;
            if (c.copia != null) { c.copia.Destruir(); c.copia = null; }
            if (c.pegar != null) { Destroy(c.pegar.gameObject); c.pegar = null; }
            gps?.RemoverMarcador(c.marca);
            if (caidaNaMao == c) { caidaNaMao = null; gps?.PararDeSeguir(); }
            caidas.Remove(c);
        }

        /// <summary>Depois de carregar o save: as pipas que ficaram caídas voltam deitadas no chão onde estavam, com o tempo que sobrou.</summary>
        void RecriarPipasNoChao()
        {
            foreach (var it in new System.Collections.Generic.List<ItemEq>(Equip.NoChao(estado.equip)))
            {
                if (caidas.Exists(x => x.uid == it.uid)) continue;
                var skin = !string.IsNullOrEmpty(it.skin) ? Catalogo.De(it.skin) : null;
                Color cor = skin != null ? skin.cor : Color.white;
                if (skin == null && it.Construida) ColorUtility.TryParseHtmlString(it.corCima, out cor);
                var c = new PipaCaida { uid = it.uid, marca = MARCA_PIPA_CAIDA + it.uid, nome = it.nome, fim = it.chaoFim, estadoAntes = EstadoPipa.Perdida };
                c.copia = Pipa.PousarCaida(vento, cor, it.material, new Vector3(it.chaoX, it.chaoY, it.chaoZ));
                caidas.Add(c);
            }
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
