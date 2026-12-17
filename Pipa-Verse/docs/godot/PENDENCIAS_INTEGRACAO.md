# Pendências de integração (vindas dos relatórios dos lotes) — resolver ao juntar tudo

## raiz_jogo_1
- FilaCarga.PedirPrimeiro deve aceitar Callable (RestoDoStart virou função async com `sincrono`).
- MotorHistoria: eventos assinados com += precisam ser `signal`.
- Equip.ResgatarDoPoste / Equip.EquiparPipa / Pv.PilulaTinta: chamados esperando retorno Array (out).

## raiz_outros_1
- EmbaixoDagua.Criar() precisa ser chamado no boot (autoload/início), senão não existe.
- Shaders esperados: res://shaders/agua/agua_tela.gdshader e agua_particula.gdshader (fase 5).
- [DefaultExecutionOrder] → process_priority; Laco agora ordena late_update por process_priority (feito).
  Conferir que LimiteTornozeloJogador tem prioridade MAIOR que PoseCalculadaGenies e PesNoChao (Lei do Eduardo).
- Dados em espaço Unity espelhados na leitura (escadas_novas.json, escadas_mao.json, bmx_empurrar_bike.json,
  DadosSetoresCidade.aguas: célula cx Unity → -cx-1). Conferir consistência com quem mais lê esses dados.
- EspelhoPlanar sem plano de corte oblíquo: pode refletir o que está atrás da parede (testar no Quarto).
- Levar ao núcleo U: raycast_all, mover_cc, set_rotacao_global, check_capsule, aabb de mundo, frustum.

## raiz_jogo_3
- SAVE (obrigatório): posições gravadas pelo Unity (skate, bike, poste, ...) estão no espaço do Unity. Ao IMPORTAR o
  save antigo de LocalLow (Persistencia), espelhar x (−x) e rumos (−yaw) desses campos, uma vez, e gravar em user://save/.
- Contratos: PortaCasaJogador() → [porta, fora]; RetirarSkate() → [ok, msg]; PipaParaReu() → [pipa, mira];
  historia.PontoDeReinicio() → [ok, volta, yaw]; Equip.ResgatarDoPoste(e, item) → [ok, destino, motivo]. Conferir com Historia/Demo.
- JogoVida.Apagar(motivo) renomeado ApagarVida (colidia com static Apagar de jogo_cenas_loja).
- Título "Pipa Verso" do prólogo sem a fonte do jogo (usar Pv.Texto na integração).
- Levar ao U: dt_real (unscaledDeltaTime), bounds de renderer, rotação de câmera convertida.

## raiz_jogo_2
- ERRO DO GUIA (corrigido 29/11): blocos `#if GENIES_SDK` são ATIVOS no jogo e foram descartados no raiz_jogo_2
  (ConfirmarCriacaoGenies, FecharBarbearia, CancelarBarbearia, RestaurarVisual, RemoverModeloLegadoDoPlayer,
  AbrirGuardaRoupa, AplicarModelo). Pedido de restauração enviado ao agente. CONFERIR TODOS os lotes já entregues
  (raiz_jogo_1, raiz_outros_1, raiz_jogo_3) pelos 17 arquivos com GENIES_SDK.
- pontos.json, marcadores.json, diarias.json, Hall da Fama: dados em espaço Unity → espelhados no uso (PontoDe).
- Contratos: PercursoCaminho → [pontos, tipo]; CentroNoChao decide pelo tipo; MalhaDoModelo recebe instância.
- Pós-processamento URP → Environment (sem filtro de cor/vinheta: fase 5 pode fazer em shader de tela).

## Demo_3 + Diarias
- Boot: chamar ReinicioMenu.AoIniciarProcesso() uma vez antes da 1ª cena (era automático no Unity).
- TelaAbertura.RegistrarIniciador(Callable) substitui os AfterSceneLoad do Unity — quem precisava rodar após carregar cena deve se registrar.
- TelaCarregando passa TextAnchor como número (MiddleLeft=3...): UIUtil/Pv do lote UI devem aceitar.
- PlayerPrefs = user://prefs.cfg seção "PlayerPrefs" (padrão para todos).
- Conferir nomes: EstadoCampanha.prologoConcluido (camelCase); CatalogoAvatar.Instancia/Peca(id).partes[].malha/.material/entradas[].icone; Tri.Achar devolve algo com .position.

## Historia (save testado: leu jogador.json do Unity, missoesConcluidas=["1.1"])
- RESOLVE a pendência de save do raiz_jogo_3: Persistencia guarda posições em memória no espaço Godot e no ARQUIVO no
  espaço Unity (x negado) — save compatível nos dois sentidos. CONFERIR que o código do jogo não espelha de novo.
- Jogo deve preencher MotorHistoria.posJogador, yawJogador, resolverPonto (Vector3 espaço Godot ou null).
- estado_demo.gd: `equip.skins = []` atribui Array sem tipo a Array[String] (erro em execução) — corrigir.
- Membros esperados: HudUI.canvas/Toast/Objetivo; GpsMapa.waypoints/Limpar/AlternarMundo; Dialogo.F/Falar(seguir, falas: Array)/Cancelar.

## Mundo_2
- multidao_cidade.gd: 2 out/ref como Array-parâmetro (fora do §0.7) — checar quem chama.
- NavigationObstacle3D só recorta no próximo bake (não em tempo real como NavMeshObstacle carve).
- Recursos.carregar devolve .bytes como TEXTO: criar Recursos.bytes(caminho) → PackedByteArray (JanelasNoite usa local).
- VRAM: Godot não informa; perfil por placa só com -vram N.

## raiz_outros_2
- Personagem: PlayableGraph → AnimationPlayer manual, SEM root motion e SEM foot IK. Na integração: ligar Personagem aos
  clipes de res://animacoes_json via ClipesJson (lote Avatar_1) e reimplementar root motion pela trilha do Hips
  (delta horizontal do quadril por quadro aplicado ao nó). Pés: PesNoChao/PesNoChaoNpc cobrem o apoio (conferir Lei do Eduardo).
- LojaVitrineRodas.Config: valores de cena não aplicados (só os padrões do C#).
- Amarelinha (Objetos): PlaneMesh girado 180° — conferir visualmente o "CÉU" em +Z.
- PercursoTeste: coordenadas do roteiro -conferir espelhadas.
- Levar ao U: raycast_all, linecast, check_capsule, check_box, from_to_rotation, rotate_around, set_rot (mantendo escala).

## Mundo_3
- Inicialização: StreamingSetores, SombraConstrucao, PovoarCidade, PovoarArenaRuntime, RecolherNoite, TatuagensVazias
  usam _static_init — o boot precisa REFERENCIAR essas classes (ou chamar seus inicializadores) para rodarem.
- CenasSetores (Mundo_1) é quem carrega .scn dos setores (load_threaded_request).
- Montador CORRIGIDO (29/11): Bounds→AABB, Vector2i/Vector3i, classes [Serializable] aninhadas, .bytes→PackedByteArray
  (Recursos.bytes / bytes_de_asset). Remontar cenas com --refazer depois do porte.
- Contratos supostos: ChaoMundo.Medir→[ok,y,...]; CarroEstacionado.Limites→[ok,AABB]; CaoDeRua.Configurar(raca,esc,Animador);
  Jogador.Atual.go; FilaCarga.Pedir aceita função async.
- Levar ao U: amostrar_nav (SamplePosition), check_box/overlap_box, frustum (TestPlanesAABB), rotate_towards, relógio intra-quadro.
- NPCs/carros nascem em outros pontos (RNG do Godot ≠ .NET), determinístico.

## raiz_pipa_1 (física/visual da pipa, linha, rabiola, combate, carretel)
- Boot: chamar DicaPipaCeuGancho.Iniciar().
- pipa.gd depende do pipa_parede.gdpart (lote raiz_pipa_2): Varrer, PousarEm, ConferirPouso, PassoCaidaLivre,
  ApoioVisual (suposto [bool, dApoio]), ColidirSobra, LinhaNoChao, apoiada.
- Eventos estáticos Pipa.AoAparar/AoEnroscar → Signal em Pipa._Eventos (assinar com .connect).
- LineRenderer → Pipa.LinhaDesenho (faixa ImmediateMesh voltada à câmera) — candidata a ir para o núcleo.
- Linha: conferir visualmente espessura em px (PxNoMundo usa scaling_3d_scale + fov vertical) vs Unity (1 px, alfa mín. 0,7).

## Demo_1 (criação de personagem, diálogo, cachorro, capas barbearia, mochila, espaço das pipas)
- Dialogo.AoAvancar: static var Array[Callable] (não signal) — quem assina usa .append.
- CapaBarbeiroGravada: ajuste de capa em GDScript pode ficar MUITO mais lento que 15 s do C# → medir; se ruim,
  pré-calcular no Unity e exportar o resultado (cache em user://capa_barbearia).
- AlcasMochila: corpo vira 2 formas de face única (camadas 30/31); risco de corpo recém-criado não consultável no mesmo quadro (Jolt).
- Cachorro: AgenteNav local (sem desvio de obstáculos).
- missao.gd (Demo_2): conflito de membro `start` com Componente — avisado.
- Levar ao núcleo: Recursos.bytes (FEITO), check_capsule, AgenteNav (NavMeshAgent) compartilhado, tecla "apertou neste quadro".

## raiz_pipa_2+3 (parede/pouso, pipa realista, planador, rabiola de fitas, réu, rival, símbolo) — Pipa completa
- `Material` proibido como nome (esconde a classe): PipasModelos.Info/RabiolaFitas usam `Material_` (conferido: nenhum `.Material` restante).
- ConfigReu: vetores JÁ espelhados (não espelhar de novo no JogoReu).
- Rabiola nos fios: streaming deve esconder célula por `visible=false`.
- PipasModelos.RandomNet = Random do .NET reimplementado (mesmas pipas dos NPCs que no Unity) — candidato a substituir os RandomNumberGenerator dos outros lotes onde a sequência importa.
- Irmãos com nome repetido: nome Unity em meta("nome_unity") (PipaRealista.NomeUnity).
- U.sphere_cast devolve distância 0 quando já encosta (Unity ignora) — alinhar no núcleo; levar Linecast/CheckSphere ao U.

## Malhas com pele exportadas como estáticas (374 renderers: 267 pipas, Digo, mochilas, bichos, skate, 29 nas cenas)
- Exportador corrigido (29/11): malha "<id>_pele" com pesos/juntas + "ossos":[ids dos GameObjects-osso].
- Montador: criar Skeleton3D plano + Skin (bind = bindpose espelhado) e script PeleDeNos que copia a pose global dos nós-osso
  para os ossos a cada quadro (frame_pre_draw) — código portado continua movendo os nós (cauda da pipa, skate, rigs).
- Clipes genéricos (bichos/objetos): ExportarClipesGenericos → animacoes_genericas/<prefab>__<clipe>.json (pose local de cada nó por caminho).

## Demo_2 (estado da demo, catálogo, inventário, menu inicial, qualidade auto, missões, prévia de manobra)
- PlayerPrefs UNIFICADO na seção "prefs" de user://prefs.cfg (tela_abertura e voz_digo corrigidos de "PlayerPrefs"; guia atualizado).
- EstadoDemo pressupõe para_dict/de_dict em EstadoEquipamento/Bike/Skate/PipaManobras/Diarias (Historia/Diarias têm).
- Missao assume EspacoPipas.PlanejarCeu / EscolherAosPoucos async (Demo_1 fez como async: conferir assinatura).
- PersonagemMovel.AgenteMovel estende Cachorro.AgenteNav (Demo_1).
- Contratos assumidos: Personagem.MaoDireitaNoInstante/PosicaoMaoDireita → [ok, v]; VelocidadeNatural → float|null;
  RecolherNoite.Porta → [ok, porta]; Jogo.SoNaPrevia/Niveis/TextoRecompensaCorte estáticos; Publico.NaAba; CatalogoAvatar.SoltarNaoUsadas.

## Mundo_1 (carga da cidade, setores via ResourceLoader, ciclo dia/noite, chão, assentos/agenda NPC, corpo de luta, diagnóstico)
- Setores: load_threaded_request(.scn) + instantiate, filhos da cena principal com meta cena_setor; CenasSetores.CenaDe(nó) = GameObject.scene.
- Boot: carregar classes com _static_init (CicloDiaNoite, CortePorTamanho, CaixotesNoNavMesh, Censos, Diagnóstico + as do Mundo_3/raiz).
  → criar um script de BOOT (autoload) que referencia TODAS as classes com _static_init / Iniciar() listadas neste arquivo.
- Fase 5: calibrar intensidades de luz (valores do Unity), WhiteBalance sem efeito (só guardado), sol/postes: conferir direção (−Z).
- Pele na CPU duplicada em vários lotes (ApoioNoChao._Assar, Telefonando, VarredorPraca, Pedalar, Planador) → unificar no núcleo.
- Nomes de membros iguais a classes globais (Dados, Ordem, Mundo()) — só aviso de sombra.

## GTA4_Luta (47 tipos; lógica testada: 41 ações/35 resultados, danos e bloqueio IA = C#)
- golpes.gd:188 CORRIGIDO: U.get_comp(tv.Alvo.go, Morador) (Alvo é LutadorGTA).
- Boot: InstaladorLuta.Iniciar() (registra em TelaAbertura.RegistrarIniciador).
- APIs esperadas de outros lotes: EsporteTeclas.Manobras; TremorCamera.Disparar(nome, mult);
  EventosUrbanos.Anunciar(tipo, pos, autor=null, vitima=null); EventosUrbanos.AoAnunciar (Array[Callable] ou Signal); evento {tipo, posicao, autor, vitima}.
- Strings nulas do C# viraram "" (acaoLiberadaPorRamo, resultadoOponente, clipe).

## GTA4_Corpo (ragdoll) — LimitesAnatomicos rodou: "LEI OK" 15 juntas; RotAnat↔Angulos erro 1,5e-5°; joelho −30° → 0°
- Boot: GatilhosCorpo.Iniciar via TelaAbertura.RegistrarIniciador.
- IgnoreLayerCollision ajusta máscaras UMA vez por camada: objetos criados depois nessas camadas NÃO são ajustados → no
  integrador, aplicar a regra também a corpos novos (ou mover o ajuste para quando o objeto entra na árvore).
- Jolt: balanço da junta pode ser em pirâmide (não cone elíptico) — pose visível continua presa pela lei a cada quadro.
- Molas PD com teto de estabilidade (k ≤ 0,25·I/dt², d ≤ 0,8·I/dt): MEDIR em cena se corta mãos/pés.
- TESTAR EM CENA: ragdoll montado (queda, atropelamento) — nunca rodou ainda.
- Última edição de corpo_ativo.gd (MoverRaiz) não reverificada.

## GTA4_Jogador (atributos, equilíbrio, escorar/agarrar, pegadas, queda de altura, recuo de golpe, tombo de veículo)
- EventosUrbanos CONFERIDO: Anunciar(e_ou_tipo, pos, autor, vitima) aceita 4 args; AoAnunciar = Array de Callables (consumidores aceitam Array/Signal); EventoUrbano {tipo, posicao, autor, vitima}. OK com Luta/Corpo/Jogador.
- PegadasMaterial.AoPasso = lista de Callables (.append).
- Helper de CharacterController repetido em 4 arquivos → levar U.cc_move(go, d) ao núcleo.
- Limite ±60° da coluna no recuo (Lei do Eduardo) mantido.

## Avatar_2 (pés no chão NPC, sem penetração, tingir roupas/DXT, pesos de pele, streaming de texturas)
- Lei do Eduardo conferida no relatório: tornozelo −34…+19, cotovelo 144, punho 78, joelho 140, cadeira 2…140/33/18, restauração da perna fora da lei.
- DESEMPENHO a medir: TingirDxt (Burst → WorkerThreadPool, bem mais lento) e TingirRoupas (get_image síncrono por quadro).
  Se travar o jogo: pré-tingir/pré-comprimir no Unity e exportar as texturas prontas.
- StreamingTexturas: Godot 4.7 sem streaming de mip — só calcula orçamento.
- Levar ao núcleo: U.from_to_rotation, posição de mundo de ponto com pele (repetido em vários lotes).

## AvatarProprio (TESTADO em execução: menino/menina 11 malhas, humanoide completo, cabelo 10 ossos extras, boné 0/4836 fios atravessando, ficha ida-e-volta idêntica)
- roupas_genies.gd:110 CORRIGIDO: FormaCorpo.Malha(..., skin).
- Shaders Genies (MegaSkin/MegaHair/MegaEyes) → StandardMaterial3D só com cor base; demais cores em meta → .gdshader na fase 5.
- Catálogo "baixo" (qualidade baixa) não exportado → sempre alta.
- Animador: ler mapa humano da meta "humano" do Skeleton3D (hoje AvatarMontado escreve direto em Animador._cache) → ajustar núcleo.
- 1ª montagem de cada forma ~1 s (deformação GDScript), depois cache.
- Materiais do avatar só gravados em .tres depois do import das texturas (rodando).

## Trafego (rede, motoristas, semáforos, rodas, orçamento de carros, medidor de fluxo)
- PV_OTIMIZADO/UNITY_WEBGL desligados = CORRETO para PC (Standalone do Unity63 só define GENIES_SDK;TOOLBOX_FORCE_DEFAULT_LISTS).
  Na exportação WEB (fase 8) rever esses ramos (a cópia PipaVerse-Web usa outros defines).
- Boot: TrafegoCidade registra Iniciar/InscreverCarrosCenas em TelaAbertura.RegistrarIniciador via _static_init (carregar a classe).
- RaycastAll em malha côncava pode achar faces de baixo do mesmo colisor (Unity não dava) — observar em cena.
- Contratos p/ lotes GTA4_Veiculos/Populacao: RegrasTransito.AvaliarTroca(m, vAlvo, rnd)→[ok, nova, sNova], Projetar, TVerde/TAmarelo/TVermelhoTotal/Ciclo;
  DinamicaTrafego ALong/AFreio/AEmerg/ALateral/CabeNaCurva/ficha.massa; DanoVeiculo Destruido/Vida/vidaMax/Consertar/RegistrarImpacto;
  Quebravel.TentarDerrubar/Leve/Solto; AtropelamentoTrafego.ToqueReal; SonsCidade.Buzina; NpcsGenies.FichaBoa;
  CatalogoVeiculosTransito.Padrao.MultReto/ModeloDoObjeto.
- Levar ao Recursos: carga em segundo plano (load_threaded_request por chave do índice).

## Perseguicao (cães atrás do jogador, corredor da pipa, perseguição das pipas)
- Contrato CaoDeRua/BancoSons e nomes de estado das animações do cão enviados ao lote Animais+Audio (registrar animação também pelo nome do ESTADO do Animator).
- CorredorPipa usa ClipesJson + ReacaoNpc.AvaliarClipe (mesmo caminho do RevideNpc).
- PerseguicaoPipas se cria via _static_init (preload no fragmento do Jogo garante a carga).

## Rig humano (Digo e outros) — CORRIGIDO 29/11 no montador
- Rig Genies tem 2 hierarquias (ossos de animação Root/Hips/... + ossos de pele *Bind). Montador sobe ao topo do rig e cria
  UM Skeleton3D "Skeleton3D" com a árvore inteira (Digo: 139 ossos = esqueleto do avatar), malhas ligadas por nome,
  filhos não-osso → BoneAttachment3D. Animador.de OK (Hips 0,77 m, Head 1,28 m, LeftHand +x). Foto: evidence/godot-migracao/digo_esqueleto.png.
- Rigs não humanos (pipas, bichos) continuam com PeleDeNos (nós movem a malha).
- Refs de componentes para nós-osso apagados ficam inválidas (raro) — observar.
- ClipesJson usa trilhas "Skeleton3D:<osso>": bate com o nome do esqueleto do montador; o AvatarProprio usa "Esqueleto" →
  na integração, Personagem.UsarHumanoide deve reescrever o caminho das trilhas para o esqueleto real.
- Dialogo.Falar(seguir, Array) recebe Fala em algum chamador ("argument 2 should be Array but is Fala") → corrigir na integração.
- Cópia de recursos CORRIGIDA: GeniesNpcs/DigoGenies2/MochilasGenies estavam fora (filtro "Genies" pegava pastas do jogo).

## GTA4_Populacao+Transito (37 arquivos)
- DiretorPopulacao: boot via TelaAbertura.RegistrarIniciador (_static_init) — carregar a classe.
- Motorista deve ter .go/.pos/.s/.v/.Atual (lote Trafego portou motorista.gd: conferir).
- EventosUrbanos.MaisImportantePara assumido → [achou, evento] (conferir no eventos_urbanos.gd).
- Rotas .rrr em user://rotas no espaço Unity (x espelhado ao gravar/ler).

## FutebolPES_2 + GTA4_Camera (motor PES, câmera cinema, tremor, colisão da câmera, desfoque, névoa por altura)
- TremorCamera.Disparar(nome, mult) OK (luta). ColisaoCamera.SphereCast → [achou, hit] (camera_rig usa).
- ChutePES.Jogador esconde a global Jogador → pedido ao lote FutebolPES_1 renomear p/ JogadorChute e ajustar motor_pes.gd.
- DesfoqueSituacao: Godot sem motion blur de pós → só calcula IntensidadeBlur; fase 5: efeito de Compositor que leia esse valor.
- MotorPES.Ang renomeado AngGraus (colidia com classe Ang).

## GTA4_Npcs+Nucleo (63 arquivos: cérebro, personalidade, decisores, testemunhas, eventos urbanos, relações, tarefas)
- CerebroNpc.Personalidade → Personalidade_ ; Personalidade.Tem(ReacaoCrime) → TemReacao(r) (Tem(h) segue p/ Habitos).
- TarefaNpc.Id/Simples: filhas sobrescrevem _Id()/_Simples().
- Eventos estáticos = listas de Callable: EventosUrbanos.AoAnunciar, Testemunhas.AoTestemunhar/AoDenunciar, GanchosAnimacao.Tocar/AoFaltar.
- out → Array: MaisImportantePara→[achou, melhor] (bate com População), Decidir→[decidiu, tarefa], DecidirChoque→[tarefa, tempo], MultidaoChoque.Atual→[centro, raio2].
- Boot: InstaladorIaNpc.Criar via TelaAbertura.RegistrarIniciador.
- Lei do Eduardo: sem poses calculadas (TPoseReacao/TSusto só pedem animação aprovada).

## GTA4_Veiculos (35 tipos: CarroDirigivel/VehicleBody3D, dano/amassado, atropelamento, luzes, portas, flutuação, geração)
- TROCA DE NÓ no 1º quadro (RigidBody3D → VehicleBody3D, VeiculosGTA4.TrocarPorCorpo): referências guardadas ao nó antigo morrem.
  → Na integração: o MONTADOR deve criar VehicleBody3D direto quando o objeto tem PipaVerse...CarroDirigivel (e o porte pula a troca se já for VehicleBody3D).
- Quebravel: AddComponent<Rigidbody> também troca o nó (mesmo cuidado).
- Freio = força × dt (impulso por passo no Godot); esterço com sinal invertido (espelho) — testar dirigindo.
- Calibrar energia das luzes (faróis/semáforos) na fase 5.
- Falta SonsCidade.Buzina (lote Animais+Audio) — motorista.gd:594.
- Levar ao núcleo: CaixaDo/CentroLocal/Tamanho (BoxCollider), Formas (colliders), EhGatilho, TrocarPorCorpo.

## Animais+Audio (ClipesGenericos testado: galinha 6 anims, cão cur 26, transições OK)
- BancoSons CONVERTIDO (29/11): tools/godot/converter_banco_sons.py → recursos/banco_sons.json + 851 áudios em res://audio/unity/
  (0 referências faltando); BancoSons.Atual monta do JSON (_DoJson). PRECISA de import dos áudios novos.
- Mapa estado→clipe dos bichos: animacoes_genericas/estados.json (gerador salvo em tools/godot/gera_estados_animais.py).
- Buses: Master → Jogo → MixerPipaVerse (compressor) → 8 grupos; Protegido p/ ignoreListenerVolume.
  Players de outros lotes no bus "Master" NÃO abaixam na cutscene → na integração, mandar AudioStreamPlayers criados pelos lotes para os buses do MixSom.
- Rolloff Custom do Unity virou queda inversa (perde desvanecer final): ajustar de ouvido na fase 8.
- 115 JSON de clipes = 100 MB lidos sob demanda (1ª vez por prefab) — converter para .res na integração para carregar rápido.

## GTA4_Mundo (41: clima, objetos de rua, fratura procedural, sensores, placas, zonas, HUD, efeitos)
- Resources .mat/.asset carregados direto pelo código NÃO tinham sido exportados (FumacaMotor.mat, CeuNublado.mat, GotaChuva.mat,
  GeracaoTrafego.asset...) → ExportarResources rodando (resources/<rel>.json). Na integração: copiar_dados.py precisa indexar
  esses JSON (Material → res://materiais/unity/<id>.tres via montador; SO → dicionário) e o Recursos.carregar devolver o tipo certo.
- EfeitosGTA4.Material() → Material_() (quem chama precisa usar o nome novo).
- ObjetoDeRua.VirarCorpo: RigidBody3D envoltório "<nome>_corpo" (RigidBody apaga escala) — ida/volta via CorpoDe/RaizFisica/GoDoColisor.
- Juntas Generic6DOF: unidades de mola ≠ Unity; quebra de junta estimada no PassoFisico — testar postes.
- PosicaoHud.alvo → alvoCaminho (NodePath).

## Basquete+Bike+Centro (quadra/partida de basquete, atletas, bike tombada, desencaixe do corpo, guidão, elevador)
- RESOLVIDO: class_name Dados (basquete) escondia a classe interna Dados do planador.gd → renomeado BasqueteDados
  (arquivo basquete/basquete_dados.gd; registro com RENOMEAR fixo).
- Erros de outros arquivos vistos: gestos_npc.gd:151 PreCarregar com 6 args; mergulho.gd:186 tipo de `chao` não inferido;
  jogo.gd dialogo.Falar(fim, Fala) espera Array (linhas ~8629–8963).
- ElevadorTorre: terreo/topo/vidro como Dictionary/Array crus convertidos no start (nós pela meta unity_caminho).
- DesencaixeCorpo depende do Jolt acertar face de trás (hit_back_faces) com normal certa — TESTAR em jogo.
- QuadraBasquete.Material → NovoMaterial.

## INTEGRAÇÃO — achados gerais (29/11)
- "Objeto destruído == null" do Unity: no Godot a referência a nó liberado NÃO é null (dá "previously freed" ao passar a parâmetro tipado
  ou ao acessar). Corrigido em caes_atras_do_jogador.gd; varrer outros pontos conforme aparecerem no log (usar is_instance_valid).
- sceneLoaded em carga aditiva: TelaAbertura.AoCarregar agora emite scene_changed (sem isso o StreamingSetores nunca nascia → cidade cinza).
- Trafego.Conflitos levou 57 s em GDScript (C# do Unity bem menos) — otimizar (cache em disco do resultado, ou thread).
- Componentes sem porte nas cenas: NVBoids (59, bandos de pássaros/peixes), NavMeshSurface/NavMeshModifierVolume (malha de navegação:
  precisa de NavigationRegion3D + bake no Godot), KevinIglesias.SpineProxy (2).
