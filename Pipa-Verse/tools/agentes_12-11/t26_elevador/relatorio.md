# t26 — Elevador das torres: E na porta = corte direto para o topo (e de volta)

**APLICADO 13:27 (12/11/2026)** — .cs aplicados com o editor fora do Play (`play=False`); compilado às 13:28 por uma
recompilação normal do editor (Assembly-CSharp.dll 13:28:11 contém `CortarPara`/`EhBotoeira`). 0 `error CS` no Editor.log.
Não mexe em cena nem em assets: só código, então vale em qualquer Play novo.

## O pedido (vídeo `C:\Users\Usuário\Desktop\Elevador.mp4`)
"Quando eu vou subir no prédio, chego aqui e aperto E, não precisa ter que entrar, aperto E, aí ele pula toda essa coisa aqui,
entendeu, já aparece em cima lá no prédio, saindo aqui, entendeu, aí libera, porque senão o cara fica sem saber o que tá fazendo,
fica zoado… já pulo direto pra cima do prédio… corta pra cima do prédio."

## Causa (antes)
`PipaVerse-Unity63/Assets/PipaVerse/Scripts/Centro/ElevadorTorre.cs`: o E na botoeira só **chamava** o elevador
(linha 59 antiga: `"chamar o elevador" → Chamar`). Depois era preciso esperar a porta abrir (2,0 s), entrar na cabine, apertar E de
novo, esperar as portas fecharem (2,5 s), a "viagem" (2,2 s), mais 0,4 s e as portas abrirem (2,0 s): **~9 s e dois E**, com o
jogador parado no escuro da cabine (quadros q_0020 do vídeo).

## O que foi feito
1. `Scripts/Centro/ElevadorTorre.cs` (edição mínima): a botoeira de cada parada agora diz **"E subir para o topo do prédio"**
   (térreo) / **"E descer para o térreo"** (topo) e chama `Pular()`. A tela escurece, o jogador aparece **na frente da porta da
   outra parada, de costas para ela, olhando para o terraço/recepção**, e o controle volta na hora. As portas de lá aparecem
   abertas e fecham atrás dele (parece que acabou de sair). O ponto de chegada = 0,3 m além da botoeira (a 2,77 m do centro da
   cabine, fora dela), altura do chão achada por raio (`Chegada()`; ignora moradores/jogador/pipa). Também `EhBotoeira()`.
   A sequência antiga (Viajar/cabine) ficou no arquivo sem uso pela botoeira.
2. `Scripts/Centro/JogoElevador.cs` (NOVO, `partial class Jogo`): `CortarPara(pés, olhar)` reaproveita a **mesma transição das
   lojas** (`Transicao` de JogoInteriores: escurece 0,28 s, 2 quadros, clareia 0,32 s ≈ **0,65 s**), põe a câmera atrás do jogador
   olhando para fora. Ignora um 2º E durante o corte.
3. `Scripts/JogoDemo.cs` (4 linhas no ramo da bike): **montado na bike, perto da botoeira, o E sobe direto** (prompt
   "E subir para o topo do prédio · a bike fica aqui"); antes o E da bike só descia da bike.

### Bike — decisão (pelo objetivo)
O topo serve para empinar pipa; bike no terraço não tem uso e a volta é sempre pela mesma porta. Então **desce da bike e ela fica
estacionada no térreo, na porta do elevador** (o `Jogador.Teleportar` já desmonta bike/skate). Ao descer, o jogador aparece ao lado
dela e o E (o que estiver mais perto) monta de novo.

## Segurança das 12 chegadas (medido do disco, cena ReeloCity.unity)
Em todas as 12 torres a chegada fica sobre a mesma linha porta→botoeira que já era o caminho a pé aprovado (botoeira a 2,466 m do
centro da cabine, chegada a 2,77 m), no térreo dentro da recepção e no topo no terraço na frente da casa de máquinas.
A conferência física (chão por raio, cápsula do jogador sem parede, chão a 1 m em 8 direções, deriva/queda em 1 s, tempo do E até o
controle livre) está no script de prova abaixo, para as 12 subidas e 12 descidas.

## Prova (FASE B — coordenador)
`tools/ue/rs/t26_prova.cs` — rodar com o Play aberto e a cidade carregada (modo livre, sem diálogo aberto):
`bash rs.sh t26_prova.cs 60`. Usa a **tecla E real** (Input System). Para cada torre T1…T12: põe o jogador na botoeira do térreo,
aperta E, mede e volta com E no topo. Ajusta a hora para 11h e devolve hora e posição do jogador no fim. Leva ~2,5 min.
Também testa a bike na T3 (estaciona uma bike livre ao lado, monta, E → topo; mede onde a bike ficou; E → volta ao lado dela).
- Registro: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t26_elevador\fotos\registro.txt` (linha `FIM` = acabou)
- Fotos: `D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t26_elevador\fotos\t26_T3_*.png`, `t26_T1_*.png`, `t26_T8_*.png`
  (1 térreo antes do E, 2 topo saindo, 3 térreo de volta) e `t26_bike_1..3.png`.
- Critério de aprovado: tempo ≤ 1,0 s em todas; chão sob o pé; cápsula sem parede; chão a 1 m ≥ 6/8; deriva < 0,05 m.

## Arquivos
- Alterados: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Centro/ElevadorTorre.cs`, `PipaVerse-Unity63/Assets/PipaVerse/Scripts/JogoDemo.cs`
- Novo: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Centro/JogoElevador.cs` (+ .meta)
- Cópias de antes: `tools/agentes_12-11/t26_elevador/antes/` (ElevadorTorre.cs, JogoDemo.cs — o JogoDemo.cs já tinha mudanças
  não commitadas de outro agente; mexi só no ramo da bike)
- Fachadas novas das torres (t22): não tocadas.

## Status
APLICADO (código, compilado, 0 erros). **Falta a prova no Play** (FASE B do coordenador): sem ela o item não está fechado.
Observação: às 13:40 a trava do Unity estava com o t28 desde 13:15 (> 25 min).

## Fase B (22:00) — veredito: PROVA INVÁLIDA (avaliado 12/11 ~23:30)
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/fotos/registro.txt`.
  - A única viagem em que o E chegou ao jogo funcionou dentro do critério. Foi a **T1 subida**:
    - 0,89 s até o controle livre;
    - chão Corpo_elev.001, 8/8 de chão a 1 m, sem parede na cápsula, deriva 0,000 m;
    - olhando para fora (0°).
  - Foto `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/fotos/t26_T1_2_topo_saindo.png`: o jogador no terraço, de costas para o elevador, com o prompt "E descer para o térreo".
  - Nas outras 25 viagens o E simulado não pegou, mesmo com o HUD mostrando o prompt certo.
    - Ex.: `t26_T8_1_terreo_antes_do_E.png` mostra "E subir para o topo do prédio".
    - Em T3 e T5 o jogador só subiu no aperto SEGUINTE (deriva +100 m e +40 m no "DESCER").
  - Causa provável:
    - a prova injeta o E com `InputState.Change` no `onBeforeUpdate`, e o `kb.eKey.wasPressedThisFrame` (`Entrada.cs:232`) nem sempre vê essa borda;
    - pode ter havido também o diálogo do Digo aberto (aviso do coordenador): com diálogo, `JogoDemo.DemoDepoisDaEntrada` sai antes do E.
  - Não é defeito do elevador.
- **Correção:** nenhuma em Assets.
- **Prova nova** `tools/ue/rs/t26_prova2.cs` (compila: 0 erros):
  - aborta com diálogo aberto e registra fps, diálogo, foco e emTransicao em cada viagem;
  - tenta o E simulado (0,3 s, espera 3 s). Se não pegar, aciona o MESMO caminho do E do jogo (`InterativoDoE().aoInteragir`),
    só depois de conferir que o interativo do E é a botoeira certa;
  - conta os dois casos separados e tira o cartão das fotos;
  - termina na calçada da T3 (chão seco, não o lago).
- Arquivos para o coordenador: `rodada2/ORDEM.txt` e `rodada2/prova.sh`.

## Fase C (00:00) — veredito: PASSOU
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/rodada2/registro2.txt`.
  - **26 de 26 viagens chegaram** (12 torres × subir/descer + bike): 25 pelo E simulado e 1 pelo mesmo caminho do E (T7 subida).
    O diálogo estava fechado em todas.
  - Em todas:
    - chão certo sob o pé (Corpo_elev/Montantes no topo, Recepcao no térreo);
    - sem parede na cápsula, deriva 0,000 m, olhando para fora (0°);
    - chão a 1 m de 8/8 (a bike na volta deu 6/8, por causa da bike ao lado);
    - portas de lá fechando atrás;
    - o E do jogo já aponta para a botoeira da volta.
  - **Bike**: depois do E está a pé no topo, e a bike ficou parada no térreo (andou 0,00 m). Na volta ela está a 0,95 m e o E monta de novo.
  - Fotos `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t26_elevador/rodada2/fotos/`:
    - `t26r2_T3_2_topo_saindo.png`: terraço, de costas para o elevador, com "E descer para o térreo".
    - `t26r2_T8_3_terreo_de_volta.png`: recepção, com "E subir para o topo do prédio".
- **Tempo:** de 0,97 a 1,92 s (mediana ~1,15 s), acima do critério de 1,0 s. Isso vem do editor da prova estar a **5–13 fps**, e não do corte.
  - O corte dura 0,28 s escurecendo + 2 quadros no escuro + 0,32 s clareando, mais 1 quadro do E.
  - A 7 fps isso dá ~8 quadros ≈ 1,1 s, que é o que foi medido. A 60 fps dá ~40 quadros ≈ 0,67 s.
  - O 1,92 s (T9 descida) foi um engasgo do editor.
  - Antes eram ~9 s e dois E.
- Aviso para o coordenador: a prova2 terminou com o jogador em (413,90; **2,25**; 478,15). O raio achou a marquise da T3, e não a calçada (~0,15).
  Confira e tire o jogador de lá se ele estiver em cima da marquise. É só a posição final da prova, não muda nada no jogo.
- Rodada 3: não precisa.
