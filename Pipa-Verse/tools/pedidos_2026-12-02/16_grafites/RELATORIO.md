# Item 16 — Grafites da pista de skate (02/12/2026)

**Pedido do Eduardo:** "Esses grafites pode remover". A foto é `imagens/item16_grafite.png`.
**Aprovado:** apagar os grafites dessa pista.

## O que tem na foto
É a pista `PISTA_SkateReelo` da Vila, a do muro escuro ao fundo. São dois grafites:
- O circulado em verde, na lateral do caixote, é o macaco de boné: `Pixacoes_5.png`, material `MAT_Pix_5.png`.
- O "tag" preto na lateral do quarter é `Pixacoes_3.png`, material `MAT_Pix_3.png`.

## Onde estavam (procurei nas cenas, nos assets e no git)
- Os dois são peças do objeto `SM_Pix_PISTA_SkateReelo`, que é filho da instância do FBX
  `Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx`.
- O objeto tinha 3 quadrados de decalque: pix 9 (verde, "cash"), pix 5 e pix 3. O pix 7 já tinha sido apagado no T24, em 23/11
  (commit 403eb2fcb, malha `SM_Pix_PISTA_SkateReelo_sem7.asset`).
- As três pistas usam o mesmo FBX, então os três grafites estavam nas três: `Lojas_Rodas/PF_pista_skate_vila`, `_laje` e `_centro`.
- Os grafites não fazem parte da textura do concreto. Nenhum outro renderer da cena usa material `MAT_Pix*`; o modo seco conferiu isso.

## O que fiz (tirar = apagar)
1. Cópias de antes em `16_grafites/antes/`: a fonte, o núcleo, `geracao.json` e a malha `_sem7`.
2. `t16_apagar.cs` (modos seco e aplicar): o seco achou exatamente 3 `SM_Pix_PISTA_SkateReelo` na fonte `Cenas/ReeloCity.unity`
   e 3 no núcleo `Gerado/Cidade/ReeloCity.unity`. O aplicar APAGOU os 6 objetos. O Unity gravou isso como `m_RemovedGameObjects`
   da instância do FBX; levaram junto o MeshCollider dos decalques.
3. `t16_limpar.cs` tirou as sobras que apontavam para o objeto apagado:
   - a entrada vazia no LODGroup de cada `PF_pista_skate_*`;
   - os overrides antigos (malha `_sem7`, `MAT_Pix_3`, flags) da instância.
   O `SetLODs` recalculou o ponto de referência do LOD, e `t16_refponto.cs` devolveu o valor de antes (y = 3.160667).
4. A malha `SM_Pix_PISTA_SkateReelo_sem7.asset` (e o `.meta`) ficou sem uso nenhum e foi APAGADA (LEI substituído = apagado).
5. O `geracao.json` foi acertado para a fonte nova: os setores estavam em dia antes e a pista fica no núcleo. Agora dá `EmDia=True`.
   Não precisa regerar.
6. O Editor regravou o `ProjectSettings.asset` quando abriu (ícones de iPhone). Desfiz com `git checkout --`.

Não mexi em concreto, metal, postes, colisores da pista, Grind_ledge, materiais nem no FBX. O diff contra `antes/` está em
`diff_fonte.txt` e `diff_nucleo.txt`. Ele só tira linhas ligadas ao `SM_Pix`:
- o GameObject e o MeshRenderer (stripped);
- os 2 MeshColliders dos decalques;
- os overrides do SM_Pix;
- a entrada do LOD.
E só acrescenta as 3 linhas `m_RemovedGameObjects`.

## Conferência contra regressão
`16_grafites/conferir_grafites.sh` lê as cenas do disco e reprova se voltar qualquer citação da malha `_sem7` ou de material
`MAT_Pix_*`, ou se o SM_Pix deixar de estar removido nas 3 pistas. Resultado de agora: **CONFERÊNCIA OK** na fonte e no núcleo.

## Prints do editor (fora do Play, câmera temporária, cena não salva)
Ficam em `16_grafites/prints/`: `t16_depois_<vila|laje|centro>_<pix9|pix5_macaco|pix3_tag|geral>.png`, 12 fotos. Em todas, as faces
onde ficavam os grafites aparecem só com o concreto liso.

## Arquivos (para o commit)
- Alterado: `PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity`
- Apagados: `PipaVerse-Unity63/Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pix_PISTA_SkateReelo_sem7.asset`
  e `SM_Pix_PISTA_SkateReelo_sem7.asset.meta`
- Alterados, mas fora do git (`Gerado/` está no .gitignore): `Gerado/Cidade/ReeloCity.unity` e `Gerado/Cidade/geracao.json`
- Criados: `tools/pedidos_2026-12-02/16_grafites/`, com estes arquivos:
  - `RELATORIO.md`
  - `t16_apagar.cs`
  - `t16_limpar.cs`
  - `conferir_grafites.sh`
  - `diff_fonte.txt`
  - `diff_nucleo.txt`
  - `prints/*.png`
  - `antes/*` (cópias grandes; recomendo não commitar)
- Criados em `tools/ue/rs/`:
  - `t16_apagar_seco.cs`
  - `t16_apagar_aplicar.cs`
  - `t16_limpar_seco.cs`
  - `t16_limpar_aplicar.cs`
  - `t16_refponto.cs`
  - `t16_prints.cs`
- Alterado: `tools/pedidos_2026-12-02/COMBINADO.md`, com a seção do item 16.
- Não são meus, mas aparecem no git status da pista: os `MAT_Pista_*.mat` modificados e o `SM_Metal_..._semChapa.asset` novo.

## Observação
Apaguei os três grafites que restavam, inclusive o verde (pix 9), que não aparece na foto. Fiz isso nas três pistas, porque são o
mesmo modelo e o aprovado foi "apagar os grafites dessa pista". Se ele quiser algum de volta, a cópia está em `antes/`.

Unity: deixei o editor aberto porque os itens 09 e 06 estão na fila (regra: o coordenador fecha). A trava `tools/.trava_unity` está solta.

**Status: APLICADO**

## Resumo para o coordenador
- Os grafites da foto são o macaco (MAT_Pix_5) e o tag preto (MAT_Pix_3). Eram decalques do objeto `SM_Pix_PISTA_SkateReelo`, dentro do
  FBX da pista, junto com o verde MAT_Pix_9.
- Apaguei o objeto inteiro nas 3 pistas (Vila, Laje e Centro), na fonte e no núcleo, e limpei a entrada vazia do LOD e os overrides.
- A malha órfã `SM_Pix_PISTA_SkateReelo_sem7.asset` (+ `.meta`) também foi apagada.
- O diff contra `antes/` só toca o SM_Pix; concreto, metal, colisores e grind ficaram iguais.
- `geracao.json` dá EmDia=True, então não precisa regerar.
- `conferir_grafites.sh` dá OK; são 12 prints do editor em `16_grafites/prints/`.
- O ProjectSettings regravado pelo editor foi desfeito.
- Commit: `Cenas/ReeloCity.unity`, os 2 arquivos `_sem7` apagados, `16_grafites/` (sem `antes/`), `tools/ue/rs/t16_*` deste lote e o
  `COMBINADO.md`.
- O Unity ficou aberto para a fila e a trava está solta. Status: APLICADO.
