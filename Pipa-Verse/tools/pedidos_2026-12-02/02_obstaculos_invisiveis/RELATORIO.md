# Item 02 — Obstáculos invisíveis (lote 02/12/2026) — RELATÓRIO

**Pedido do Eduardo (verbatim):** "olha do nada ela fica flutuando e tem algo q trava ela tem isso em varios lugares do mapa como ja mandei antes"
**Aprovado:** achar os colisores sem desenho no mapa inteiro (cena ReeloCity e setores gerados que o jogo carrega), APAGAR e deixar
conferência que reprova se voltar.

## 1. O que se vê no vídeo
Vídeo `videos/obstaculos_invisiveis/` (Desktop "Obstaculos invisiveis.mp4", 02/12 15:25, jogo compilado = build b20 de 01/12 14:55,
a última que existe). Folhas próprias: `f_a.jpg` (5–12,5 s), `f_b.jpg` (13–20,5 s), `f_c.jpg` (21–28,5 s).
- De skate pela avenida do Centro rumo à Arena (estádio ao fundo). Por volta de 13–15 s ela fica **no ar, ~1,5–2 m acima da calçada**,
  na esquina com a árvore grande e as palmeiras (câmera embaixo olhando para cima).
- De ~18 s a ~28 s fica **presa no mesmo ponto** da calçada, ao lado do prédio baixo com árvore e palmeira, sem nada visível na frente.
- No fim (30 s) o HUD mostra **"Rua do Bambu"**. Pela rede de tráfego (`Resources/Trafego/rede_trafego.json` + `nomes_ruas.json`) a Rua
  do Bambu vai de x 216 a 525, z ≈ 213: o trecho é a ponta do Centro dessa rua.

## 2. Causa
Dois fatos juntos:
1. **A fonte tinha 351 colisores LIGADOS dentro de 310 objetos DESLIGADOS** (sem desenho): árvores e postes antigos tirados da rua
   pela malha viária R1 (lista `tools/malha/unity/sobre_asfalto.txt`), as 10 ruas velhas `Rua_*` (malha `Ruas_ligacao`), as peças
   `ANTIGA_*` da G131, prédios do Centro desligados, cercas do Parque etc. No editor eles não colidem (objeto desligado).
2. **Na build, o gerador da cópia** (`WebSetoresCenas.Separar`, sem a linha o12l até 02/12 — ver `pedidos_2026-12-01/10_colisao_fantasma`)
   transforma esse colisor em objeto `_colisor` **ligado** no núcleo. No núcleo da b20 havia **135** assim: 106 com a origem desligada
   e 29 cuja origem já tinha sido apagada da fonte (postes `Poste_Rua_*`/`Poste_rua_*` e `Calcada_saida_*`).
   No trecho do vídeo (ponta do Centro da Rua do Bambu) ficavam: a rua velha `Rua_Centro_Praca` (x 526–535, z 223–237, acima do piso
   novo), as árvores `Arvore_Rua_Centro_Praca_044/045` (x 532,8, z 223,8/236,2) e o poste `Poste_Rua_Centro_Praca_015` (516,8; 235,1).
   A ligação de cada parada a um objeto é provável, não medida (sem Play e sem medição por script, pelas regras).
O item 10 de 01/12 já corrigiu o gerador da build (a próxima build não cria mais esses `_colisor`); faltava apagar a origem e o que já
estava gerado — é o que este item fez.

## 3. Onde procurei (leitura do YAML do disco, sem medir geometria)
- Fonte `Cenas/ReeloCity.unity`: 22.017 colisores. Censo `censo.py` em 3 classes: A = colisor ligado em objeto desligado (503);
  B = renderer do próprio objeto desligado com colisor ligado (0); C = colisor ligado sem renderer nele nem nos filhos (2.829).
- As 2.829 da classe C (`censo_c.py`) são TODAS colisor ao lado do desenho, não invisíveis: grupos `Colisores` das casas/frentes de pedra
  (pai desenha), e as escadas `EscadasLaje/EscadasFerro/EscadasMao`, cujo renderer foi desligado em 03/10 pelo `tools/ue/rs/integrar_mapa.cs`
  porque o desenho delas vem do mapa do Blender (CenarioBlender). Não toquei.
- Núcleo do editor `Gerado/Cidade/ReeloCity.unity` (11:42): 0 `_colisor` de origem desligada.
- Núcleo da build `PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity` (b20): 135 (acima).
- Setores do editor `Gerado/Cidade/Setores/Perto_*.unity` (862 cenas; Medio_* não têm colisor): 464 colisores em objeto desligado
  (cópias dos mesmos objetos da fonte, feitas pela regeração das 11:42) + 917 classe C (frentes de pedra, mesmo padrão da fonte).
- Scripts que ligam objeto desligado em tempo de jogo (para não apagar o que o jogo usa): `JogoInteriores`/`PecasDaSala` (Interiores),
  `JogoCapitulo2Resenha` (Cap2_*), `InterioresPredios` (só mexe no que estava ligado), `JogoEquipamento`/`DadosSetoresCidade`
  (`Casa_G131_*` exato — `ANTIGA_*` não casa), `ColisorSoComVisual`. Nenhum script cita Rua_*, ANTIGA_*, Casa_C4, Objeto_65/67/75, Cerca_*.

## 4. O que foi feito
1. **Fonte ReeloCity (Unity, sem Play, trava do editor + `travas/ReeloCity.unity`, 17:00–17:01):** aplicador
   `tools/ue/rs/i02_apagar_invisiveis.cs` (acha cada objeto pelo fileID+nome; recusa se estiver ligado, tiver script, tiver desenho ligado
   ou não tiver colisor). Simular: `lista=310 achados=310 recusas=0 -> 310 objetos (351 colisores)`. Aplicar:
   **"APLICADO: 310 objetos apagados, cena salva=True"** (`dados/i02_simular.txt`, `dados/i02_aplicar.txt`).
   Prova do arquivo (blocos YAML antes × depois): 1.791 blocos apagados, **0 novos**, 8 blocos alterados = só as linhas `m_Children` dos
   pais. 0 `error CS` no Editor.log; `git status ProjectSettings` limpo. Modo voltou a `simular`.
   Lista exata: `apagar_lista.tsv`. Ficaram de fora, com motivo, em `fica_lista.tsv`: Interiores/* (o jogo liga a sala), Cap2_Resenha_Lanche
   (missão liga), peças desligadas das Torre_T* (lei "torres ficam como estão").
2. **Núcleo da cópia de build (PipaVerse-Web, edição de texto, cópia antes em `antes/PipaVerse-Web_ReeloCity.unity`, trava
   `travas/Web_ReeloCity.unity`):** `web_apagar_colisores.py aplicar` → **135 `_colisor` apagados** (540 blocos = GO + Transform + colisor
   + ColisorSetor) e 135 linhas `m_Children`. Conferido: 0 referência restante aos blocos apagados. Fica só `Marquise_elev.001_colisor` (11,
   prefab das torres). Lista: `web_apagados.tsv`. Obs.: a b20 já compilada não muda; a próxima build refaz o núcleo a partir da fonte limpa
   (`WebOtimizar.Windows`), agora sem eles.
3. **Setores do editor (`Gerado/Cidade/Setores/Perto_*`): NÃO editei à mão.** Os 409 que restam são cópias desligadas (inertes) dos mesmos
   objetos apagados da fonte e somem na regeração. Pelo COMBINADO (seção "Item 13": "Derivados (Gerado/Cidade/Setores, 16 min) ficam para o
   coordenador regerar UMA vez no fim, depois de todos os itens de cena"), a regeração é única e do coordenador — os itens 03/04/11/13/15/16/17
   ainda mexem na mesma cena. Depois dela, rodar `python conferir_invisiveis.py` (sem flags) tem que dar OK também nos setores.

## 5. Conferência contra regressão
`tools/pedidos_2026-12-02/02_obstaculos_invisiveis/conferir_invisiveis.py` (lê só o disco; código 1 = REPROVADO):
- fonte: colisor ligado em objeto desligado, fora das exceções (Interiores/Interior_, Cap2_, Torre_T) = 0;
- núcleo do editor e núcleo da build: `_colisor` ligado sem origem LIGADA na fonte (desligada ou já apagada; exceção Marquise_elev) = 0
  (`fantasma_nucleo.py` — pega também o caso "origem apagada", que o `fantasmas_build.py` antigo não acusava);
- setores Perto_* do editor: colisor em objeto desligado = 0. Flags: `--sem-web`, `--sem-setores`.

| | antes (`conferencia_antes.txt`) | depois (`conferencia_depois.txt`) |
|---|---|---|
| fonte ReeloCity | **351** | **0** |
| núcleo do editor | 0 | 0 |
| núcleo da build (b20) | **106** (+29 sem origem, `conferencia_meio.txt` já com o detector novo) | **0** |
| setores Perto_* do editor | 464 | 409 (somem na regeração única do coordenador) |

Sugestão ao coordenador: chamar `conferir_invisiveis.py` no fim do `build20.sh`/próximos, junto do `conferir_colisor_fantasma.sh` do item 10.

## 6. Arquivos (lista exata para o commit)
Alterados:
- `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (310 objetos a menos)
- `D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity` (fora do repositório; 135 `_colisor` a menos)
- `tools/pedidos_2026-12-02/COMBINADO.md` (seção "Item 02")
Criados:
- `tools/ue/rs/i02_apagar_invisiveis.cs`, `tools/ue/rs/i02_modo.txt` (= simular)
- Em `tools/pedidos_2026-12-02/02_obstaculos_invisiveis/`: `RELATORIO.md`, `conferir_invisiveis.py`, `fantasma_nucleo.py`, `censo.py`,
  `censo_c.py`, `censo_setores.py`, `raizes.py`, `web_apagar_colisores.py`, `folha.py`, `apagar_lista.tsv`, `fica_lista.tsv`,
  `web_apagados.tsv`, `conferencia_antes.txt`, `conferencia_meio.txt`, `conferencia_depois.txt`, `f_a.jpg`, `f_b.jpg`, `f_c.jpg`,
  `dados/*.tsv`, `dados/i02_simular.txt`, `dados/i02_aplicar.txt`
- NÃO commitar: `antes/` (cópias de 150 MB e 12 MB) e `dados/*.pkl` (índices).
Apagados: nenhum arquivo (só objetos dentro das cenas). Malhas dos objetos apagados ficam: são sub-assets de arquivos compartilhados
(`Ruas_ligacao.asset` também é usado por 39 árvores; `Quadra_*.asset`, `Vila_Casas.asset`).

## 7. O que ficou (com motivo)
- Setores do editor: regeração única do coordenador (COMBINADO, item 13), depois `conferir_invisiveis.py`.
- Build: proibida aos agentes; a b20 que o Eduardo joga ainda tem os colisores até a próxima build autorizada (fonte e gerador já limpos).
- Interiores, Cap2_ e peças das torres desligadas: o jogo/missão liga ou lei das torres — não são obstáculo no jogo (objeto desligado não
  colide e o gerador da build corrigido pelo item 10 não os separa mais).
- Sem Play e sem print (regras). Retomada após a queda de internet: a aplicação JÁ estava gravada (cena salva 17:01; conferência da fonte = 0),
  por isso não rodei o aplicador de novo.

**Status: APLICADO** (fonte e núcleo da build limpos; setores aguardam a regeração única do coordenador).

## Resumo para o coordenador (≤ 12 linhas)
1. Causa: 351 colisores ligados dentro de 310 objetos DESLIGADOS na fonte (árvores/postes tirados da rua pela R1, 10 ruas velhas `Rua_*`,
   `ANTIGA_*` da G131, prédios do Centro e cercas desligados); o gerador antigo da build os virava `_colisor` ligado (135 no núcleo da b20).
2. Trecho do vídeo = ponta do Centro da Rua do Bambu: Rua_Centro_Praca velha, Arvore_Rua_Centro_Praca_044/045, Poste_Rua_Centro_Praca_015.
3. Fonte ReeloCity: 310 objetos/351 colisores APAGADOS pelo `tools/ue/rs/i02_apagar_invisiveis.cs` (17:01, trava, sem Play); 0 blocos novos, 0 error CS.
4. Núcleo PipaVerse-Web: 135 `_colisor` apagados (texto, cópia em antes/); a próxima build regenera já limpo.
5. Ficam (fica_lista.tsv): Interiores, Cap2_, peças das Torre_T (lei).
6. Conferência `02_obstaculos_invisiveis/conferir_invisiveis.py`: fonte 351→0, núcleo build 135→0, núcleo editor 0.
7. Setores Perto_* do editor: 409 cópias desligadas — somem na SUA regeração única (COMBINADO item 13); depois rodar a conferência sem flags.
8. Sugestão: pôr `conferir_invisiveis.py` no fim do build20.sh.
9. Commit: ReeloCity.unity, COMBINADO.md, i02_*.cs/.txt, pasta 02 (sem antes/ e *.pkl). Travas soltas, nenhum shell aberto.
