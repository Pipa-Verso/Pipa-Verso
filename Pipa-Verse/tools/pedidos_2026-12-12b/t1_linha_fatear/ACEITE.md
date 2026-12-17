# T1 — ACEITE (Corretor / controle de qualidade) — linha grudando + Sistema de Fatear

Pedido do Eduardo (12/12/2026, verbatim): "OLHA A LINHA GRUDANDO NA OUTRA DO NADA, QUANDO VOU COMEÇAR A CORTA ELA FICA TRAVADA NO
LUGAR, QUANDO VOU RECOOLHER VEM PRA CIMA DE MIM E FICA BUGADA IGUAL FALEI ANTES".
Também vale o documento `Desktop\Pipa_Verso_Sistema_de_Fatear.html` (texto em `referencias/Pipa_Verso_Sistema_de_Fatear.html.txt`, §11)
e a lei LEIS.md l.1202–1208: **linhas cruzadas SEMPRE terminam em corte, com som** (crianças também cortam o jogador).

Este arquivo é a régua do corretor. Só aprovo o que passar em **todos** os itens da Parte A e, de cada etapa da Parte B, os itens da
etapa que o coordenador mandar fazer. Item sem medição + foto/vídeo no Play = REPROVADO (não existe "confira quando jogar").

---------------------------------------------------------------------------------------------------------------------------------
## 0. Prova do defeito ANTES (vídeo `Desktop\Gravando 2026-12-12 104431.mp4`, 2:33, 2558×1364, 30 fps)

Quadros salvos em `tools/pedidos_2026-12-12b/t1_linha_fatear/video/` (folhas de contato em `video/folhas/`; painel "SUA PIPA" lido
quadro a quadro em `video/folhas/hud_130-146.jpg` e `status_1/2.jpg`).

| Instante | O que se vê (painel SUA PIPA: Linha / Tensão / Altura / Desgaste / status) | Quadro |
|---|---|---|
| 2:10,0 | Pipa do jogador a 24 m de linha, 9 m de altura, "Linha esticada". Ainda não cruzou. | `d01_2m10s_antes_do_cruzamento.jpg` |
| 2:10,3 → 2:16 | **"Linhas cruzadas!" "do nada"** (a pipa dele está ~25 m abaixo da outra). Linha 23,6→16,4 m (ele está recolhendo), **Tensão 0,0 N de 2:14 a 2:17** com a linha cruzada = linha **travada** no nó, a mão não conduz nada. Desgaste sobe 0→29 %. | `d02_2m13s5_…travada.jpg`, `d03_2m16s_…` |
| 2:17 | Status vira "Linha frouxa · girando" por ~1 s (desgaste 19 %) e **volta a cruzar** em 2:18 sem ele manobrar. | folha `hud_130-146.jpg` |
| 2:20 – 2:21,5 | **As duas pipas grudadas**: a dele (rótulo 10 m) e a escura de cima (35 m) andam JUNTAS, lado a lado, as duas rabiolas esticadas na horizontal; Tensão 67,8 N → 3 N. | `d04_…`, `d05_2m21s_duas_pipas_grudadas.jpg`, `z05_…zoom…` |
| 2:22 – 2:22,5 | Recolhendo (linha 9,9 m): **a linha faz um arco que desce em cima do personagem** ("vem pra cima de mim"), a pipa cai dando voltas com a rabiola enrolada, ainda "Linhas cruzadas!", desgaste 39→49 %. | `d07_2m22s_recolhendo_linha_vem_pra_cima.jpg`, `z07_…`, `d08_…` |
| 2:23 – 2:24 | **Pipa no chão (Altura 0,0 m, "A pipa caiu!") e continua "Linhas cruzadas!"**, desgaste 67→86 %, linha 9,9→11,1 m (sai linha sozinha). | `d09_…`, `d10_…` |
| 2:25,5 | Só agora "Clara cortou sua pipa! Vá buscar." — o cruzamento durou **≈15 s** e terminou com a pipa já caída. | `d11_2m25s5_clara_cortou_so_no_chao.jpg` |

Os outros cruzamentos do vídeo (0:11–0:15, 0:51–0:55, 1:04–1:05, 1:12–1:17, 1:23–1:28, 1:49–1:51, 2:05–2:06) terminaram em corte em
4–6 s; o defeito é o de 2:10–2:25 (e o mesmo mecanismo pode aparecer em qualquer cruzamento).

### Onde está no código (leitura do corretor, para o fazedor confirmar no PLANO)
- `Scripts/CombateLinha.cs:292-297` e `:625` — cruzou = `baixo.Engatar(top, f, forcar: true)`: a linha de baixo vira "presa no nó"
  da de cima. `Pipa.cs:885-900` faz a âncora da pipa de baixo passar a ser o NÓ (ponto móvel na linha do outro): a pipa segue a outra
  (grudadas), a mão não conduz (Tensão 0 N) e recolher puxa a pipa para o nó / a linha dobra pelo nó em direção à mão (arco em cima do
  personagem).
- `CombateLinha.cs:607` + `AjustesCorteLinha.tempoMaxSeguranca = 45 s` — o cruzamento pode durar até 45 s sem corte.
- `CombateLinha.cs:622-623` (10/12, "empurrando") — par que "atravessou" fica em contato indefinidamente (até 45 s).
- `CombateLinha.cs:341,624` / `Desfazer` (`:533`) — o par pode **soltar sem corte** (contra a lei l.1202).
- `Pipa.Active` (`Pipa.cs:417`) inclui `Caida`: pipa no chão continua no combate ("Linhas cruzadas!" com Altura 0,0 m).
- `Pipa.Cortar` (`Pipa.cs:438-470`): ao cortar, só sobra o pedaço do lado da pipa (máx. `sobraCortadaMax` = 15 m); o lado do
  carretel não existe como linha (o fatear §3 exige as duas partes).

---------------------------------------------------------------------------------------------------------------------------------
## PARTE A — o defeito do vídeo (BLOQUEANTE: sem isto nada da Parte B é aprovado)

Cenário de teste padrão (A-CEN): a mesma praça do vídeo (praça da Missao, crianças `praca_`), Play **só desse setor**, save copiado e
devolvido (LEIS l.60–100). Pipa do jogador no ar com 20–30 m de linha. Cruzamento provocado de forma repetível por
`tools/ue/rs/a9_cruzar.cs` (ARG = fração da linha da criança mais perto, ex. `0.6`) + `Jogo.PilotoTeste=true` /
`Jogo.AlvoPilotoTeste=<pipa da criança>` (a IA do Rival pilota a pipa do jogador até a linha alvo) ou direção pelo mouse; recolher por
`Jogo.RecolherSegurandoTeste=true` (ou `a9_zb.cs "<s> Space"`); puxões por `Jogo.ToqueEspacoTeste`. Registro quadro a quadro por um
vigia (`a9_vigia.cs` estendido — o fazedor entrega `tools/ue/rs/t1_vigia.cs`) com, POR QUADRO: tempo, estado da pipa do jogador,
`EngateEm`, `Cruzada`, `c.t` do cruzamento, Linha, Tensão, Altura acima da mão, desgaste das duas, menor distância entre as duas linhas
(m), distância entre as duas PIPAS (m), posição da pipa, `SomLinhaCortando.Toques`, `Cortes`, `SaidasSemCorte`, texto do status/toast.
Fotos por `cap_tela.cs` (nunca câmera temporária). 10 cruzamentos por rodada, no mínimo: 5 com o jogador parado, 5 recolhendo.

| # | Critério (ligado à fala) | Como medir / passa se |
|---|---|---|
| A1 | **"grudando na outra do nada"**: só cruza quando as linhas se encostam de verdade. | No quadro em que `Cruzada` vira true, a menor distância 3D entre as linhas ≤ `raioContato` (0,3 m) ou houve troca de lado no passo (atravessou). Em 10/10 inícios. Nenhum "Linhas cruzadas!" com distância > 0,3 m. |
| A2 | **Pipas não andam grudadas**: a pipa do jogador não é levada pela pipa do outro. | Durante o cruzamento, distância entre as duas PIPAS < 3 m por mais de 0,5 s seguidos = REPROVA. Foto a cada 0,5 s do cruzamento: as duas pipas nunca lado a lado com as rabiolas puxadas juntas (como `d05`). |
| A3 | **"quando vou começar a cortar fica travada no lugar"**: com as linhas cruzadas o jogador continua no controle. | Cruzado, comando de direção por 1 s → a pipa do jogador desloca ≥ 2 m para o lado pedido; puxões no Espaço → Tensão > 0 e o desgaste da linha do OUTRO sobe a cada puxão. Tensão 0,0 N com a pipa no ar e a linha esticada por > 0,5 s durante o cruzamento = REPROVA. |
| A4 | **"quando vou recolher vem pra cima de mim e fica bugada"**: recolher cruzado é suave e a linha não desce sobre o personagem. | Espaço segurado cruzado: a Linha do painel só diminui (nunca aumenta sozinha, como 9,9→11,1 m em 2:24); nenhum ponto da linha do jogador passa a < 1,5 m da cabeça/corpo do personagem a não ser o trecho da mão (medido no vigia: menor distância linha × cápsula do jogador, excluindo 1 m da mão); a pipa não gira/enrola a rabiola; foto da câmera em 3 fases (início, meio, fim do recolher) sem arco de linha atravessando a tela na frente do personagem. |
| A5 | **Lei l.1202 — cruzou, termina em corte, com som.** | 10/10 cruzamentos do jogador terminam com `[Corte]` no Editor.log + `Toques` +1 no mesmo passo + toast ("Você cortou…" / "… cortou sua pipa!"). `SaidasSemCorte` = 0 em pares com o jogador (exceto pipa guardada/entrando em loja, que o vigia mostra). Nunca "Linhas cruzadas!" que some e volta sem corte (como 2:17→2:18). |
| A6 | **O corte vem enquanto as pipas estão no ar** (nada de 15 s cruzado até cair). | Tempo de cruzamento (do 1º quadro `Cruzada` ao `[Corte]`) ≤ o valor que o fazedor declarar no PLANO (e o valor tem que ser bem menor que os 15 s do vídeo; os cruzamentos bons do vídeo levaram 4–6 s). Recolhendo cruzado: o corte acontece antes de a pipa de qualquer um chegar ao chão. |
| A7 | **Pipa no chão não fica cruzada.** | Em nenhum quadro: estado `Caida`/Altura 0,0 m e "Linhas cruzadas!" juntos. Se a pipa cai durante o cruzamento, o cruzamento acaba em corte no mesmo passo (com som). |
| A8 | **Crianças continuam cortando o jogador** (lei l.1202, "precisa ser justo"). | Em 10 cruzamentos, o jogador perde pelo menos 1 quando não puxa (vigia mostra perdedor). Nenhuma criança com `canCutLines`/`canBeCut` desligado para "facilitar". |
| A9 | **Sem regressão.** | Relo e controles iguais à base (clique esq.+mouse vira, clique dir. dá linha, Z recolhe, Espaço segurado recolhe, toques = puxões); rótulo de metros, som do corte, toast de recompensa, aparar a avoada, corte de rabiola, missões/desafios (Cap. 2 Bruninho, Digo, Roda da Vila) cortam como antes; os 19 itens aprovados do pedido 11/12 intactos; 0 `error CS`; `git status PipaVerse-Unity63/ProjectSettings` limpo. |

Evidência A: vídeo curto ou sequência de prints de 2 cruzamentos (um parado, um recolhendo) mostrando as mesmas fases do vídeo do
Eduardo (2:10–2:25), log do vigia anexado, tabela dos 10 cruzamentos (início, fim, duração, quem perdeu, som sim/não, distância mín.
entre pipas, tensão mín.). Pasta: `production/qa/evidence/pedido-2026-12-12b/t1/`.

---------------------------------------------------------------------------------------------------------------------------------
## PARTE B — Sistema de Fatear (documento do Eduardo, §3–§11), por etapa

O documento manda: diagnóstico e plano com arquivos reais primeiro; depois implementar em etapas isoladas, cada uma só com autorização
(§12). O corretor confere **somente a etapa autorizada** e reprova se mudar algo fora dela (§1: relo, controles, física de voo ativo,
economia e progressão ficam como estão; nenhum nível de jogador; nenhuma recompensa nova).

### B0 — Mapa do código (§11 passo 1)
- PLANO.md lista os símbolos reais que fazem cada módulo conceitual (LineSegmentSystem ≈ `Pipa.Cortar/sobra*`, DetachedKitePhysics ≈
  `Pipa.PassoCortada/SimularSobra`, TailCutSystem ≈ `CombateLinha.CortarRabiolas`/`Pipa.CortarRabiola`/`CaudaFisica`, FatearSystem ≈
  `CombateLinha.ApararAvoadas` (hoje vira enrosco, não corte), EntanglementSystem ≈ `Pipa.ApararNoAr`/`Embolada`, LineRecoverySystem ≈
  `Recolher/linhaSolta/JogoEquipamento.CobrarPerdaDoCorte`), as lacunas e os testes de regressão que vão rodar antes. Passa se: cada
  linha tem arquivo:linha conferível.

### B1 — Linha persistente e divisão no ponto do corte (§3)
| # | Passa se |
|---|---|
| B1.1 | Corte no ponto real: o vigia registra a fração do contato `f`; logo após o corte existem DUAS linhas: mão→ponta (comprimento = f × L ± 0,5 m) e ponta→pipa ((1−f) × L ± 0,5 m, sem o teto atual de 15 m). Testar f ≈ 0,25 / 0,5 / 0,75. |
| B1.2 | Continuidade: no quadro do corte nenhum vértice de nenhuma das duas linhas salta > 0,3 m entre o quadro antes e o depois (nada teleporta, nada some, nada é recriado reto). Foto do quadro anterior e posterior ao corte. |
| B1.3 | A parte do carretel continua visível presa à mão e pode ser recolhida (Espaço segurado) até zerar, diminuindo aos poucos (velocidade `velRecolherJogador`); a parte solta continua caindo com a pipa. |
| B1.4 | Fragmento sem vínculo some só depois de pousar (ou condição segura declarada no PLANO) — nunca no ar na frente do jogador. |

### B2 — Fluidez da queda e do vento, sem "cobra louca" (§4)
| # | Passa se |
|---|---|
| B2.1 | Linha solta: por segmento, a mudança de direção entre quadros ≤ 15° e nenhuma inversão de lado de um quadro para o outro; velocidade lateral de cada vértice ≤ vento + 2 m/s. Medido em 3 cortes. |
| B2.2 | Mesmo resultado com 30 fps e 60 fps (`Application.targetFrameRate`) e com vento fraco (~4 m/s) e forte (~8 m/s): diferença do tempo de queda ≤ 15 % entre 30 e 60 fps. |
| B2.3 | Rabiola acompanha a pipa (sem ondas próprias por vértice): foto em sequência 0,25 s na queda. |
| B2.4 | A pipa cortada plana (não despenca, não dispara); queda diferente por modelo (2 modelos comparados). |

### B3 — Fatear: cortes sucessivos (§5)
| # | Passa se |
|---|---|
| B3.1 | Sem botão novo nem captura automática: só cruzando a linha do jogador (manobras de sempre) com a linha solta da cortada. |
| B3.2 | Cada contato válido (detecção com movimento/varredura, não só proximidade) separa o segmento no ponto atingido; a parte presa à pipa continua com ela. ≥ 3 cortes seguidos na mesma pipa em pontos distintos, cada um com log `[Fatear]` e som. |
| B3.3 | Um contato = um evento (vigia: nenhum `[Fatear]` repetido no mesmo contato); sem limite artificial enquanto houver segmento. |
| B3.4 | Fatear não conta como corte ativo (estatística separada; sem recompensa nova). |

### B4 — Corte da rabiola (§6)
| # | Passa se |
|---|---|
| B4.1 | Linha que encosta SÓ na rabiola (pipa controlada e solta) separa a rabiola no ponto e **não** corta a linha principal (log `[Rabiola]`, sem `[Corte]`). |
| B4.2 | Com a linha principal inteira o jogador segue no controle; estabilidade muda de forma contínua com 100/75/50/25/0 % de rabiola (amplitude de balanço medida em cada nível, crescendo sem salto). |
| B4.3 | Modelo sem rabiola não sofre penalidade (mesma amplitude antes/depois). |

### B5 — Enrosco e resgate aéreo (§7)
| # | Passa se |
|---|---|
| B5.1 | Toque simples não captura (10 encostadas devagar = 0 capturas); enrosco só com geometria + movimento + tensão (critério numérico no PLANO). |
| B5.2 | Enroscada: vínculo sem teleporte, peso muda a resposta do controle; manobra brusca rompe e a pipa volta a voo livre com a mesma velocidade (salto ≤ 0,3 m). |
| B5.3 | Recuperação só na coleta (chega à mão / F); 1 pipa no inventário, nunca 2; criança disputando a mesma pipa: só um coleta. |

### B6 — Escolha após perder a pipa (§8)
| # | Passa se |
|---|---|
| B6.1 | Recolher: a linha do carretel volta aos poucos; o material contabilizado = antes − trecho perdido (sem duplicar). |
| B6.2 | Abandonar e correr: comando existente (ou o que o Eduardo aprovar — não inventar); a linha não recolhida é perdida uma vez só. |
| B6.3 | Preparar outra: volta ao jogo normal pelas regras de equipamento atuais. |

### B7 — Desempenho e limpeza (§10, parte local)
| # | Passa se |
|---|---|
| B7.1 | Mesma praça, mesmo ponto de câmera, 60 s com muitas pipas: `PV.Combate.Pares` + `PV.Combate.Aparar` e FPS medidos ANTES e DEPOIS; piora ≤ 10 % (números no relatório). |
| B7.2 | Fragmentos limpos sem apagar pipa em disputa (vigia mostra contagem de fragmentos subindo e descendo). |
| B7.3 | Online (dois jogadores, autoridade de servidor, idempotência): **não testável no Play local** — só aprovo com teste próprio entregue; sem isso fica "NÃO AVALIADO", nunca "feito". |

---------------------------------------------------------------------------------------------------------------------------------
## Leis que o corretor vai cobrar
- Certo de primeira (LEIS l.46): medição antes/depois em números; nada de tentativa e erro no Play.
- Sem regressão (l.659) e sem remendo (l.1010–1012): se o defeito da Parte A voltar na 2ª rodada, refazer a peça (o cruzamento/engate)
  inteira, não outro ajuste em cima.
- Corte justo (l.1202–1208): A5–A8.
- Unity: trava + fila `tools/pedidos_2026-12-12b/fila_trava.txt`, travas de .cs em `tools/pedidos_2026-12-12b/travas/<Arquivo>`, .cs
  preparado fora de Assets e copiado só com `play=False`, 0 `error CS`, um MonoBehaviour por arquivo, Play só do setor, save devolvido
  (`cmp`), ProjectSettings limpo, commit por caminho sem push.
- Nada além do pedido: não mexer em controles, relo, economia, níveis, rótulos, sons além do que o item exige.
