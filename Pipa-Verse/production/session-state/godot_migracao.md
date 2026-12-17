# Migração Godot — checkpoint (ler primeiro ao retomar)

Pedido do Eduardo (29/11/2026): fazer TODAS as fases de docs/PLANO_MIGRACAO_GODOT.md e só avisar no fim para ele
abrir o jogo e testar. GDScript. Unity é só referência (nada alterado, exceto a ferramenta de leitura abaixo).

## Ferramentas (Fase 1)
- Unity (só leitura, não salva cenas): `PipaVerse-Unity63/Assets/PipaVerse/Editor/ExportarGodot/ExportarGodot.cs`
  batch: Unity.exe -batchmode -quit -projectPath PipaVerse-Unity63 -executeMethod PipaVerse.Godot.ExportarGodot.Executar
         -godotSaida D:/Pipa Verse/Pipa-Verse/PipaVerse-Godot-Export -godotCenas <lista.txt>  (retomável)
  trava: tools/.trava_unity63/dono.txt (criar antes, apagar depois)
- Texturas: `bash tools/godot/preparar_texturas.sh` (copia + importa). IMPORTAR SEMPRE COM JANELA (sem --headless): headless trava (segfault) nas fontes .ttf.
- Montador Godot: `PipaVerse-Godot/ferramentas/montar_unity.gd` (-- <export> <lista> [--refazer])
- Foto: `ferramentas/foto.gd` (-- cena.tscn saida.png [px py pz ax ay az]); inspecionar.gd; diag_*.gd
- Evidências: production/qa/evidence/godot-migracao/

## Feito
- Fase 0 (29/11). Fase 1: pipeline provado no Quarto (205 malhas, 73 materiais, texturas ok, 0 erros Jolt).
  Materiais são glTFast (`Shader Graphs/glTF-pbrMetallicRoughness`) → mapeados (MR: G rug / B metal; AO: R).
  Colisor de malha < 0,6 m vira caixa (Jolt descarta triângulos minúsculos).
  Quarto fica em (800, 300, −804); câmera do Unity é posta por script em jogo.
- Pendência visual: superfície espelhada (EspelhoPlanar) reflete céu liso → Fase 5.

- Exportação completa OK (1266 itens: Abertura, ReeloCity, 1085 setores, 179 prefabs): 20177 malhas, 1856 materiais,
  1183 texturas, 152 erros = malhas vazias ("sem triângulos", inofensivo). 3,6 GB em PipaVerse-Godot-Export.
- Dados/recursos copiados (tools/godot/copiar_dados.py): res://recursos (+indice.txt), res://dados/unity, vídeos → .ogv.

## Porte do código (Fases 2–7) — por agentes, em ondas
- Regras: docs/godot/GUIA_PORTE.md; brief: tools/godot/BRIEF_PORTE.md; registro: tools/godot/registro_tipos.tsv (760 tipos);
  lotes: tools/godot/lotes/*.txt (35 lotes, ~119 mil linhas); parciais: tools/godot/juntar_parciais.py.
- Núcleo pronto: scripts/nucleo/ (componente, laco[autoload], u, recursos, osso, animador). checar.gd compila tudo.
- Onda 1 (lançada): raiz_jogo_1/2/3, raiz_pipa_1, raiz_pipa_2+3, raiz_outros_1, Historia.
- Onda 2 (lançada): Mundo_1/2/3, Demo_1/2, Demo_3+Diarias, UI.
- raiz_jogo_1 PRONTO (14 fragmentos). raiz_outros_2 lançado. Registro corrigido (fragmentos do Jogo em subpastas → jogo_raiz/jogo_partes).
- GUIA §0.7 contratos (nomes iguais ao C#, out→Array, propriedade→var get) enviados a todos.
- Exportador de avatar/clipes escrito: Editor/ExportarGodot/ExportarGodotAvatar.cs (ExportarAvatar) — rodar após o passo de componentes.
- JPEGs com extensão .png renomeados (39). Importar com janela.
- Falta lançar: raiz_outros_3/4, Avatar_1/2, AvatarProprio, GTA4_* (7), Trafego, Perseguicao, FutebolPES_1/2, Basquete+Bike+Centro, Animais+Audio.

## PORTE COMPLETO (35/35 lotes) — INTEGRAÇÃO em andamento
- Renomeações fixas no registro (RENOMEAR): Quadras.Dados→BasqueteDados, FutebolPES.Ficha→FutebolPESMotorFicha. motor_pes .Time→.Time_ (47).
- Resources .mat/.asset convertidos (montar --resources): 27 entradas novas no índice. BancoSons via JSON.
- Passos: juntar_parciais → gerar_boot → import (janela) → checar.gd → corrigir → remontar cenas c/ scripts → rodar.

## Lotes (29/11, atualização 3)
- PRONTOS (30): + GTA4_Luta, GTA4_Corpo, GTA4_Jogador, GTA4_Npcs+Nucleo, GTA4_Populacao+Transito, Avatar_1, Avatar_2, AvatarProprio, Trafego, Perseguicao, FutebolPES_2+Camera.
- RODANDO (5): GTA4_Mundo, GTA4_Veiculos, Basquete+Bike+Centro, Animais+Audio, FutebolPES_1.
- Rig humano real (Skeleton3D) no montador: Digo 139 ossos OK; 78 cenas com pele remontadas OK (152 avisos = malhas vazias).
- Recursos Genies* recopiados (filtro corrigido). Import completo com janela rodando/rodado (import4.log).
- BOOT pronto (não registrado ainda): tools/godot/gerar_boot.py → scripts/nucleo/boot.gd (61 _static_init + 6 inícios). Registrar como autoload "Boot" na integração (depois do import e sem erros de compilação). Regerar quando os 5 lotes chegarem.
- PRÓXIMO: quando os 5 terminarem → INTEGRAÇÃO (boot, import, checar tudo, corrigir contratos de PENDENCIAS_INTEGRACAO.md, remontar cenas c/ scripts, rodar no Godot).

## Lotes (29/11, atualização 2)
- PRONTOS (19): + Mundo_1, UI, raiz_outros_3 (tornozelo 19/−34 conferido com o C#).
- RODANDO (14): AvatarProprio, Avatar_1, Avatar_2, Trafego, GTA4_Corpo/Luta/Mundo/Veiculos/Npcs+Nucleo/Populacao+Transito/Jogador, Perseguicao, Basquete+Bike+Centro, Animais+Audio.
- FALTAM: FutebolPES_1, FutebolPES_2+GTA4_Camera.
- PELE OK: 350 malhas _pele + 115 clipes genéricos; 78 cenas remontadas; foto do gato com pele correta (evidence/godot-migracao/gato_pele.png). Olhos do gato estranhos → material (fase 5).

## Lotes (29/11, atualização)
- PRONTOS (16): raiz_jogo_1/2/3, raiz_outros_1/2/4, raiz_pipa_1/2/3, Demo_1/2/3+Diarias, Mundo_2/3, Historia.
- RODANDO: Mundo_1, UI, raiz_outros_3, AvatarProprio, Avatar_1, Avatar_2, Trafego, GTA4_Corpo, GTA4_Luta, GTA4_Mundo, GTA4_Veiculos, GTA4_Npcs+Nucleo, GTA4_Populacao+Transito.
- FALTAM: GTA4_Jogador, Perseguicao, FutebolPES_1, FutebolPES_2+GTA4_Camera, Basquete+Bike+Centro, Animais+Audio.
- Pele: exportador e montador corrigidos (PeleDeNos); Unity reexportando 78 cenas/prefabs com pele + clipes genéricos (bh7tp5tgj).
- PlayerPrefs unificado na seção "prefs".

## Lotes (29/11 ~15h)
- PRONTOS (7): raiz_jogo_1, raiz_jogo_2, raiz_jogo_3, raiz_outros_1, Demo_3+Diarias, Mundo_2, Historia (save testado com o jogador.json do Unity).
- RODANDO: raiz_pipa_1, raiz_pipa_2+3, Mundo_1, Mundo_3, Demo_1, Demo_2, UI, raiz_outros_2/3/4, AvatarProprio, Avatar_1, Trafego.
- FALTAM: Avatar_2, GTA4_* (7), Perseguicao, FutebolPES_1/2, Basquete+Bike+Centro, Animais+Audio.
- GUIA corrigido: GENIES_SDK LIGADO (portar), GENIES_PACOTE desligado. Correções pedidas e feitas em raiz_jogo_1/2/3.
- Avatar copiado p/ res://avatar e res://animacoes_json.

## Em andamento (29/11 14:30)
- Limite semanal de uso derrubou todos os agentes no meio; trabalho salvo; 13 agentes retomados por SendMessage (raiz_pipa_1 retomado pelo Eduardo).
- ExportarAvatar OK: 361 peças, 758 malhas com pele (avatar/malhas), 229 clipes humanoides (animacoes/), 0 error CS. Faltam: copiar novas texturas do avatar e montar avatar/clipes no Godot.
- Montagem Godot das 1266 cenas OK (0 falhas). Trava do Unity liberada.

## Em andamento (antes)
- Passo de componentes Unity: OK (1267, 0 erros). raiz_outros_1 PRONTO. raiz_outros_3 lançado.
- Unity: ExportarAvatar rodando (log tools/godot/unity_avatar.log).
- Godot: montagem completa das 1266 cenas rodando (ferramentas/montar_completo.log). Depois do porte: rodar de novo com --refazer (só cenas) p/ anexar scripts.
- Pendências de integração: docs/godot/PENDENCIAS_INTEGRACAO.md

## Em andamento (antigo)
- Unity passo 2 (componentes com refs estáveis): tools/godot/unity_componentes.log → PipaVerse-Godot-Export/componentes/
- Importação de texturas/recursos no Godot (preparar_texturas.sh)
- Depois: montar TODAS as cenas no Godot (montar_unity.gd com lista_completa) + anexar scripts (passo de componentes no montador).
- Fase 4: exportar animações (amostrar clipes humanoides no rig) — a fazer.
- 29/11 INTEGRAÇÃO: ReeloCity do jogo = NÚCLEO Gerado/Cidade/ReeloCity (como o build do Unity); Cenas/ReeloCity = autoria (cidade inteira, 67 mil malhas → sem VRAM). CaminhoCena ajustado em carga_cidade.gd e tela_abertura.gd. Núcleo exportando (bi1wejijv).
- 29/11 INTEGRAÇÃO (cont.): 1ª execução OK até menu + carga (run1/run2 em evidence/godot-migracao). Corrigidos no montador:
  (a) registro .tsv com \r (parciais Jogo/Pipa/Inventario/CorpoAtivo não ligavam); (b) refs {fileID,guid,type} do EditorJsonUtility
  (guid_map.tsv); (c) dados embrulhados em {"MonoBehaviour":{}} (NENHUM @export era preenchido antes); (d) AnimationClip → res://animacoes/<id>.res
  via indice_clipes.tsv + ClipesJson. Unity: ExportarClipesModelos rodando (bxjb3i0m3). Depois: remontar TODAS as cenas com --refazer.
- Pendente: clique automático no menu (run1 Continuar, run2 Começar de novo) — investigar; erros pointerLocked (entrada null no Jogo._process),
  global shader uniforms não declarados (_PV_Temperatura etc. → declarar em project.godot), "função só do editor" (global_shader_parameter_get_list).
- 29/11 run3: PRÓLOGO RODANDO no Godot (Quarto + diálogo "Você abre os olhos no seu antigo quarto."), evidence/godot-migracao/run3.
  Corrigidos: fileID int64 perdia precisão no JSON do Godot (vira string antes de parsear); clipes em .gltf (índice por varredura de arquivos,
  só Personagens/Animacoes/Resources <60 MB — prédios gigantes estouram o alocador do Unity); BarraManobras.Mostrar aceita vagas null;
  U.global_shader (global_shader_parameter_get_list é só do editor). Remontagem completa das 1266 cenas rodando (bcqkuplu3).
- Clique "automático" no menu: nenhum código faz; provavelmente clique humano na janela aberta (escolhas variaram). Confirmar com o Eduardo.
- Pendente: clipes "Assadas" .anim genéricos (seu_carlos) sem amostra; roupas do pacote Assets/Genies (loja) sem conversão; segfault ao sair (movie maker).

## ESTADO 29/11 (fim do dia) — O JOGO RODA NO GODOT
- Menu → carregamento → Reelo City (núcleo + streaming de 863 setores) com moradores andando, 28 carros, semáforos, placas,
  GPS com foto aérea ao vivo; Prólogo no Quarto com diálogo. Céu procedural (WorldEnvironment "Ambiente" posto pelo montador).
- Ferramenta de diagnóstico: autoload Diag (scripts/nucleo/diag.gd), só com `-- -diag`: câmera/jogador/UI a cada 2 s e fotos com e
  sem UI em user://diag (C:/Users/Usuário/AppData/Roaming/Godot/app_userdata/Pipa Verse/diag). Rodar: Godot --path . -- -percurso-curto -diag
- Evidências: production/qa/evidence/godot-migracao/run1..run6 (+ fotos diag).

## FALTA (em ordem)
1. LUZ: imagem superexposta (sol/ambiente/exposição com números do Unity; CicloDiaNoite tonemap_exposure=2^EV) — calibrar comparando com fotos do Unity.
2. SHADERS (fase 5): 13 HLSL + 15 ShaderGraph (água, capim/grama, chão natural, céu nublado, setor distante, triplanar, gota de chuva);
   materiais Genies (MegaSkin/Hair/Eyes) só com cor base; espelho; desfoque; filtros de cor/vinheta.
3. NAVMESH: NavMeshSurface do Unity sem porte → gerar NavigationRegion3D + bake (NPCs/cão/IA dependem).
4. Colisores das paredes do Quarto (percurso atravessa parede) — conferir.
5. NVBoids (59 bandos), KevinIglesias.SpineProxy (2): portar.
6. Desempenho GDScript: Trafego.Conflitos 57 s (cache/thread); medir fps na cidade (Diag) e comparar com Unity (10–13 fps editor).
7. "Objeto destruído == null" do Unity → is_instance_valid onde aparecer "previously freed".
8. Segfault ao sair (movie maker / quit) — investigar.
9. Clipes "Assadas" (.anim genéricos soltos) e roupas do pacote Assets/Genies (loja).
10. Fase 8: export_presets (PC + Web; filtro *.bytes,*.json,*.txt), áudio de ouvido, online (Supabase), lista de equivalência.
11. Teste interativo (input real) — pedir ao Eduardo só ao final.
- 29/11 noite: FASE 5 começou. Triplanar → StandardMaterial3D com uv1_world_triplanar (52 materiais): asfalto/reboco/tijolo OK.
  BUG MEU corrigido: ExportarClipesModelos chamava Finalizar sem Preparar e ZEROU indice_malhas/materiais/texturas.tsv;
  indice_texturas recriado dos 2768 arquivos (tipo "?"); exportador agora nunca grava índice vazio. Luz: ambiente 0.5 + ACES (calibrar mais).
  Próximo: PisoPraca, ChaoNatural, ChaoTerraGrama, TerrenoMistura, CeuNublado, AguaLago, Capim/Grama, MegaHair/Skin/Eyes, Boids.
- 30/11: shaders portados em PipaVerse-Godot/shaders/: chao_terra_grama, agua_lago, MegaHair_P, MegaFlair, MegaSkin_P, MegaEyes_P
  (uniforms com nomes do Unity; scripts/nucleo/materiais_unity.gd = conversor comum ao montador e ao CatalogoAvatar).
  TerrenoMistura/PlantaAquatica/GotaChuva → Standard aproximado (tools/godot/patch_materiais_especiais.py).
  ChaoNatural/PisoPraca usam o _BaseMap pelo caminho genérico; CeuNublado (skybox) não usado — céu procedural.
- 30/11 (cont.): NavMesh lido dos .asset do Unity (tools/godot/converter_navmesh.py, UnityPy; formato do bloco v16 documentado
  no script) → res://navmesh/<guid>.res; montador põe NavigationRegion3D sob cada NavMeshSurface. Teste: ferramentas/teste_nav.gd
  (caminhos de >100 m pela cidade). Célula do mapa 0,05 (project.godot).
  Colisor de malha: backface_collision=true (PhysX colide dos 2 lados). Rugosidade URP (alfa do _MetallicGlossMap × _Smoothness)
  → textura derivada res://texturas/derivadas/*_rug.res (calçada deixou de ser espelho).
  Céu: shaders/ceu_panorama.gdshader com o panorama de nuvens do Unity (_Tint/_Exposure p/ o CicloDiaNoite); névoa de distância;
  ambiente 0,4; ACES. Trafego.Conflitos com pré-filtro por retângulo. load_threaded_request sem sub-threads (Parse Error).
  NVBoids portado (scripts/terceiros/nv_boids.gd, registrado no registro_tipos.tsv) + shaders BoidsPassaro/BoidsPeixe.
  SpineProxy: só nos bonecos de demonstração do pacote Kevin Iglesias — não usado no jogo (sem porte).
  Laco: saída ordenada no fechar da janela; AINDA dá segfault no quit (erro do motor "indexing did not unpair geometries from light").
  export_presets.cfg (Windows + Web). ATENÇÃO Web: Forward+ não roda no navegador — Web exige renderer Compatibility.
  Fotos de prova: production/qa/evidence/godot-migracao/cidade_ceu_nuvens_30-11.png, quarto_30-11.png

## ESTADO 30/11 (tarde) — provado em execução (run32, -percurso-curto -diag)
- PROVADO: 727 scripts 0 erro (checar.gd); 10 shaders compilam (teste_shaders.gd); cidade carrega em 23 s; Quarto ok.
- PROVADO: morador com MegaSkin/MegaEyes/MegaFlair/MegaHair (foto npc_cabelo_pele_olhos_30-11.png — olho refeito: a textura
  "LODSwitch" é MÁSCARA da íris, não cor); 59 bandos NVBoids, aves com BoidsPassaro (passaros_boids_perto / bando_passaros).
- TEXTURAS: as 2768 de texturas/unity estavam importadas SEM compressão e SEM mipmap (16 MB cada na placa; 675 falhavam
  por falta de VRAM). Agora compress/mode=2 (VRAM) + mipmaps; 700 mapas de relevo com normal_map=1. teste_texturas.gd: 0 falhas;
  diag: 566 texturas em cena, 0 sem textura na placa.
- U.pendurar: add_child adiado quando o pai ainda monta os filhos (379 → 0 "busy" nos componentes); NVBoids cria as aves
  depois do _ready; MoradorInfo com Array tipado; percurso_teste para de andar se o Jogo sumiu.
- ERROS QUE AINDA APARECEM no run32 (contagem):
  62 'Parameter "tex" is null' (texture_set_size_override/set_path/detect_3d no servidor de render; NÃO são texturas da cena —
     0 quebradas nos materiais; origem ainda não achada: provavelmente textura criada em carga com threads);
  15 '!is_inside_tree()' (caes_atras_do_jogador:117, U.frente, Jogador.Posicao — durante troca de cena);
  5 'bone_count <= 0' (SemPenetracao.Medir: bake_mesh de malha sem esqueleto);
  4 'get_visible_rect' em U.tela no _static_init do PerfilGrafico (antes de existir viewport);
  4 'indexing did not unpair geometries from light' + SEGFAULT ao encerrar (erro do motor; ocorre em todo quit);
  2 'Lambda capture freed'; 1 'get_camera_3d' null; 2 TypedArray em DigoNovoVisual.Montar (instanciar do prefab).
- percurso_teste: o "Andar" move o jogador por PercursoMover mesmo no Quarto (sai pelas paredes) — é o TESTE, não colisão.
- FALTA: shaders de capim/grama em cartão (CapimCartao/GramaLamina/SetorDistante: conferir se algum material usa);
  clipes "Assadas" e roupas da loja (Assets/Genies); Web exige renderer Compatibility; templates de exportação não instalados;
  calibrar luz contra fotos do Unity (está mais clara); segfault no encerrar.

## 30/11 (noite) — correções provadas
- TRAVAMENTO AO FECHAR: causa achada por bissecção (Jogo.start → Pipa.new): a lambda estática da Pipa.LinhaDesenho ligada ao
  RenderingServer.frame_pre_draw sobrevivia aos scripts. Laco._exit_tree desliga frame_pre_draw/frame_post_draw e espera as
  tarefas do WorkerThreadPool (U.tarefa). Provas: Quarto direto 0, fluxo completo fechando em 1300–2600 quadros: 0 (8 de 9;
  1 travamento isolado no meio do Jogo.Start com -diag que não se repetiu em 6 tentativas). O jogo marcava "fechou antes da
  hora" e caía para qualidade Baixa na abertura seguinte.
- "tex is null" (62): eram as 69 texturas de rugosidade salvas VAZIAS como PortableCompressedTexture2D (362 bytes). Agora
  ImageTexture com dados (24 MB). teste: 0 erros. A rugosidade dessas calçadas antes estava errada (textura vazia).
- Vegetação do chão (VegetacaoChao) NUNCA aparecia: materiais e malhas não exportados (.mat/.asset YAML) e Instancias .bytes virava
  texto. Agora: tools/godot/converter_malhas_yaml.py, converter_materiais_yaml.py, ferramentas/montar_vegetacao.gd, shaders
  CapimCartao/CapimVento/GramaLamina (GramaLamina sem o "chão gasto"), Recursos.de_asset aceita {fileID,guid}, montador mantém
  .bytes binário, MultiMesh com material na malha (instância não aceita material por superfície). Fotos: vegetacao_*_30-11.png.
- Céu: CeuNublado portado inteiro (foto + nuvens leves + estrelas + lua + sol + céu coberto), globais _PV_* no projeto.
- Digo: DigoRoupaDoDia acha as peças pelo nome (a lista do prefab chegava vazia). PesNoChao: 374 avisos → 0 (go preenchido no add_comp).
- Clipes "Assadas" (162, 54 usados pelos moradores): tools/godot/converter_clipes_assadas.py (YAML → animacoes_json, Hermite).
- Modelos de exportação 4.7.2 instalados (%APPDATA%/Godot/export_templates/4.7.2.stable: windows + web).
- Roupas do pacote Assets/Genies: NÃO se aplica (o jogo não usa o pacote da Genies; a pasta fica fora da cópia por decisão do Eduardo).
- Luz: mesmo pós do Unity (ACES, +0,15 EV, contraste 12, saturação 8); sem foto do Unity no mesmo ponto/hora para comparar.
