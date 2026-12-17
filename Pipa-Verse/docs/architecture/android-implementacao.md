# Android · estado em 16/12/2026

Base local `otimizacao-cidade-leve`, HEAD `850f548c2acbfcac2b215f4bfe6370a1c22b9ca6` com alterações locais. A revisão do APK das fotos é desconhecida. A preparação recupera da receita local And6 os símbolos de compilação e a conversão de texturas de avatar. O HUD e os perfis desta rodada estão no código. Nenhum APK desta rodada foi gerado ou distribuído.

## Controles

[A pé](android-hud-pe.jpg) · [Em voo](android-hud-voo.jpg). São renderizações do HUD e GPS em cena isolada do Unity, 1920 × 1080, com dados de teste, fundo uniforme e sem retrato carregado. O protótipo forneceu os ícones e a referência de composição. O vidro usa gradiente e bordas sem captura da câmera. Medir o custo antes de considerar refração.

- O analógico move o personagem e controla o bico na horizontal em voo. O arraste à direita controla a câmera fora dos painéis e do GPS. A faixa superior aciona Bag, troca de câmera e menu. O mapa mantém a rota e o acesso pelo minimapa.
- A pé há salto, interação contextual e lançamento sujeito às regras do jogo. O quarto bloqueia a pipa. Em voo, segurar Puxar ou Dar linha envia comandos contínuos. O controle local usa também `reel` para respeitar a prioridade da física desta revisão. Recolher tem botão próprio com confirmação ao soltar e chama `Pipa.Recolher()`. A recuperação depende do estado e da distância.
- O código local não oferecia uma ação geral de diálogo chamada Passar. O fluxo usa as ações disponíveis no diálogo.

### Arquivos em PipaVerse-Unity63/Assets/PipaVerse

- Scripts — Entrada, Jogo, JogoDemo, JogoDicaPipaCeu.
- Scripts/UI — HudUI, HudToque, ControleToque, VidroToque, GpsMapa, DicaControle, BarraManobras.
- Scripts/Demo — Dialogo, Inventario, InventarioManobrasBag, InventarioManobrasPipa, InventarioRodas, InventarioSkateBag, MenuInicial.
- Resources — IconesToque.png e Hud/dica_pipa_ceu.json.
- Editor — TesteToqueAndroid e ConteudoAndroid.
- Scripts/Mundo — CenarioAndroid, PoliticaCenarioAndroid, PoliticaCenarioAndroidTeste, CenasSetores, FilaCarga, JanelasNoite, LodPersonagens, OrcamentoVideo, PlantasInstanciadas, StreamingSetores.

## Conteúdo e memória

O [preparador e validador](../../tools/android/README.md) em tools/android/conteudo.py separa a cópia da fonte. ConteudoAndroid gera a variante leve ou equilibrada, deriva malhas visuais por distância, configura texturas, Addressables e manifesto. O jogo antecipa setores por direção, velocidade e latência p95 e ajusta trabalho opcional conforme pressão de memória. Os custos usados para admitir cargas ainda são estimativas.

## Evidência anterior à build

| Verificação | Resultado |
|---|---|
| Unity 6000.3.25f1, recompilação e Pipa Verse/Android/Validar controles | 198 verificações passaram em simulação de geometria e cena isolada. Incluem formatos 16, 20 e 22 por 9, recortes, reserva do GPS, rota, entradas por ponteiro, cancelamento, bloqueios e estados da pipa |
| Ensaios adicionais com componentes do editor | GPS abriu e fechou. Com toque desativado, o HUD não criou ControleToque. ReeloCity permaneceu limpa |
| Roslyn com referências Bee de Android e Windows | 515 scripts de jogo por alvo, sem erros. Não cobre IL2CPP, empacotamento ou execução |
| python -B -m unittest discover -s tools/android -v | 3 testes de test_conteudo.py passaram. Enumeração separada encontrou 44.550 entradas locais elegíveis |
| adb devices | Nenhum aparelho conectado |

Para ensaio interativo, use Pipa Verse/Android/Alternar toque no próximo Play antes de iniciar o jogo no editor. Repita o comando após o ensaio para restaurar a preferência. Verifique primeiro o bloqueio no quarto e saia para a rua antes de empinar.

## Pendências do plano

1. Executar a geração completa na cópia, auditar o catálogo, medir dependências exclusivas e comparar colisões, IDs e transições no trecho piloto. Concluir o carregamento de roupas sob demanda e a liberação de prévias e tráfego sob pressão.
2. Percorrer História e Online no Game View e no aparelho, incluindo troca de app, bloqueio, retorno, rotação, toques simultâneos, mapa, inventário, diálogo e recuperação. Repetir teclado, mouse e gamepad no Windows.
3. Medir memória, temperatura e intervalos de apresentação nos aparelhos do [plano](android-conteudo.md). A meta de 60 FPS continua sem aprovação.
