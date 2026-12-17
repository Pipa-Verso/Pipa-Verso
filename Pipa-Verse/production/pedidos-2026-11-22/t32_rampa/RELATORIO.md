# T32: rampa da pista não sobe de skate nem de bike (22–23/11/2026)

**Pedido:** "Cara, não dá pra andar direito na rampa da pista nem de skate e nem de bike… ele deveria, quando vir na rampa, subir a rampa e descer na mesma rampa."

**A rampa:** é a dos quarters da pista de skate da Praça (`Perto_13_1/Pista_skate/Skate_quarter_leste`, 28 m de comprimento, e `Skate_quarter_sul`). A curva tem 1,62 m de altura e vai de 0° até cerca de 60–90° no lábio. Em cima há um deck plano.

## O que acontecia (medido no Play antes de mexer)
| | o que fez |
|---|---|
| skate, W segurado (como no vídeo) | Chegou ao pé a 6,8 m/s e **rebateu**: a velocidade foi para −1,9 m/s (30%) e ele voltou sem subir. É o que se vê no vídeo dele. |
| skate a 7,5 m/s, sem tecla | Subiu até cerca de 0,8 m. Na metade da curva a velocidade caiu de uma vez (5,4 → 3,7 → 0). As rodas ficaram até **145 mm fora da malha**, e algumas entraram até 22 mm nela. |
| bike a 6 m/s | **Travou no meio da curva**: ficou parada a 0,57 m de altura, com velocidade 0, até o fim do teste. |
| bike W+Shift | Deu o pulo automático de meio-fio no pé da rampa, **passou por cima** do quarter, atravessou o deck e caiu do outro lado. |

Fotos do antes: `antes_skate_*`, `antes_bike_*` e as folhas `*_SEQUENCIA.jpg`.

## Causa
As otimizações não causaram isto.
- O colisor da rampa é um `MeshCollider` com a malha original (58 triângulos), e as otimizações O12 não o mexeram: o O12J marcou "sem ganho" e o deixou igual.
- O problema vem do jeito como o skate e a bike andam:
1. **Skate, no pé da curva:** a busca de meio-fio (`SubidaDegrau`) lia a curva que sobe à frente como um degrau de mais de 22 cm. Por isso ela virava "parede" e o skate rebatia a 30%.
2. **Skate, na curva:** o chão era lido por raios verticais, com um curso de 5 cm medido na vertical. Acima de uns 45° as rodas "saíam do chão". Além disso, o movimento era o da cápsula em pé do personagem, que bate na curva como numa parede.
3. **Bike:** a velocidade vinha só da tecla, sem gravidade ao longo da rampa. A cápsula em pé parava na curva (limite de 50°). E o pulo automático de meio-fio também lia o pé da rampa como degrau.
4. **Queda:** a regra de queda olha só a velocidade horizontal. Subindo a curva ela cai rápido e chega a zero no ar acima do lábio, então derrubaria o jogador sem batida nenhuma.

## Correção
Com a rampa à frente, o skate e a bike passam a andar colados na superfície.
- **Quando liga:** já no quadro antes do pé, se há uma rampa de verdade (mais de ~26°) até 2 m à frente. Desliga no chão plano.
- **Como segue a rampa:**
  - A superfície é buscada pela normal da própria rampa, não na vertical.
  - Cada roda é assentada na malha. O centro fica a um raio da superfície, a roda é empurrada para fora se encostar numa quina entre faces, e a distância entre os eixos fica fixa (o veículo é rígido).
- **Física na rampa:** a gravidade age ao longo da rampa, então a velocidade cai na subida e volta na descida. A parte da gravidade que puxa para o lado curva o rumo para baixo. A/D continua virando.
- **No alto:**
  - **Skate:** para e volta **de costas pela mesma rampa (fakie)**, como no skate de verdade. O corpo não vira de repente.
  - **Bike:** dá **meia-volta em 0,3 s** e desce de frente.
- **Se passar do lábio:** sobe reto, sem ir para o deck, e cai de volta na mesma rampa.
  - O corpo vai endireitando conforme sobe: no alto fica em pé, e perto do lábio nada gira, para não entrar no deck.
  - A bike gira 180° no ar.
- **O que não acontece na rampa:**
  - não rema;
  - não freia com o pé;
  - não pedala;
  - não faz ollie nem pulo de meio-fio;
  - não cai pela regra da queda horizontal.

### Arquivos
Todas as edições foram pontuais, com `tools/.trava_codigo` e a `tools/.trava_unity` na mão, e com o editor fora do Play.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/RampaSuperficie.cs` (**novo**, classe estática, sem MonoBehaviour). Faz a busca da superfície pela normal, o assentamento das rodas, o passo da física e a rotação no ar acima do lábio.
- `Scripts/Skate.cs`:
  - entrada e saída da rampa no `Update`;
  - bloco "RAMPA DE TRANSIÇÃO (T32)", com `NaRampa`, `NoVert`, `EntrarRampa` e `AtualizarRampa`;
  - corpo no referencial do shape assentado (`Animar`);
  - sem remar ou frear na rampa;
  - `SubidaDegrau` ignora superfície inclinada;
  - reset no montar e no descer.
- `Scripts/Pedalar.cs`:
  - entrada na rampa no `Update`;
  - bloco "RAMPA DE TRANSIÇÃO (T32)", com `NaRampa`, `NoVert`, `Velocidade`, `EntrarRampa`, `AtualizarRampa` e `RodasRampa`;
  - `Colocar` usa as rodas assentadas;
  - `DegrauNaHora` não pula quando há rampa à frente;
  - reset no montar e no soltar.
- `Scripts/GTA4/Corpo/QuedaBicicleta.cs`: não mede batida com o skate ou a bike na rampa.

As cópias datadas de antes estão em `tools/pedidos_2026-11-22/t32_rampa/antes/` (rodadas de 02:43 a 03:15). Os scripts de aplicação são `aplicar.py`, `aplicar2.py` e `aplicar5.py`; as rodadas 3, 4 e 6 foram trechos inline sem script, com as cópias `*_r3/_r4/_r6.cs`. Não mexi no ProjectSettings nem na cena.

## Prova no Play (cidade por setores, Continuar sem gravar, mundo livre)
Teste: `tools/ue/rs/t32_rampa_teste.cs`, rodado por `tools/pedidos_2026-11-22/t32_rampa/rodada.sh`.
- Com "W" o veículo segura a tecla de verdade desde 10 a 14 m antes e solta no pé. Com "vel" ele começa a 3 m com a velocidade dada.
- A **folga rodas × malha** de cada roda é medida a cada quadro com um leque de raios a partir do centro da roda, no plano dela. Negativo quer dizer dentro da malha.

| teste (versão final) | v no pé | altura alcançada (origem) | v no alto | desceu e voltou | v ao voltar ao chão | folga rodas×malha na rampa |
|---|---|---|---|---|---|---|
| skate, W | 6,49 m/s | 0,97 m | 1,48 m/s | SIM | 6,24 m/s | −0,1 … +2,5 mm (13 quadros) |
| skate, W+Shift | 8,34 m/s | 1,56 m (até a borda de cima) | 0,18 m/s | SIM | 7,96 m/s | −4,7 … +2,7 mm; 1 quadro no pé com 38 mm |
| skate, 5 m/s | 4,33 m/s | 0,52 m | 0,17 m/s | SIM | 4,01 m/s | −0,7 … +2,3 mm |
| skate, rampa sul, 6 m/s | 5,30 m/s | 0,74 m | 0,57 m/s | SIM | 5,03 m/s | −0,6 … +2,7 mm |
| bike, W | 4,33 m/s | 0,61 m | 0,93 m/s | SIM (meia-volta no alto) | 4,23 m/s | −3,5 … +2,0 mm (28 quadros) |
| bike, W+Shift | 11,0 m/s | 2,14 m (passou do lábio: no ar acima dele, girou 180°) | — | SIM | 11,8 m/s | −3,5 … +1,7 mm; 1 quadro com −10 mm a 9,9 m/s |
| bike, rampa sul, 6 m/s | 5,16 m/s | 0,79 m | 0,88 m/s | SIM | 4,93 m/s | −3,4 … +4,9 mm |

- A velocidade cai na subida e volta igual na descida (perde só o atrito), como num half-pipe. A altura bate com v²/2g, usando a gravidade do jogo de 22 m/s².
- Nenhum teste atravessou a rampa nem travou. Os dados por quadro estão em `tools/pedidos_2026-11-22/t32_rampa/medidas/*_quadros.csv`. Os logs (com o colisor e o perfil da rampa) estão em `*_log.txt`. Final do skate: `g_*`; final da bike: `f_*`.
- **Fotos** em `production/qa/evidence/pedidos_2026-11-22/t32_rampa/`, tiradas de lado a cada 0,2 s na rampa:
  - `g_skate_leste_W_10_SEQUENCIA.jpg`, `g_skate_leste_WS_14_SEQUENCIA.jpg` e `g_skate_sul_vel_6_SEQUENCIA.jpg`;
  - `f_bike_leste_W_10_SEQUENCIA.jpg`, `f_bike_leste_WS_14_SEQUENCIA.jpg` e `f_bike_sul_vel_6_SEQUENCIA.jpg`;
  - as fotos soltas `g_*_NN.png` e `f_*_NN.png`;
  - antes: `antes_*`.
- **Save do Eduardo:** foi copiado antes e conferido depois. O md5 continua 5e2f9d401ff689a8586e90df1911060b (`cmp` igual).

## O que sobrou
- **Dois quadros isolados fora do limite de 2 cm:**
  - skate a 8,3 m/s no quadro do pé: 38 mm fora da malha, um quadro só;
  - bike a 9,9 m/s: 10 mm dentro da malha, um quadro só.
  - Em velocidade normal ficou tudo entre −4,7 e +4,9 mm.
- **Animação:** nas rampas o corpo usa a pose de andar (skate) ou de pedalar com os pedais na horizontal (bike), alinhada perpendicular à superfície. Não há animação nova de agachar no fundo da curva nem de kickturn.
- **Rodada 3 sem a trava de código:** a edição do alcance do `DegrauNaHora` (Pedalar.cs) foi feita sem a `tools/.trava_codigo`, mas com a `tools/.trava_unity` na mão, e a cópia de antes foi guardada (`*_r3.cs`).
- **Sem commit e sem build**, como manda a regra (fica com o coordenador). A linha T32 foi apagada de `tools/.fila_unity.txt` e a trava foi solta às 03:21.
