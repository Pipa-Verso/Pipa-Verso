# T11 — Sons da cidade equalizados (18/11/2026)

Pedido do Eduardo: "Tá muito poluído os barulhos da cidade… muito barulho de pássaro estourando, gente gritando e crianças gritando; tudo o que for ruído pode baixar bastante."

## Causas (medidas, não suposição)
1. **Bichos "estourando" por causa do Normalize do Unity.** Os clipes de bicho são estéreo, e a importação força mono com Normalize ligado, o que joga o pico de cada um a 0 dBFS. Medido no Play, com o clipe tocando sozinho a volume 1:
   - galinha: o arquivo tem pico de −8,3 dBFS e saía a **−3,0 dBFS** no jogo;
   - miado: o arquivo tem pico de −19,3 dBFS e saía a **−3,4 dBFS** no jogo (+16 dB).

   A galinha cacarejava a 0,45 a cada 4–10 s. As vozes (Voices-Essentials e as 1028 falas dos NPCs) já são mono, e o Normalize não mexe nelas (falas: −11,1 no arquivo e −11,0 no jogo), então não foram reimportadas.
2. **O som não sumia com a distância.** O rolloff `Logarithmic` do Unity para de atenuar em `maxDistance`, então toda voz de morador ficava a cerca de −22 dB em qualquer distância. A cidade inteira falava, tossia e gritava junto.
3. **A gritaria das crianças era o som mais alto da praça:** laço "Crowd – School excursion" a 0,55, cheio até 8 m e audível até 70 m. Na Vila e na Praça tinha −33 dB RMS, acima do ambiente (−37 a −42).
4. **O laço de ambiente tem piados com 23 dB de pico sobre o RMS.** São os "estouros" curtos.
5. Não havia AudioMixer nem limitador. Nada impedia o acúmulo de briga, buzina e vozes de passar de 0 dBFS.

## O que mudou
- **Mixer novo** `Assets/PipaVerse/Resources/Audio/MixerPipaVerse.mixer`:
  - grupos do Master: Ambiente, Animais, Vozes, Efeitos, Dialogo, UI, **Musica (para a T9)** e **Veiculos (para a T13)**;
  - Compressor no Master (−6 dB, 2/120 ms);
  - uso: `MixSom.Por(fonte, MixSom.Grupo.Musica)` (ou `.Veiculos`).
- **`Scripts/Audio/MixSom.cs`** (novo, estático):
  - grupos do mixer;
  - `Rolloff(min, max)` realista: cai 6 dB a cada dobro da distância e SOME em max;
  - `PodeGente`: no máximo 2 vozes, gritos ou tosses de morador juntos, com 0,7 s entre um e outro. Quem está a até 5 m do jogador sempre fala (conversa) e quem passou de 24 m não toca;
  - `AjustesSom`, os números lidos de `Resources/ajustes_som.json` (novo).
- **`Scripts/Audio/LimitadorSaida.cs`** (novo MonoBehaviour): limitador de pico no AudioListener, com teto de −1,5 dBFS. O SonsCidade põe ele no ouvinte. Pega também o que passa pelo mixer (provado abaixo).
- **`SonsCidade.cs`** (edições pontuais):
  - **Volumes antes → depois:**

    | Som | Antes | Depois |
    |---|---|---|
    | Ambiente do dia | 0,32 | 0,20 |
    | Pássaros | 0,22 | 0,07 |
    | Grilos | 0,22 | 0,12 |
    | Crianças | 0,55 (8–70 m) | 0,20 (6–40 m, some) |
    | Cão | 0,7, a cada 9–22 s | 0,3, a cada 18–40 s, até 35 m |
    | Galinha | 0,45, a cada 4–10 s | 0,3, a cada 10–22 s |
    | Gato (o arquivo já caiu ~16 dB sem o Normalize) | 0,5 | 0,5 |
    | Tosse/riso de morador | 0,5, a cada 10–22 s | 0,22, a cada 20–45 s, com limite de gente |
    | Grito no golpe | 60% a 0,6 | 35% a 0,4 |
    | Gemido de quem apanha | 0,75 | 0,45 |
    | Susto da plateia | 0,5, todos juntos | 0,25, com limite de gente |
    | Sair da água (2 clipes vêm saturados) | 0,6 | 0,35 |

  - **Grupos e rolloff:** todos os sons soltos usam o rolloff que some e vão para o grupo certo. Motor e buzina só foram ligados ao grupo Veiculos; volumes e rolloff do motor ficaram com a T13.
- **`VozNpc.cs`:**
  - fala dos moradores de 0,9 para 0,7 (criança ×0,8);
  - alcance de 2,5–30 m (log, nunca sumia) para 2,5–22 m, sumindo;
  - grupo Vozes;
  - limite de gente: quando a fala é barrada, só o balão aparece.
- **`Editor/BancoSonsGerar.cs`:**
  - bichos (cão, gato, galinha e pombo) sem Normalize;
  - laços tratados: `Assets/PipaVerse/Audio/Ambiente/{cidade_dia_eq,passaros_eq,criancas_eq}.ogg`. Agudos −5 a −7 dB (onde estão o piado e o grito), picos comprimidos e limitados, mesmo RMS. O pico caiu de −7 para −16, de −12 para −24 e de −7 para −15 dBFS. Gerados com o ffmpeg a partir dos próprios clipes grátis do projeto (`tools/pedidos_2026-11-18b/t11_sons_cidade/tratar_ambiente.py`). Nada baixado de fora.
  - `Resources/BancoSons.asset` regenerado: só mudaram as 3 referências de laço.
- **Mantidos audíveis e sem mudança:** Digo (VozDigo), diálogo, UI e moedas (só foram ligadas ao grupo UI), "tec" e "plim" do corte de linha, passos e golpes do jogador, e o latido da perseguição.

## Prova no Play (por setor, 11h, sem chuva, ouvinte na cabeça do jogador)
Gravação da saída do AudioListener: 20 s da mistura mais 7 s de cada grupo em solo. Os arquivos estão em `production/qa/evidence/pedidos_2026-11-18b/t11_{antes,depois}_{vila,praca,centro}.{wav,txt}`. Os wav foram conferidos também fora do Unity.

| Ponto | Mistura RMS antes → depois | Pico antes → depois | Crianças em solo (RMS) | Bichos em solo (pico) |
|---|---|---|---|---|
| Vila (−26; −26) | −27,9 → **−37,0** dBFS | −2,7 → **−14,0** | −33,8 → −38,3 | — |
| Praça do Vento (775; 36) | −25,9 → **−38,0** dBFS | −2,7 → **−17,1** | −33,2 → −38,5 | −5,0 (galinha) → nenhum estouro |
| Centro (371; 371) | −34,6 → **−43,5** dBFS | −12,4 → **−24,5** | — | — |

- O ambiente em solo ficou entre −43 e −47 dB RMS, com pico de −27 a −33 dBFS, em vez de −18 a −23. Os estouros dos piados acabaram.
- **Nenhuma amostra passou de −1 dBFS** em nenhuma gravação.
- O limite de gente funcionou nas três gravações do depois: 10 vozes liberadas e 34 barradas.
- **Teste de estresse:** 8 pancadas juntas, cada uma com pico de cerca de 0 dBFS, pelo grupo Efeitos do mixer. Na entrada do limitador havia **+1,6 dBFS**; na saída, **−1,5 dBFS** (redução de 3,1 dB). O limitador pega a mistura do mixer.
- **Bichos tocando sozinhos a volume 1, antes → depois:** galinha de −3,0 para −17,5 dBFS e miado de −3,4 para −27,7 dBFS.
- **Save do Eduardo:** md5 5e2f9d401ff689a8586e90df1911060b, conferido com `cmp` depois de cada Play. O `.bak` ficou intacto. Os testes rodaram com `sem_gravar` e `com_gravar` no fim.

## Achado para o coordenador
No Play de teste (Abertura → Continuar → `db_modo_livre`), a **CameraPrincipal com o AudioListener ficou parada em ~(5; 1,3; 59)** e não seguiu o jogador teleportado (tela=Jogo, timeScale 1). Por isso o gravador desliga esse ouvinte e usa um ouvinte de teste na cabeça do jogador. Não investiguei se isso acontece no jogo normal. Se acontecer, o Eduardo ouve a cidade de um ponto fixo.

## Para a T9 e a T13 (coordenação)
- Use `MixSom.Por(src, MixSom.Grupo.Musica)` e `MixSom.Grupo.Veiculos`. Para sons 3D que devem sumir longe, use `MixSom.Rolloff(src, min, max)`.
- Os laços de motor (`Vehicle_*`) também vêm com Force To Mono e Normalize (pico a 0 dBFS). Fica a cargo da T13.
- Edições pontuais em SonsCidade com a `tools/.trava_codigo`. Nada da T9 ou da T13 foi sobrescrito: as âncoras estavam todas intactas às 16:06.

## Ferramentas e cópias
- Cópias de antes: `tools/pedidos_2026-11-18b/t11_sons_cidade/antes/`.
- Ferramentas na mesma pasta: `aplicar.py` (patch reaplicável), `medir_clipes.py`, `tratar_ambiente.py`.
- Scripts do editor: `tools/ue/rs/t11_gravar.cs`, `t11_pico_voz.cs`, `t11_estresse.cs` e `t11_criar_mixer.cs`.

## Sobrou
- O limitador só está na ReeloCity (o SonsCidade só existe lá). O Quarto e a Abertura não têm limitador.
- A chuva e a trovoada não foram mexidas. A "Thunder strikes 30 second loop" vem saturada no arquivo (5340 amostras) e só toca na tempestade.
- O Eduardo ainda precisa ouvir no jogo. Sem commit e sem build.
