# Item 6: manchas escuras na camisa do jogador andando de bike. Agente f_camisa, 06/12

## 1. Peça que ele está usando: não deu para ter certeza
Não há save dele neste PC. O save daqui (`compilar/save_eduardo_antes_1319/jogador.json`) veste o Moletom_M1 preto, então não
é a camisa da foto. Na foto 63 e no retrato do HUD a camisa é creme clara, de manga comprida e larga, com faixas escuras na
frente. Essas faixas podem ser as alças da mochila ou um zíper. Candidatas, do catálogo, todas tratadas pela correção:
- `ReeloWear/Moletom_M3`: Jaqueta bomber cinza claro (manga comprida, zíper escuro). É a mais provável pelo ícone.
- `ReeloWear/Moletom_M4`: Moletom careca Reelo Wear cinza mescla.
- `WardrobeGear/91562e80731c78cc`: Suéter de tricô branco (ou `b7a46051fd012ecf`, Camisa social branca).
Se for uma roupa da loja de fora do catálogo (RoupasGenies, ex. "Blusa gola alta"), a correção também cobre, pelo caminho da loja.

## 2. Causa: o que foi provado por conta e o que ainda falta medir
**Pela cor da mancha.** Medi os pixels da foto 63. As manchas são quase pretas, puxando para azul ou roxo: (5,8,27), (11,9,31),
(4,0,0), (37,18,37). A pele do avatar é (0,94; 0,85; 0,76). Na mesma sombra, o tecido creme dá cerca de (110,88,57), então a
pele daria um bege parecido, nunca preto-azulado. **Isso mostra que a mancha não é pele aparecendo pela camisa.** A cor
bate com:
- (a) **as alças da mochila**. Usam o material da mochila (roxo-marinho, (52,37,94) no sol e (16,12,45) na sombra). O caminho
  delas desce pela frente, passa debaixo da axila e volta às costas. É exatamente onde estão as manchas: lateral das costas e
  braço junto da axila;
- (b) a regata preta do corpo base, se a camisa for uma roupa da loja de fora do catálogo.

**NaN do pow no MegaSkin: descartado pela conta.** O `MegaSkin_P.shadergraph` tem 4 nós Power. Todos recebem um canal de
textura comum (0…1, tipo Default) com expoentes fixos positivos (1,5; 3; 5; 5). Com base ≥ 0 e expoente > 0 o pow nunca dá
NaN. O `MegaHair_P` não tem nó Power. **Não mexi nos shaders.**

**Alças da mochila: causa mais provável, num arquivo que não é meu.** `Scripts/Demo/AlcasMochila.cs`, função `CorpoPrincipal`,
mede o caminho das alças num único SkinnedMeshRenderer: o que tem mais vértices. Esse código foi escrito para o Genies antigo,
que era uma malha só com pele e roupa juntas (o comentário da linha 82 diz isso). No avatar próprio cada peça tem o seu
renderer, e a escolha muda conforme a roupa (contagem em `m_VertexCount` dos .asset):
- pele do corpo: 3718 vértices;
- Moletom_M3: 5174;
- Moletom_M4: 4858;
- Suéter branco: 1553;
- Camisa social: 7260;
- cabelo "Chapéu com juba": **13919**. Com esse cabelo as alças são medidas sobre o cabelo.

Quando a malha escolhida não é a camisa, a alça fica a 4 mm da pele, **por baixo** do tecido. Também acontece com qualquer
roupa da loja, porque `roupa_genies` é pulada de propósito. A alça ainda herda os pesos de outra malha. Na pose da bike ela
fura a camisa e aparece em pedaços triangulares escuros, como na foto.

**Pele atravessando a camisa: corrigida na minha parte.** O recorte antigo só tirava a pele que já atravessava o tecido
parado: janela de 6 mm para dentro e 4 mm para fora, tanto no catálogo (`escondeBase`) quanto na loja. A pele que fica 0,5 a
3 cm sob o tecido continuava lá. Na bike ela pode furar o tecido, principalmente com camisa clara. Isso não explica a cor
escura, mas é o defeito pedido no item 3 e foi corrigido.

**Distâncias pele × camisa na pose da bike: não medidas.** As malhas e os clipes estão em formato binário do Unity, e eu não
podia abrir o editor, então não consegui medir offline. O script de medida está escrito e não foi rodado:
`tools/ue/rs/camisa_medir.cs` (ver a seção 5).

## 3. Arquivos mudados (cópia em f_camisa/, original em f_camisa/antes/)
- `Assets/PipaVerse/Scripts/AvatarProprio/AvatarMontado.cs`:
  - **Novo `PeleCoberta`.** Tira todo triângulo de pele que tem tecido da peça de cima por fora. A busca vai de 6 mm para
    dentro até 5 cm para fora, com o mínimo forçado em 1,5 cm, e só conta tecido virado para o mesmo lado. Fica uma borda de
    2 cm (mínimo 1,5 cm) junto da pele descoberta (pescoço, punhos, cintura), para não abrir buraco na gola, no punho nem na
    barra. Como não sobra pele sob o tecido, a correção vale em qualquer pose.
  - **Novo `MascaraCima`.** Para cada peça do catálogo de vaga "cima" ou "inteira" (Shirt, Hoodie, Jacket, Dress), assa a peça
    e a pele com os mesmos ossos e a forma menino/menina e aplica o `PeleCoberta`. O resultado é somado ao `escondeBase` em
    `Remontar`. É calculado uma vez por peça, corpo e qualidade (cache `mascarasCima`, zerado em `SoltarCaches`).
  - **`Mascara` (roupa da loja).** A pele passa pelo mesmo `PeleCoberta`. A regra da regata e da cueca não mudou.
  - **Nova classe `AjustesPeleSobRoupa`** (não é MonoBehaviour), com os campos ativo, dentro, fora e borda. Lê
    `Resources/AvatarProprio/pele_sob_roupa.json`; sem o arquivo usa os padrões.
- `Assets/PipaVerse/Resources/AvatarProprio/pele_sob_roupa.json`: **arquivo novo** (o Unity cria o .meta).
- Shaders: nenhuma mudança (ver a seção 2).

Custo: uma medida por peça distinta, estimada em 50 a 150 ms (por volta de 7 mil triângulos de pele contra até 9 mil de
tecido, numa grade de 4 cm). Os 93 moradores com peças repetidas reaproveitam o cache. Se a carga da cidade engasgar, o
arquivo json permite desligar (`"ativo": false`).

## 4. Fica para outro dono (não editei): alças da mochila, em `Scripts/Demo/AlcasMochila.cs` e `Vestuario.cs`
Proposta para o dono de Demo:
- Em `CorpoPrincipal` e `Colisor`, assar num colisor só a pele mais a peça de cima vestida. No avatar próprio são os renderers
  com `AvatarMontado.papeis` = "pele" e as peças de `pecaDe` de vaga cima; na loja, o filho `roupa_genies`. Excluir cabelo,
  olhos e boca.
- A "marcha" de `Externa` já para na camada mais de fora, então a alça passa a correr sobre o tecido.
- Os pesos da alça devem vir do vértice mais próximo **da camisa**.
- Refazer as alças a cada `AvatarMontado.Remontado` (troca de roupa).

Log de prova sugerido: `[Mochila] alças sobre <renderer> (<n> vértices)`.

## 5. Para rodar no editor (o coordenador decide)
`bash tools/rs.sh camisa_medir.cs 600`, fora do Play e com a trava. O script monta um avatar masculino com cada candidata, toca
os clipes de bike (nome com bike, pedal ou bmx) em 5 tempos e grava `f_camisa/medida_camisa.txt`. Para cada tempo: quantos
vértices de pele visível ficam **por fora** do tecido (FORA, separado em costas e braço) e os percentis da distância
pele→tecido em mm. Esperado depois da correção: FORA = 0 em todos os quadros.

## 6. Logs de prova no jogo compilado
- `[Roupa] pele escondida=N tris peça=<nome> (<id>, masc|fem, X ms)`: uma vez por peça do catálogo ao vestir.
- `[Roupa] pele escondida=N tris peça=<obj> (loja; ...)`: roupa da loja.

Com a camisa do Eduardo, N tem que ser > 0 (centenas). N = 0 numa peça de cima indica que a medida não achou tecido.

## 7. Roteiro de fotos (.exe)
O comando `foto` só posiciona a câmera. O jogador precisa estar montado na bike na orla da arena, primeiro parado e depois
pedalando, vestindo a candidata (M3 primeiro, depois M4 e o suéter branco), de preferência com a mochila.
```
foto f6_bike_tras 371 - 60 371 1.2 49 2.5 1.6
foto f6_bike_lado 371 - 60 374 1.2 60 2.5 1.4
foto f6_bike_costas_zoom 371 - 60 371 1.3 58.8 1.0 1.4
foto f6_bike_braco_zoom 371 - 60 372.2 1.3 60 0.9 1.3
```
Ajustar x/z para a posição real do jogador; olhar = posição do tronco. Repetir as 4 fotos pedalando. Critério: nenhuma mancha
escura nem bege nas costas e na manga.

**Atenção:** se as manchas escuras continuarem com mochila e sumirem sem ela, a causa são as alças (seção 4). A minha correção
não resolve isso.
