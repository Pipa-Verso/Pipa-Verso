# Pipa Verse | Arquitetura de conteúdo para Android

**Plano de 15/12/2026 · História e Online · [implementação experimental e testes](android-implementacao.md).** Manter uma simulação compartilhada e gerar uma representação visual própria para Android a partir da cidade de autoria. Selecionar o conteúdo na build. Reservar ao perfil do aparelho a escolha de qualidade, residência e cadência dentro dessa variante. Preservar a distribuição Windows.

A primeira entrega experimental cobre o quarto, uma rua da Vila, a Praça e o voo entre setores. Manter novas publicações Android suspensas até resolver o encerramento por memória. Expandir a cidade somente após a prova desse percurso. Habilitar 60 FPS por aparelho e cenário com evidência sustentada.

## Evidência e limites

O [diagnóstico de Android](../Pipa_Verse_Android_60_FPS.html#dados) identifica o Redmi M2103K19G. Os registros mostram Android 13, 3.606 MB de RAM, Mali-G57 MC2, Vulkan e painel de 2.400 × 1.080 a 60 Hz.

| Fonte local | Observação | Consequência |
|---|---|---|
| [Redmi v2](../../tools/pedidos_2026-12-12b/builds/modos1512/redmi2.txt) | Última janela de ReeloCity com 2 FPS, pior quadro de 1.237 ms, 3.408 chamadas de desenho e 2,324 milhões de triângulos | Medir geometria e custo de submissão no mesmo enquadramento |
| [Memória v2](../../tools/pedidos_2026-12-12b/builds/modos1512/redmi2mem.txt) | Três segundos após carregar ReeloCity, 668 MB alocados e 865 MB reservados pelo Unity, 262 MB de texturas | Contadores se sobrepõem. Falta memória do processo nessa amostra |
| [Redmi v5](../../tools/pedidos_2026-12-12b/builds/modos1512/redmi5.txt) | Perfil leve, escala 0,278 (~300p), LOD 0,35 e orçamento indicado de 96 MB. Últimas quatro janelas com 8, 6, 4 e 5 FPS, 351–516 chamadas, 404–516 mil triângulos e 394–424 MB de texturas | Medianas de 5,5 FPS, 205,35 ms de CPU e 44,25 ms de GPU. O orçamento de streaming não limita todas as texturas |
| [Build v6](../../tools/pedidos_2026-12-12b/builds/modos1512/and6.log) | Projeto PipaVerse-Web, resultado Succeeded, 0 erros e 48 avisos. Relatório de assets com 976,9 MB de texturas e 588,0 MB de malhas, juntos 91,1% | Auditar avisos e dependências. O campo size do relatório não comprova tamanho do APK, instalação ou desempenho |

O HTML atribui a saída da v5 à pressão de memória com PSS próximo de 1,3 GB. Esse valor vem do diagnóstico do sistema, não da coluna RAM do registro. Não é um limite fixo do Android. As janelas de v2 e v5 não constituem um ensaio pareado. A redução observada de geometria ainda deixa CPU e GPU acima da meta. Separar esperas, montagem, simulação e desenho antes de atribuir causalidade. Não há validação da v6 no aparelho nessas fontes.

## Fronteira da variante

Usar o [editor registrado](../../PipaVerse-Unity63/ProjectSettings/ProjectVersion.txt) 6000.3.25f1 como referência. O [gerador de setores](../../tools/web/WebSetoresCenas.cs) já registra ReeloCity e cenas locais por setor via Addressables. Aproveitar essa divisão na cópia de build Android. Conferir a revisão efetiva da cópia antes de cada comparação. O [ModosBuild local](../../tools/pedidos_2026-12-12b/builds/modos1512/ModosBuild.cs) expõe Windows(), enquanto o log registra ModosBuild.Build. Arquivar a entrada realmente executada para reproduzir a build.

| Contrato proposto | Invariante e verificação |
|---|---|
| Mundo lógico | Mesmos IDs de objetos, setores, portas, itens, missões e pontos de interação. Preservar transformações mundiais, camadas, colisores, gatilhos, navegação e pontos de surgimento. Comparar inventários por ID e testar trajetos |
| Representação | Cada ID aponta para zero ou mais renderizadores derivados. Ausência só para decoração dispensável documentada. Uma fachada combinada mantém o vínculo de cada interação com o objeto lógico original |
| Catálogo | Um catálogo local por plataforma e revisão. Manter a chave ReeloCity e os endereços dos setores. No [índice](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/IndiceCenasSetores.cs), parear enderecos e caixas por posição, validar unicidade, cobertura espacial e tamanho da célula. Incluir a extensão dos visuais derivados |
| Persistência e rede | Saves, posse, físico, roupa, progresso, regras, relógio e protocolo permanecem comuns. Serializar IDs lógicos. Endereços de bundles, LOD e índices de atlas ficam privados ao cliente |
| Ciclo de vida | Núcleo retém jogador, câmera e estado ativo. Setor possui sua cena e dependências exclusivas. Recursos comuns vivem até o último consumidor. Prévia de roupa tem dono e prazo próprios |

### Pipeline proposto

1. **Congelar a entrada.** Registrar revisão, alterações locais relevantes, versões de editor, pacotes, ferramentas, configuração Android e hashes dos insumos. Extrair a lista de IDs, referências, caixas, pinos e dependências antes da conversão. Trabalhar em saída isolada por plataforma e versão, sem regravar as fontes.
2. **Derivar por distância.** Perto, preservar mãos, rosto, encaixe das roupas, linha, pipa e silhuetas interativas. Remover faces ocultas e canais comprovadamente ociosos. Manter leitura em CPU onde montagem, deformação ou colisão exigirem. Na rua, agrupar fachadas por bloco pequeno e material, testar atlas e instâncias para repetições. Ao longe, gerar volumes simplificados ou imagens pré-renderizadas. Conferir telhados, oclusão, costuras e câmera alta.
3. **Preparar materiais e texturas.** Comparar ASTC 6×6 e 8×8 em superfícies de baixo detalhe, verificando o formato residente. Proteger letras, pele, normais e linha. Testar iluminação assada no cenário e iluminação simples nos móveis. Conferir renderer e passes reais por câmera antes de remover profundidade, sombras ou transparências usadas por água e efeitos.
4. **Empacotar.** Separar núcleo mínimo, setores, recursos compartilhados por área e peças de avatar sob demanda. Inspecionar o Build Layout para detectar duplicação entre bundles, Resources e cenas iniciais. Impedir referências do núcleo ao catálogo visual inteiro ou aos originais pesados. Medir tamanho instalado, bytes por dependência e pico residente separadamente.
5. **Verificar e versionar.** Emitir manifesto com versão de esquema, plataforma, revisão de origem, regra de geração, ID, setor, endereço, caixa, dependências, custo estimado e hash de cada saída. Repetir a geração e explicar divergências. Bloquear ID obrigatório ausente, chave ambígua, referência quebrada, shader incompatível ou mistura de revisões. Arquivar executável, catálogo, bundles e manifesto como unidade.

## Residência e transição

[OrcamentoVideo](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/OrcamentoVideo.cs) seleciona AndroidLeve no celular com RAM ≤ 4.096 MB ou VRAM ≤ 1.024 MB. [StreamingSetores](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/StreamingSetores.cs) usa visão de 25 m, detalhe de até 25 m e retenção de 2 s nesse perfil. [CenasSetores](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/CenasSetores.cs) admite uma carga por vez e descarrega a cena pelo handle. Esses parâmetros são o ponto de partida.

- **Antecipar.** Priorizar chão, destino imediato, pinos de missão e direção do movimento. Dimensionar a pré-carga pela velocidade máxima × latência p95 até o setor utilizável + margem de frenagem e giro. A 12 m/s, 2 s e 6 m de margem, seriam 30 m. Medir esses termos independentemente do raio visual.
- **Admitir.** Estimar o pico com PSS atual + incremento exclusivo das dependências novas + temporários de montagem. Descontar apenas liberações confirmadas ainda não refletidas na amostra. Em excesso, descartar prévias, adornos e tráfego distante, adiar montagens opcionais e medir de novo. Preservar a área segura anterior até o destino ter piso, interação e visual mínimo.
- **Ativar.** Separar leitura assíncrona da ativação e montagem na thread principal. Distribuir trabalhos divisíveis entre quadros. Medir o maior custo indivisível e subdividir a cena se necessário. Em falha, cancelar a troca, liberar aquisições parciais e oferecer nova tentativa a partir da área segura.
- **Liberar.** Após a saída e expiração dos pinos, retirar consumidores, descarregar pelo handle e verificar conclusão, referências persistentes e memória após estabilização. Invalidar retornos assíncronos de uma rota abandonada. Contar recargas e bloqueios para detectar oscilação nas bordas.

## Orçamentos de engenharia

Adotar o [modelo de tempo](../Pipa_Verse_Android_60_FPS.html#meta) de 16,67 ms por apresentação e 20% de folga. Buscar até **13,33 ms na CPU principal e 13,33 ms na GPU**, em paralelo. Apurar tempos exclusivos na CPU, com esperas e thread de renderização discriminadas.

| Trabalho de CPU | ms por quadro |
|---|---:|
| Entrada, jogador, pipa e física local | 3,50 |
| IA, tráfego, NPCs e animação | 3,00 |
| Preparação do desenho | 2,50 |
| Ativação e montagem | 1,50 |
| Interface, rede e áudio | 1,50 |
| Demais custos do motor | 1,33 |

**Hipótese inicial para o Redmi.** Usar 1.000 MB de PSS de pico como teto experimental, cerca de 300 MB abaixo da saída relatada. Planejar até 800 MB em regime e reservar 200 MB para transições. Incluir no regime uma meta de até 256 MB no contador de texturas totais, acompanhando à parte os 96 MB de streaming. Esses valores são propostas para o piloto. Calibrar por aparelho com pressão real e reduzir o teto se houver encerramento ou aviso. Não somar PSS e contadores internos.

Medir o núcleo vazio e descontar seu custo do regime para distribuir o restante entre setores simultâneos, avatar e recursos comuns, contando cada dependência uma vez. Se o núcleo já exceder a verba, investigar persistência e sistemas globais antes de reduzir mais os modelos. Definir limites de triângulos, chamadas e materiais por vista a partir da maior carga que cumpra o tempo de GPU no piloto.

[Jogo.cs](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs) solicita 30 FPS no perfil leve e −1 nos demais. O laço permite três passos de 1/60 s e descarta o saldo ao atingir o limite. A 5 FPS isso permite apenas 0,25 s simulados por segundo real. Na experiência de 60, solicitar 60 explicitamente e medir apresentação, passos perdidos e duração das ações. Preservar física, toque e mensagens essenciais.

Testar a adaptação do [plano técnico](../Pipa_Verse_Android_60_FPS.html#plano) em janelas de 5 s. Após duas acima de 14 ms de GPU, reduzir efeitos e transparências. Para CPU, escalonar animações cosméticas distantes e montagens. Restaurar um nível após 30 s de folga térmica e temporal. Pressão de memória tem prioridade.

## Etapas e critérios de passagem

| Etapa | Evidência necessária para avançar |
|---|---|
| 0. Referência | Verificar integridade, assinatura e origem da v6 antes do ensaio. Medir o perfil atual de 30, preservar motivo de saída e conclusão da rota. Separar caminhada de teleporte de estresse |
| 1. Memória | Menu → História → quarto → Vila → Praça → retorno, com troca de roupa. Medir PSS, RSS e recursos vivos por fase, após 60 s e após três ciclos. Exigir pico dentro da verba, ausência de crescimento contínuo após estabilização, zero encerramentos por memória, ANR ou falhas fatais |
| 2. Piloto | Comparar cidade completa, núcleo vazio e trecho derivado. Reintroduzir cenário, NPCs, tráfego e pipas isoladamente. Exigir contratos íntegros, piso pronto e orçamentos atendidos no giro, telhado, voo e travessia rápida de dois setores |
| 3. História | Comparar com Windows usando as mesmas entradas. Conferir duração de caminhada, soltar, cruzar, cortar, recolher e fatear, colisões e progresso. No quarto, nenhuma pipa ou opção de empinar. Verificar roupa, prévia sem posse, salvar e reabrir. Exigir paridade e ensaio sustentado |
| 4. Online | Repetir a rua offline, online solo e com Windows e Android em contas distintas na mesma sala. Validar login, posição bidirecional, aparência, reconexão, saída e ausência de duplicatas. Medir atraso da réplica, bytes, erros e CPU de aplicação separadamente da câmera local. Repetir o ensaio sustentado |
| 5. Expansão | Gerar bairro a bairro. Repetir auditoria de dependências, fronteiras, paridade e sessões longas por perfil. Bloquear promoção se Windows regredir ou se faltar evidência de um modo anunciado |

### Aprovação de 60 FPS

Seguir o [protocolo de validação](../Pipa_Verse_Android_60_FPS.html#testes). Fixar revisão, save de teste, câmera, rota, horário, NPCs, brilho, energia, rede e frequência. Registrar bateria e temperatura. Variar um fator por comparação, inclusive Vulkan versus GLES3 ou 300/400/480p. Separar primeira execução, cache quente e transições sem controle. Incluir streaming durante o controle.

Começar pelo Redmi e repetir em ARM64 de 2 GB, GPU de entrada de outra família e intermediário de controle. Não extrapolar suporte a partir da RAM. Para cada cenário e aparelho a 60 Hz, exigir **três execuções aprovadas** em release sem profiler conectado, cada uma com 5 minutos de aquecimento e 20 minutos interativos.

- Média ≥ 59 FPS em cada minuto, calculada por quadros apresentados sobre tempo real.
- p95 ≤ 17,5 ms, p99 ≤ 20 ms, menos de 1% dos intervalos acima de 25 ms e nenhum acima de 100 ms com controle.
- Zero encerramentos e regressões funcionais. Comparar os primeiros e últimos cinco minutos com p50, p95, p99, pior quadro, atualizações perdidas, temperatura e PSS.

Capturar os intervalos reais da superfície do jogo, verificando cobertura por SurfaceFlinger ou Swappy quando disponível. Sem essa série, a aprovação fica pendente. As médias de janela do [diagnóstico interno](../../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/DiagnosticoDesempenho.cs) servem para triagem. Guardar por rodada manifesto, métricas, motivo de saída e resultado do percurso, sem credenciais ou dados pessoais.

## Riscos e reversão

| Sinal | Resposta |
|---|---|
| Pico na troca, dependência retida ou encerramento | Interromper expansão, comparar recursos vivos e revisar grupos e temporários. Reduzir FPS por si só não resolve a residência |
| Buraco, colisão divergente, item trocado ou missão interrompida | Reprovar o conjunto, localizar o ID no manifesto e regenerar a partir da fonte preservada |
| Queda térmica ou cadência irregular | Retirar a oferta de 60 no perfil afetado. Oferecer 30 somente após validar estabilidade e paridade nessa cadência |
| Catálogo incompatível ou mistura de versões | Recusar a carga antes de abrir o save e restaurar o conjunto compatível completo |

Antes da promoção, ensaiar a volta à última versão Android aprovada com uma cópia de save de teste. Restaurar juntos cliente, catálogo, bundles e configuração, isolar caches por revisão e conferir hashes, leitura do save, entrada na Vila e reconexão. Preservar dados do jogador e canal Windows. Se não houver versão Android segura e compatível com o serviço e os saves atuais, manter a distribuição suspensa até corrigir e repetir os critérios afetados.
