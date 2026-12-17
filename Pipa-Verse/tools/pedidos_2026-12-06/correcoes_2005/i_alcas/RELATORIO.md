# Item 6: manchas escuras (alças da mochila) atravessando a camisa na bike. Agente i_alcas, 06/12

Causa (de f_camisa/RELATORIO.md, conferida no código): `AlcasMochila.CorpoPrincipal` media o caminho das alças numa malha só,
a de mais vértices, e pulava a roupa da loja (`roupa_genies`). No avatar próprio essa malha é a pele, a camisa ou o cabelo,
conforme a roupa. A alça ficava a 4 mm da pele, POR BAIXO da camisa, e herdava os pesos dessa outra malha. Na bike ela furava
o tecido.

## Arquivos (cópia em i_alcas/Assets/..., original em i_alcas/antes/Assets/...)
- `Assets/PipaVerse/Scripts/Demo/AlcasMochila.cs`
  - `CorpoPrincipal` foi trocado por **`Superficies`**, que junta a pele e TODAS as roupas vestidas.
    - Avatar próprio: renderers de `AvatarMontado.papeis` com papel "pele" ou "roupa", mais os filhos de `roupa_genies*` (loja).
      Cabelo, barba, olhos, boca, cílios e sobrancelha ficam de fora.
    - Genies antigo: todas as malhas visíveis, menos as de cabelo, olho, cílio, sobrancelha e dente (filtro pelo nome).
    - Nunca entram acessórios (`acessorio_*`) nem as próprias alças (`alca_*`).
    - Só entram os renderers que estão no dicionário `papeis` da montagem atual. Os da montagem anterior ainda existem até o
      fim do quadro, porque o `Destroy` é adiado.
  - **`Colisor`** assa todas essas malhas na pose atual num MeshCollider só, no mundo. O índice é UInt32. A marcha
    `Intervalo`, que já existia, atravessa as camadas, então a "última camada" agora é o tecido mais externo.
    - Corrigi também a escala: `BakeMesh(..., true)` já traz a escala, então vai para o mundo só com posição e rotação.
      O código antigo usava `localToWorldMatrix` nos pesos, o que aplicava a escala duas vezes.
  - **Folga** = `max(folgaTecido, espessura + 5 mm)`, contada do tecido até a face de dentro da alça. Com os padrões dá
    9 mm: 4 mm de alça + 5 mm. Antes era 4 mm da pele.
    - A restrição final por vértice agora usa `tecido + folga`, e não mais `+1 mm`.
    - A busca da altura onde a alça passa sob a axila exige uma fresta de `folga + espessura + 1 mm`. Antes eram 6 mm.
    - Onde a fresta entre o tronco e o braço não cabe, a alça fica no meio dela, e esses vértices são contados como "apertos"
      no log.
  - **Pesos**: vêm do vértice mais próximo da superfície unificada, que é o tecido, porque a alça está por fora dele.
    - Os ossos das malhas foram unificados numa lista só: o mesmo osso com a mesma bindpose vira uma entrada.
    - `localBounds` foi ampliado em 10 cm.
  - Novo **`Vincular(suporte, personagem, Func<Referencias>)`**: cria as alças e se inscreve em `AvatarMontado.Remontado`, o
    aviso de cada troca de roupa, catálogo ou loja.
    - Refaz as alças no quadro seguinte, pelo `LateUpdate` do `Vinculados`, quando as malhas antigas já foram destruídas.
    - Ao destruir a mochila, se desinscreve do aviso.
  - `Vinculados` ganhou `refazer`, `aoDestruir` e `Pedir()`.
  - Nova classe **`AjustesAlcas`** (não é MonoBehaviour), com largura, espessura, folgaTecido, folgaMinimaAlemEspessura,
    alcanceCamada e cascaMax.
    - `alcanceCamada` subiu de 5 para 8 cm, para pegar camisa folgada.
- `Assets/PipaVerse/Resources/ajustes_alcas_mochila.json`: **arquivo novo** (o Unity cria o .meta).
- `Assets/PipaVerse/Scripts/Demo/Vestuario.cs` (em `Vestir`, no ramo da mochila): no lugar de `AlcasMochila.Criar` mais
  `AddComponent<Vinculados>`, agora chama `AlcasMochila.Vincular`. Uma função local `Refs()` recalcula a frente, a caixa e a
  face da mochila a cada refazer.

## Como a folga vale também na pose da bike (ombros à frente)
- A alça é um SkinnedMeshRenderer com os ossos e as bindposes das malhas do corpo. Cada vértice recebe os **mesmos pesos do
  vértice de tecido mais próximo**, ou seja, da camisa (ossos Spine/Chest/Clavicle/Arm).
- No skinning linear, os dois pontos com os mesmos pesos se movem pela **mesma matriz misturada**. O vetor de 9 mm entre a
  camisa e a alça é transformado pela mesma matriz, então a distância se mantém em qualquer pose, a menos de uma pequena
  escala da mistura de matrizes.
- Antes a alça herdava os pesos da pele ou do cabelo e a camisa tinha outros. Por isso, na bike, as duas se separavam e a alça
  saía por cima do tecido.
- **Limite honesto:** vértices vizinhos da alça podem pegar vértices de tecido diferentes, e a camisa pode ter ossos extras
  (capuz). A folga de 9 mm dá margem para isso. A prova final são as fotos abaixo. **Não medi** a distância na pose da bike:
  não podia abrir o Unity.

## Logs de prova (jogo compilado)
Uma linha ao vestir a mochila e outra a cada troca de roupa:
`[Alcas] medidas sobre N malhas (peças: <nomes>) folga=9 mm (espessura 4 mm) menor folga medida=X mm apertos entre tronco e braço=K alças=2`
- Com o avatar próprio vestido, N tem que ser ≥ 2 e as peças têm que incluir a camisa: o nome do renderer da peça, ou
  `roupa_genies_*`/filhos no caso da loja.
- Cabelo não pode aparecer na lista.
- "menor folga medida" tem que ser ≥ 9 nos trechos livres. Se K > 0, esses vértices estão espremidos entre o braço e o tronco
  na pose de repouso.
- Se aparecer `[Alcas] ajustes_alcas_mochila.json inválido`, o json está com erro de sintaxe.

## Roteiro de fotos (.exe)
Jogador com mochila e camisa clara (M3, depois M4 ou o suéter branco), montado na bike na orla da arena. Fazer o roteiro
parado e repetir pedalando. Ajustar x/z para a posição real do jogador; olhar = tronco.
```
foto i6_bike_tras 371 - 60 371 1.2 49 2.5 1.6
foto i6_bike_lado 371 - 60 374 1.2 60 2.5 1.4
foto i6_bike_costas_zoom 371 - 60 371 1.3 58.8 1.0 1.4
foto i6_bike_axila_zoom 371 - 60 372.2 1.3 60 0.9 1.3
foto i6_bike_lado_oposto 371 - 60 368 1.2 60 2.5 1.4
```
- Critério: as alças aparecem inteiras por fora da camisa, sem nenhum triângulo escuro saindo do tecido nas costas, na
  lateral ou na axila.
- Trocar de roupa com a mochila vestida e conferir que sai uma linha `[Alcas]` nova, com a peça nova na lista.

## Pendências e o que não fiz
- Nada roda no editor. Só compila e aplica pelo `aplicar.sh` do coordenador.
- `AvatarMontado.VagasDeFora` sai cedo quando a vaga e o recorte não mudam. Nesse caso troca de roupa da loja sem
  `Remontado`, e as alças não são refeitas. Para cobrir, `RoupasGenies.cs` (não é meu) poderia chamar
  `GetComponent<Vinculados>()?.Pedir()` na mochila depois de vestir.
- A refação acontece na pose em que o personagem estiver. O caminho assume o tronco em pé, que é o caso da troca de roupa na
  loja e no guarda-roupa.
- Custo: a busca do vértice mais próximo agora percorre todas as malhas vestidas, cerca de 500 vértices de alça contra cerca
  de 15 a 25 mil. Roda só ao vestir ou trocar de roupa. NPCs com mochila pagam o mesmo uma vez.
