# Item 5: quarto único ("Quarto depois") desde a 1ª cena. ANÁLISE (fase só de leitura)

Agente L05, 01/12/2026. Nada foi corrigido. O Unity e o Blender não foram abertos. Gravei arquivos só nesta pasta.

## 1. O pedido

Eduardo (verbatim): "O quarto ta mudando antes dele girar o carretel e depois, eu quero que mude isso, vai ser só um quarto que
é o quarto desse vídeo "C:\Users\Usuário\Desktop\Quarto depois.mp4" o jogo já começa nesse quarto e o quarto não muda nunca, sei
que tinha tomado uma decisão que seriam dois quartos antes, mas agora quero mudar, tem que ser somente o segundo quarto desde a
primeira cena do jogo."

## 2. O que os vídeos mostram

Tirei 2 quadros por segundo, com 960 px de largura (`extrair.py`), e gravei em `quadros_antes/` e `quadros_depois/`. O q_0001 é o
instante 0,0 s.

**"Quarto antes.mp4" (27,4 s): este é o quarto que deve deixar de existir. É o `Interior_prologo_adulto`.**
- q_0001 (0 s): pausa dentro do quarto moderno. Aparecem o guarda-roupa branco de portas ripadas, a persiana preta e o PC na
  escrivaninha.
- q_0008 a q_0015 (3,5 a 7 s): narração "Procurando outra coisa, você acha uma caixa antiga no fundo do armário.". A cena está em
  1ª pessoa, olhando para baixo. Aparecem a caixa de papelão com papel de seda, a foto no chão, a cadeira de escritório, a cama de
  casal cinza e o piso de madeira clara.
- q_0030 (14,5 s): a câmera chega perto da caixa.
- q_0038 (18,5 s): as mãos giram o carretel riscado (animação girar_carretel).
- q_0045 (22 s): a tela fica toda branca (o FadeBranco).
- q_0055 (27 s): pausa, e o quarto já é outro, o da criança.

**"Quarto depois.mp4" (11,4 s): este é o quarto que vai ficar. É o `Interior_prologo_crianca` (Quarto_Crianca.glb).**
- q_0001 (0 s): pausa. Aparecem a janela com grade e veneziana, o abajur de cúpula florida, o despertador e a porta de madeira.
- q_0006 a q_0017 (2,5 a 8 s): narração "Você abre os olhos no seu antigo quarto.". A cena está em 3ª pessoa. Aparecem a cama de
  solteiro com colcha verde, a pipa laranja na parede, a prateleira com a bola, a mesinha com o caderno sob a janela, o
  guarda-roupa de madeira com espelho e o piso vermelhão.

Conclusão: hoje o Prólogo mostra o quarto do adulto da 1ª cena até o branco do carretel, e só depois disso entra o quarto da
criança. O Eduardo quer apenas o quarto da criança, do primeiro quadro até a porta.

## 3. Como a troca acontece hoje (onde procurei)

Procurei em `Assets/PipaVerse/Scripts` (Grep), na cena `Assets/PipaVerse/Cenas/Quarto.unity` (li o texto com
`hierarquia_cena.py`), nos nós dos `.glb` (`nomes_glb.py`), em `ReeloCity.unity` (grep), no git log, nas memórias e na cópia
`D:\Pipa Verse\PipaVerse-Web`.

### Cena `Quarto.unity`
É a cena própria do Prólogo desde o commit 131034293, de 06/11. Por dentro, `Interiores` tem as duas salas:

| Sala | Linha no .unity | Estado | Conteúdo |
|---|---|---|---|
| `Interior_prologo_adulto` | 20789 | ativa | 230 objetos: `cena/` com 218 objetos que usam as malhas de `Quarto_Adulto.glb` (148 renderers), mais `Carretel_v3` (6 malhas de `carretel_v3.glb`), `entrada`, `luz0`, `luz1` e `luz2` |
| `Interior_prologo_crianca` | 12687 | inativa | 80 objetos: `cena/` com 76 objetos de `Quarto_Crianca.glb` (51 renderers), `entrada`, `luz0` e `luz1` |

As peças do enredo da Cena 1 estão todas na sala do adulto:
- a caixa: `Interior_prologo_adulto/cena/Caixa_Fundo`, `Caixa_Lado_A..D` e `Caixa_Aba_A/B`;
- o papel de seda: `Papel_Seda_0..3` e `Papeis`;
- as fotos: `Foto_Equipe` e `Foto_0..3`;
- o carretel: `Interior_prologo_adulto/Carretel_v3`.

O `Quarto_Crianca.glb` NÃO tem caixa, foto nem carretel. Os nós dele são: Cama_Solteiro_Abajur, Espelho, GuardaRoupa(_Divisao),
Caderno, Mesa, Janela, Porta, Pipa_Parede, Prateleira, Bola, Banquinho, paredes, piso e teto.

`ReeloCity.unity` não tem mais nenhuma sala do Prólogo (0 ocorrências de "Interior_prologo").

### Código: `Assets/PipaVerse/Scripts/JogoPrologo.cs`
- `:60-64` `SalasDoPrologoAqui()` e `:67-73` `EntradaDoQuarto()` procuram a sala `Interior_prologo_adulto`.
- `:177` `IniciarPrologo()` chama `EntrarSalaPrologo("prologo_adulto")` e liga a 1ª pessoa com `pitch -0.6`, para que a caixa
  apareça logo de cara. **É aqui que o jogo começa no quarto errado.**
- `:185-206` `EntrarSalaPrologo()` desliga a sala anterior (`:187`), liga a nova, prende a câmera nela (`CameraInterior`),
  teleporta para `entrada` e aplica a luz, o brilho das lâmpadas, os espelhos e a foto da equipe. O comentário em `:193` diz
  "trocar de quarto (adulto → criança) troca a caixa".
- `:617-631` `Cena1()` cria o ponto de E em `Caixa_Fundo` e diz as falas "O barulho some. Sem saber como, você está no seu
  quarto." e "Procurando outra coisa, você acha uma caixa antiga no fundo do armário.".
- `:633-640` `Vibracoes()` faz um laço que só roda enquanto `salaPrologo.name.EndsWith("adulto")`.
- `:642-668`: AbrirCaixa leva a OlharFoto (ponto de E em `Foto_Equipe`), e OlharFoto cria o ponto de E em `Carretel_v3`.
- `:670-684` `GirarCarretel()`: **no meio do branco, em `:680`, `EntrarSalaPrologo("prologo_crianca")` é a troca de quarto.** Na
  mesma linha de execução, `rig.primeiraPessoa = false` e depois vem `Cena2`.
- `:702-710` `Cena2()` diz "Você abre os olhos no seu antigo quarto." e cria os pontos de E (espelho, guarda-roupa, caderno e
  porta).
- `:789` `TesteNoQuartoCrianca` depende do nome da sala, `EndsWith("crianca")`.
- `:533` `AbaixarBrilhoLampadas` trata o material `Tela_Notificacao`, que só existe no celular do quarto do adulto.

### Código: `Assets/PipaVerse/Scripts/JogoPrologoCarretel.cs`
- `:49` `PecaDaSala("Carretel_v3")` e `:65/:85` usam `salaPrologo`. A animação é relativa aos pés e ao carretel, e não ao quarto.
  Ela foi conferida contra a caixa, as abas e a cama de casal do quarto do adulto (`tools/agentes_21-10/T02_girar_carretel/v4/
  conferir_quarto.py`).
- `PegarFoto` (pegar_foto_chao, em JogoPrologo.cs) também foi aprovada com a foto no chão do quarto do adulto.

### Testes
- `TesteGuardaRoupa.cs:66-82` espera `TesteNoQuartoCrianca` para saber que o carretel já passou. Com um quarto só, essa condição
  fica verdadeira logo no começo e o teste passa a mentir.
- `TesteQuarto.cs:74` usa `TesteNoQuarto`. Esse continua valendo.

### Assets do quarto do adulto
- `Assets/PipaVerse/Cenario/Prologo/Quarto_Adulto.glb`: 23,2 MB, 220 nós, 38 imagens.
- `Assets/PipaVerse/Cenario/Prologo/Comprimido/Quarto_Adulto/`: 49 materiais `*_compr.mat`. A cena aponta para eles 148 vezes.
- `Assets/PipaVerse/Texturas/Prologo/PC_Tela_Menu_cor.png` e `PC_Tela_Menu_emissiva.png`: a tela do PC, do commit 25be1222b.
  Nenhum outro material usa essas duas texturas.
- Texturas extraídas em `Assets/PipaVerse/TexturasGlb/`: 37 são usadas pelos materiais do adulto. Pelo `texturas_adulto.py`, 31
  delas (15,4 MB) só aparecem no adulto. As outras 6 são compartilhadas (Casa_G129, CasasFavela e a parede amarela do
  Quarto_Crianca) e NÃO podem ser apagadas.
- A mesma coisa existe na cópia da build `D:\Pipa Verse\PipaVerse-Web\Assets\PipaVerse\Cenario\Prologo\`, que também tem o
  `Quarto_Adulto.glb`.

## 4. O que corrigir, exato

O caminho é alterar o que já existe. Não é para criar sistema novo.

### 4.1 Levar as peças do enredo para o quarto da criança. Primeiro no Blender, com a aprovação do Eduardo
A caixa, as fotos e o carretel precisam existir no quarto que fica. Hoje as malhas da caixa e das fotos vêm de dentro do
`Quarto_Adulto.glb`. Se elas forem só mudadas de pai no Unity, apagar o glb do adulto quebra essas malhas. Por isso:

1. Em `cenarios/prologo/Prologo_Quartos.blend`, separar a caixa, o papel de seda, as fotos e o carretel. São estes nós:
   `Caixa_Fundo`, `Caixa_Lado_A..D`, `Caixa_Aba_A/B`, `Papel_Seda_0..3`, `Papeis`, `Foto_Equipe` e `Foto_0..3`. Exportar só eles
   num glb pequeno (proposta: `Cenario/Prologo/Caixa_Prologo.glb`). Isso mantém intacto o `Quarto_Crianca.glb` aprovado.
2. Posicionar a caixa no chão livre do quarto da criança: o vão entre o guarda-roupa, a cama e a mesinha que aparece em q_0017 do
   vídeo "depois". A foto vai ao lado da caixa, e o `Carretel_v3` vai na mesma posição relativa à caixa que tem hoje.
3. **Conferir as duas animações aprovadas nesse lugar novo**, pegar_foto_chao e girar_carretel, em todos os quadros. As leis do
   CLAUDE.md valem aqui: `Biomecanica`, nenhum membro dentro da cama, da mesa, do banquinho ou do guarda-roupa, e pé×objeto
   ≤ 1 mm. A ferramenta é o `conferir_quarto.py` da T02, apontado para as peças do quarto da criança. O quarto da criança é
   menor, então precisa de cerca de 1,2 × 1,2 m livres na frente da caixa.
4. Mostrar ao Eduardo no Blender. Só depois do "aprovado" vai para o Unity.

### 4.2 Cena `Quarto.unity` (Unity, só com a ordem dele e com a trava)
- Colocar dentro de `Interior_prologo_crianca` a caixa/fotos (do glb novo) e o `Carretel_v3` (é o mesmo `carretel_v3.glb`, basta
  mudar o pai para `Interior_prologo_crianca`).
- Deixar `Interior_prologo_crianca` ativa no arquivo da cena. Hoje ela está inativa e a do adulto está ativa.
- A `entrada` do quarto da criança precisa de um yaw que deixe a caixa à vista com o pitch −0,6 da 1ª pessoa. O jeito é ajustar a
  `entrada` existente ou posicionar a caixa na frente dela. Não é para criar uma segunda entrada.
- **APAGAR o GameObject `Interior_prologo_adulto` inteiro** (230 objetos: cena, luzes, entrada).

### 4.3 `JogoPrologo.cs`
- `:63` e `:70`: trocar `"Interior_prologo_adulto"` por `"Interior_prologo_crianca"`.
- `:177`: trocar `EntrarSalaPrologo("prologo_adulto")` por `EntrarSalaPrologo("prologo_crianca")`. A 1ª pessoa e o `pitch -0.6`
  ficam como estão, porque a Cena 1 continua em 1ª pessoa.
- `:677-682` `GirarCarretel`: no `meio` do branco, **remover `EntrarSalaPrologo("prologo_crianca")`**. Ficam o
  `SoltarCarretel()`, que devolve o carretel ao chão, e o `rig.primeiraPessoa = false`. O branco continua, porque é a passagem
  da memória adulto→criança. O Eduardo pediu só que o quarto não mude, então o branco não é para tirar.
- `:635` `Vibracoes`: trocar a condição `salaPrologo.name.EndsWith("adulto")` por uma marca que acaba no carretel. O
  `StopCoroutine` em `:673` já existe. Com só a troca do nome, o laço tocaria para sempre.
- `:789` `TesteNoQuartoCrianca`: passar a significar "a Cena 2 começou" (uma marca ligada no `Cena2()`), e não mais o nome da
  sala.
- `:193`: apagar o comentário "trocar de quarto (adulto → criança)". `:533`: apagar o caso `Tela_Notificacao`, que era só do
  celular do adulto.
- Falas: "Sem saber como, você está no seu quarto." (Cena 1) e "Você abre os olhos no seu antigo quarto." (Cena 2) continuam
  coerentes com um quarto só, porque a Cena 2 é o despertar na memória. **Não mexer nelas**, porque ele não pediu (lei "só o que
  ele mandou").
- Atualizar o resumo do topo (`:17-18`): "no quarto do presente" passa a ser "no antigo quarto".

### 4.4 `JogoPrologoCarretel.cs`
Só os comentários de `:6` e `:21` ("quarto do ADULTO", "antes de trocar de quarto"). A lógica não muda.

### 4.5 `TesteGuardaRoupa.cs:66-82`
Passa a esperar a nova marca da Cena 2 em vez do nome da sala. Hoje esse teste daria um falso OK.

### 4.6 APAGAR, porque o quarto foi substituído (lei: substituído = apagado)
Antes de apagar, fazer uma cópia datada da cena e do `JogoPrologo.cs`. Os itens:
- `Interiores/Interior_prologo_adulto` na `Quarto.unity`.
- `Assets/PipaVerse/Cenario/Prologo/Quarto_Adulto.glb` e o `.meta` (23,2 MB).
- `Assets/PipaVerse/Cenario/Prologo/Comprimido/Quarto_Adulto/` inteira, com o `.meta` (49 materiais).
- `Assets/PipaVerse/Texturas/Prologo/PC_Tela_Menu_cor.png` e `PC_Tela_Menu_emissiva.png`, com os `.meta`. Se a pasta ficar
  vazia, apagar a pasta e o `.meta` dela.
- As texturas de `TexturasGlb/` que ficarem órfãs. **Rodar o `texturas_adulto.py` de novo DEPOIS** de criar o `Caixa_Prologo`,
  porque algumas das 31 "só do adulto" são da caixa, do papel de seda e das fotos e passam a ser usadas pelo glb novo. Apagar só
  as que continuarem sem uso nenhum.
- Os mesmos arquivos na cópia `D:\Pipa Verse\PipaVerse-Web\Assets\PipaVerse\Cenario\Prologo\...`. O sincronizar só copia e não
  apaga. Se o glb velho ficar lá, ele volta na build (é a regressão que a lei de 01/12 proíbe).
- NÃO apagar: `Quarto_Crianca.glb`, `carretel_v3.glb`, `Comprimido/Quarto_Crianca`, `Comprimido/carretel_v3`, nem as 6 texturas
  compartilhadas.
- Arquivos do Blender (`Prologo_Quartos*.blend`, que têm os dois quartos): ficam como fonte. Apagar backups grandes só se ele
  disser.

## 5. Como combinar com o item 4 (o save sempre começa no quarto e o baú fica no quarto)

- Hoje `TelaAbertura.cs:138-146` manda Começar e Começar de novo para a `Quarto` e manda Continuar para a `Quarto` só enquanto o
  `prologoConcluido` for falso. Depois disso, Continuar vai para a CIDADE.
- Hoje a casa do jogador na cidade (`ReeloCity.unity`, `Interiores/Interior_casa` na linha 354421, `Casa_G129.glb`) tem o seu
  próprio quarto, com o baú (`Bau_*`). Ele é **uma cópia do Quarto_Crianca com os móveis rearranjados** (`tools/historia/casa/
  arrumar_quarto.py`, 16/10: a mesa foi para a parede da porta e a cama foi para a parede da janela). Ou seja, já existem dois
  "quartos da criança" diferentes.
- Para valer o "quarto não muda nunca" junto com o item 4, o quarto onde o save começa precisa ser **o mesmo quarto "depois"**,
  com o mesmo layout do vídeo. Isso pede uma decisão do coordenador e do agente do item 4:
  - (a) Continuar abre a cena `Quarto` (o quarto único, que já carrega leve, conforme a LEI "carregar por partes"). O baú
    (`Bau_*` do Casa_G129) entra nesse quarto, e a porta leva à rua como no fim do Prólogo. Nesse caso, o quarto de dentro da
    `Interior_casa` fica duplicado e vira candidato a APAGAR. É a opção mais coerente com os dois pedidos.
  - (b) O save começa no `Interior_casa` da cidade. Nesse caso, o quarto dessa sala tem que ficar idêntico ao "depois" (mesmo
    layout). Hoje ele não está.
- Nas duas opções, as mudanças deste item 5 (uma sala só, nenhuma troca no carretel, o adulto apagado) servem como estão. Não
  conflitam com o item 4, porque o item 4 só muda para onde o Continuar leva e onde fica o baú.

## 6. Como provar e como garantir que nunca volta

**Prova, em Play e com a ordem dele:**
- Novo Jogo → cutscene → quarto. O primeiro quadro tem que ser o quarto do vídeo "depois" (cama verde, pipa na parede, janela com
  grade).
- Caixa → foto → carretel → branco → "Você abre os olhos no seu antigo quarto.": o mesmo quarto antes e depois do branco.
- Depois, espelho, caderno e porta funcionando como hoje, e a saída para a rua (cutscene P3) também.
- Guardar prints em `production/qa/evidence/quarto-unico-<data>/`: início, caixa, carretel, logo depois do branco e Cena 2.

**Log:** `[Prologo]` registra o nome da sala em `EntrarSalaPrologo`. Tem que aparecer uma vez só, e `prologo_crianca`.

**Contra a regressão:**
- O `TesteQuarto` falha se `salaPrologo` mudar de nome durante o Prólogo, ou se existir `Interior_prologo_adulto` na cena.
- Antes de compilar, uma verificação que reprova a build se existir `Quarto_Adulto.glb` no projeto ou na cópia `PipaVerse-Web`.
- Pôr o item na lista de correções fixadas.

## 7. Riscos e o que mais o conserto toca

- **Animações aprovadas num quarto novo** (pegar_foto_chao e girar_carretel). As poses são relativas aos pés, mas o espaço em
  volta muda. É obrigatório reconferir colisões e biomecânica no lugar novo antes de mostrar (leis 4 e 5 do CLAUDE.md).
- **Quarto menor.** Na 1ª pessoa, com o adulto, a câmera fica mais perto das paredes. A `CameraInterior` já prende a câmera no
  cômodo, mas é preciso conferir que a caixa aparece com o pitch −0,6.
- **Luz.** A sala do adulto tinha 3 luzes e a da criança tem 2. A Cena 1 passa a usar a luz da criança. O vídeo "depois" mostra
  que ela está boa, mas não deve ser mexida sem pedido.
- **Testes e ferramentas que citam o adulto** (TesteGuardaRoupa, e o `tools/ue/rs/cc_tela_pc.cs` da tela do PC, que é antigo)
  passam a apontar para algo que não existe mais. O `cc_tela_pc.cs` fica em tools/ e não entra na build.
- **A cópia PipaVerse-Web** precisa receber as deleções, senão o quarto velho volta.
- **Ganho:** cerca de 23 MB de glb, 49 materiais e até cerca de 15 MB de texturas saem do projeto. A cena do quarto carrega menos
  (sai uma sala de 148 renderers).

## Arquivos desta pasta
- `extrair.py`: extrai os quadros (imageio_ffmpeg).
- `nomes_glb.py`: lista os nós dos glb do Prólogo.
- `hierarquia_cena.py`: hierarquia da `Quarto.unity`, lida do texto.
- `texturas_adulto.py`: texturas do quarto do adulto e quem mais as usa.
- `quadros_antes/` (55 quadros) e `quadros_depois/` (23 quadros).
