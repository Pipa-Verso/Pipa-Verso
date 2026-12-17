# Item 07 — pipa cortada: ignorar e seguir jogando + pipa caída no mapa

## Pedido (Eduardo, verbatim)
"Precisa ter como eu ignorar minha pipa se ela for cortada, porque jogo agora nao ta deixando fazer mais nada se nao ir buscar ela,
tem a rota localização com um tempo pra poder ir buscar e se nao for buscar ela deve ficar no mapa pra qualquer um pegar e dai para e
mostrar no mapa pra mim, ai acabou o tempo qualquer jogador pode pegar, mais se tiver com skim comprada a skin volta pro dono ne e o
resto da pipa fica com o outro cara dentro dos niveis permitido q é de graça, pq quando me cortam eu perco a pipa e o jogo nao deixa
eu coprar outra na loja nao deixa pegar outra na bag, eu so posso correr atras dela no momento".

Aprovado: (1) ignorar e seguir jogando (comprar/pegar outra na loja, equipar outra da bag); (2) pipa caída no mapa com rota e tempo,
fica no chão; (3) acabou o tempo, qualquer um pega; skin comprada volta ao dono, o outro fica só com a pipa (níveis grátis); fora do
online quem pega são os NPCs empinadores.

## Material
Não há foto/vídeo deste item em `imagens/` nem `videos/` (procurei: só item03..17 e vídeos do skate/roupas/obstáculos).

## Causa (onde procurei: JogoEquipamento.cs, Jogo.cs Atalhos, Demo/Missao.cs PassoLivre, Demo/Inventario.cs OfertasPipas/gratis,
Historia/Equipamento.cs, Perseguicao/*, Pipa.cs, servidor tools/online/servidor/modulo/src/equip_servicos.ts)
1. `Jogo.cs` Atalhos: o jogador tem UM objeto de pipa (`pipa`). Cortada/Perdida = `pipa.InWorld` → o F não solta outra pipa
   (só pega a caída se estiver a < 3 m).
2. A cortada continuava EQUIPADA e com `local = "bag"` → a loja recusava a pipa grátis (`Equip.SemPipaParaSoltar`: "Você já tem pipa
   na bag") e equipar outra da bag não adiantava (o objeto continuava no mundo; e equipar trocaria a cara da pipa caída).
3. No mundo livre (corte da molecada, `Missao.PassoLivre`) nem a regra antiga das 5 min rodava: `AoCortaremMinhaPipa` só é chamado no
   combate com `rival` (Jogo.cs). Resultado: só restava correr atrás dela — exatamente o que ele descreveu.

## O que foi feito (alterando o sistema que existe; nada paralelo)
- **Historia/Equipamento.cs** — local novo `"chao"` (`ItemEq.chaoX/Y/Z`, `chaoFim` UTC) e `Equip.MandarParaChao`, `NoChao`,
  `PegarDoChao` (volta inteira, sem custo: equipada se não houver outra; senão bag ou baú do quarto), `PodeSerLevada`
  (protegida — Rubis/nível 10/torneio — e a da campanha nunca ficam com outro: voltam ao dono, regra P2 que já existia),
  `LevadaDoChao` (sai do equipamento; a skin continua na coleção `skins` do dono). `ChaoSegundos = 300` (as 5 min da Bíblia P1).
- **Pipa.cs** — `LargarCaida()`: a cortada (caindo ou no chão) vira uma cópia no mundo (mesmo corpo, igual à enroscada do
  `Enroscar`) que continua a queda pelo MESMO PassoCortada/PousarEm; a pipa do jogador volta para a mão. `PousarCaida()` refaz a caída
  deitada no chão depois de carregar o save.
- **JogoEquipamento.cs** (região "pipa caída no mapa"):
  · Cortou no mundo livre (`MundoLivrePerseguicao`; corte do rival OU da molecada) → a pipa sai do equipamento na hora e fica
    marcada no mapa com **rota e tempo** (GPS "alvo que anda": "Sua pipa 4:12", rota pelas ruas e feixe). Aviso: "Cortaram sua
    pipa! Ela está marcada no mapa: 5 min para ir buscar. Ou equipe outra na bag (Enter) ou pegue a grátis na Reelo Pipas".
  · Agora a loja dá a grátis (se não houver outra pipa na bag) e a bag equipa outra. Equipar/pegar outra = a caída vira cópia no
    chão (guarda no topo de `AplicarPipaEquipada`) com "E pegar a sua pipa" e marcador "Minha pipa caída" (preso no aro do minimapa).
  · F longe da caída com outra pipa pronta = a caída fica no mapa e a outra sobe; sem outra pronta, o aviso explica o que fazer.
  · Pegar do chão (F perto, E na cópia, ou o E do resgate da perseguição) = `PegarDoChao`.
  · Aviso com 1 min restante e no fim do tempo. Acabou o tempo: fica no chão para qualquer um (o dono ainda pode pegar); com o jogador
    a mais de 60 m (nada some na frente dele), o empinador mais perto (`Missao.EmpinadorPerto`) pega: "Fulano pegou a sua pipa caída.
    A skin X é sua e continua na sua coleção." Protegida: "achou, mas ela é protegida" e volta ao dono.
  · Save: a caída fica gravada (posição + fim do tempo); ao carregar volta deitada no chão onde estava.
  · Em missão/cena (fora do mundo livre) fica a regra de antes (5 min → loja), para não quebrar roteiro.
- **Jogo.cs** — uma linha no ramo do F (`IgnorarPipaCaidaNoF()`).
- **Perseguicao/JogoPerseguicao.cs** — `PipaLevadaPeloLadrao` manda para a loja a pipa CAÍDA (antes mandaria a equipada, que agora
  pode ser a nova). **Perseguicao/PerseguicaoPipas.cs** — `ComAlguem` + `SumirComPipa()`: se o jogador ignora com a pipa na mão/boca de
  alguém, vale a regra de sempre do ladrão (vai para a loja). As fases da perseguição não mudaram.
- **Demo/Missao.cs** — só o método público `EmpinadorPerto`.

## Online (Nakama) — implementado e testado
- Servidor `tools/online/servidor/modulo/src/pipa_caida.ts` (NOVO), registrado em `main.ts` e `tsconfig.json`; `equip.ts` ganhou
  `chaoX/Y/Z/chaoFim` no ItemEq. Rotas:
  · `equip_pipa_caiu` — o dono avisa que a PRÓPRIA pipa caiu em (x,y,z): sai do equipamento (`local "chao"`) com prazo de 300 s e
    entra no índice global `pipas_chao`. · `equip_pipa_chao_pegar` — o dono pega a dele (enquanto ninguém levou), inteira, sem custo.
  · `pipa_chao_lista` — as caídas VENCIDAS de outros jogadores. · `pipa_chao_pegar_outro` — outro jogador pega uma vencida: o dono perde
    a pipa, a skin comprada continua na coleção dele (`skins`), quem pegou ganha a "Pipa achada no chão" (quadrada) no NÍVEL GRÁTIS (o mesmo
    cálculo da grátis da Reelo Pipas, 1–9). Protegida/campanha/campeão: ninguém leva, volta ao dono.
- Cliente (JogoEquipamento.cs, `CaidaNoServidor` via `LojaServidor.Chamar/Aplicar`): no Modo Online o corte chama `equip_pipa_caiu`, o
  "pegar a sua pipa" chama `equip_pipa_chao_pegar`, e a cada 30 s `pipa_chao_lista` põe no mapa as caídas vencidas dos outros (deitadas no
  chão, "E pegar a pipa caída" → `pipa_chao_pegar_outro`). No online os empinadores NÃO pegam (só fora do online, como aprovado).
- Teste de ponta a ponta (`testes/rodar_local.sh`, Nakama local de verdade): bloco novo "pipa cortada caída no mapa" com **12/12 ok**
  (sai do equipamento com prazo; loja dá a grátis com a cortada no chão; dentro do prazo não aparece/não pega para outro; dono pega de volta;
  vencido aparece para o outro; outro pega e ganha a quadrada no nível grátis; não se pega duas vezes; dono perdeu a pipa e a coleção de skins
  continua; dono não pega a que outro levou; posição absurda recusada). Saída completa: `integracao_saida.txt`.
  Total da suíte: 528/530. As 2 FALHAS NÃO são deste item: "bag cheia: recuperar a pipa da loja é recusado" e "com lugar na bag, recupera
  por 250" — o teste antigo espera recusa, mas o commit 9343f8319 (lote 01/12 item 04, "baú sem limite") passou a mandar a recuperada
  para o baú; o teste não foi atualizado (aviso para o coordenador; não mexi para não sair do meu item).
- **Não publiquei no servidor de produção** (deploy não foi pedido): o módulo está compilado (`npm run build` → build/index.js) e testado
  localmente; vai ao Vultr no próximo deploy do coordenador/Eduardo.

## Arquivos (para o commit)
Alterados:
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Historia/Equipamento.cs
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pipa.cs (o item 05 também mexeu: 2 linhas no PassoCortada)
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoEquipamento.cs (o item 14 também mexeu: linha do marcador do skate)
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Jogo.cs (só a linha `IgnorarPipaCaidaNoF();` no Atalhos; o resto do diff é de outros itens)
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Perseguicao/JogoPerseguicao.cs (já estava fora do git: `??`)
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Perseguicao/PerseguicaoPipas.cs
- PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs
- tools/online/servidor/modulo/src/equip.ts, src/main.ts, tsconfig.json, testes/integracao.js
- tools/pedidos_2026-12-02/COMBINADO.md (seção do item 07)
Criados:
- tools/online/servidor/modulo/src/pipa_caida.ts
- tools/ue/rs/i07_compilar.cs
- tools/pedidos_2026-12-02/07_pipa_cortada_fluxo/RELATORIO.md, integracao_saida.txt, antes/*.cs e antes/servidor/* (cópias de 02/12)
Apagados: nenhum arquivo. Apagado código: o bloco "pousou no telhado: escorrega para a rua" da cópia (substituído pelo PousoNaCidade do item 05,
combinado no COMBINADO.md).

## Conferência contra regressão (pelo código + teste do servidor; Play é do Eduardo)
- Corte em missão/cena: `RegistrarPipaCaida` devolve falso fora do `MundoLivrePerseguicao` → segue o caminho antigo (5 min → loja), código
  dele não mudou.
- Perseguição de 11/11 (ladrão/cão/briga/resgate E): as fases não mudaram; só lê `ComAlguem`; o GPS da caída só segue quando ninguém está com
  a pipa. Pipa levada pelo ladrão vai para a loja como antes — agora a CAÍDA, nunca a equipada nova (antes do ajuste, com a cortada fora do
  equipamento, `PipaEquipada` mandaria a pipa errada).
- Grátis com a cortada no chão: provado no servidor (teste "loja dá a pipa grátis"); no jogo a regra é a mesma (`SemPipaParaSoltar` só conta
  pipa com `local == "bag"`; a cortada passa a "chao").
- Resgate do poste, pipa aparada, recuperar na loja: código não mudou.
- O que se VÊ (rota no GPS, pipa no chão, "E pegar") não foi testado em Play — regra do lote: quem testa é o Eduardo.

## Compilação (Unity 6000.3.25f1, editor já aberto, trava do Unity 16:52–16:55, SEM Play)
- `.PARAR_MEMORIA` estava ligado; usei o editor aberto pela regra nova do coordenador (RAM livre 5,3 GB ≥ 5 GB).
- `tools/ue/rs/i07_compilar.cs` (reimporta os 7 scripts + RequestScriptCompilation). Editor.log a partir da linha 20640:
  `*** Tundra build success (46.50 seconds), 1268 items updated, 2846 evaluated` · `Reloading assemblies after finishing script compilation.`
  · `*** Tundra build success (24.20 seconds)` · **0 `error CS`**. `so_play.cs`: `play=False compilando=False`.
- `git status PipaVerse-Unity63/ProjectSettings`: sem mudança. Servidor: `npx tsc` sem erro.

## Status: APLICADO
(jogo compilado sem erro; servidor implementado e testado localmente 12/12; falta só o Eduardo ver em Play e o deploy do servidor quando ele mandar)

## Resumo para o coordenador (≤ 12 linhas)
1. Causa: a cortada continuava equipada e na bag (loja recusava a grátis) e o objeto da pipa ficava no mundo (F não soltava outra); no mundo
   livre nem a regra das 5 min rodava.
2. Cortou no mundo livre = sai do equipamento na hora, GPS com rota e tempo ("Sua pipa 4:12"); bag equipa outra, loja dá a grátis.
3. Equipar outra / F com outra pronta = a caída vira cópia no chão (Pipa.LargarCaida) com "E pegar a sua pipa" e marcador no mapa; fica no save.
4. Acabou o tempo: fica no chão para qualquer um; fora do online o empinador mais perto pega (jogador a > 60 m), skin fica com o dono;
   protegida volta ao dono. Em missão/cena: regra antiga intacta.
5. Online: Nakama `pipa_caida.ts` (4 rotas) ligado ao cliente; outro jogador pega a vencida e ganha a quadrada no nível grátis. Teste 12/12 ok.
6. Suíte do servidor 528/530: as 2 falhas são do teste antigo de "recuperar com bag cheia" (commit 9343f8319, baú sem limite), não deste item.
7. Unity compilado com a trava, sem Play: 0 error CS. Servidor NÃO publicado (deploy não pedido).
8. Commit: lista exata acima (Jogo.cs/Pipa.cs/JogoEquipamento.cs têm diffs de outros itens também).

## Coordenador, 02/12 ~17:15 — suíte do servidor 530/530
- As 2 falhas (528/530) eram do teste "bag cheia: recuperar é recusado": o commit 9343f8319 (lote 01/12 item 04, baú sem
  limite, aprovado) mudou `equip_servicos.ts` (rpcEquipRecuperar) para mandar a pipa recuperada ao baú quando a bag está cheia,
  mas `testes/integracao.js` continuou esperando a recusa; a 2ª falha ("com lugar na bag, recupera por 250") era consequência
  (a pipa já tinha sido recuperada no passo anterior). O diff do item 07 em equip.ts/main.ts só acrescenta linhas e não toca a recuperação.
- `testes/integracao.js` atualizado para a regra aprovada (bag cheia → cobra 250 e vai para o baú; com lugar → vai para a bag).
  Nenhum teste apagado nem pulado. `testes/rodar_local.sh`: **530 de 530** (saída em `integracao_saida.txt`).
- Para o commit também: `tools/online/servidor/modulo/testes/integracao.js`.
