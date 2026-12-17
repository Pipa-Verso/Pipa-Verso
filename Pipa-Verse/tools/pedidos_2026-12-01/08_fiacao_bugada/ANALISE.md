# Item 8 — Fiação bugada (fios soltos no céu) — ANÁLISE (fase só de leitura, 01/12/2026, agente L08)

Nada foi corrigido. Não abri o Unity nem o Blender e não gravei nada fora desta pasta.

## 1. O pedido e a imagem

Frase do Eduardo: *"Fiação bugada ainda, já cansei de te falar como era pra ter arrumado isso, porra parece que tu ta brincando com a
minha cara, tem um monte de bug que já nem deveria existir, já tinha te falado o que era pra corrigir"*.

A imagem não chegou a mim. Pela descrição do coordenador, ela mostra:
- uma avenida larga com faixa de pedestre;
- à esquerda, um poste com cruzetas;
- **no meio do céu, 3 ou 4 riscos curtos de fio, quase horizontais, sem ligar a poste nenhum**;
- **um fio curto pendurado, descendo do poste até o nada**;
- ao fundo, à direita, postes com fios longos.

## 2. Onde procurei

- **Código:**
  - `Scripts/FiosLod.cs`
  - `Scripts/Mundo/StreamingSetores.cs` e `CenasSetores.cs` (com o git log dos dois)
  - `Editor/Cidade/CidadeSetoresCenas.cs`, o gerador dos setores
  - `Scripts/Mundo/PcFraco.cs` e `Demo/MenuInicial.cs`
- **Cenas de setor da build b20**, lidas do disco: `PipaVerse-Web/Assets/WebGerado/Setores/Cenas`, 1.302 cenas geradas em 01/12 entre 12:11 e 12:26 a partir da ReeloCity de hoje. É o que o Eduardo jogou na build.
- **Cenas de setor do editor:** `Gerado/Cidade/Setores`, geradas em **26/11 18:38**, antes do I08.
- **Cena fonte:** `ReeloCity.unity`, por grep e pelo `cena02.pkl` do L02, também só leitura.
- **Malhas `.asset`:** as do poste RE (`WebGerado/MalhaGlb/964882309920…_*.asset`) e `CasasNovas/LOD_T30/cidade_lod_t30.asset`.
- **Pedidos anteriores de fiação:**
  - `pedidos_2026-11-23/p05_postes_fios`: pontas no isolador, `FiosLod` e "picotado";
  - `pedidos_2026-11-26/t02_t12_fios`: pontos pretos no céu e regra dos vãos;
  - `pedidos_2026-11-26/t12b_fios_mapa` e `t12c_obstaculos`;
  - `pedidos_2026-11-29/i08_postes_fio`: I08, I08b e I08c;
  - `tools/energia/cidade` (rede de 19/10);
  - `tools/ue/rs/t07q_aplicar.cs` (LOD dos postes, 29/10).
- **Memórias:** `pipa-verse-rede-eletrica` e `feedback-fios-sempre-aereos`.

Scripts meus, todos só de leitura (os `.txt` com o mesmo nome guardam a saída):
- `lod_postes_fios.py`
- `poste_hierarquia.py`
- `ramais_sem_casa.py`
- `ramais_perto_de_que.py`

## 3. Causa principal: o poste RE não tem o fuste no LOD, e no anel MÉDIO só aparece a cruzeta, com os fios

### 3a. O defeito no poste: o LOD do T30, de 29/10

Está em `tools/ue/rs/t07q_aplicar.cs`, parte B, linhas 23 e 38. O filtro de linha 23 pega só os **filhos** do poste:

```csharp
var rs = p.GetComponentsInChildren<MeshRenderer>()...Where(r => ... && r.transform.parent == p)
lg.SetLODs(new[] { new LOD(0.12f, rs), new LOD(0.04f, new Renderer[] { nr }) }); lg.RecalculateBounds();
```

O glTF põe a submalha 0 (o **fuste de concreto**) no próprio objeto `Poste_RE_NNNN`, e não num filho. Por isso o fuste ficou fora do
LODGroup e fora da malha simplificada `LOD1_T30`.

Confirmado no disco (`poste_hierarquia.txt` e as malhas):

| Peça | Onde está | Altura (y) | Situação |
|---|---|---|---|
| Fuste | malha `…_-5194631216312831598` no próprio `Poste_RE_0380` | 0 a 9,3 m | não está em LOD nenhum |
| `PosteRE_simples_lum_1..6` | filhos | 5,9 a 9,3 m | cruzeta, isoladores e luminária |
| `LOD1_T30` (`Poste_LOD1_T30_1`) | filho | 5,9 a 9,1 m | **só a cruzeta**, sem fuste |

Consequência: o tamanho do LODGroup fica **4,35 m** (poste de luminária) ou **6,70 m** (poste de canteiro), em vez de cerca de 9,3 m. Vale
para os **871** postes RE da build: 857 originais e 14 do I08c, que copiaram o poste de referência. Os postes da LN antiga (9,32 m) e da
Vila não têm esse defeito.

### 3b. O gerador dos setores copia para o anel médio só o último LOD

`CidadeSetoresCenas.cs:250-277` copia para as cenas `Medio_` apenas os renderizadores do último LOD (`ult.renderers`). Para o poste
RE, isso é só a cruzeta `LOD1_T30`.

Contagem nas cenas da build:

| Objeto | Perto | Medio |
|---|---|---|
| `LOD1_T30` (cruzeta) | 871 | 871 cópias `_medio` |
| Fuste do poste RE (`Poste_RE_NNNN_medio`) | 871 | **0** |
| Cabos `Fios_RE_*` | 2.630 | **842 cópias `_medio`** |

Ou seja: **do fim do anel perto (50 a 75 m) até o fim do anel médio (110 a 170 m), cada poste RE vira uma cruzeta solta a 6–9 m de
altura, com os fios presos nela e nenhum poste embaixo.** A cruzeta tem 1,7 × 0,3 m e quase não aparece a essa distância. O que se vê
são os fios pendurados no ar.

### 3c. A cruzeta some antes do fio

Os dois somem por regras diferentes (`lod_postes_fios.txt`; FOV 65, que é o da câmera da ReeloCity):

- **Cruzeta:** some com 4 % da tela, pelo tamanho errado do grupo. A distância é d = tam·lodBias / (2·0,04·tan 32,5°).
- **Cabo:** o `FiosLod.cs` (P05 de 26/11 e T02 de 27/11) faz cada cabo sumir a **200 m fixos em metros**, para qualquer lodBias
  (`FiosLod.cs:21-26` e `106-108`). Além disso, ele **engrossa** o cabo até 15 cm de raio (30 cm de diâmetro) entre 100 e 200 m.

| Máquina | lodBias | Poste RE some a | Fio some a | Faixa só com fio |
|---|---|---|---|---|
| Ultra | 2 | 171 m (luminária) / 263 m (canteiro) | 200 m | 171–200 m |
| PcFraco Windows (`PcFraco.cs:31`: vídeo ≤ 2,6 GB, RAM ≤ 4,6 GB ou placa integrada) | 0,7 | **60 m / 92 m** | 200 m | **60–200 m** |
| PcFraco Web | 0,85 | 73 m / 112 m | 200 m | 73–200 m |

Nessa faixa, o vão de 34 m engrossado vira um **risco curto e grosso no céu, sem poste**: são os "3–4 riscos" da foto. Olhando a
avenida até o fundo, os vãos seguem a linha e saem da tela: são os "fios longos" da direita.

### 3d. O fio passa do fim do anel médio

O anel médio carrega a célula pela distância da caixa dela: 110, 150 ou 170 m no campo de visão (`StreamingSetores.cs:33-36`). Um vão de
até 40 m muitas vezes fica numa célula e o poste da ponta na vizinha. No limite do anel, a célula do cabo está carregada e a do poste
não, e a ponta do fio fica no ar. Com o cabo visível até 200 m, maior que o anel, isso acontece sempre que se olha longe.

### 3e. Histórico: como isso voltou (regressão)

| Data | Mudança |
|---|---|
| 29/10 | T30 (`t07q_aplicar.cs`) cria o LOD do poste sem o fuste. |
| 06/11 | Os setores passam a ter anel médio, que copia só o último LOD. Desde aí o poste RE não tem fuste no médio. |
| 26/11 10:14 | **9b62c2d88**: `CenasSetores.SemCabosNoMedio` desliga as cópias `_medio` dos cabos. Os fios do médio somem. |
| 26/11 10:20 | **620102ceb** (P05 "fios picotados") **desfaz o 9b62c2d88**, porque os fios sumiam a partir de 50 m. Ao mesmo tempo, o `FiosLod` passa a desenhar e **engrossar** os cabos do médio até 200 m. |
| 27/11 | **bf9412aac** (T02): os cabos pretos filhos `_1`/`_2` também ganham LOD próprio até 200 m. |

Nenhuma dessas correções olhou o poste. Os fios foram consertados três vezes (picotado, pontos pretos, LOD), sempre **sem conferir se o
poste estava lá**. Daí o "já tinha te falado".

## 4. Causa do "fio pendurado descendo do poste até o nada": ramal para casa ou prédio que não existe mais

O ramal RE vai do poste (7,3 m) até a parede (calçada + 3,2 m). O ponto da parede é `rede_nova.json["ramais"][i]["ate"]`, calculado em
19/10 sobre as pegadas de 19/10 (`cena_objs.json`). Desde então muitas casas e prédios foram apagados ou trocados: CasasNovas da Praça
e de Quadras, prédios do Centro (Sketchfab e LP).

Resultados (`ramais_sem_casa.txt`, `ramais_refino.txt`, `ramais_perto_de_que.txt`):
- Ramais RE presentes na build: **523**.
- **176** perderam o objeto-alvo de 19/10, pelo mesmo nome e pai.
- **133** não têm o alvo na cena com nenhum nome, nem como `LP_<nome>`.
- **54** (forte): nenhuma casa ou prédio ativo hoje tem o pivô a ≤ 8 m da ponta. A lista está no fim de `ramais_perto_de_que.txt`, por
  exemplo `Ramal_RE_0378/0382/0383/0386…` no Centro, `Ramal_RE_0191`, `Ramal_RE_0463`, `0494`…`0533`, `0552`…`0618`.
- Os 133 são candidatos. O pivô de prédio grande pode ficar longe da fachada, então a decisão final deve ser **pela malha de hoje** (ver
  6.3).

À parte, o LODGroup dos ramais tem tamanho 0,06 a 0,15 m. Por isso o ramal some a 37 m (Ultra) ou 13 m (PcFraco) e não tem cópia no
médio. Isso não cria fio solto: o ramal só fica pipocando perto do jogador. Só cito.

## 5. Outras fontes de ponta solta já registradas, a conferir no mesmo aplicador

- **Laje Nova antiga (`Fios_LN_*`):** o I08 mediu em 30/11 que **metade dos Fios_LN tem a ponta fora do poste, a 0,2–2,6 m**
  (`000_001`, `001_002`, `003_004`, `021_022`, `024_025`…, em `i08_postes_fio/PROVA.txt` seção 5). É fio terminando no ar ao lado
  do poste. O P05 corrigiu as pontas da rede RE, mas não essas.
- **Setores do editor são de 26/11 18:38**, mais velhos que o I08, o I08b e o I08c de 30/11. Quem joga pelo editor ainda vê a rede sem
  os 61 vãos e os 15 postes novos. Isso não é fio solto, mas é estado velho. A build b20 já está com a cena de hoje.
- **O L02 (item 2) já conferiu os vãos de hoje** (`02_postes_duplicados/rede_hoje.txt`: "pontas sem poste achado: []"). Na cena
  fonte, todo vão tem os dois postes. O fio solto vem do LOD e do anel médio (seção 3) e dos ramais (seção 4), não de vão sem poste
  na fonte.

## 6. O que corrigir, exato

Tudo altera o que já existe. Nenhum sistema novo.

### 6.1 Poste RE completo em todo LOD: cena fonte + gerador do T30

1. **Na `ReeloCity.unity`**, nos 871 `Poste_RE_*` de `ReeloCityBairros/RedeEletrica/RE_Postes`:
   - LOD0 = o renderizador do próprio poste (fuste) + os 6 filhos;
   - LOD1 = `LOD1_T30` + o fuste;
   - depois `RecalculateBounds`. O tamanho vai para cerca de 9,3 m e o poste passa a sumir a ~366 m (Ultra) ou ~128 m (lodBias 0,7).

   Sem malha nova: o fuste já é leve. Assim o gerador copia fuste + cruzeta para o anel médio, e o poste aparece inteiro de 50 a 170 m.
2. **Corrigir a origem**, para não voltar:
   - `tools/ue/rs/t07q_aplicar.cs` linha 23: incluir o renderizador de `p` (tirar o filtro `r.transform.parent == p` ou somar
     `p.GetComponent<MeshRenderer>()`);
   - o `i08c_aplicar.cs`, que copia o poste de referência, passa a copiar o poste certo depois do passo 1.
3. Aplicador de editor no padrão do projeto (`medir`/`aplicar`/`desfazer`, trava, cópia da cena antes). **Só com a ordem do Eduardo.**

### 6.2 O fio nunca vive mais que o poste nem que o anel: `FiosLod.cs`

Trocar o `FimVisivel = 200` fixo pelo fim efetivo, calculado em `Processar`:

`FimEf = min(200 m; 0,95 · D_poste; Medio_chão − 20 m)`

- `D_poste = 9,3 · lodBias / (2 · 0,04 · tan(fov/2))`: a mesma regra que a Unity usa para o poste.
- `Medio_chão`: o anel médio do nível (110, 150 ou 170 m). Os 20 m são meio vão máximo; com isso a célula do poste está sempre
  carregada quando o cabo aparece.
- Na Ultra (lodBias 2): `FimEf = min(200, 348, 150)` = **150 m** na Alta.
- No PcFraco Windows (lodBias 0,7): `FimEf` = 122 m, limitado a **90 m**, porque o anel da Baixa é 110 m.
- Recalcular quando o nível ou o lodBias mudar: o `FiosLod.Ligar` já reaplica os níveis.

Não volta o "sumiço a 50 m" do 9b62c2d88: o fio continua no médio, só que nunca sozinho.

### 6.3 Ramais que chegam no nada: apagar (lei "substituído = apagado")

- Na cena fonte, apagar os `Ramal_RE_*` cuja ponta na parede não está sobre nenhuma malha de casa ou prédio de hoje, como filho
  removido da instância `RE_Ramais.glb`, igual ao T12.
- O aplicador decide **pela malha**: a ponta tem de estar a ≤ 0,3 m da caixa ou dos triângulos de algum renderizador ativo de casa ou
  prédio. Parte dos 133 candidatos e todos os 54 fortes devem sair.
- Se a casa foi trocada por outra no mesmo lote, o ramal pode ser religado ao poste mais perto pela regra do T12, em vez de apagado. Isso
  é decisão do Eduardo: hoje a lei é só apagar o que foi substituído.
- Regerar `Resources/obstaculos_pipa.bytes` com `pipa_obstaculos_gerar.cs`, senão a pipa enrosca em ramal que não existe.

### 6.4 Pontas da Laje Nova antiga fora do poste

Levar cada ponta de `Fios_LN_*` que está a mais de 5 cm do isolador até o isolador do `PosteEnergia_LN` mais perto. É a mesma
deformação do P05 na rede RE (`p05_aplicar*.cs`, passo C).

### 6.5 Depois

- Regerar os setores do editor (`o12f_gerar_cidade.cs`), que estão em 26/11. A build regera sozinha.
- Regerar os obstáculos da pipa.

## 7. Como provar, e garantir que não volta

Tudo pelo disco, sem Play de medição (lei de 26/11):

1. **Postes:** rodar `lod_postes_fios.py` nas cenas de setor regeradas. Esperado:
   - todo LODGroup de poste RE com tamanho ≥ 9 m;
   - `Poste_RE_*_medio` (fuste) = 871 nas cenas `Medio_`;
   - nenhum renderizador de poste fora de LOD (`poste_hierarquia.py`).
2. **Distâncias:** conferir que `FimEf` ≤ distância de corte do poste, para lodBias 2, 0,85 e 0,7, e ≤ `Medio − 20`. É conta, numa
   tabela no PROVA.
3. **Ramais:** 0 `Ramal_RE` com ponta a mais de 0,3 m de malha de casa ou prédio.
4. **Laje Nova:** 0 pontas de `Fios_LN` a mais de 5 cm do isolador.
5. **Trava contra regressão:**
   - uma conferência no `build20.sh` (e no gerador `CidadeSetoresCenas`) que **reprova a build** se alguma cena `Medio_` tiver cópia
     `Fios_*_medio` sem o fuste `Poste_*_medio` dos dois postes da ponta;
   - ou se algum LODGroup de poste deixar renderizador do próprio poste fora dos LODs.

   Assim, qualquer novo LOD ou poste que esqueça o fuste derruba a build em vez de chegar ao Eduardo.

## 8. Riscos e o que mais o conserto toca

- **Desempenho:** +871 renderizadores (fustes) nas cenas `Medio_`, sem sombra (o gerador já desliga). O fuste é um cilindro leve.
  No perto, o fuste passa a sumir a 4 % (hoje nunca some), o que deixa um pouco mais leve.
- **O fio some antes do que hoje:** na Alta, 150 m em vez de 200; na Baixa, 90 m. É o preço de nunca ficar fio sem poste. Se o
  Eduardo quiser fio mais longe, o certo é aumentar o anel e o corte do poste junto, nunca só o fio.
- **Coordenação com o item 2 (postes duplicados, L02):**
  - se o L02 apagar um poste duplicado (por exemplo LN antiga a 2,6–3 m de um RE, ou os do I08c a 3,8–4,6 m de outro), **o mesmo
    aplicador tem de apagar ou religar todo fio e ramal que termina naquele poste**. Senão nasce fio solto novo;
  - a correção 6.1 deve rodar **depois** do item 2, sobre a lista final de postes, por padrão de nome e não por lista fixa.
- **Toca em:**
  - `ReeloCity.unity`;
  - `Scripts/FiosLod.cs`;
  - `tools/ue/rs/t07q_aplicar.cs`;
  - `Resources/obstaculos_pipa.bytes`;
  - os setores do editor e da build (regerados).

  Nenhuma malha nova. Nenhuma mudança no Blender.
- **Lei dos fios aéreos:** nada vira subterrâneo e nenhum poste de energia é apagado por este item.
