# O12I — Trocar as casas pesadas pelas casas da Vila (12/11/2026)

Status: **APLICADO em 13/11 (fora do Play), com o "aprovado" do Eduardo.** As 167 Praca_Casa1 saíram e entraram 278 casas da Vila. Cena: md5 `129d897ce1ebb4881cfe03891602814b`. Falta a prova no Play, que depende de o O12F gerar os setores.

## 1. Classificação dos modelos pesados (ajuste do Eduardo, 12/11: "as casas que nós fizemos que tem tijolo a vista tu mantém, mude somente aquelas casas mais complexas")

As fotos estão em `tools/agentes_2026-11-12/o12i/fotos_modelos/`. Os materiais foram lidos de dentro dos .glb.

| Modelo | Tri LOD0 | Cópias | Origem | Materiais | Classificação |
|---|---|---|---|---|---|
| `Cenario/CasasNovas/Praca_Casa1.glb` (+ `LOD_T30/lod_t30.asset` e `Praca_Casa1_LOD1.glb`) | 105 mil | 129 (equivalentes) | Baixado (cenarios/Casas, 16/10) | Concrete, **Fer_forgé** (ferro forjado, 62 mil tri), Glass, Roof, Tile, Wall; **sem tijolo** | **complexa → TROCAR** (`Praca_Casa1_COMPLEXA.png`) |
| `Cenario/CasasFavelaLN/CasaFavela_A.glb` | 130 mil | 26 | Feita do zero por nós (T13, 20/10) | **CF_Tijolo** + tijolo_cor/normal/rugosidade (1º andar em tijolo aparente) | **manter (tijolo)** — 130 mil tri (`CasaFavela_A_TIJOLO.png`) |
| `Cenario/CasasFavelaLN/CasaFavela_B.glb` | 89 mil | 69 | Feita por nós (T13) | **CF_Tijolo** (3º pavimento em tijolo) | **manter (tijolo)** — 89 mil tri |
| `Cenario/CasasFavelaLN/CasaFavela_D.glb` | 82 mil | 68 | Feita por nós (T13) | **CF_Tijolo** | **manter (tijolo)** — 82 mil tri |
| `Cenario/CasasFavelaLN/CasaFavela_C.glb` (fora da lista, 111 mil × 5) | 111 mil | 5 | Feita por nós (T13) | **CF_Tijolo** (puxadinho) | **manter (tijolo)** |
| `Cenario/CasasNovas/Praca_Casa2.glb` (mansão murada com piscina, fora da lista) | 305 mil | 4 | Baixado | 42 materiais, sem tijolo; a grama foi aprovada em 18/10 | **dúvida** — complexa, mas é uma mansão de lote de 37 × 30 m. Uma casa da Vila não ocupa esse lote (`Praca_Casa2_DUVIDA.png`) |

Resultado: dentro da lista da tarefa, **só a Praca_Casa1 é trocada**. As favelas A/B/D (e a C) ficam, porque são de tijolo à vista e foram feitas por nós. Juntas, elas somam cerca de 15 M de triângulos de perto, que continuam na cena.

**Dúvida para o Eduardo, com foto:** "casas da Vila que foram feitas primeiro, de onde acontecem as primeiras missões" pode querer dizer duas coisas:
- (a) os modelos `Cenario/CasasNovas/Vila_Casa1/2/3.glb` (0,8 a 1,5 mil tri; já usados em 534 + 459 casas das quadras). É o que o coordenador indicou e o que o script usa. Fotos: `Vila_Casa*_SUBSTITUTA.png`.
- (b) as casas originais do Bairro_Vila (G###, Cap. 1, `ReeloCity/Malhas/Vila_Casas.asset`). São peças feitas lote a lote, e não modelos que dê para repetir.

As (a) também têm tijolo aparente em cima e reboco colorido embaixo.

## 2. Dependências já conferidas (leitura do disco)
- **Escadas de agarrar/escalar** (`Resources/escadas_mao.json`, 201 escadas, e `escadas_novas.json`, 47 escadas): **nenhuma na Praça do Vento.** Por região: Parque 105, Vila 89 + 47, Arena 7. As casas da Praça não têm escada nem laje onde se anda. O script de levantamento ainda confere a distância de cada casa às escadas, para pegar também as casas das quadras.
- **Portas dos NPCs:** o `LugaresCidade.cs` só cria "porta" para objetos com `_porta` no nome. As casas novas foram juntadas por material, então a Praca_Casa1 não tem porta com nome. O levantamento conta isso casa a casa (`portas_nome`).
- **Código:** nenhum script do jogo cita `CasaNova_`, `Praca_Casa`, `CasasNovas` ou `CasaFavela` pelo nome (grep em Assets/*.cs). Missões e agenda não dependem dessas casas.
- **NavMesh:** depois da troca, refazer o NavMesh do bairro Praca. Há uma receita pronta em `tools/ue/rs/t07b_nav_Praca.cs`: copiar trocando a pasta de backup.
- **Build:** o pipeline das cenas de setor (`DadosSetoresCidade`) recalcula tudo na build. No Play do editor nada muda.

## 3. Scripts prontos (NÃO rodados)
- `tools/ue/rs/o12i_levantar.cs` — **só lê.** Para cada casa de `CasasNovas/*` que usa a Praca_Casa1, a CasaFavela ou a Vila_Casa, grava em `tools/agentes_2026-11-12/o12i/levantamento.json`:
  - posição, giro e escala;
  - largura × fundo × altura;
  - bairro e frente (voto: o eixo que aponta para a rua mais próxima);
  - linha da fachada e distância ao eixo da rua;
  - chão por 5 raios;
  - triângulos do LOD0 e colisores;
  - escadas a menos de 3 m;
  - objetos a até 2 m da pegada, por categoria (escada, rede elétrica, porta, laje/telhado, frente de pedra, interior, missão/gatilho, vegetação, outra casa).
- `tools/ue/rs/o12i_trocar.cs` (`@ARG@` = `listar` | `teste` | `todas`). Troca só a Praca_Casa1. Regras:
  - a casa nova fica dentro da pegada da antiga, com a mesma frente e a mesma linha de fachada;
  - 1 ou 2 casas da Vila lado a lado, centradas;
  - escala uniforme de 1,00 a 1,15;
  - chão por 9 raios por casa; recusa calçada/asfalto e desnível acima de 0,30 m;
  - OverlapBox contra o resto da cena;
  - não repete a mesma variante (modelo + cor) a menos de 12 m.
  - No `teste`, as antigas vão desligadas para `CasasNovas/O12I_antigas_teste`, e a reversão é imediata. No `todas`, elas saem da cena. Os .glb ficam.
  - Grava `plano_<modo>.json` com as recusas e o motivo de cada uma.
- `tools/ue/rs/o12i_quadro.cs` — no Play, mede triângulos, vértices, desenhos, batches e ms (main, render e GPU) em 120 quadros, no Editor.log.
- `tools/ue/rs/o12i_foto.cs` — fotos no Play sem câmera nova (`set px py pz ax ay az` / `foto NOME` / `fim`), salvas em `production/qa/evidence/o12i_*.png`.
- `tools/agentes_2026-11-12/o12i/com_trava.sh` — espera a trava, confere se o editor não está em Play, roda o script e solta a trava.

## 4. Por que parou aqui (12/11, 16:52)
- A trava do Unity ficou ocupada a tarde inteira: o12d de 14:55 a ~15:48, depois o12c. Às 16:52 o dono.txt dizia: "editor sem responder desde ~15:56".
- O Claude Code **matou meus processos de espera por falta de memória no PC**. Pela regra, não reiniciei sozinho.
- O levantamento **não rodou**: `levantar.log` está vazio, e eu nunca peguei a trava.
- A `o12a_colisores.md` ainda não existe, então não posso gravar a cena.

## 5. Próximos passos (na ordem)
1. Com o editor respondendo e a trava livre: `bash tools/agentes_2026-11-12/o12i/com_trava.sh o12i_levantar.cs 400 levantamento`. Depois, a tabela casa a casa entra neste relatório.
2. Rodar `o12i_trocar.cs` com `@ARG@=listar` (trocar o texto `@ARG@` numa cópia, como nos outros scripts) e conferir as recusas.
3. Depois que a O12A disser que terminou:
   - copiar a cena para `tools/agentes_2026-11-12/o12i_antes/`;
   - escolher de 6 a 10 Praca_Casa1 seguidas numa rua da Praça e gravar os nomes em `o12i/teste_nomes.txt`;
   - rodar `teste` e refazer o NavMesh da Praça.
4. No Play (com o save de teste e `sem_gravar.cs`), mesmo ponto antes e depois:
   - fotos da rua, de cima e na altura do jogador;
   - medição com o `o12i_quadro.cs`;
   - jogador andando;
   - nenhuma casa flutuando ou enterrada.
   Mostrar ao Eduardo.
5. Só com o "aprovado" dele: `todas`, NavMesh, e medir a cidade inteira antes e depois.

Arquivos alterados até agora: nenhum da cena ou do jogo. Só foram criados os scripts em `tools/ue/rs/o12i_*.cs`, a pasta `tools/agentes_2026-11-12/o12i/` e este relatório.

## 6. Retomada (12/11, 17:35–18:55)
- Respostas do Eduardo (pelo coordenador):
  - usar os modelos **Vila_Casa1/2/3.glb**, como o script já faz;
  - **a Praca_Casa2 (mansão) NÃO entra na troca**: ela vai ganhar uma versão low poly dela mesma em outra tarefa;
  - o `o12i_trocar.cs` só pega a Praca_Casa1.
- `o12a_colisores.md` existe, mas diz **"NÃO APLICADO"**. A O12A ainda não terminou, então a cena continua sem ser gravada por mim.
- Fiquei sondando a trava a cada 25 s, em blocos curtos e sem laço em segundo plano, das 17:35 às 18:55. Ela ficou o tempo todo com **o12f** ("pôr scripts do gerador e compilar", desde 17:24). Não peguei a trava, então o levantamento e o `listar` ainda não rodaram.


## 7. APLICADO (13/11, 10:43–10:50; trava passada pelo coordenador; editor em D3D11, sem Play)
Decisões: troca aprovada pelo Eduardo (modelos Vila_Casa1/2/3). A Praca_Casa2 já é low poly (O12G) e não foi mexida. As casas de tijolo à vista ficam.

**Cópia antes:**
- `tools/agentes_2026-11-12/o12i_antes/2026-11-13/ReeloCity.unity` (+ .meta), md5 `eb60ef01bdf12c608c64e845503833b0`, igual à cena que recebi;
- NavMesh antigo: `…/2026-11-13/nav/{Praca,PracaVento,Parque}.asset`.

**Passos e resultado:**
1. Levantamento (`o12i_levantar.cs`): 1.402 casas lidas, sendo **167 Praca_Casa1**:
   - Praca 57;
   - Quadras_T07 60 (56 na Praça do Vento, 4 no Parque);
   - Quadras 50 (24 na Praça do Vento, 26 no Parque Solto).

   Todas com escala 1, 13,1 × 16,7 × 7,7 m, **nenhuma escada de agarrar/escalar a menos de 3 m**. Arquivo: `o12i/levantamento.json`.
2. Listar: 167 trocadas, 0 recusadas.

   Duas correções no script antes de aplicar:
   - o chão `Pracas_novas` era lido como asfalto (8 casas recusadas);
   - os conjuntos repetiam o mesmo modelo lado a lado; agora só alternam 1+2, 3 e 2+1.
3. `todas` (`o12i_trocar_todas.cs`):
   - **278 casas novas** em `ReeloCityBairros/CasasNovas/Vila_O12I`, com o nome `CasaNova_VilaPraca_####_<variante>`;
   - conjuntos: 56 × Vila_Casa1+Vila_Casa2, 56 × Vila_Casa3, 55 × Vila_Casa2+Vila_Casa1;
   - 18 variantes de cor;
   - escala uniforme de 1,05 a 1,15;
   - mesma frente e mesma rotação da antiga, centradas na largura dela;
   - 100 recuadas da linha da fachada para não pisar em calçada nem bater em poste (a nova é mais rasa: 6–8 m contra 16,7 m);
   - 0 sobre calçada.

   As 167 antigas saíram da cena **inteiras**. Os .glb e o LOD_T30 continuam no projeto. A cena foi salva com `!u!115 = 0`.
4. Conferência (`o12i_conferir.cs`, 9 raios por casa + OverlapBox da pegada):
   - **0 flutuando**;
   - **0 enterradas** (> 0,30 m);
   - **0 sobreposições** com qualquer colisor que não seja chão;
   - 0 Praca_Casa1 sobrando em CasasNovas.
5. NavMesh refeito pela receita do editor (`NavMeshBairros.Assar("Praca,PracaVento,Parque")`, script `o12i_nav.cs`):
   - Parque: 1.766 fontes;
   - Praca: 2.593 fontes;
   - PracaVento: 6.085 fontes.
6. `compilar.py`: **errors 0**.

**Números (fora do Play, malhas LOD0 das casas trocadas):**

| | Antes | Depois |
|---|---|---|
| Casas | 167 Praca_Casa1 | 278 Vila_Casa1/2/3 |
| Triângulos LOD0 | **13.169.860** | **236.942** (−98,2 %, −12,93 M) |
| Triângulos por casa | 78,8 mil (média, com o T30 sem perda) | 0,78–0,95 mil |

- Os níveis de longe das antigas (`lod_t30.asset` e `Praca_Casa1_LOD1`) também saíram da cena.
- Arquivo da cena: 148,7 → 151,0 MB (mais objetos: 278 contra 167).
- Triângulos, tempo de quadro e memória no Play: **a medir** quando o O12F gerar os setores. Não entrei no Play, por ordem do coordenador.

**Fotos (câmera temporária fora do Play, nada gravado; a cena continuou "não suja"):** `production/qa/evidence/`
- `o12i_depois_rua.png`, `o12i_depois_alto.png`, `o12i_depois_jogador.png`;
- `o12i_antes_rua.png`, `o12i_antes_alto.png`, `o12i_antes_jogador.png`.

Ponto das fotos: em volta da antiga `CasaNova_Praca_0527` (937, 16), Praça do Vento. No "antes", as Praca_Casa1 foram recolocadas temporariamente nas poses originais, com a cor padrão do .glb. As cores das variantes não entram na foto.

**Dependências:**
- nenhuma escada nem laje andável nessas casas;
- nenhum script cita as casas pelo nome;
- as portas dos NPCs (`LugaresCidade`) são achadas na carga pelos nomes `_porta`. As casas da Vila trazem portas (levantamento: 118/88/21 casas Vila_Casa1/2/3 com porta perto), então a agenda ganha portas novas na Praça. A conferir no Play.

**Arquivos alterados:**
- `Assets/PipaVerse/Cenas/ReeloCity.unity`;
- `Assets/PipaVerse/Resources/NavMeshBairros/{Praca,PracaVento,Parque}.asset`.

Scripts: `tools/ue/rs/o12i_*.cs`.

**Falta:**
- prova no Play depois dos setores do O12F: jogador andando, NPCs entrando nas portas, triângulos e ms no mesmo ponto (`o12i_quadro.cs`, `o12i_foto.cs`);
- mostrar ao Eduardo.
