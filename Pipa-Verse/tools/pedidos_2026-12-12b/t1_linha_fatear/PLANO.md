# T1 — Linha grudando + Sistema de Fatear — PLANO (FAZEDOR, 12/12/2026)

Pedido do Eduardo (vídeo `Gravando 2026-12-12 104431.mp4`, 153 s): "OLHA A LINHA GRUDANDO NA OUTRA DO NADA, QUANDO VOU COMEÇAR A
CORTA ELA FICA TRAVADA NO LUGAR, QUANDO VOU RECOOLHER VEM PRA CIMA DE MIM E FICA BUGADA IGUAL FALEI ANTES" + documento
`Pipa_Verso_Sistema_de_Fatear.html` (6 etapas). Nada foi gravado no Unity. Só leitura de código e do vídeo.

## 0. O que o vídeo mostra (quadros extraídos com ffmpeg, 1 qps + zoom 128–146 s)
- HUD "Linhas cruzadas!" acesa por muitos segundos seguidos com as pipas longe uma da outra e o desgaste subindo
  (ex.: 9–15 s, 50–60 s, 128–146 s), com a tensão saltando (104 N, 120 N) sem manobra.
- 138–146 s (zoom): a pipa do jogador (galo, 10–13 m de linha) fica parada ao lado da quadrada escura da Clara (36 m); a linha do
  jogador aparece dobrada num ponto da linha da Clara; ao segurar Espaço (recolher) a pipa despenca e vem para perto do jogador
  ("Sua pipa 10 m" no chão) e logo "Clara cortou sua pipa!". Ao ser cortada, a linha da mão SOME inteira (hoje não existe trecho da carretilha).

## 1. Causa do defeito (arquivo:linha) — prioridade, faz parte da etapa 1
Código real: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/CombateLinha.cs` (classe `CombateLinha`, não MonoBehaviour) e `Pipa.cs`
(classe `Pipa`, enum `EstadoPipa { Guardada, Voando, Caida, Recolhendo, Cortada, Perdida }`). Config: `Resources/ajustes_corte_linha.json`
(`AjustesCorteLinha`; hoje `linhaMinCorte = 0`, `distSeparar = 1,2`, `tempoMaxSeguranca = 45`).

C1 — "grudando do nada" (par cruzado que nunca solta): `CombateLinha.PassoCruzados`, l.619–624. A regra de 10/12 ("empurrando")
é testada ANTES de `d > distSeparar` e NÃO tem limite de distância: `empurrando = Dot(pa−pb, nE) < 0` com `nE = tTop × tBaixo`
recalculado a cada passo. O sinal de nE vira sozinho quando as linhas mudam de direção, então um par a 5, 10, 20 m continua
"em contato": chama `Contato()` todo passo (desgaste sobe, HUD "Linhas cruzadas!", `EmpurroesContato++`) e só sai pelo corte ou pelos 45 s.

C2 — entrada falsa no cruzamento: `CombateLinha.Update`, l.281–284. "Atravessou" = a ordem de ALTURA (`pa.y >= pb.y`) dos pontos
mais próximos trocou entre dois passos com d < 1,2 m. Duas linhas quase paralelas a ~1 m trocam essa ordem sem se cruzar → o par
vai para `cruzados` + `Engatar(top, f, forcar:true)` — gruda sem ter cruzado.

C3 — "fica travada no lugar": `Pipa.Engatar` l.1999–2012 com `forcar=true` aceita qualquer dobra (`engateSobra` de dezenas de m) e,
desde 07/12, a sobra nunca é recolhida. Em `Pipa.Passo` l.884–895 a âncora da pipa passa a ser o NÓ na linha da OUTRA pipa
(`ancora = NoDoEngate`), então a pipa do jogador fica presa numa esfera em volta de um ponto da linha da criança e é arrastada por
ela; o desenho (l.1147–1155) mostra a linha dobrada ali = "grudada".

C4 — "recolher vem pra cima de mim e fica bugada": recolhendo engatado, `lineLength` cai mas a conta usa o caminho mão→nó→pipa;
quando `lineLength + engateSobra − ateNo < 2` (l.894) solta o engate (`SoltarEngate` l.2014: lineLength volta ao menor entre
reta e dobra) e no mesmo subpasso a restrição passa a ser a reta da mão → a pipa é puxada de uma vez para a mão, perde sustentação
(tautNow0) e cai/vem para cima do jogador. Além disso `PuxoesAgora` (l.456) conta recolher como puxões (`recolherPuxoesPorSeg`)
enquanto o par segue no registro → o desgaste dispara e o corte acontece durante o recolher.

Antes de mexer, PROVO as 4 causas com o log do Play (trava + fila): por par cruzado a cada 0,25 s — d, lado (nE), empurrando,
engateSobra, ateNo, lineLength, estado, desgaste (`a9_vigia.cs` + um `t1_diag.cs` só de leitura). Se uma causa não aparecer no
log, ela sai do plano (não mexo no que não está quebrado).

## 2. Correção do defeito (etapa 1a — a peça "cruzamento/engate" refeita inteira, sem remendo, LEIS l.1010)
Em `CombateLinha.cs` (trava `travas/CombateLinha`):
- Cruzou = cruzamento REAL em 3D: teste de varredura entre passos (o segmento de uma linha passa pelo plano do segmento da outra,
  com o ponto de passagem dentro dos dois segmentos), não a ordem de altura. Paralelas próximas só se roçam.
- "Empurrando" só vale com as linhas a até `raioContato` (0,3 m); o lado é medido contra o lado guardado NA ENTRADA do cruzamento
  (não um nE novo a cada passo). Afastou além de `distSeparar` → `Desfazer` (solta sem corte, ou arrebenta se já gasta — regra atual).
- LEI l.1202 preservada: par que cruzou de verdade continua preso até o corte (desgaste/puxões, `tempoMaxSeguranca`); o que muda é
  só que par que NÃO cruzou não entra, e par que se separou de verdade sai.
Em `Pipa.cs` (trava `travas/Pipa`):
- Engate com dobra limitada (`SOBRA_MAX_ENGATE` vale também no `forcar`; dobra maior = contato sem nó, que também desgasta e corta).
- Recolher engatado: a linha corre pelo nó (o nó escorrega para a ponta da pipa de baixo, `engateFracao`), sem trocar de restrição
  no meio do passo; soltar o engate mantém o caminho atual (sem salto de posição/velocidade).
Medida de aceite do defeito: 0 pares em `cruzados` com d > 1,2 m por mais de 0,5 s; 0 saltos de posição da pipa > 0,5 m num passo
fixo; recolher engatado = distância à mão diminui suave (≤ VelRecolher × dt por passo).

## 3. Plano por etapa (Fatear) — cada etapa isolada, provada no Play, antes da próxima
1b. Linha cortada vira 2 partes (Pipa.Cortar l.438): nova classe `TrechoLinha.cs` (classe C# comum, 1 por arquivo; Verlet com passo
    fixo, restrição de comprimento nos 2 sentidos, gravidade, arrasto, vento por ponto via `Vento.Amostra`). No corte em `fracao`:
    trecho da carretilha = mão→ponto do corte (comprimento = fracao × linha curva) com as posições e velocidades atuais; trecho da
    pipa = ponto do corte→pipa com o comprimento inteiro (hoje é cortado em `sobraCortadaMax` 15 m — passa a preservar). Recolher
    (Espaço segurado, `Jogo.cs` l.975) com a pipa Cortada/Perdida enrola o trecho da carretilha a `VelRecolher`. Economia igual:
    a perda continua `CorteLinhaCalculo.Perda` cobrada uma vez em `JogoEquipamento.CobrarPerdaDoCorte` (l.460).
2.  Queda fluida: `SimularSobra` (l.557) hoje é "segue o líder" de um lado só (chicoteia = cobra) → usa o mesmo `TrechoLinha`
    (iterações de restrição, amortecimento, passo fixo `PASSO_CORTADA`). Medir: curvatura máxima entre pontos e velocidade lateral
    dos pontos a 30/60/144 fps e vento 4/8 m/s; sem inversão de lado > X entre quadros.
3.  Fatear: em `CombateLinha.ApararAvoadas` (l.668) o cruzamento real já é detectado (troca de lado, ângulo ≥ 30°, vel ≥ 1,5 m/s).
    Cruzar a linha solta COM puxão (`Pipa.Puxando`, a mesma regra de "tentando cortar" da rabiola, l.744) = corte no ponto: o pedaço
    ligado à pipa fica, o resto vira `TrechoLinha` solto que cai e some ao pousar/limpeza. Sem puxão = enrosco (regra de hoje).
    Sem limite de cortes; um evento por contato (memória de lado rearma depois da separação).
4.  Rabiola: JÁ EXISTE (07/12 item 12 / 08/12): `CombateLinha.CortarRabiolas` l.746, `Pipa.CortarRabiola` l.395,
    `CortarCaudaModelo` l.384 e estabilidade × rabiola restante (`Pipa` l.367, 35%→100%). Só provo no Play (ativa e solta, sem cortar
    a linha principal, modelo sem rabiola sem penalidade); corrijo só se falhar.
5.  Enrosco e resgate: JÁ EXISTE a base (`ApararAvoadas` → `Pipa.ApararNoAr` l.1371 → `PassoEmbolada` l.1466 → chega na mão
    recolhendo, `Aparar` l.1431). Falta: peso da pendurada na pipa que transporta, romper o vínculo em puxão brusco (tensão acima
    do limite) e terceiro cortar a linha que transporta (a embolada volta a avoar com a inércia). Coleta só na mão/F (regra atual).
6.  Escolha após perder: Recolher = Espaço segurado (etapa 1b); Preparar outra = já existe (`JogoEquipamento.IgnorarPipaCaidaNoF` /
    `LargarPipaCaida`, F longe com outra pipa pronta); Abandonar e correr = DECISÃO PENDENTE do Eduardo (não há comando hoje). Proposta:
    andar além do comprimento do trecho da carretilha (ou F) larga o trecho no chão, sem cobrança extra (economia igual).

## 4. O que NÃO muda
Controles, puxões do Espaço, relo, regras de nível (`CorteLinhaCalculo`), cobrança de linha, recompensas, pipas caídas no mapa,
Missao/Rival/Desafios (só herdam a correção do combate), os 19 itens aprovados de 11/12 (LEIS l.659). Nada de nível de jogador.
Online (Nakama/FishNet): fora desta tarefa — eventos ficam locais como hoje.

## 5. Prova no Play (por etapa)
Fila `fila_trava.txt` + `.trava_unity`; save copiado e devolvido (`sem_gravar` → `play_on` → `fundo_on` → `continuar_sem_gravar`);
só o setor da Vila/praça das crianças (`db_entrar_cidade`, `db_modo_livre`, `tel.sh`); teclas `a9_zb.cs`; registro `a9_vigia.cs`;
prints `cap_tela.cs` ANTES/DEPOIS (mesma posição e manobra do vídeo: linha cruzando a da criança e recolher). Lógica pura também
no editor fora do Play, no molde de `tools/ue/rs/t4_corte_*.cs`/`t25_logica.cs` (cruzado real × paralelas, separação, recolher engatado,
corte em 3 pontos preservando comprimentos). .cs preparados em `t1_linha_fatear/`, copiados com `so_play`=False, 0 `error CS`,
`git status ProjectSettings` limpo. Relatório + prints em `t1_linha_fatear/`.

## 6. Leis aplicadas
LEIS l.46 (medir antes/depois, certo de primeira), l.60–100 (travas, fila, teste no Play, entrega), l.659 (sem regressão),
l.1010–1012 (refazer a peça do cruzamento inteira), l.1202–1208 (cruzou de verdade = termina em corte, com som; crianças cortam o
jogador), um MonoBehaviour por arquivo, nunca Play na cidade inteira, sem build, commit só por caminho.

## 7. Decisões pendentes (para o coordenador/Eduardo)
1. Comando do "abandonar e correr" (proposta na etapa 6).
2. Fatear = cruzar com puxão; cruzar sem puxão = enrosco (proposta da etapa 3).
3. Trecho solto da pipa cortada com o comprimento inteiro (hoje limitado a 15 m) — o documento pede preservar.
