# Item 10: muro invisível em volta da cidade e rede de segurança (agente e_muro, 06/12/2026)

Nada foi gravado em `PipaVerse-Unity63/Assets`. O Unity não foi aberto e nada foi compilado.

## Arquivos (os dois são NOVOS; `antes/` fica vazio porque não existia original)
| Cópia (e_muro/…) | Destino em Assets |
|---|---|
| `Assets/PipaVerse/Scripts/Mundo/MuroInvisivelCidade.cs` | `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/MuroInvisivelCidade.cs` |
| `Assets/PipaVerse/Resources/muro_cidade.json` | `PipaVerse-Unity63/Assets/PipaVerse/Resources/muro_cidade.json` |

O `.meta` fica por conta do Unity. **Não é preciso mexer no Jogo.cs nem em outro arquivo.** O sistema se cria sozinho com
`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` → `CargaCidade.Sempre("MuroInvisivelCidade.Criar", …)`, o mesmo padrão de
NoiteCidade e LugaresCidade: roda uma vez em cada carga da ReeloCity, sem duplicar quando se recarrega a cidade.

## De onde vem o contorno (só leitura do disco)
- Li o núcleo gerado `Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity` (11 MB) por script, sem abrir a cena de 136 MB. Os colisores de
  malha do núcleo que formam o chão são `ReeloCityBairros/Chao_grama_cidade` (4 partes), `MalhaViaria`, `Chao_lago*` e
  `Chao_riacho_colisor`. O `geracao.json` confirma que os colisores de chão ficam no núcleo: o muro e a rede **não dependem de setor
  carregado**.
- **Chão jogável** = a malha de colisão `Gerado/ColisorSo/6ada081ee303ec34397618abf53deee4_4300000_p0..p3_col.asset`
  (Chao_grama_cidade, transformação identidade). Caixa: **x −552…1100, z −480…752**, y −1,2…67. Rasterizei os triângulos em
  células de 5 m: o retângulo está todo coberto. O único buraco, em x −275…−150 e z −325…−150, é o lago, que tem colisor próprio
  e fica no meio da cidade. Nas bordas o chão sobe para 17–65 m (morros).
- Tudo o que tem colisão fica dentro do retângulo. Menor distância de cada parte até a borda:
  - MalhaViaria x −232…1026, z −157…586: a rua mais próxima está a **72 m da borda leste**.
  - Bairros (Vila, LajeNova, Arena, Centro, Praça, Parque) x −180…980, z −112…533.
  - Células de setor com colisores (IndiceCenasSetores): x −500…900, z −500…650.
- **Água:** não há mar nem praia. O lago fica no meio da cidade. O **riacho** (`Chao_riacho_colisor`, x −180…−116) desce até a borda
  sul (z −480). Com a folga de 12 m o muro corta o riacho em z = −468, antes do fim da água, como foi pedido para quem nada.
- **Linha do muro** = borda menos 12 m: **x −540…1088, z −468…740**. Perímetro **5672 m**. Saem **32 paredes** (lados de 1628 m
  em 9 pedaços e de 1208 m em 7 pedaços, cada pedaço com até 200 m). A rua mais perto da linha fica a cerca de 60 m (leste), então
  nenhuma rua nem lugar jogável é fechado.
- Uma célula de setor em (−797, 301, −741) tem uma caixa de 4 m flutuando a 301 m de altura, fora do chão e sem colisor. Não é
  jogável e ficou fora do muro.

## Como funciona (MuroInvisivelCidade.cs)
1. **Paredes:** só `BoxCollider`, sem renderer, filhos de `MuroInvisivelCidade`. A face de dentro fica na linha e a espessura de
   10 m vai para fora, de modo que a face de fora fica 2 m antes da borda do chão. Vão de y −60 a 300 (o chão chega a 67 m). Cada
   pedaço passa meia espessura das pontas, então as quinas ficam fechadas. Um carro a 50 m/s anda 1 m por passo de física (0,02 s),
   e a parede tem 10 m: não atravessa.
2. **Camada 11 (Panorama), configurável no json.** Pela matriz do `DynamicsManager.asset`, a camada 11 colide com Default (carros),
   Moradores (8) e Jogador (9). O jogador a pé, de bike e de skate usa `CharacterController` (`cc.Move` em Jogador, Pedalar e
   Skate), que respeita a matriz. A camada 11 fica **fora** de `Tri.MascaraCenario` e de `Tri.MascaraCamera`. Por isso:
   - a câmera não bate no muro;
   - os raios de chão (`ChaoMundo`), de escalar muro, das rodas e da queda da bike (`ParametrosBikeQueda.camadasSolidas`) ignoram
     o muro: ninguém fica em pé em cima dele nem tenta escalá-lo.

   Física da pipa: `Physics.IgnoreLayerCollision(11, Pipa, true)` (com `ignorarPipa`). Também liga a ignorância 11 × SoCamera,
   que a matriz já tem.
   - **Efeito colateral:** a camada Panorama inteira deixa de colidir com a Pipa. Hoje a Panorama só tem o horizonte de silhuetas e
     o objeto "Panorama", que é visual.
   - **Limite:** o CorpoAtivo (ragdoll, camada 13) já ignora a Panorama, então um corpo em ragdoll passaria pelo muro. O jogador
     não fica nesse estado ao andar.
3. **Rede de segurança (Update, barato).** Vigia dois corpos, cada um com seu próprio ponto seguro.
   - **A pé, de bike e de skate:** o corpo vigiado é o próprio Jogador. A bike e o skate movem o `CharacterController` do Jogador,
     então o resgate a pé cobre os dois casos. Provas no código:
     - `Pedalar.cs:155`: `cc = GetComponent<CharacterController>()`, no objeto do Jogador.
     - `Pedalar.cs:646`: `cc.Move(...)`.
     - `Skate.cs:508`: `cc = GetComponent<CharacterController>()`.
     - `Skate.cs:811`: `cc.Move(desl)`.

     O resgate desliga o cc, move e religa. O pivô do Jogador é o pé: `Jogador.cs:570` faz `cc.center = (0, CENTRO_AOS_PES, 0)`.
   - **Carro:** verifiquei como o jogador dirige hoje.
     - O carro dirigível com física é `GTA4/Veiculos/CarroDirigivel.cs` (Rigidbody com WheelCollider, `:17` RequireComponent).
     - As entradas vêm "de quem dirige" (`:14`). A única fonte que existe é o modo de teste `lerTeclado` (`:42`, lido em `:138`).
     - Não existe código que faça o jogador entrar no carro. Nenhum `SetParent` põe o jogador dentro do carro e nenhum script liga
       `acelerador`/`volante`: o grep só acha `GravadorRota`, que grava rota de trânsito. `PortasEmbarque.cs:38` diz que "ainda não
       há animação aprovada de entrar/sair do carro".
     - O CarroDirigivel não está no núcleo gerado nem em `Cenas/ReeloCity.unity`: busca pelo guid do script
       `533c0a6e6205b904c99aeca2c65c3332`, 0 ocorrências.

     Por isso o muro acha o carro do jogador, nesta ordem:
     1. o campo estático `MuroInvisivelCidade.CarroDoJogador`, gancho para o futuro script de entrar e sair (pôr ao entrar, `null`
        ao sair);
     2. um `CarroDirigivel` acima do jogador na hierarquia;
     3. a cada 1 s, o `CarroDirigivel` ativo com `lerTeclado` ligado, que é como se dirige hoje.

     Enquanto dirige, registra o ponto seguro do carro medindo o chão embaixo dele com `ChaoMundo.Medir(rb.position, carro)`. O
     `Medir` pula os colisores filhos do carro (carroceria e rodas), e a tolerância é 1,5 m maior por causa da suspensão.
   - **Quando há resgate:** se o y fica abaixo de −30, ou a posição passa mais de 1 m para fora da linha, o corpo volta para o
     último ponto seguro dele. No carro: zera `linearVelocity` e `angularVelocity`, põe `rb.position` no ponto seguro + 1 m e
     `rb.rotation` só com o yaw (rumo mantido, sem inclinação). Se o carro ainda não tem ponto, usa o último ponto do jogador; sem
     nenhum ponto, usa a reserva (0, 0) com o chão achado por raio.
   - **Pausas:** nada é registrado nem resgatado em interior (`CameraInterior.Ativo`), e nada é registrado enquanto o streaming
     segura o jogador (`StreamingSetores.Segurando`). Há espera de 2 s entre resgates.

## Logs de prova (Player.log)
- `[Muro] paredes=32 perimetro=5672m vertices=4 folga=12.0m espessura=10.0m y=-60..300 camada=11 pipa=atravessa` (uma vez por carga
  da cidade)
- `[Muro] resgate de (x, y, z) para (x, y, z) motivo=abaixo do chão|fora do contorno a pé|veículo <nome do carro> pontoSeguro=sim|reserva`
- Sem json: `[Muro] desligado ou sem contorno em Resources/muro_cidade.json`

## Config (Resources/muro_cidade.json)
`contorno` (borda do chão, em qualquer sentido, qualquer polígono), `folga`, `espessura`, `comprimentoMaxParede`, `alturaBase`,
`alturaTopo`, `camada`, `ignorarPipa`, `limiteY`, `margemForaContorno`, `intervaloRegistro`, `toleranciaChao`,
`distanciaMinBorda`, `esperaEntreResgates`, `reservaX/Z`, `ligado`. Para afastar ou aproximar o muro basta mudar `folga`. Para
recortar, trocar o polígono `contorno`.

## Roteiro de fotos para o .exe
Para cada lado: correr contra o muro, mostrar que o jogador para (posição 3 m antes da linha, olhando para fora) e repetir de bike
no mesmo ponto, pedalando reto contra o muro. As linhas abaixo posicionam e enquadram. Montar a bike e acelerar é feito à mão, ou
pelo comando de bike do roteiro, se houver.
```
esperar 25
foto e_muro_oeste_pe   -534 - 100   -560 2 100   8 2
foto e_muro_oeste_alto -534 - 100   -560 2 100   20 15
foto e_muro_leste_pe   1082 - 100   1110 2 100   8 2
foto e_muro_leste_alto 1082 - 100   1110 2 100   20 15
foto e_muro_sul_pe     300 - -462   300 2 -490   8 2
foto e_muro_sul_alto   300 - -462   300 2 -490   20 15
foto e_muro_norte_pe   300 - 734    300 2 760    8 2
foto e_muro_norte_alto 300 - 734    300 2 760    20 15
foto e_muro_riacho     -148 - -455  -148 2 -490  10 4
```
- **Bike:** repetir as quatro posições `_pe` com o nome `e_muro_<lado>_bike`, montado e pedalando em sprint contra o muro por 3 s.
  O log não pode ter `[Muro] resgate`: o muro segura sem precisar da rede.
- **Carro contra o muro nos 4 lados:** no editor ou numa build de teste, ligar `lerTeclado` num CarroDirigivel. Nas quatro
  posições `_pe` acima, com o nome `e_muro_<lado>_carro`, acelerar no máximo (W) reto contra o muro por 5 s. O carro para no muro,
  e o log não pode ter `[Muro] resgate`.
- **Resgate do carro:** dirigir uns 10 s em rua normal (registra o ponto seguro) e depois teleportar o carro para (300, −50, 0).
  Log esperado: `[Muro] resgate de (300.0, -50.0, 0.0) para (…) motivo=abaixo do chão veículo <nome do carro> pontoSeguro=sim`.
  O carro volta de pé, no rumo que tinha e parado.
- **Teste da rede:** teleportar para (300, −50, 0), abaixo do chão. Tem que sair
  `[Muro] resgate … motivo=abaixo do chão pontoSeguro=sim` e o jogador volta para o último ponto de chão.
- **Conferir no log:** `paredes=32 perimetro=5672m` e nenhuma linha `[Muro] resgate` durante um passeio normal pela cidade.

## O que precisa no editor
Nada além de aplicar os dois arquivos com a trava e compilar. Nenhum script de relay é necessário.

## Pontos para o coordenador
- O contorno é o retângulo do chão (medido na malha de colisão), não um polígono justo. Como a rua mais próxima está a 60 m ou mais
  da linha, ele não fecha nada jogável. Se o Eduardo quiser o muro mais perto dos bairros, basta mudar `contorno`/`folga` no json.
- Quando houver o script de entrar e sair do carro, basta ele fazer `MuroInvisivelCidade.CarroDoJogador = carro` ao entrar e `= null` ao sair. O resto já está pronto.
