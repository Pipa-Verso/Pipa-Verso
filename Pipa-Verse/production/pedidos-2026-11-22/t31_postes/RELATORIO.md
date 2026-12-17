# T31: postes invisíveis (sombra e colisão, sem o poste) — RELATÓRIO PARCIAL (23/11, 10:05)

**Situação: NÃO está arrumado.** A causa ainda não foi achada e não mudei nenhum arquivo do jogo.
O teste que falta precisa do Unity, que está parado desde 05:55:
- o T25 segura a `tools/.trava_unity` e não mexe nela desde 05:59;
- o editor caiu às 07:37 (crash em `%TEMP%/Unity/Editor/Crashes`);
- reabri o editor às 09:40, mas não peguei a trava;
- a fila está T25, T29, T26, T23, T31. Estou no fim.

## O que já foi visto

### 1. Lugar do vídeo: Arena
O terreiro de terra tem faixa de pedestre ao lado, o mural colorido com pérgola e a estátua do Digo, que fica em (400; −33).
As fotos da build no lado norte da Arena (x 290–450, z 140–180) são o mesmo cenário do vídeo:
`production/qa/evidence/pedidos_2026-11-22/t31_postes/build_antes_norte/`.

### 2. Play por setores no editor (Baixa): nenhum poste sem visual na Arena
Fiz o censo com `t31_censo.cs`: todo colisor com forma de poste, em 6 pontos de 100 m de raio na Arena.
- Total: 679 colisores. Todos os postes têm renderizador ligado, com malha, material e camada visível.
- Os 205 "só colisor" são troncos da `FlorestaColisores`, que é desenhada por instância. Não são postes.
- Medidas em `tools/pedidos_2026-11-22/t31_postes/censo_arena.txt`.

### 3. Mesmo Play na Alta (GPU Resident Drawer ligado)
Os postes da Arena aparecem nas fotos, de perto e a 30–60 m:
`production/qa/evidence/pedidos_2026-11-22/t31_postes/p40_*`, `p41_*`.

### 4. Build b16 (Alta, cidade inteira)
Rodei a build com `-conferir` e save de teste. O save do Eduardo foi devolvido; `cmp` e md5 dão 5e2f9d40….
- Fotografei 22 postes do sul, 11 postes da rede (Poste_RE) da avenida sul e 20 postes do norte da Arena. Todos aparecem.
- A exceção é o `Poste_05` (371; −103), que está DESLIGADO na cena desde 08/10. Foi desligado pela malha viária, por estar no asfalto (`tools/malha/unity/sobre_asfalto.txt`), e por isso não tem sombra nem colisor.
- Fotos em `.../t31_postes/build_antes_v2/`, `build_antes_re/`, `build_antes_p05/` e `build_antes_norte/`.

### 5. Achado à parte (não é a causa do vídeo, mas pesa na build)
- A build b10–b16 usa a `ReeloCity.unity` inteira. É idêntica à original: conferi com `cmp`.
- O log não tem a linha `[Setores]`, porque a cena não tem `SetorCidade`. Por isso o streaming por setores não roda na build.
- Mesmo assim, ela registra 1.556 cenas de setor velhas, de 10/11 (`PipaVerse-Web/Assets/WebGerado/Setores/Cenas`), que nunca são carregadas.

### 6. Hipóteses descartadas, conferidas no disco
- **Material e malha:** nenhum renderizador de poste está só com sombra (`ShadowsOnly`), desligado, sem material ou sem malha. Conferi os 7.383 das cenas Perto e os 461 da cena fonte.
- **Camada e câmera:** todos os postes estão na camada 0, e câmera e sol têm máscara "Everything".
- **Oclusão:** não há oclusão assada. A oclusão de GPU está desligada (`Horizonte.OCLUSAO_GPU`).
- **Sombra do anel médio:** é sempre desligada (27.154 de 27.154).
- **Colisor "_colisor" de objeto desligado:** corrigido em 15/11 (O12L).

## O que falta (pronto para rodar quando a trava vier)
- **`tools/pedidos_2026-11-22/t31_postes/t31_ab.cs`:** prova por pixel se cada poste é desenhado (foto A, poste com `forceRenderingOff`, foto B) e se a sombra muda. Também conta o colisor no lugar. Roda na Alta com a lista `lista_arena.txt`: 195 postes, cerca de 15 min.
  - Dá a contagem "visível × com colisor".
  - Responde se o `forceRenderingOff` do `SetorCidade` deixa a sombra acesa. É a hipótese que sobra para "sombra sem poste" no Play por setores.
- **`t31_fotos.cs`, `t31_qualidade.cs` e `rodada.sh`:** Play por setores com save de teste, qualidade escolhida e fotos de perto/longe, com e sem GPU Resident Drawer (`grdoff`).
- **Lista de todos os postes da cidade com posição:** `tools/pedidos_2026-11-22/t31_postes/postes_setores.json`, com 1.239 raízes de poste nas cenas Perto.

Não fiz commit nem build. Não mexi no ProjectSettings.

## 23/11 — RODADA_FINAL: t31_ab NÃO rodado (PENDENTE)
- Motivos: o PC reiniciou às ~12:32 (tela azul 0x1A); às 12:47 a RAM livre ficou abaixo de 8 GB; desde 12:49 existe `tools/.PARAR_MEMORIA`.
- A contagem "postes visíveis × com colisor" nos 195 postes da Arena (`t31_ab.cs` na Alta, `lista_arena.txt`) continua **PENDENTE**.
- Comando pronto para a próxima vaga, a partir de `tools/`: `bash pedidos_2026-11-22/t31_postes/rodada.sh ab 100 "" "pedidos_2026-11-22/t31_postes/t31_qualidade.cs;2" "pedidos_2026-11-22/t31_postes/t31_ab.cs;ab;lista_arena.txt"`.

## 23/11 13:11–13:34 — RODADA_FINAL: t31_ab na Alta MEDIDO (Play por setores, save de teste, sem correção)
Qualidade: 2 (manual), GPU Resident Drawer = InstancedDrawing, telaMin 0,4, sombra 70 m, 2 cascatas, lodBias 2.

| | Postes |
|---|---|
| Na lista da Arena | 195 |
| **Visíveis** (pixels mudam quando o poste é desligado) | **193** |
| Visíveis **com** colisor no lugar | **193** |
| Visíveis **sem** colisor | 0 |
| Com sombra ou colisor e **sem malha desenhada** | **0** |
| Sem objeto na cena | 2: `Poste_05` (371; −103) e `Poste_15` (540; 47,7) |

- O `Poste_05` e o `Poste_15` não têm renderizador, colisor nem sombra. Os dois estão em `tools/malha/unity/sobre_asfalto.txt`, ou seja, foram desligados pela malha viária (08/10) por estarem no asfalto. Não há poste invisível com sombra ou com colisor.
- Menor poste visível: `Poste_RE_0255`, com 10.613 px, e `Poste_RE_0219`, com 13.177 px.
- O "sombra sem poste" do vídeo **não se reproduziu** no Play por setores na Alta.
- Medidas: `tools/pedidos_2026-11-22/t31_postes/ab_ab.tsv` (uma linha por poste) e `rodada_ab.log`. O t31_ab não grava fotos; ele compara pixels entre dois quadros.
- O save foi devolvido pelo script (`cmp` ok, md5 5e2f9d40…).

## 23/11 ~15:00 — T31b (60 min): vídeo revisto quadro a quadro; causa AINDA NÃO achada
- **Vídeo** (`production/qa/evidence/pedidos_2026-11-22/t31_postes/video_*.png`, 2× ampliado): é UM objeto só, sempre a mesma
  sombra (0–31 s). Ele anda de skate numa praça larga de terra rosada com tufos de grama, ao lado de uma rua com faixa de pedestre
  (canto inferior esquerdo); à frente uma faixa larga de grama, uma rua com carros e o muro de mosaico colorido da Arena com o anel
  da pérgola e a estátua do Digo atrás; à esquerda, ao fundo, um muro marrom comprido com postes de madeira.
  A sombra é de uma haste fina com uma CABEÇA RETANGULAR na ponta (~3–4 m de altura pela sombra do jogador): parece placa de
  rua/trânsito ou luminária de praça baixa — NÃO o poste alto de concreto da Arena que o agente anterior mediu.
  Em 13 s ele bate e para no lugar da haste ("Ele bate"); 20–22 s a câmera tremida; 26–31 s volta e mostra a sombra de novo.
- **Build b16 (Alta manual) rodada** com `tools/pedidos_2026-11-22/t31_postes/roteiro_build_volta.txt` (12 pontos a 170 m em volta
  da Arena): FALHOU como prova — o `save_build/jogador.json` é o save REAL do Eduardo (md5 5e2f9d40…), que entra na fala do Marreco
  ("Cheguei primeiro! O mandado é meu!") e a câmera fica presa na pipa: as 12 fotos são iguais
  (`.../t31_postes/build_volta/`). Save devolvido (cmp ok, md5 5e2f9d40…), PipaVerse.exe fechado. Para a próxima rodada é preciso o
  save de teste das rodadas antigas (Réelo Coin 2020), que não está em `save_build/`.
- **Pistas de causa ainda não provadas** (disco, cópia PipaVerse-Web): (1) a cena da build não tem nenhum `m_CastShadows: 3`; (2) o
  `InstaladorObjetosRua` põe Rigidbody/ObjetoDeRua em 579 objetos (PosteLuz 274, PlacaRua 28…); ao bater, `ObjetoDeRua.VisualMovel`
  desliga o renderizador estático e cria a cópia `_movel` com `FraturaProcedural.MalhaOriginal` — se a malha original vier nula/ilegível
  na build, nada é desenhado e o colisor fica; falta provar se isso deixa sombra. NENHUMA correção preparada (não há causa provada).

## 23/11 ~15:10 — T31b: ACHADO E REPRODUZIDO NA BUILD — são os SEMÁFOROS (correção preparada, não aplicada)
- **Objeto:** semáforo (Resources/Trafego/Semaforo, posto em Play pelo `Semaforos.cs`; 201 na cidade). O do vídeo:
  cruzamento 41, em **x 551,9 ; z 142,5**, na praça de terra a NE da Arena, ao lado da faixa. A sombra do vídeo (haste ~3 m com
  cabeça retangular, `video_sombra_zoom_*.png`) é a do semáforo. O agente anterior só procurou "Poste*" da cena; o semáforo nasce em Play.
- **Build b16, Alta manual:** `roteiro_build_t31b_perto.txt` com save de teste (`save_teste/`, de item6_save_teste) — fotos em
  `production/qa/evidence/pedidos_2026-11-22/t31_postes/build_t31b_perto/`: mesmo ângulo do vídeo, de perto pelos 4 lados e
  a 30 m: só a sombra, nenhum poste; o poste de rede ao lado aparece. Save do Eduardo devolvido (cmp do .json e do .bak OK,
  md5 5e2f9d40…), exe fechado, sem .PARAR_MEMORIA, ≥12 GB livres nas 3 rodadas. (A 1ª rodada desta tarefa usou por engano
  `save_build/`, que é o save REAL do Eduardo — só lido, devolvido idêntico.)
- **Causa:** na cópia PipaVerse-Web, o passo "Web/2c Texturas dos glb" (WebOtimizar.GlbCompr, 28/10) trocou os 5 materiais
  do Semaforo.prefab por cópias em `WebGerado/MatGlb` com o shader **Built-In** do glTFast (guid 99fa998b…). O URP não desenha a
  cor desse shader, só o passo de sombra -> sombra sem poste; a cápsula de colisão do prefab continua. As outras 64 cópias usam
  o Shader Graph URP e aparecem. Detalhes e prova: `tools/pedidos_2026-11-22/t31_postes/correcao/PROVA.txt`.
- **Correção preparada:** `tools/pedidos_2026-11-22/t31_postes/correcao/aplicar.py` (--conferir / aplicar com cópia datada /
  --desfazer), testada numa cópia (`teste_em_copia.txt`: 5/5 -> 0/5 -> devolvido idêntico). Ferramenta para não voltar:
  `WebOtimizar_GlbCompr_patch.txt`. Falta: aplicar na vaga, reimportar, build (só com ordem) e repetir o roteiro.
