# t16 — "Os cara em pé em cima do banco" (12/11/2026)

**APLICADO 13:25** (2 edições mínimas em .cs, compilado com 0 `error CS`, editor fora do Play).
**Status: APLICADO — AGUARDA A PROVA NO PLAY DO COORDENADOR** (`tools/ue/rs/t16_prova.cs`, ver abaixo).
Ainda não tenho as fotos de perto (dia e noite) porque não peguei a trava do Unity entre 11:05 e 15:55.

## O que o Eduardo pediu
Imagem `tools/agentes_12-11/imagens/t16_npc_em_pe_no_banco.png`: praça de piso intertravado à noite, com um morador em pé em cima
do banco de madeira (ao lado da lixeira azul) e outro em cima de outro banco.

## Causa (medida no Play com `tools/ue/rs/t16_diag.cs`, só leitura, no Play de outros agentes; arquivos `diag_*.txt` nesta pasta)
Achei duas causas que se somam:

1. **O pé usava o assento do banco como se fosse chão.** Está em `Scripts/Avatar/PesNoChaoNpc.cs`, no `Folga` (antiga linha 84).
   O raio de cada pé sai 1,2 m acima e para no primeiro colisor; o pé mais "enterrado" levanta o corpo inteiro.
   - Quem está sentado fica com a raiz no x/z do assento. Os pés da pose ficam em cima do banco, então o corpo subia até o assento.
   - Medido às 12:54 (`diag_125446.txt`): **4 de 4 sentados** tinham o corpo levantado de **+0,41 a +0,81 m**, com o quadril a 1,04–1,57 m do chão, em cima de `Banco_034`, `Banco_036` (o da `Lixeira_016`), `Banco_passeio_006` e `Banco_031` (Bairro_Praca).
   - Os mesmos 4 tinham a pose de pé, com passo e pés ±0,16 m. Eram moradores longe da câmera (dcam ~100 m, fora da tela), onde a pose fica parada.
2. **O NavMesh passava por cima dos bancos.** Os bairros são assados com degrau `agentClimb = 0,45` e os assentos têm 0,36–0,48 m.
   - Medido: havia **NavMesh em cima do assento em 23 de 108 lugares de banco**.
   - Por isso o pedestre podia subir e andar por cima do banco.

## O que fiz (edição mínima, com trava de arquivo; cópias de antes em `antes/`)
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs`
  - O raio do pé passa por `ChaoSemMovel`.
  - Um colisor de banco, mesa ou lixeira (nome dele ou de até 2 pais) que esteja mais de `MOVEL_ACIMA = 0,2 m` acima da base do morador não vale como chão. Nesse caso o raio continua por baixo dele.
  - O que é móvel fica guardado por colisor, então o custo é o mesmo raio de antes, com cache.
  - Escada, rampa, laje e elevador continuam iguais, porque o motor do morador sobe junto.
- `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/LugaresCidade.cs`
  - Cada banco reconhecido ganha um `NavMeshObstacle` de caixa (caixa das malhas) com recorte (`carveOnlyStationary`), filho do LugaresCidade.
  - O NavMesh sai de cima do banco e o pedestre contorna.
  - Quem vai sentar continua chegando pela frente: a chegada fica 0,45 m à frente do banco.

## Medição ANTES → DEPOIS (o código novo já rodou no Play de outros agentes, que foi compilado depois das 13:25)
| medida | antes (12:52–12:54) | depois (13:53–15:46) |
|---|---|---|
| NavMesh em cima do assento | 23 de 108 lugares | **0 de 108** (vários censos) |
| sentado levantado em cima do banco (ajuste do quadril) | 4 de 4, de +0,41 a +0,81 m | **0**. O sentado medido às 13:56 (`Morador da cidade 94`, Banco_passeio_016) tinha ajuste −0,01 m |
| morador com o pé apoiado em cima de banco/mesa/lixeira | 4 | 0 nos censos de depois. O único sinalizado é falso positivo: passada na escada da Vila |

## Falta (vai na prova do coordenador)
- Fotos de perto, de dia e de noite, do banco da lixeira (Banco_036), de outro banco (Banco_passeio_006) e de um morador sentado de frente e de lado.
- Medida de perto do quadril sobre o assento e dos pés no chão.
- A pose sentada só foi medida de longe (pose parada). De perto (até 45 m) a animação "sentado" tem que tocar: conferir na foto.
  - Se de perto ele aparecer de pé no lugar do assento, a causa é a pose sentada que não toca (Personagem/LodPersonagens).
  - Nesse caso o próximo passo é nesse ponto, e não no banco.

## Prova (FASE B): `bash rs.sh t16_prova.cs 60` dentro do Play com a cidade carregada
- Roda sozinha por ~5 min, numa corrotina.
- Põe 15h e mede a cidade, depois fotografa o Banco_036 (lixeira), o Banco_passeio_006 e o morador sentado mais perto (frente e lado). Repete às 21h30.
- Volta a hora de antes e devolve a câmera.
- Relatório em `tools/agentes_12-11/t16_npc_banco/prova_resultado.txt` (termina com "FIM").
- Fotos em `tools/agentes_12-11/t16_npc_banco/fotos/t16_*.png`.
- Não entra nem sai do Play, não grava cena nem .cs e não mexe no save.
- Teleporta o jogador: rodar quando for a vez do t16.

**Compilação do script de prova:** ainda não confirmada. O editor parou de responder das 15:56 às 16:27 (o12c entrando na cidade).
- Antes da prova, rode `bash rs.sh t16_prova_compila.cs 60`. É o mesmo código, mas devolve "compila ok" sem executar.
- Se aparecer `error CS`, me chame. Não rode o `t16_prova.cs` nesse caso.

## Arquivos
- Alterados: `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs`, `PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/LugaresCidade.cs`
- Antes: `tools/agentes_12-11/t16_npc_banco/antes/`
- Scripts: `tools/ue/rs/t16_diag.cs` (diagnóstico, só leitura), `tools/ue/rs/t16_prova.cs`, `tools/ue/rs/t16_olhar.cs`, `tools/ue/rs/t16_hora.cs`
- Save: não entrei em Play, então não houve teste com o save.
  - `jogador.json` nesta pasta é só a cópia de 11:07 e não deve ser devolvida.
- Aviso: `git status` mostra ProjectSettings modificados (NavMeshAreas, Quality etc.), mas não fui eu, porque não abri Play.
- Trava: t14 segurou a trava das 11:05 até ~11:52 (> 25 min). o12d segurou das 14:55 às 15:45.

## Fase B (22:00) — veredito: PASSOU (avaliado 12/11 ~23:30)
- Prova: `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t16_npc_banco/prova_resultado.txt`.
  - NavMesh em cima do assento: **0 de 108** bancos, nos 4 censos (dia e noite). Antes eram 23 de 108.
  - Moradores com o pé em cima de banco, mesa ou lixeira: **0** nos 4 censos. O censo pega todo AgendaNpc com animator ativo,
    de 24 a 30, e não só os que estão na tela. Antes eram 4 de 4 sentados.
  - Sentado medido de dia (Morador da cidade 33, anim=sentado, frente e lado):
    - dedos dos pés a 0,020–0,024 m do Praca_piso, TOCA COLISOR;
    - resíduo 0,000.
- Fotos:
  - `D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t16_npc_banco/fotos/t16_dia_sentado_frente.png`: menina sentada no banco, com os pés no chão. Ninguém em pé no banco.
  - `t16_noite_sentado_frente.png`: morador em pé NA FRENTE do banco, no chão.
- Ressalvas:
  - O cartão "Clique para jogar" cobre o centro das fotos do Banco_036 (o da lixeira).
  - À noite o "sentado mais perto" escolhido estava de pé (anim=espera/andar), então falta foto de alguém sentado à noite.
  - Os números são diretos e cobrem o defeito pedido. Isso não reprova.
- O diálogo aberto não muda NavMesh nem PesNoChaoNpc, então o resultado vale.
- Rodada 2: não precisa. Se o coordenador quiser fotos limpas, basta pôr `revisaoFotos=true` no Jogo (por reflexão) antes das fotos, como nas prova2 do t15/t26.
