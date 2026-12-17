# T13 — Som dos carros passando perto (18/11/2026)

Pedido do Eduardo: "Os carros quando passam perto não têm barulho de carro, precisa colocar barulho de carro quando a gente
passar perto de um carro em movimento."

## Causa (medida)

Já existia um motor no `SonsCidade`: 6 fontes iam para os 6 carros mais perto. Ele não soava como carro passando por quatro
motivos:

1. **O laço só tinha ronco grave.** O `Vehicle_Car_Drive_Exterior_Short_Loop.wav` tem 80 % da energia abaixo de 250 Hz. Na saída
   do jogo, com o carro a menos de 10 m, a fração grave era 0,75, e a banda de 0,5–4 kHz (o que caixinha ou notebook reproduz
   e o ouvido percebe) ficava em **−42,4 dBFS**. Faltava o chiado do pneu no asfalto, que é o que se ouve de um carro passando.
2. **O motor virava um zumbido constante.** Ele tocava até em carro parado (marcha lenta a 0,35) e tinha queda linear. Com
   todos os motores ligados o nível ficava entre −31,5 e −33 dBFS em qualquer lugar, e entre perto e longe só mudava uns 10 dB.
   O motor se misturava ao ambiente em vez de "passar".
3. **Havia estalo na emenda dos laços.** No laço de rodagem o salto era de 0,038, contra um p99 de 0,009 entre amostras vizinhas.
   No laço de marcha lenta era de 0,060 contra 0,011.
4. **A fonte reiniciava a toda hora.** A cada 0,3 s os carros eram reordenados. Quando a fonte trocava de carro, recomeçava num
   ponto aleatório, e o Doppler da Unity saltava de tom. Além disso, `FindObjectsByType<Motorista>` custava **2,47 ms** a cada 3 s.

## O que mudou

- **`Scripts/Audio/SomVeiculos.cs` (novo, um MonoBehaviour).** O próprio SonsCidade cria esse componente no mesmo objeto.
  - **Pool de fontes 3D:** são 6 fontes, ou 4 na máquina fraca e no perfil mínimo. Elas vão para os carros **em movimento** mais
    perto do ouvinte. A escolha roda 4 vezes por segundo sobre `TrafegoCidade.Motoristas`, sem `Find`. Quem já tem fonte tem
    preferência, para trocar menos. A fonte que perde o carro baixa o volume até zero antes de ir para outro: não há estalo nem
    salto de tom.
  - **Velocidade:** o volume sobe com a velocidade, e carro parado fica em silêncio (abaixo de 0,6 m/s). O volume é cheio a
    partir de 11 m/s, cerca de 40 km/h. O tom vai de 0,82 a 1,22 conforme a velocidade, com uma variação fixa de ±6 % por carro.
  - **Doppler leve:** é calculado no código, com 60 % do valor físico.
  - **Queda 3D:** cheio até 4 m, depois 1/d (−6 dB a cada vez que a distância dobra), sumindo em 40 m. A curva é a mesma do
    `MixSom.Rolloff` do T11.
  - **Abafado** dentro da loja (×0,15) e embaixo d'água (×0,1).
  - **Grupo do mixer:** usa `Master/Veiculos` do `Resources/Audio/MixerPipaVerse` (T11).
  - **A/B:** com `SomVeiculos.Ativo = false`, o motor antigo do SonsCidade volta.
  - **Números ajustáveis** em `Resources/SomVeiculos/ajustes_som_veiculos.json`.
- **`Resources/SomVeiculos/veiculo_carro_a|carro_b|pesado.ogg` (novos):** cada um é um laço de 8 s, mono, 44,1 kHz, ~71 KB.
  Importação DecompressOnLoad (nada de decodificar Vorbis durante o jogo) e sem normalizar.
  - **carro_a** (sedã, hatch, Kia, picape): rodagem + motor a 2000 rpm + pneu.
  - **carro_b** (Fusca, Chevette, Compacto, Perua): motor a 1000 rpm, mais seco + pneu mais claro.
  - **pesado** (ônibus, caminhão de gás, caminhão-baú, furgão): diesel mais grave + rodagem da van + pneu largo.
  - Todos com RMS −18 dBFS e fração grave de 0,30 a 0,47 (antes 0,80). A emenda em cross-fade foi conferida **sem estalo**: o
    salto fica abaixo do p99 e o degrau de nível é menor que 1,5 dB.
  - Gerados por `tools/pedidos_2026-11-18b/t13_som_carros/gerar_lacos.py`.
  - Motos e Kombi estão na tabela de geração do trânsito, mas não têm prefab, então não circulam. Se um dia entrarem, basta um
    laço `veiculo_moto` e uma linha no `Atribuir`.
- **`Scripts/Audio/SonsCidade.cs`:** 3 edições pontuais, feitas com a trava de código e relendo o arquivo depois das edições do
  T11.
  - O `Awake` cria o SomVeiculos.
  - O `Transito` só usa o motor antigo quando `SomVeiculos.Ativo` é false; senão para as fontes antigas.
  - A buzina de vez em quando agora é `BuzinaDeVezEmQuando`. Ela procura um carro parado pela lista do trânsito e manteve o
    `grupo: MixSom.Grupo.Veiculos` que o T11 tinha posto.

Cópia de antes: `tools/pedidos_2026-11-18b/t13_som_carros/antes/SonsCidade_2026-11-18_1540.cs`, que é a versão anterior ao T11.
A versão com o T11 e sem o T13 é a de `git diff` menos as linhas marcadas "T13". Ferramentas `aplicar.py` e `desfazer.py` na mesma
pasta. Compilação: 0 `error CS`, tanto no compilador fora do editor quanto no Editor.log depois do Refresh.

## Prova no Play (setores, 18/11 16:15–16:34)

Condições:
- O jogador foi posto na beira da faixa; o carro passou a ~5 m, a 28–32 km/h. Câmera olhando o carro.
- Gravação do AudioListener com `tools/ue/rs/t13_som_carros_prova.cs`.
- Durante a passagem **só o motor do carro-alvo** tocava, para medir nível × distância daquele carro.
- "Fundo" = 3 s com todos os motores mudos. "Natural" = 4 s com todos os motores ligados.
- O "antes" é o mesmo jogo com `SomVeiculos.Ativo = false`.

**Nível do carro × distância (dBFS na saída do jogo, carro = total − fundo):**

| passagem | fundo | natural (todos) | 5–10 m | 10–15 m | 15–20 m | 20–30 m | 30–40 m |
|---|---|---|---|---|---|---|---|
| antes1 (Fusca) | −43,7 | −32,8 | −31,5 | −33,1 | −35,0 | −36,8 | −42,0 |
| antes2 (Compacto) | −47,6 | −31,5 | −31,3 | −33,7 | −34,1 | −36,6 | −40,7 |
| depois1 (Compacto) | −44,1 | −42,0 | −28,9 | −34,6 | −37,3 | −40,5 | −51,2 |
| depois2 (Sedan94) | −44,5 | −37,7 | −28,8 | −33,5 | −37,5 | −42,2 | −52,6 |
| depois3 (Hatch95) | −48,2 | −41,6 | −28,3 | −34,1 | −37,0 | −40,6 | −46,9 |

**Espectro com o carro a menos de 10 m** (`t13_espectro.txt`):

| | fração grave | 0,5–4 kHz |
|---|---|---|
| antes | 0,75 | −42,4 dBFS |
| depois | 0,34 | **−33,5 dBFS (+9 dB)** |

Leitura:
- **Perto:** o carro passando aparece claramente, cerca de **+3 dB no total e +9 dB na faixa que se ouve**.
- **Longe:** some de verdade. Entre 5–10 m e 30–40 m a queda é de ~20 dB (antes eram ~10 dB).
- **No trânsito normal:** com todos os motores ligados o nível fica entre −38 e −42 dBFS, contra −31,5 a −33 antes. Fica 3 a 6 dB
  acima do fundo da cidade já equalizada pelo T11 (−44 a −48): **presente, sem poluir**. Carro parado não faz zumbido.

**CPU:** `SomVeiculos.Update`, incluindo a escolha, mediu **0,013–0,024 ms** em média por quadro e no máximo 0,11 ms, no editor.
O antigo pagava 2,47 ms a cada 3 s só no `FindObjectsByType`, e esse custo saiu.

Evidência em `production/qa/evidence/pedidos_2026-11-18b/`:
- `t13_antes1.wav`, `t13_antes2.wav`, `t13_depois1.wav`, `t13_depois2.wav`, `t13_depois3.wav`. Cada um tem passagem, depois
  fundo e depois natural.
- `t13_*.png`: foto no momento da passagem.
- `t13_resumo.txt`, `t13_log.csv` e `t13_espectro.txt`.

**Save do Eduardo:** devolvido e conferido, md5 5e2f9d40… com `cmp` igual (`.bak` também). `com_gravar` foi rodado.
`ReeloCity.unity` e `ProjectSettings` não foram tocados por mim. Trava solta às 16:34.

## Licença dos sons

- **Origem:** pacote "Vehicle - Essentials" da Unity Asset Store, preço **Free**, já estava no projeto (`Assets/Vehicle_Essentials`,
  productId 194951): https://assetstore.unity.com/packages/slug/194951
- **Licença:** Standard Unity Asset Store EULA. Permite uso comercial no jogo e não exige atribuição.
- **Clipes usados:**
  - `Vehicle_Car_Drive_Exterior_Loop`
  - `Vehicle_Car_Engine_2000_RPM_Rear_Exterior_Loop`
  - `Vehicle_Car_Engine_1000_RPM_Rear_Exterior_Loop`
  - `Vehicle_Car_Engine_Idle_Exterior_Loop_02`
  - `Vehicle_Van_Drive_Exterior_Loop_01`
  - `Vehicle_Van_Idle_Exterior_Front_Loop_01`
- **Chiado de pneu:** sintetizado no `gerar_lacos.py` (ruído rosa filtrado), sem direito de terceiros.
- Nada pago e nada que exija crédito, então não houve entrada em `creditos_audio.md`.

## O que sobrou

- **Ouvido humano:** a medição prova nível, espectro e emenda, mas o timbre de cada laço precisa da aprovação do Eduardo no Play.
  Se ele quiser mais ou menos alto, basta mudar `volumeCarro`/`volumePesado` no json, sem recompilar código.
- **Coordenação com o T11:** a buzina do SonsCidade continua no grupo `Veiculos`. Se o T11 mexer de novo no `Transito`, as
  linhas "T13" devem ficar.
