# Reformulação do combate de pipa — relatório (07/12/2026)

Código direto em `PipaVerse-Unity63/Assets/PipaVerse/Scripts` (Unity fechado; trava pega e liberada). Compilado com o Roslyn do
editor fora do Unity (`ferramentas/compilar.sh`): **0 erros**. Testes da conta (`testes/`, `dotnet run -c Release`): **190 ok, 0 falhas**.
Arquivos de antes: `antes/`. Sem commit (o documento proíbe sem autorização).

## Pose das mãos puxando (lei dos membros)
`pose_reu_puxar` = quadros 162–192 da animação do réu, gerada **no avatar do jogador** (Genies + AvatarJogo, `tools/reu/gerar_reu.py`)
e aprovada pelo Eduardo em 11/11. Conferência gravada em `tools/reu/conferencia_reu.json` (todos os quadros): Biomecanica OK (0 juntas
fora), colisão braço×corpo, braço×membro, perna×corpo e perna×membro = 0 mm, torção do punho máx. 23,5° (limite 36°).

## Parâmetros novos (Resources/ajustes_corte_linha.json → AjustesCorteLinha; ausentes no json = estes valores)
| Parâmetro | Valor | O que faz |
|---|---|---|
| espacoSegurar | 0,25 s | segurar mais que isto = recolher |
| espacoToqueMax | 0,2 s | apertar e soltar até isto = toque |
| espacoJanelaDoisToques | 1,0 s | 2º toque até isto = entra na puxada |
| espacoOcioPuxada | 1,2 s | sem toque: segura a linha parada |
| espacoVoltarSozinho | 3 s | sem toque: pega o carretel e volta ao normal |
| espacoPegarCarretel | 1,33 s | abaixar e pegar o carretel (emenda q88→120) |
| espacoMaxPuxoes | 5 /s | teto anti-autoclicker |
| espacoJanelaFrequencia | 1,5 s | janela da frequência medida |
| puxaoMetros / puxaoDuracao | 0,35 m / 0,15 s | linha por puxão e duração |
| puxaoAcel | 16 m/s² | tranco para onde o bico aponta |
| puxaoPoseVelMax | 2,5× | velocidade máx. da pose das mãos |
| combate.desgastePuxao | 0,125 | desgaste por puxão (nível igual: 8 puxões) |
| combate.multDiferenca | 0; 0,5; 0,7; 1; 1,4; 2; 4 | multiplicador por diferença de nível (−3…+3) |
| combate.eficiencia / resistencia | 1 em todos os 10 níveis | ajuste fino por nível |
| combate.tensaoMin / anguloMin | 0,3 / 0,2 | piso de tensão e de seno do ângulo |
| combate.vRef, vFatorMin/Max | 2,3 m/s; 0,25/1,5 | efeito da velocidade da linha |
| combate.atritoPassivo | 0,03 /s | cruzadas sem puxar: corta em ~34 s |
| combate.recuperacao | 0,15 /s | linha recupera fora do contato |
| combate.fracaoPerda | 0,6 | perda = 60% do trecho corte→pipa |
| nivelCriancaMin/Max | 1 / 3 | bairros e praça |
| nivelArenaMin/Max | 3 / 6 | Arena |
| puxadaCriancaMin/Max | 1 / 2,5 por s | ritmo fixo de cada criança |
| recolherPuxoesPorSeg | 2 | recolher cruzado desgasta como 2 puxões/s |
| tempoMaxSeguranca | 45 s | trava de segurança (decide pelo desgaste) |
| derivaMaxCortada | 50 m | deriva máxima da cortada |
| velMaxHorizCortada | 3 m/s | velocidade de lado da cortada |
| escorregarEnroscada / atritoEnroscada | 4 m/s / 0,15 | enroscada escorrega linha abaixo |
| somCarretelPuxao / Giro / Toque | 0,5 / 0,3 / 0,6 | volumes |
| CombateLinha.raioRabiola / tautCortaRabiola | 0,12 m / 0,3 | linha que corta rabiola |
| CombateLinha.enroscoAnguloMin / enroscoVelMin | 30° / 1,5 m/s | condição de enroscar |

## Como testar no Play
1. **Recolher:** soltar a pipa (F), segurar Espaço → a pipa vem; soltar → para onde chegou. F com a pipa no ar não recolhe mais.
2. **Puxada:** dois toques rápidos no Espaço → o carretel cai aos pés (som "toc"), as duas mãos puxam; cada toque = um puxão ("fiu"),
   a pipa dá um tranco para onde o bico aponta (mouse vira o bico). A linha puxada aparece em voltas no chão. Parar de tocar 3 s → pega o
   carretel. Segurar Espaço durante a puxada → pega o carretel e recolhe (enrola primeiro o monte do chão).
3. **Réu contra criança da praça (nível 1–3):** acima de 30 m de linha, cruzar a linha e tocar o Espaço rápido: com linha de nível igual
   corta em ~8 puxões; sem puxar, ninguém corta antes de ~34 s. Console: `[Corte]`.
4. **Arena (crianças 3–6):** com linha nível 1 não se corta uma de nível 4+ (máx. 2 acima); ela corta a sua.
5. **Perda de 60%:** ser cortado e ver no console `[PerdaLinha] trecho=… perda=…` (perda = 0,6 × trecho, uma vez); metros da linha no inventário caem isso.
6. **Cortada planando:** a pipa cortada não sobe nem dispara, anda até 50 m e pousa onde cai (se for chão alcançável a pé).
7. **Rabiola:** passar a linha esticada pela rabiola de outra pipa → ela encurta no ponto, o pedaço cai; vale para a de laços e para a
   cauda das pipas-modelo. Console: `[Rabiola]`. Pipa sem rabiola fica mais instável; relançada, volta inteira.
8. **Enroscar e recolher uma cortada:** passar a linha atravessando o pedaço de linha solta dela (por cima/baixo, rápido) → console
   `[Enrosco]`; ela escorrega pela linha até 3 m da mão; segurar Espaço → chega na mão e entra na bag (qualquer dono).

## Multiplayer
Não há sincronização de pipas em tempo real hoje (Nakama só HTTP: contas, loja, pipas caídas). Nada foi alterado no online; a conta do
corte é determinística (sem sorteio), pronta para ser validada no servidor quando o online em tempo real existir.

## Desempenho
- `Missao.PipasEmCombate`: era `ToArray()` a cada passo fixo (lixo 60×/s) → vetor reaproveitado (só muda quando muda a quantidade).
- `PipaParede.ConferirPouso`: dois `Physics.OverlapSphere` (vetor novo a cada chamada) → `OverlapSphereNonAlloc` com buffer fixo.
- Corte da rabiola: caixa antes da conta fina e passo sim/passo não. Par do corte agendado calculado uma vez (era em duas instâncias).
- Medição de quadro antes/depois não foi feita (lei de 26/11: sem medição no Unity).

## Teste no Play (07/12/2026, ordem do Eduardo) — save conferido idêntico antes/depois, ProjectSettings sem mudança
Sondas e saídas em `play/`; fotos em `production/qa/evidence/combate_pipa_2026-12-07/`.

**Corte (CombateLinha do jogo com os ajustes do jogo, linhas cruzando, `play/sonda_corte.txt`):**
| Caso | Resultado |
|---|---|
| nível 2×2, jogador 2 puxões/s | corta a criança em 4,0 s = 8 puxões |
| nível 2×2, ninguém puxa | corta em 35,7 s (só atrito) |
| jogador nível 1 puxando 4/s × criança nível 4 (1,5/s) | jogador não corta; a criança corta o jogador em 1,3 s |
| jogador nível 4 × criança nível 2 | jogador corta em 2,0 s = 4 puxões |
| linhas de 20 m (abaixo de 30 m) | nunca corta |
| criança 3 × criança 1 | a de nível 3 corta em 2,0 s |

**Espaço com a pipa no ar (`play/sonda_puxada.txt`):** 2 toques → puxada, carretel no chão (apoiado 8 cm acima dos pés), pose
`pose_reu_puxar` em 197 quadros, cada toque = 1 puxão com som; a 3 toques/s a linha esticada desceu de 33,5 para 25,1 m e 8,4 m ficaram
soltos no chão; parou de tocar → segura a linha (1,2 s) → pega o carretel (3 s) → enrola a linha solta (8,4 m → 0); segurar o Espaço
recolhe (pose de girar, som do carretel) e soltar para. Recolher segurando com a pipa caída também conferido.

**Pipas-modelo:** no Play as crianças cortaram caudas umas das outras: `[Rabiola] ... cortou a cauda do modelo ... sobrou 82% → 0%`.

**Defeitos achados no Play e corrigidos (Unity recompilado, 0 erros; testes 191 ok):**
1. Cruzamento cortava "na marra" quando o nó escorregava até a ponta ou as linhas se separavam (regra antiga de 11/11): o jogador foi
   cortado com `forcado=1` e a perda saiu 0 m (o ponto do corte ficava na pipa). Agora essas duas saídas soltam as linhas sem corte;
   só arrebenta quem já está com a linha gasta até o fim. A trava de 45 s continua. (`CombateLinha.Desfazer`)
2. Espaço já apertado quando a pipa sobe não recolhia (o controle esperava a tecla descer). Agora segurar vale. (teste 9 novo)
3. Com a pipa caída, a puxada punha o carretel no chão mas as mãos ficavam na pinça; agora usa a pose das duas mãos.
4. Dica do Cap. 1 "Segure Espaço  recolher a pipa" → "Segure Espaço para recolher a pipa".

5. Criança no cruzamento recolhia linha sem parar (`Rival`: `contact` → `pull`), regra de quando o corte saía em 4 s: com o corte
   agora decidido pelos puxões, a linha dela descia de 48 m para 29 m em 60 s de briga, abaixo do mínimo de 30 m, e ninguém cortava.
   Agora a criança com ritmo próprio segura a linha no cruzamento e serra pelos puxões do ritmo dela. (`Rival.cs`)
6. O carretel ficava mudo enquanto enrolava a linha solta do chão. Agora `Pipa.RitmoEnrolarSolta` (m/s de linha solta indo para o
   carretel) entra no giro: som e mão girando. Prova (`play/sonda_som_solta.txt`): 6 puxões, a linha solta voltou a 3 m/s e o
   `SomCarretel.VolumeGiro` ficou em 0,30 em 10 de 11 quadros (o 1º é a entrada do volume).

**Briga real no Play** (criança de verdade do Missao, combate do Missao, linha do jogador posta cruzando a dela; `play/briga_*.txt`):
| Caso | Resultado |
|---|---|
| jogador parado × Igor 2 (nível 1, 2,2 puxões/s) | contato o tempo todo; desgaste do jogador 0 → 0,51 (3,5 s) → 1,00 (6,3 s), o da criança 0; linha dela firme em 65 m. `[Corte] venc=Rival perd=Você forcado=0 origem=combate` e `[PerdaLinha] trecho=13,6 m perda=8,1 m` (= 60 %) |
| jogador puxando 3/s × Igor 2 | desgaste da criança 0,99 e do jogador 0,44 em 3,0 s; `[Corte] venc=Você perd=Rival forcado=0 origem=combate`; trecho dela 29,4 m, perda 17,66 m (= 60 %) |

**Pipa do jogador caindo depois do lançamento — investigado, não é regressão:** `play/diag_voo2.txt` (lança sem comando nenhum): sobe e
fica parada a 7 m por 15 s. `play/diag_voo3.txt` (lança e dá linha sem parar, como a sonda antiga): a linha afrouxa (`taut` 0), a pipa gira e
cai em 3 s — é o "dar linha" de sempre com a pipa baixa. Em todos os quadros das duas os termos novos ficaram desligados:
`EstabilidadeEf = stability = 3`, sem puxão (`Puxando=False`, `puxaoRestante=0`), `linhaSolta=0`; e o diff do `Pipa.cs` contra o commit
mostra que, com `linhaSolta=0`, a conta de soltar linha (`Min(Max(linha, alvo), Max(antes, maxLine))` e `Clamp(…, maxLine − 0)`) é a mesma
de antes.

A foto das mãos puxando não sai no Play: a câmera do jogo segue a pipa e câmera nova no Play é proibida. A pose está provada pelo
registro (`pose_reu_puxar` em 197 quadros).

## 08/12/2026 — vídeo do Eduardo (rabiola cortando sozinha; linhas cruzadas sem corte)
Causas no código: (1) `CombateLinha.CortarRabiolas` cortava a rabiola/cauda em QUALQUER linha esticada que encostasse; (2) a linha dele
no vídeo tinha 18–22 m e o mínimo `linhaMinCorte` = 30 m (regra de 06/12) bloqueava todo corte (a regra de mesma altura já estava
desligada; o contato é conferido na linha inteira).
Correções: rabiola/cauda só corta quem está tentando — o jogador dando puxões (`Pipa.Puxando`) ou a criança que está caçando aquela pipa
(`Pipa.cacando`, posto pelo `Rival`) puxando a linha; `linhaMinCorte` = 0 (json e padrão): corta com qualquer metragem.
Prova no Play (`play/sonda_0812.txt`, save idêntico, ProjectSettings devolvidas, Unity fechado):
| Caso | Resultado |
|---|---|
| A: linha do jogador encostada na cauda da Igor 2 por 4 s, sem puxar | cauda 100 %, 0 cortes |
| B: mesma coisa puxando 3/s | `[Rabiola] linha de Você cortou a cauda do modelo de Rival (sobrou 46%)` |
| C: linha do jogador com 20 m cruzando a da Bela 2 (69 m) a 15 % da mão dela, puxando 3/s | contato o tempo todo, desgaste subindo nas duas; `[Corte] ... linhaP=20 forcado=0 origem=combate min=0`, `[PerdaLinha] trecho=8,8 perda=5,3` (60 %). A Bela é nível 2 e o jogador nível 1, por isso ela ganhou |
Testes 191 ok; compilação 0 erros. Sem build e sem commit.
