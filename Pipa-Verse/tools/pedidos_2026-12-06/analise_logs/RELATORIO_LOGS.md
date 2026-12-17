# Análise dos logs da compilação completa de 06/12 (15:43–18:16, Succeeded)

Pedido do Eduardo (06/12): "faça uma análise de todos os logs da compilação ... pra que a gente procure mais anomalias como essa".
Logs lidos: `unity_Windows_completa.log` (Unity, 620 mil linhas), `sinc.log` (cópia), `compilar_5.log`/`compilar_6.log` (roteiros),
`smoke_player.log` (teste do .exe — ver fim). Ferramenta: `resumir_log.py` (agrupa por tipo; saída `unity_build_completa.txt`, 33 tipos).

| # | Anomalia | Vezes | Prejudica o jogo? | Correção |
|---|---|---|---|---|
| 1 | Malha de colisão sem triângulo ("must have at least one non-degenerate triangle") — 47 malhas | 602 | Não se vê nem se pisa, mas é lixo na cena e no pacote | **Corrigindo**: `vazias_fonte.cs` (fonte, com cópia) + `WebMalhasVazias.cs` (cópia) apagam os objetos/componentes; a compilação rápida já sai sem |
| 2 | Cidade empacotada DUAS vezes (Addressables de novo dentro do BuildPlayer: 6242 aberturas de cena x 3903 em 05/12) | 1 | Não muda o jogo; custou ~40 min | **Corrigido**: `m_BuildAddressablesWithPlayerBuild: 2` (não empacotar com o player) no Unity63 e na cópia; o `BuildWindows.Gerar` já empacota uma vez (`ConteudoAddressables`) |
| 3 | Aviso de shader `pow(f, e)` com f negativo — MegaSkin_P (pele) e MegaHair_P (cabelo) dos avatares | 8 | Risco: se a entrada ficar negativa sai NaN = ponto preto na pele/cabelo | A conferir nas fotos do .exe (rosto/cabelo em zoom); se aparecer ponto preto, trocar por `abs()` no grafo |
| 4 | "Missing types" no UniversalRenderPipelineGlobalSettings (SSAO, reflexo, grão, PathTracing) | 1 | Não: nenhum renderizador usa SSAO/reflexo (só a lista de recursos globais cita); igual em 05/12 | Nenhuma |
| 5 | `SubGraphAsset is in editor assembly` (sub-grafo de emissão do glTFast no catálogo) | 22 | Não: o Unity tira do pacote ("will be stripped") | Nenhuma |
| 6 | Vazamentos de memória do EDITOR ao fechar (JobTempAlloc, StackAllocator, abort_threads, MemoryLeaks) | 5 | Não: são do Unity em lote ao sair, não do jogo | Nenhuma |
| 7 | "Request Asset Garbage Collect" (editor passou de 1,9 para 3,3 GB) | 1 | Não (memória do editor durante a compilação) | Nenhuma |
| 8 | "Cache do Genies não encontrado" | 1 | Não: o Genies não vai no jogo (GENIES_PACOTE=False) | Nenhuma |
| 9 | Licença do Unity (404, token), Cinemachine (classe parcial), iOS (caminho duplicado), FallbackLoading (palavra-chave duplicada) | 8 | Não | Nenhuma |
| 10 | Arquivos que não precisavam ir no jogo: `.glb` fonte das pipas (`PipasModelos/FonteGlb`, `PipaRealistaFonte`, ~3–6 MB cada) e malhas de roupa repetidas em `AvatarProprio/Malhas` e `AvatarProprio/Baixo/Malhas` | — | Não muda o visual; ocupa disco/memória | Anotado para otimização (não é qualidade); não mexido nesta rodada |

Sincronização (`sinc.log`): 0 falhas, "correções fixadas: 100 OK". Roteiros: regeração OK, lista de arquivos 13.255 (213 vãos novos),
furos de chão 0, correções na cópia idênticas, setores de hoje 1.301, colisor fantasma 0, bundles fora do catálogo 0.
Problema de roteiro achado e corrigido hoje: `compilar_4.sh` com caminho do relay duplicado; `compilar_5.sh` esperava só 2 min o editor fechar.

## Teste do .exe da completa (smoke, 18:19–18:24): 0 exceções, 0 câmera NaN, 0 shader sem suporte (contagem do roteiro)
`smoke_completa.log` agrupado em `smoke_completa.txt` (9 tipos):

| # | Anomalia no jogo compilado | Prejudica? | Correção |
|---|---|---|---|
| 11 | **Hall da Fama SEM as portas "E entrar"** ("Hall_corpo não está na cena"): na cópia o Hall vai para os setores Perto_15_2/Medio_7_1 do streaming, que chegam depois do início | **Sim** (não dava para entrar no Hall no .exe; no editor funciona porque o Hall está na ReeloCity) | **Correção feita, prova pendente** (linha "[Hall] portas do Hall prontas" no log das fotos + foto c6_hall_porta com o "E entrar"): `JogoHall.cs` cria as portas sempre e acha o Hall depois, só com o jogador a < 80 m, no máximo a cada 2 s (`hall_fix/`); na cópia (md5 f5749020…); Unity63 quando o editor da limpeza fechar (hall_fix/aplicar_unity63.sh) |
| 12 | Colisor sem triângulo (Bairro_Centro_Rua_NE_h1b_1 e outros, 73 linhas) | Lixo | Limpeza das vazias (item 1) |
| 13 | `DBufferClear shader is not supported` | Não: nenhum renderizador usa decalques (nenhum DecalRendererFeature nos .asset); o Unity tirou o shader | Nenhuma |
| 14 | "PeladaPES: 0 moradores prontos" / "4 pipas sem céu livre" / "esperando o chão" | Não: o teste dura poucos segundos, antes de a cidade encher | Nenhuma |
| 15 | JobTempAlloc ao fechar | Não (saída do jogo) | Nenhuma |

## Disco
D: estava com 18 GB (a compilação exige 30 GB). Nada apagado: TesteChao, Windows.rar, il2cpp_simbolos e a build completa de hoje
foram MOVIDOS para `C:\PipaVerse_guardado\` (C: tinha 80 GB livres).
