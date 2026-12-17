# Estado da sessão — 03/11/2026 (Claude, PC do Eduardo) — projeto agora em D:\Pipa Verse (era C:\Users\Usuário\Documents\Pipa Verse)

Checkpoint anterior (30/09): active_antes_2026-11-03.md.

## Feito e verificado hoje
- Caminhos C: -> D: em 5.520 arquivos (tools, PipaVerse-Web/Assets, lançadores UTF-16). Sobram só C:/Users/BREDA (outra máquina).
- .claude/settings.json: vírgula faltando (linha 19) — corrigido.
- Build otimizada (PipaVerse-Web, tools/web/lancar_Windows.ps1): WebCirurgia não simplifica mais digo_novo/mochilas (Protegidos) nem as pipas.
- Mochila do jogador: shader glTF não desenhava na build -> JogoDemo.MateriaisUrp troca por URP/Lit. VERIFICADO (evidence/build-otimizada-2026-11-03).
- RoupasGenies.Vestir: osso sem par segue o pai mais próximo; moldarAoCorpo=false para a mochila.
- Pipas NPC (Rival.vivo, EspacoPipas VIVO_*/CORTE_*, Missao cortes em todas as turmas): compila; NÃO verificado visualmente.
- Build anterior guardada: PipaVerse-Web/Build/Windows_antes_2026-11-03.

## Lista do Eduardo (03/11 tarde) — em andamento
1 escada: não pula · 2 sombra/textura listrada na laje · 3 planar: mão dentro da pipa + pouso travado (quer cair e sair correndo)
4 pular/escalar muro lento (quer rápido) · 5 linhas embolam/enroscam, corte errado, pipa não responde · 6 casa do jogador no mapa + entrar
7 menino sentado entra na cadeira (já corrigido antes, voltou) · 8 câmera da pipa travada + 1ª pessoa sem braços · 9 chutar andando/correndo
10 lojas: texto "Comprar por" fora do botão; rabiola fora da mão; mão atravessa pipas (pose só de 1 modelo); manobras repetidas
11 noite escura demais (personagem perde detalhe, GTA como referência), sem lua/estrelas; dia sem sol/nuvens
12 (do vídeo) "bag cheia" mas não dá para abrir a bag/inventário
Vídeos: C:\Users\Usuário\Desktop\*.mp4 (Pipa enrroscada 3 = mesmo arquivo que Casa.mp4). Quadros+fala: scratchpad/videos.
Ao final: testes em Play (editor) e, se aprovado, build otimizada.
13 (03/11 noite) avatar todo escuro no espelho da criação ("O espelho...", fundo amarelo) — sem iluminação
14 guarda-roupa: dentro de casa poder abrir de novo para trocar de roupa desde o começo (vídeo Desktop\Guarda roupa.mp4)
15 crashes "do nada" em várias situações (vídeo Desktop\Crash.mp4) — corrigir tudo que possa causar
Depois: build otimizada de novo.
## Progresso
- Lote 1 aplicado: casa no aro do minimapa (GpsMapa.sempreNoAro), textos bag (Enter), botão loja (Inventario.NumaLinha), escada pulo
  (Jogador escada==null) VERIFICADO 6/6, travessia 1,7× + alcance 1,05, bias de sombra, noite GTA (VERIFICADO foto), céu sempre
  CeuNublado com lua/estrelas/sol/nuvens leves (_PV_AstroDir/_PV_Noite).
- Testes: tools/ue/rs/teste_pulo_escada.cs, foto_alvo.cs, foto_ceu.cs; fotos em production/qa/evidence/build-otimizada-2026-11-03/
- 15 travadas: Pipa.AtualizarVisual (25 mil avisos LookRotation zero — causado pelo passo em pedaços das pipas NPC de hoje),
  Tri.PontoMaisPerto nas 6 chamadas ClosestPoint (183 erros), build sem pilha em Log/Warning (WebOtimizar.Windows), noite 2,5× mais
  rápida (FATOR_RELOGIO_NOITE). O "crash" das 14:49–14:54 coincidiu com o Claude reiniciando o Play no Editor — Eduardo avisado.
- 5 agentes implementando em paralelo (arquivos exclusivos): A Planador/CameraRig/Jogo/AvatarJogador/JogoVida/PoseCalculadaGenies;
  B Pipa/CombateLinha; C JogoCenasLoja/PreviaManobra; D Morador/Objetos/Golpes/Jogador/FutebolPES; E criação/espelho/guarda-roupa.

## 03/11 noite — verificado no Play (Editor)
- Escada pula 6/6; casa no aro do minimapa (foto hud_minimapa_casa); noite/lua/estrelas/sol (fotos ceu_*); guarda-roupa da casa abre à
  noite com prévia iluminada + Voltar devolve controle (tela=Jogo, timeScale 1, anda); 1ª pessoa corpo visível (cabeça fora);
  câmera da pipa pitch ≤0,35 e 2,2 m acima do pé com pipa a 67°; planador pouso imediato, mãos×pipa 0,5 mm após maoAjusteMax 0,1
  (com 0,05 ficava −18 mm); 0 avisos LookRotation/ClosestPoint; miniaturas Reelo Wear 141 refeitas (IconesSemFundo, catálogo apontado)
  e loja usa a mesma (VitrinePrevia). LodPersonagens pula Animator inativo.
- Cadeira: 1ª versão encolhia a cadeira a 61% (ERRADO); agente refez: escala 0,85–1, corpo elevado Δ, pés soltos (PesNoChaoNpc.suspenso).
- Noite: MINUTOS_REAIS_POR_DIA 20 (10 min de dia), FATOR_RELOGIO_NOITE 3 (~3,3 min de noite).
## Lista 3 (03/11 15:50, 22 itens) — 12 agentes: Skate(1); Andar(2); Arena+NPCs(3,22, editor PovoarArena); Vidros(4); BikeA Pedalar
  (6,7,8,20,21); BikeB queda/recuperar (23,17); Pipa andando+câmera (9); Pipa corte avoada + poste/restaurar (10,16); Se deu mal (11);
  Lojas porta E/vendedor/manobra bike (12,13,14a); Casa+mapa+ícone bike (18,14b); Lutas/quedas rápidas (15). Vídeos: scratchpad/videos2.

## 03/11 19:55 — build otimizada final OK (Build/Windows 17:31; anterior em Windows_build4_2026-11-03)
- Player.log: 0 LookRotation/ClosestPoint/Animator inativo, 0 exceções; PovoarArena 26 moradores/5 cães. Foto build_final_cidade.png.
- Verificado no Editor: arena povoada (bug: classes MonoBehaviour num arquivo só -> MISSING; separadas), Se deu mal, chapéus 0/22
  (folga 7 mm), cadeira escala 1 + Δ elevação, pé normal, vidros 111 mats, noite 10/3,3 min.
- Decisões do Eduardo: pé tamanho normal (FormaCorpo PeMenino = 1); recuperar bike com taxa (30 RC); skate sobe meio-fio 22 cm.
- NÃO testado em Play: skate, bike A/B, andar empinando, corte avoada/poste, lojas porta/vendedor/peg, ícone bike, lutas.
- Nada commitado.

## 04/11/2026 — desempenho (Eduardo: "otimização péssima, trava em PC 2gb / 12gb RAM")
Medido (evidence/desempenho-2026-11-04):
- Build otimizada era VULKAN primeiro: com pouca memória de vídeo (Editor aberto) CONGELOU ao entrar na cidade (384 "low memory");
  D3D11 na mesma situação: 50 fps, 0 avisos, avatar igual. -> BuildWindows: D3D11 primeiro, Vulkan reserva.
- PC fraco na build otimizada herdava a regra da Web: 1.536 MB de texturas, renderScale 1. -> PcFraco: mip 1 (fora personagens/pipas/UI:
  WebOtimizar.SemCorteDeMip), lodBias ≤0,7; JogoDemo: renderScale 0,7 + FSR no fraco.
- CPU: pipas NPC 9,7 ms/quadro (editor) -> 2,6 ms: fora da tela e >40 m não calcula (Missao, EspacoPipas.PARADA_FORA_DA_TELA) e só pipas
  ≤150 m (+corte programado/engate) entram no CombateLinha (EspacoPipas.COMBATE_RAIO). ATENÇÃO: parar sem tirar do combate dava 86 ms.
- Desenho: ~5.200 objetos/quadro, 98 mil MeshRenderers na cidade, 1.611 materiais distintos; GRD só tira ~20%. lodBias quase não muda.
  Próximo passo grande (NÃO feito, propor ao Eduardo): juntar casas em malhas por quadra com atlas de textura.
- Build gerando (lancar_Windows.ps1); anterior guardada em Build/Windows_2026-11-03_vulkan.
- 11:40 build nova (D3D11, Ultra restaurado) VERIFICADA com -pc-fraco: 53-55 fps, CPU 18,4 ms, GPU 10,5 ms, texturas 844 MB, 0 "low memory",
  ~6.100 draws. Evidência: evidence/desempenho-2026-11-04. Acidente corrigido: fechar o Editor regravou QualitySettings/Dynamics/Time
  (build saiu "Very Low") — restaurados do git. Build anterior: Build/Windows_2026-11-03_vulkan.
- Pendente: Eduardo testar no PC fraco e mandar Build/Windows/desempenho.txt; decidir sobre juntar malhas por quadra (atlas).

## 04/11/2026 tarde — PLANO DE OTIMIZAÇÃO (Desktop/PipaVerse_Plano_Otimizacao_Jogo_Completo.html + Prompt): "fazer exatamente"
Branch otimizacao-cidade-leve (main intacta em 920153a). Commits: ec0e29d base; 691e9bd etapa 1 (percurso + linha de base).
- Etapa 1 FEITA: PercursoTeste.cs (-percurso / -percurso-curto; -qualidade N; -mapa-ao-vivo), tools/web/percurso_rodar.sh,
  percurso_resumo.py; linha de base em evidence/otimizacao-etapa1-linha-de-base (D3D11 normal 32 fps andando, RAM 5,3 GB...).
- Etapa 2 (mapa pronto): FotoAerea usa Resources/Mapa/foto_aerea.png (2048 DXT1, 2,7 MB; gerada FORA do Play por
  tools/ue/rs/mapa_gerar.cs — LEI Unity não quebrar); Jogo.OnDestroy libera. Build 14:11 gerando; medir A/B com -mapa-ao-vivo.
- Etapa 4 (código pronto, falta medir): Demo/QualidadeAuto.cs, Mundo/PerfilGrafico.cs (antes do mundo), menu Automático.
- Etapa 3: runtime StreamingSetores/SetorCidade + shader SetorDistante + tools/web/WebSetores.cs (NÃO ligado no pipeline).
  Protótipo no editor (tools/ue/rs/setores_prototipo.cs, descartado): 115 células, desenhos −37%, CPU ~igual; versão distante
  com cor lisa = blocos claros de longe ("lego" — LEI proibido low poly) e 16,8 mi tris. Precisa: atlas + simplificar + cenas
  por setor para liberar RAM (4–5 GB hoje). Pipa NaN (1×): proteção Pipa.Valida + aviso; causa pendente.
- Memórias antigas copiadas de C--Users-Usu-rio-Documents-Pipa-Verse/memory para a pasta atual (165).
- 17:30: commits 8b5f35f (etapas 2+4: mapa/retrato imagem, qualidade auto, shaders aquecidos, pipa NaN corrigida) e medição.
  Câmeras ligadas = 1 em todo trecho. Travada 1ª ida ao Centro 12,7 → 3,0 s; ~5 s após reiniciar (suspeita NPCs Genies).
  PRÓXIMO: build dev + profiler (GerarDev/AnaliseDesempenho) na chegada ao Centro; depois etapa 3 de verdade (cenas por setor +
  versão distante com atlas e malha simplificada) e etapa 5 (Web/Android: sem celular conectado, sem PC 4 GB aqui).
- 21:50 AGENTES (regras tools/AGENTES_REGRAS_2026-11-04.md): A menu leve, B travadas NPCs, D recarga → commit 43470f0;
  E tingimento → 6c34d05 (fora da build medida). C setores (HLOD atlas): da rua ok, do alto do Centro NÃO passa; C2 continuando.
  Build integrada medida (evidence/otimizacao-integrado-2026-11-04): menu 294–297 MB (era 4 GB); >100 ms andando 248 → 42 (Alta);
  MAS RAM pico Alta 6,9 GB (era 5,3), fps 29 (era 32); PC fraco 35 fps (era 40); volta ao menu fica 4,1 GB e reentrar
  congela 45 s → agente F (memória) investigando. Rodando: F e C2.

## 05/11/2026 ~14h — coordenador (otimização, branch otimizacao-cidade-leve)
- Build 05/11c medida (production/qa/evidence/otimizacao-2026-11-05c): Alta 32 fps, p95 44 ms (era 50), >50 ms 2285 (era 3714), texturas 1279 MB (era 1512), RAM pico 4232 MB (era 4025, investigar); PC fraco 42 fps, p95 33 ms, 3708 MB. Save igual.
- Reinício do menu corrigido (7b500cd3f): CreateProcessW/WaitForSingleObject/TerminateProcess; menu depois da cidade 294–311 MB.
- tools/web/WebSoScripts.cs: build só de scripts (1,9 min) sobre Build/Windows — usar quando só código mudou.
- Agentes rodando: U (RAM pico Alta), V (botão Menu inicial na pausa), W (conferir roupas DXT1 e casas no chão na build), X (setores, retomar C2), Y (glb não legível + compressão total sem UI).

## 05/11 18h10 — coordenador
- Build 05/11e (setores) FALHOU: global-metadata.dat aberto por outro processo na cópia final; executável misturado (dados novos + código velho) — medição das 17h (24 fps) INVÁLIDA. Refazendo como 05/11f (scratchpad antigo build_medir_0511f.sh, log .log), mede só sem editor aberto.
- Commits do dia: 7b500cd3f reinício, 75cc63043 U/V/Y, d5e5bd633 -conferir, 3576eb9a6/2efdd4cc8 setores, 6d94e4090..ddf3818d1 casas Z (4 rodadas), 25be1222b tela do PC.
- Agentes retomados após reinício: BB (braço da foto, mão para cima), DD (horizonte/distância de desenho).
- Pendente do Eduardo: aprovar placa sob a escada das Quadras 0440/0457/0458; fechar janela "Launch Unity" PID 15008.

## 06/11 02h30 — build 05/11g (HH aditiva + EE + FF + GG + CC + Z)
- Alta: 41 fps andando, p95 33 ms, picos >50 ms 214 (era 1016), CPU 23 ms, GPU 12, ativação 3316 ms (era 4300), RAM pico 3628 MB.
- PC fraco: 51 fps, p95 33, picos 23, CPU 18, ativação 1950 ms (era 3050), RAM 3465 MB.
- Integração dentro do quadro na build: 801 ms. Save igual, 30 fotos -conferir ok (evidence/otimizacao-2026-11-05g).
- -sem-fila-carga travava (LoadAsync em laço síncrono): corrigido c21488948; A/B fica para a próxima build.
- Agente II: aplicando Longe vazios, PlantasInstanciadas, Box->Colisores, LOD0 no LODGroup; medir MeshColliders. Juntar malhas por casa = aguarda Eduardo.

## 06/11 08h30 — build 06/11h (II+JJ+KK+LL)
- Alta: 43 fps, p95 33, picos >50 ms 53 (era 214), CPU 22, GPU 10, ativação 1967 ms (era 3316), RAM 3711.
- Alta sem fila (A/B): 43 fps, picos 111, ativação 2850 ms → a fila vale ~0,9 s na entrada.
- PC fraco: CAIU aos 838 s (d3d11 D3DKMTOpenResource na render thread, após troca de qualidade automática). Agente MM investigando; suspeita desenho instanciado do LL/II.
- Save igual; 30 fotos -conferir.

## 06/11 ~12h — aprovações do Eduardo
- Braço segurando a foto (mão para cima) APROVADO: aplicado (aplicar_no_unity.sh, compila 0 erros); agente OO confere em Play + commit.
- Placa sob a escada das Quadras 0440/0457/0458 APROVADA (já estava na cena, commits Z) — nada a fazer.
- Juntar malhas por casa AUTORIZADO "se melhorar o desempenho": agente NN, mede antes/depois, desfaz se não melhorar.
- Novo bug: "câmera bugada na cena da foto" — passado ao OO.

## pipa-verse-db — 11/11/2026 (noite)
- Ordem do Eduardo: quando TUDO estiver pronto → avisar a pipa-verse-a9 (terceira sessão) para começar; a a9 avisa a pipa-verse-a8 (primeira) para iniciar a compilação quando terminar. Mandar à a8 a lista de arquivos mudados (scratchpad arquivos_db.txt + apagados em tools/pipas_3varetas/1B/apagados*).
- Rodando: Play réu+perseguição (play_teste.sh), agente animações perseguição (Animacoes/Blender/perseguicao_APROVAR_2026-11-11.blend), agente painel da loja (tools/pipas_3varetas/1E).
- Depois: reabrir no Blender MCP D:\Pipa Verse\Pipa-Verse\Avatar\Digo_Genies_bracos_2026-11-11.blend e avisar a a8 (sem salvar por cima).
