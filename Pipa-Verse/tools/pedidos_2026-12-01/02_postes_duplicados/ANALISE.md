# Item 2: postes duplicados e circuito antigo. ANÁLISE (fase só de leitura, 01/12/2026, agente L02)

Nada foi corrigido. Não abri o Unity nem o Blender. Só li arquivos do disco e escrevi nesta pasta.

## 1. O pedido

Eduardo (verbatim): "voce refez todo o circuito eletrico novo, deixou o antigo e tem um monte de poste duplicado ... eu havia
mandado voce alterar o que já existia e não sair fazendo coisa de novo ... arruma essa porra, remova o circuito antigo e os postes
antigos, remova postes um do lado do outro, ta cheio de poste nessa merda, não precisa de tudo isso".

A imagem eu não vi. Pela descrição do coordenador: rua de favela com casas coloridas e escada de pedra; dois postes com cruzeta
e muitos fios, um logo atrás do outro na mesma calçada; mais postes enfileirados ao fundo.

O lugar que bate com isso é a **Laje Nova**, a favela de lajes e escadarias. É lá que as duas redes estão em cima uma da outra.
Na rua de baixo (z ≈ 267) há pares de postes a 2,6–3,1 m um do outro na mesma calçada, com dois cabos paralelos a menos de 1 m:
- LN_025 × RE_0407
- LN_026 × RE_0408
- LN_029 × RE_0412
- LN_018 × RE_0405
- LN_038 × RE_0415

Veja a `planta_laje_nova_hoje.png`.

## 2. Onde procurei

- **Cena fonte** `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity` (30/11 14:19, md5 b179646b…). Lida em fluxo, linha
  a linha, por `ler_cena.py` → `cena02.pkl`: 44.911 GameObjects e 701 prefabs. A cópia `Gerado/Cidade/ReeloCity.unity` tem o
  mesmo md5. Está na build: `EditorBuildSettings` linha 15.
- **Posição dos 857 Poste_RE** (ficam dentro do prefab `RE_Postes.glb`): `tools/pedidos_2026-11-23/p05_postes_fios/setores_rede.pkl`,
  com a posição de mundo de cada um. Conferi contra `rede_nova.json`: bate.
- **Vãos de hoje:** os mesmos planos que o i08 usou no censo (`RE_Fiacao.glb` com malha − T12/T12b + I08 + I08b + I08c),
  mais os `Fios_LN_*` ativos na cena. Resultado em `vaos_hoje.json`.
- **Histórico e planos:**
  - memória `pipa-verse-rede-eletrica`: rede nova RE de 19/10, "Vila e Laje Nova mantidas e ligadas à rede nova";
  - `tools/energia/cidade/rede_nova.py`;
  - `tools/pedidos_2026-11-29/i08_postes_fio/` (PROVA, i08c_plano, ORDEM_COORDENADOR_I08c), commit **51722f84e** de 30/11
    (15 postes e 61 vãos I08/b/c);
  - commit 99cd0597e de 30/11 15:00 (obstáculos da pipa).
- **Malhas:** os 55 postes ornamentais da Laje Nova estão fundidos numa malha só (`Cenario/RedeEletrica/P05/Postes_ornamentais_P05I.asset`).
  Contei pelos vértices (`ornamentais.py`).
- **Código que lê postes e fios:**
  - `ObstaculosPipa.cs` (Resources/obstaculos_pipa.bytes);
  - `FiosLod.cs` e `CicloDiaNoite.cs` (LuzLED);
  - `TabelaObjetosRua.cs:140` (exclui Bairro_LajeNova);
  - `TrafegoCidade.cs:1365`;
  - os geradores `tools/ue/rs/p05_obstaculos_gerar.cs` e `pipa_obstaculos_gerar.cs`.

## 3. O que existe hoje (cena fonte, só objetos ativos)

| Rede / tipo | Postes | Fios | Onde |
|---|---|---|---|
| **RE – rede NOVA** (19/10, `RedeEletrica/RE_Postes.glb`) | 857 | 802 vãos | a cidade toda, **inclusive dentro da Laje Nova (41)**; cada poste já tem braço e luminária LED |
| RE acrescentados pelo I08c (30/11) | 14 (Poste_RE_0900–0913) | 36 vãos I08c + 8 do I08b | espalhados (3 dentro da Laje Nova) |
| **LN – rede ANTIGA da Laje Nova** (`Bairro_LajeNova/PosteEnergia_LN_*`) | 46 + 1 do I08c (LN_100) | 31 `Fios_LN` + 3 do I08b + 6 `Ramal_LN_*` | só a Laje Nova |
| **Vila – rede antiga da Vila** (`Bairro_Vila/Vila_Rua/Poste_*`) | 51 | 60 `Fios_*` (Vila_Fiacao) + 106 `Ramal_Casa_*` | só a Vila; **nenhum poste RE na Vila** (0 na caixa x −90…90, z −100…62) |
| Postes de luz (Arena, Centro, Parque, Praça, oficina G125) | 289 | — | — |
| Postes de luz **ornamentais da Laje Nova** (malha única `Postes_ornamentais`) | **55** (4,3 m) | — | 45 deles a 0,8–2,7 m de um poste de energia |
| Postes **desligados** que sobraram na cena | 55 | — | 36 `Bairro_Centro/Poste_*`, 14 `ReeloCityBairros/Poste_Rua_*` (os 8 Lateral_Oeste etc.), 3 `Praca/Poste_rua_*`, 2 `Arena/Poste_*` |

Só na caixa da Laje Nova (cerca de 225 × 120 m) há 47 postes LN, 44 RE e 55 ornamentais: **146 postes**. Esse é o "cheio de
poste".

Duplicados medidos (`levantar.txt`, `duplicados.txt`):

- **Laje Nova:** 27 dos 47 postes LN estão na mesma calçada de um fio RE (a menos de 4 m do fio). 19 cabos `Fios_LN` correm
  100 % colados num cabo RE: rua de baixo inteira (024→032), rua de cima (000→005), 017–018, 036/037/038, 033–040.
  Há também 36 pares LN × RE a menos de 12 m.
- Os outros 20 postes LN não estão colados na RE, mas quase todos são o **gêmeo do outro lado da mesma rua**. A rede antiga
  punha uma fileira em cada calçada, a 8 m uma da outra:
  - 000/007, 001/008, 004/011, 006/012;
  - 014/020, 015/021, 016/022, 017/023;
  - 033/034, 035/037, 036/038, 013/019.
  - Assim, na rua de cima ficam **3 fileiras paralelas em 9 m**: LN 359,6 / LN 367,8 / RE 368,6.
- **Só a rede antiga cobre** os becos e escadarias LN_039, 041, 043, 044 e 045 (fio RE a 17–31 m).
- **Postes de luz colados em poste RE** (menos de 5 m), sendo que o RE já tem luminária: 16. Centro 001, 002, 003, 006, 040 e 056;
  Arena 25, 40, 42, 43, 52, 69 e 73; Praça rua_012 e rua_030; Parque rua_025.001. Outros 16 estão na mesma linha do fio RE,
  a 6–17 m de um poste RE (`plano.txt`).
- **Feitos pelo I08c colados em poste que já existia:** RE_0906 a 3,8 m do RE_0493 (vão de 3,81 m), RE_0912 a 4,0 m do RE_0428,
  RE_0908 a 4,1 m do RE_0815.
- **RE × RE:** RE_0433 × RE_0419 a 3,0 m. Mais 12 pares RE a 5–6 m, quase todos esquinas onde uma linha acaba e a outra começa
  (lista em `plano.txt`).
- **Ornamentais da Laje Nova × RE que fica:** 14 colados (a menos de 5 m de um poste RE), 20 na linha do fio RE, 21 sozinhos
  (`ornamentais2.txt`).
- **Vila:** sem duplicação com a RE. Só o Poste_39.001 a 3,9 m do Poste_20 (e a 5,1 m do Poste_15), e o Poste_19 a 1,9–3,5 m
  dos 4 `OF_poste` do quintal da oficina G125. Os `Poste_NN_Liso` não são postes: são peças finas e horizontais (AABB 0,13 × 0,0125 m).

## 4. Causa (com origem)

1. **19/10, rede nova RE.** `tools/energia/cidade/rede_nova.py` (linhas 135–171) põe uma linha de postes em **todo eixo de rua**
   de `malha.json`, inclusive nas ruas da Laje Nova (eixos LN_Rampa_S, LN_Rua_Media…). Os postes que já existiam entraram só como
   **obstáculo de 0,25 m** (linhas 64–68 e 96–97). Por isso a linha nova foi posta a 1 m da antiga, na mesma calçada. A Vila
   escapou porque as ruas dela não estão nos eixos (0 RE lá). A memória registra "Vila e Laje Nova mantidas e ligadas", ou seja,
   o antigo ficou de propósito e nada foi apagado.
2. **30/11, I08/I08b/I08c (commit 51722f84e).** Acrescentaram vãos e 15 postes para não deixar poste sem fio, **ligando a rede
   antiga LN à RE** (6 vãos `Fios_RE_I08c_*LN*`, LN_100). Três postes novos ficaram a menos de 4,1 m de um poste existente.
   Isso piorou a mistura em vez de apagar o antigo.
3. **Sobras.** 55 postes desligados nunca foram apagados, contra a lei "substituído = apagado".

## 5. O que corrigir: UM circuito só, a rede RE (alterar o que existe, sem sistema novo)

Fica a RE: cobre a cidade inteira, foi aprovada em 19/10 e já tem luminária. A rede antiga da Laje Nova sai inteira, como ele
mandou. Tudo é feito **apagando ou religando objetos que já existem**. Nenhum poste novo.

**A. Apagar a rede ANTIGA da Laje Nova** (dona de tudo: `Bairro_LajeNova` e `RedeEletrica/RE_Fiacao`):
- os 46 `PosteEnergia_LN_000…045` + `PosteEnergia_LN_100` (I08c);
- os 31 `Fios_LN_*` + os 3 do I08b (`Fios_LN_004_005`, `015_017`, `022_043`);
- os 6 `Ramal_LN_*` (B2, B3, B4, Loja_Materiais, Quiosque_Praca e o que restar);
- os 6 vãos I08c que tocam LN: `Fios_RE_I08c_PosteEnergia_LN_013/016/041/042/100_*` e `Fios_RE_I08c_Poste_RE_0423_PosteEnergia_LN_009`;
- as malhas órfãs desses objetos (P05/I08/I08b/I08c `.asset`), apagadas também.

Na simulação (`plano.txt`) saem 47 postes e 43 vãos.

**B. Postes "um do lado do outro" (menos de 5 m):**
- **I08c colados.** Apagar RE_0906, RE_0908 e RE_0912 e religar o vão direto no poste que já existia:
  - 0770–0493 (13,4 m);
  - 0815–0796 (12,0 m);
  - 0428–0421 (37,6 m). Este precisa passar na regra do T12 (≤ 40 m, sem prédio, sem asfalto em diagonal). Se não passar,
    fica o 0912 e sai o vão 0428–0912.
- **RE_0433 × RE_0419 (3,0 m).** Juntar num poste só: fica o 0433 (3 vãos) e os vãos do 0419 (0415–0419) vão para o 0433.
- **RE_0423.** Fica sem fio quando a LN sai e está a 5,8 m do RE_0422. Apagar (é poste colado, não poste a ligar).
- **16 postes de luz a menos de 5 m de poste RE** (lista no §3). Apagar: o RE do lado já ilumina com o LuzLED.
- **14 ornamentais da Laje Nova colados em poste RE.** Recortar da malha `Postes_ornamentais_P05I` (as ilhas de vértices de
  cada coluna estão em `ornamentais.json`; a P05 já fez esse recorte uma vez). Os 20 "na linha do fio RE" e os 21 sozinhos
  ficam, salvo ordem dele. Ficam a 6–16 m e são luminárias de 4,3 m, não poste de energia.

**C. Apagar os 55 postes desligados** (lista no §3). Hoje só pesam na cena e confundem os censos.

**D. Vila: não mexer.** É o único circuito ali (0 RE) e já está ligada à RE pelo RE_0391 → Poste_26 (`rede_nova.json`,
`ligacoes_existentes`). Apagá-la deixaria a Vila sem nenhum fio, o que vai contra a lei dos fios aéreos e a pipa enroscando.
Dentro dela, conferir na correção o Poste_39.001 (3,9 m do Poste_20). Se não tiver cabo, sai como "colado".

**Ponto para o Eduardo decidir (uma pergunta só).** Ao apagar a LN inteira, os becos e escadarias que só a antiga cobria
(LN_039, 041, 043, 044, 045: três trechos de 28–46 m) ficam sem fio. A ordem dele é apagar o antigo, então o padrão é **apagar**.
Se ele quiser fio nesses becos, há duas saídas: manter só esses 5 postes LN ligados à RE (como já estão), ou passar para lá
postes RE que já existem. Nada de criar rede nova.

Totais depois de A + B + C: **−47 LN, −5 RE/I08c, −16 luz, −14 ornamentais, −55 desligados = 137 postes a menos**. Ficam
871 − 5 = 866 postes de energia RE, mais os 51 da Vila. Na Laje Nova, **uma** fileira por rua.

## 6. O que regerar depois (na ordem)

1. **`Resources/obstaculos_pipa.bytes`** com `tools/ue/rs/p05_obstaculos_gerar.cs`, a versão que pula objeto desligado.
   O de hoje (commit 99cd0597e, 871 postes RE e 4.365 fios) ainda tem os postes e fios LN, que virariam obstáculos invisíveis
   para a pipa.
2. **Cenas de setor** `Gerado/Cidade/Setores` (Perto e Medio, incluindo as malhas `_medio` de `PosteEnergia_LN`, `Fios_LN` e
   `Poste_*`) e a cópia `Gerado/Cidade/ReeloCity.unity`, pelo caminho da lei "build com a cidade de hoje": `WebOtimizar.Windows`
   + `web_medir` com o editor aberto. O `geracao.json` diz que os setores são de 26/11 (fonte de 151.555.384 bytes; a de hoje
   tem 152.262.850), ou seja, já estão velhos.
3. A cópia de build **PipaVerse-Web**: levar só os arquivos alterados (lei "sem regressão": nada de estado velho da cópia).
4. **Não precisa regerar:** `CicloDiaNoite` (acha LuzLED e postes no Play), `FiosLod` (percorre a cena no Play) e
   `TabelaObjetosRua` (só exclui caminhos).

## 7. Como provar e como garantir que não volta

- **Antes e depois pelo disco** (os scripts desta pasta, sem Unity): `python ler_cena.py && python levantar.py && python rede_hoje.py
  && python duplicados.py && python plano.py && python ornamentais.py && python ornamentais2.py`. O depois tem que dar:
  - 0 `PosteEnergia_LN` e 0 `Fios_LN` / `Ramal_LN`;
  - 0 pares de postes de energia a menos de 5 m;
  - 0 poste de luz a menos de 5 m de poste RE;
  - 0 postes desligados;
  - 0 poste de energia sem fio (vão ou ramal), contando os 7 que hoje só têm ramal;
  - planta nova `planta_laje_nova_hoje.png` com uma fileira por rua.
- **No Play** (só com autorização dele, por setor, não a cidade inteira): prints da rua de baixo da Laje Nova (LN_025/RE_0407),
  da rua de cima (z 368), das escadarias x≈40 e x≈95 e do Centro z 521, guardados em `production/qa/evidence/`. A pipa tem que
  enroscar nos fios RE e não pode parar em fio invisível onde ficava a LN.
- **Contra regressão (lei 01/12):**
  1. Os aplicadores `i08b_aplicar.cs` e `i08c_aplicar.cs` (que religam a LN) e os `t12*`/`P05_LN` que mexem em LN passam para
     `antes/` com aviso "NÃO RODAR: rede LN apagada em 01/12".
  2. `rede_nova.py` ganha a regra "não pôr linha em eixo que já tem rede a < 6 m".
  3. Um conferidor `duplicados_conferir.py` (a soma do `levantar.py` + `duplicados.py`) entra na lista de correções fixadas que
     se confere antes de toda build: falha se houver qualquer `PosteEnergia_LN`, qualquer par de energia a menos de 5 m, luz
     colada em RE ou objeto `Poste*` desligado.
  4. Conferir o md5 da cena e do `obstaculos_pipa.bytes` na cópia de build.

## 8. Riscos e o que mais o conserto toca

- **Laje Nova (casas):** os 6 `Ramal_LN_*` saem. Conferir se as casas B2–B4, a Loja de Materiais e o Quiosque ficam com algum
  ramal RE. Se não ficarem, ficam sem ramal; ramal novo seria criação, então só com ordem dele.
- **A RE já está partida em ilhas:** hoje são 49; depois do plano, 41 (maiores com 268/164/127/95 postes). Vem dos vãos que o
  T12 apagou nas travessias. Não é duplicação e não entra neste item. Se "fios ligados" for ligar as ilhas, é o item "fiação
  bugada" e passa pela regra do T12.
- **RE_0904, RE_0424, RE_0400 a 0403** viram uma ilha de 7 postes sem a LN. Continuam com fio entre si.
- **Recorte da malha `Postes_ornamentais_P05I`:** mexe numa malha que o P05 já editou. Fazer cópia datada antes (lei "não
  piorar o que ficou bom").
- **Colisores:** cada poste tem cápsula, que `TrafegoCidade` e os carros usam. Apagar o GameObject leva a cápsula junto. Nos
  setores, só regerando.
- **Escrita no Unity:** com trava `tools/.trava_unity`, fora do Play e com o editor abaixo de 8 GB. Nunca varrer todos os objetos
  (o editor já caiu assim); buscar os grupos por nome.

## Arquivos desta pasta

- **Scripts:** `ler_cena.py`, `base02.py`, `levantar.py`, `vizinhos.py`, `rede_hoje.py`, `duplicados.py`, `plano.py`,
  `ornamentais.py`, `ornamentais2.py`, `malhas.py`, `explorar.py`.
- **Dados:** `cena02.pkl`, `postes.json`, `vaos_hoje.json`, `plano.json`, `ornamentais.json`.
- **Relatórios:** `levantar.txt`, `vizinhos.txt`, `duplicados.txt`, `plano.txt`, `ornamentais*.txt`, `rede_hoje.txt`.
- **Imagem:** `planta_laje_nova_hoje.png`.

## Resumo para o coordenador

- O duplicado é na **Laje Nova**. A rede nova RE (19/10, `rede_nova.py`) pôs uma linha em todo eixo de rua e tratou os postes
  antigos LN só como obstáculo de 0,25 m. Resultado: linha nova a cerca de 1 m da antiga na mesma calçada, com 19 cabos LN 100 %
  colados em cabo RE.
- O I08c (51722f84e, 30/11) ainda ligou a LN à RE e pôs 3 postes a menos de 4,1 m de postes existentes.
- Na caixa da Laje Nova (cerca de 225 × 120 m) há **146 postes**: 47 LN de energia + 44 RE + 55 luminárias ornamentais
  fundidas numa malha só.
- **Remover:**
  - a rede antiga LN inteira: 47 postes, 34 fios, 6 ramais e 6 vãos I08c ligados a ela;
  - os I08c colados RE_0906, 0908 e 0912 (religando 0770–0493, 0815–0796, 0428–0421);
  - RE_0419 juntado no RE_0433, e RE_0423;
  - 16 postes de luz a menos de 5 m de poste RE;
  - 14 ornamentais colados em RE;
  - 55 postes desligados.
  - Total: 137 postes a menos e um só circuito, a RE.
- **Vila:** não mexer. É o único circuito ali (0 RE) e já está ligada à RE.
- **Pergunta única ao Eduardo:** os 5 becos e escadarias que só a LN cobria (LN_039, 041, 043, 044, 045) ficam sem fio. Padrão:
  apagar, como ele mandou.
- **Regerar depois:** `Resources/obstaculos_pipa.bytes` (`p05_obstaculos_gerar.cs`), cenas de setor e `Gerado/ReeloCity` (os de
  hoje já são de 26/11) e a cópia de build.
- **Contra regressão:** aplicadores i08b/i08c para `antes/` com "NÃO RODAR", regra nova no `rede_nova.py` e conferidor de
  duplicados antes de toda build.

## CORREÇÃO DO COORDENADOR (01/12) — lei dos fios aéreos (30/11)
Poste de ENERGIA sem fio NÃO se apaga (lei feedback-fios-sempre-aereos: "poste de energia sem fio = pôr mais postes de energia e
ligar"). Portanto:
- os 55 postes "desligados" que forem de ENERGIA → ficam e são ligados à rede RE (postes intermediários na calçada, atrás da guia,
  se o vão passar do limite);
- os 5 becos/escadarias da Laje Nova (LN_039, 041, 043, 044, 045) → mantêm poste de energia ligado à RE (não é pergunta);
- apagar vale SÓ para: a rede LN duplicada colada à RE (postes a < 5 m de um RE na mesma calçada e os Fios_LN colados em cabo RE),
  os 3 postes I08c colados e os postes de LUZ colados em poste RE.
