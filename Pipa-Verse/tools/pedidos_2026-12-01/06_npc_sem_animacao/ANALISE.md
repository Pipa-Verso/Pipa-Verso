# Item 6: NPC andando sem animação e gesto de celular sem celular (análise, só leitura)

**Pedido do Eduardo (verbatim):** "C:\Users\Usuário\Desktop\Npc sem animação.mp4" npc andando sem animaçao so flutuando, e um deles pelo movimento da mao era pra ter um celular e nao existe.

Nesta fase não corrigi nada: não abri o Unity nem o Blender e não fiz commit. Só escrevi nesta pasta.

---

## 1. O que aparece no vídeo

O vídeo tem 16,4 s, 1920×1080. Os quadros estão em `quadros/q_0001..q_0033.jpg` (2 por segundo; q_0001 = 0,0 s) e nas folhas `quadros/folha_00..05.jpg`. Os recortes ampliados estão em `zoom/`.

- **0–2,5 s:** jogo pausado. Depois a jogadora anda numa praça da Vila, ao lado de uma escadaria com corrimão e de um muro verde.
- **2,5–13 s:** passa uma **dupla de moradores andando junto**. O balão "Malandro da vila" mostra as falas de conversa da ficha `malandro_da_praca` (apelido "Malandro da vila", `Resources/Npcs/fichas.json`): "Qual é, moleque?" e "Aqui é tranquilo, só não arruma confusão.". Essas falas de conversa entre os dois saem do `GrupoNpc.Conversa`.
  - **Morador A (camisa azul-clara, calça roxa): é o que FLUTUA.**
    - Em `zoom/seq_9a12.jpg` (9,5–12,5 s) e `zoom/seq_bone.jpg` (10,8–12,8 s) ele vai da praça para o pé da escada. O corpo fica numa pose parada: pernas juntas e retas, braços caídos, punhos fechados. Ele se desloca sem dar passo.
    - O corpo fica de frente para a câmera enquanto anda para a esquerda, ou seja, desliza de lado.
    - Em 3–5 s (`zoom/seq_par.jpg`) aparece o mesmo: pernas quase paradas enquanto a dupla avança. Às vezes ele leva a mão ao rosto, que parece ser o gesto de conversa (gesticular).
  - **Morador B (boné verde, óculos roxos, camiseta preta): é o do CELULAR.**
    - Ele anda e as pernas mexem: desce a escada com passo (`zoom/seq_bone.jpg`).
    - De 9,5 a 12,5 s ele anda com **uma mão erguida na frente do peito e a cabeça baixa, olhando para a mão**. É exatamente a pose aprovada do `gesto_celular` ("tela a ~32 cm dos olhos, na altura do peito; cabeça baixa olhando a tela", `tools/animacao/gestos/gesto_celular_APROVADA_fonte.py:4`).
    - **Não se vê nenhum celular na mão** (`zoom/t12.0_crop.jpg`, `zoom/seq_bone.jpg`).
- **13–16 s:** a câmera gira e o jogo é pausado de novo.

**Que tipo de NPC é:** são **moradores Genies do PovoarCidade** (a base "Malandro da praça" está em `PovoarCidade.cs:48` e `NpcsGenies.cs:144`). A cadeia é NavegacaoNpc + AgendaNpc + VidaNpc + GestosNpc + IA GTA4.
- **Não são a multidão VAT:** `MultidaoCidade.DesenharCopias=false`, e de perto quem aparece são os Genies.
- **Não é LOD:** estão a cerca de 8–15 m da câmera. Com menos de 35 m, o `LodPersonagens` avalia a pose em todo quadro (`LodPersonagens.cs:259`).
- **Não é a otimização O12:** ela não toca nisso.

**"Npc trocando de roupa.mp4":** não tem relação com este item. É o TingirRoupas desligado pelo LOD a 35 m, tratado no t01 de 26/11 (`LodPersonagens.cs:25-29`).

---

## 2. Causa do "flutuando": o acompanhante da dupla (GrupoNpc) liga e desliga o andar a cada 0,2 s

Onde procurei:
- Em `Scripts/Mundo`: `GrupoNpc.cs`, `NavegacaoNpc.cs`, `AgendaNpc.cs`, `VidaNpc.cs`, `GestosNpc.cs`, `LodPersonagens.cs` e `PovoarCidade.cs`.
- Fora dela: `Scripts/Personagem.cs`, `Scripts/Avatar/NpcsGenies.cs`, `Scripts/Avatar/AvatarJogador.cs` e `Scripts/GTA4/Npcs/*` (Instalador, Desvio, Ambiente, Tarefas).
- O git log desde 10/11 desses arquivos e as memórias npcs-vida, multidao, animacoes-do-jogador-nos-npcs e andar-npcs-fica.

### Como acontece, linha por linha

1. **O GrupoNpc fica no acompanhante (`GrupoNpc.cs:15`).** A cada 0,2 s (`GrupoNpc.cs:61-62`) ele recalcula o lugar ao lado do líder.
   - O alvo fica **0,72 m ao lado e 0,45 s × a velocidade do líder à frente**, cerca de 0,5 m (`GrupoNpc.cs:90`).
   - Ele chama `nav.IrPara(alvo)` de novo (`GrupoNpc.cs:98`).
2. **O `IrPara` religa o agente:** `ag.isStopped = false` e manda um destino novo (`NavegacaoNpc.cs:193-200`).
3. **Com destino, o `NavegacaoNpc.Update` entra no ramo "agenda" (`NavegacaoNpc.cs:328-338`).** Quando `remainingDistance <= stoppingDistance (0,25) + folgaChegada (0,2) = 0,45 m`, ele considera que **"chegou"**:
   - `ag.isStopped = true`;
   - `p.Tocar("idle_peso"/espera, 0.4f)`, que **toca a pose parada**;
   - **não atualiza o giro do corpo** (só com `OlharParado`, e o GrupoNpc só o usa quando o líder está parado: `GrupoNpc.cs:100`);
   - `return`.
4. **O alvo fica a só ~0,5 m e anda com o líder.** Quem acompanha bem fica quase sempre dentro dos 0,45 m. Por isso o acompanhante passa o tempo todo alternando:
   - "chegou" (parado, pose idle, isStopped);
   - 0,2 s depois, `IrPara` de novo (anda um pouco: `p.Tocar("andar", 0.3f, …)` em `NavegacaoNpc.cs:352-356`);
   - "chegou" outra vez…
5. **Cada troca recria o clipe do zero.** `Personagem.Tocar` faz um `AnimationClipPlayable.Create` novo, que começa no tempo 0 (`Personagem.cs:489-511`), com mistura de 0,3–0,4 s. O passo **nunca chega ao meio da passada**: as pernas ficam entre a pose idle e o primeiro quadro do andar. É a "pose de pé" que se vê.
6. **Enquanto isso o corpo continua indo.** O NavMeshAgent anda nos instantes em que está ligado. Com `isStopped = true` ele ainda freia com `acceleration = 3,5` (`NavegacaoNpc.cs:238`); o detalhe dessa frenagem é a confirmar no Play. A raiz se desloca com pose parada, e o corpo fica virado para o lado antigo porque o giro não é atualizado no ramo "chegou". Resultado: **flutuando de lado**, como no vídeo.

### Não é regressão recente

O limite de chegada (`stoppingDistance + 0,2`) e o tique de 0,2 s do grupo são os mesmos desde 09/10 (criação dos grupos, commit 920153aae). O `folgaChegada` do 0cab0bcb8 (26/11) manteve o 0,2 para o caso comum.

O trabalho de 26/11 (beb0ecd0b … c8d104009, "ninguém desliza") corrigiu o ritmo do andar de quem anda **pelo ramo normal** (`NavegacaoNpc.cs:346-358`). O acompanhante quase nunca passa por esse ramo: fica preso no ramo "chegou". Por isso ele ficou de fora da correção.

### O mesmo defeito, em menor grau, em outros ramos

Todos fazem `isStopped = true` + idle com o corpo ainda em velocidade:
- `esperaGrupo` (`NavegacaoNpc.cs:314-320`);
- `pausado` (`:299-305`; a IA GTA4 pausa para "usar o celular parado" em `AmbienteNpc.cs:51` → `TarefasNpc.Parar`);
- `espera` (`:321-327`);
- `Travessia` (`:121-128`).

Esses dão um deslize curto, de algumas dezenas de cm por parada.

---

## 3. O celular que "não existe"

### Existe modelo e existe código para prendê-lo na mão

- **Modelo:**
  - `Assets/PipaVerse/Objetos/celular/celular.gltf` (+ .bin e 2 texturas; Sketchfab "Smart Phone", CC-BY);
  - prefab `Assets/PipaVerse/Resources/Gestos/Celular.prefab`;
  - encaixe na mão `Resources/Gestos/objeto_celular.json`;
  - pose `Resources/pose_gesto_celular.json` (aprovado 08–09/10).
- A cópia de build (`D:\Pipa Verse\PipaVerse-Web`) tem os mesmos arquivos: o .bin está ao lado e o prefab é idêntico.
- **Código:**
  - `GestosNpc.cs:169` mostra o celular quando `atual == Celular && peso > 0.35`.
  - `:173-189` cria o objeto do prefab, filho do morador, sem colisor e sem sombra.
  - `:199-216` posiciona o celular a cada quadro no referencial anatômico da **mão direita do avatar visível**, depois da pose (ordem 21000 > PoseCalculadaGenies 20000).
  - A evidência de que funcionou está em `production/qa/evidence/2026-10-09_gestos_unity/props_perto.png`: o celular aparece na mão.
- **Quem pede o gesto andando:** `AgendaNpc.cs:155` (passeio: "às vezes anda mexendo no celular") e `GTA4/Npcs/AmbienteNpc.cs:52` (hábito do celular andando). Os dois passam pelo mesmo `GestosNpc.Tocar`.
- Não há outro modelo de celular no projeto. A busca por "celular" e "phone" em Resources achou só estes. O `Telefonando.cs` (celular na orelha, era Meshy) não tem objeto próprio e não é o caso do vídeo.

### Por que não aparece

Não consegui fechar a causa só lendo código. A pose toca (portanto o `GestosNpc` está em `Celular` com peso alto), e pelo código a mesma condição cria e mostra o objeto.

Também não há log do Play desta gravação para conferir:
- o `Player.log` mais recente da build é de 23/11;
- os `Editor.log` atuais são de sessões depois do vídeo e não citam `GestosNpc` nem o celular.

Hipóteses, em ordem, para o primeiro Play da correção:
- **H1: o objeto não é criado ou fica desligado.** É a verificação mais barata. No NPC do vídeo (morador em GrupoNpc, de boné verde), olhar:
  - o campo `celular` do GestosNpc (null ou não);
  - `activeSelf`;
  - `Renderer.enabled` e `isVisible`;
  - a escala calculada.
- **H2: o celular está na mão errada ou longe da mão.** Medir a distância entre o centro do celular e o osso RightHand do `AnimatorVisivel` (deve ser < 10 cm), e qual mão está erguida no gesto: o celular é preso **sempre na direita**.
- **H3: o celular existe, mas não se vê daquele ângulo.**
  - É pequeno (~11 cm) e escuro: a cor média da textura é (57, 88, 81).
  - A tela fica virada para o rosto. Visto por trás e de lado a 8–10 m, contra a camiseta preta, a mão e a cabeça o escondem.
  - Se for isso, o objeto está lá e funcionando. A decisão (mudar ou não) é do Eduardo, porque o celular e a pose foram aprovados.

---

## 4. O que corrigir (alterando o que já existe; nada de sistema novo)

**A. `NavegacaoNpc.cs`: a animação segue a velocidade real em TODOS os ramos, como no jogador.**

Tirar o `p.Tocar(idle)` fixo dos ramos `pausado`, `esperaGrupo`, `espera`, "chegou" (agenda) e `Travessia`. Usar um método só, o mesmo do ramo normal (`:350-358`):
- `vel > 0,15` toca o andar com ritmo `vel / VelocidadeNatural`;
- abaixo disso, toca a espera.

Acrescentar uma **histerese**, para não trocar de clipe a cada 0,2 s:
- só vai para a espera depois de ficar abaixo de 0,15 m/s por 0,3 s;
- só volta ao andar acima de 0,25 m/s.

Nesses ramos, também girar o corpo pela velocidade enquanto ele ainda se move. Assim, o idle só toca quando o corpo está de fato parado.

**B. Mesmo arquivo: parar de verdade quando para.**

Junto com cada `ag.isStopped = true`, fazer `ag.velocity = Vector3.zero`. A raiz não pode continuar andando por inércia com a pose parada. Isso vale para todos os moradores, não só a dupla.

**C. `GrupoNpc.cs`: o acompanhante não "chega" enquanto o líder anda.**

O acompanhante segue um alvo que se move; não deve entrar no ramo de chegada da agenda. No `Update` do GrupoNpc, enquanto `sL > 0,2`:
- usar `nav.IrPara(alvo)` com `stoppingDistance` ~0, ou um sinal no NavegacaoNpc (`Seguindo`) que pule o "chegou";
- deixar a velocidade (já corrigida em `GrupoNpc.cs:95-97`) fazer o encaixe.

Só quando o líder parar (`sL < 0,15`) o acompanhante usa a chegada e o `OlharParado`, como hoje.

Isto não pode mudar a chegada de quem usa `IrPara` para a agenda (vitrine, barraca, banco/`IrParaExato`, casa) nem `TarefasNpc.AndarAte`/`Chegou` da IA GTA4.

**D. Celular: só depois do diagnóstico H1/H2/H3 no Play.**
- Se for H1 ou H2, corrigir em `GestosNpc.Objetos`/`LateUpdate`. É o único lugar que cria e posiciona o celular.
- Se for H3, não mexer sem ordem do Eduardo (celular, encaixe e pose estão aprovados). Mostrar a ele a foto de perto e de frente provando que o celular está na mão.

**Nada a apagar:** não há sistema substituído. Não criar clipe novo nem abrir o Blender (LEI feedback-animacoes-do-jogador-nos-npcs). Não mexer no clipe `andar` antigo (pipa-verse-andar-npcs-fica).

---

## 5. Como provar e garantir que não volta

**No Play (com ordem do Eduardo e com a trava), num setor só:** achar duplas do `GrupoNpc.todos` na tela, a menos de 35 m. Medir por 20 s cada uma, nos dois membros:
- **Trocas de clipe por segundo andando:** a meta é ≤ 0,5/s. Hoje deve passar de 2/s no acompanhante.
- **Deslize do pé de apoio** (a mesma medida do 26/11, c8d104009): ≤ 0,06 m/s.
- **Ângulo entre a frente do corpo e a velocidade** andando: < 20°.
- **"Raiz andando com clipe de espera":** % de quadros com `vel > 0,2` e `Animacao = idle_peso/espera`. Meta: 0%.

**Celular:**
- Em todo quadro com `GestosNpc.Atual == Celular` e peso > 0,35: `celular != null`, ativo, renderer ligado e distância à mão direita < 0,10 m.
- Foto de perto e de frente no `production/qa/evidence/2026-12-xx_item06/`.

**Para não voltar:**
- deixar essas medidas num relatório reaplicável (o mesmo script de Play do teste de grupos de 09/10, `tools/ue/rs/teste_vida.cs`, com a conta nova);
- rodar de novo a cada mudança em NavegacaoNpc, GrupoNpc ou Personagem;
- comentário no código citando este item.

---

## 6. Riscos e o que mais o conserto toca

- **NavegacaoNpc é usado por todos os pedestres:**
  - agenda (vitrine, barraca, banco com clipes de cadeira via `IrParaExato`, casa);
  - travessia na faixa;
  - fuga;
  - IA GTA4 (`TarefasNpc.AndarAte`, `Parar`, `Restaurar`; `DesvioNpc.Travado` lê `isStopped`/`velocity`).
- **Zerar `ag.velocity`** muda a frenagem de todos os pedestres. Ninguém pode "parar seco" de forma estranha: a histerese e a mistura de 0,4 s cobrem isso.
- **Sentar no banco (26/11, f818d9c22/3510d55a9):** o corpo tem de parar exatamente onde o clipe começa. A mudança C não pode tocar no `IrParaExato`.
- **Visita (o grupo entra junto em casa)** e espera do líder (`chefe.Esperar`): conferir que o acompanhante ainda chega à porta e some.
- **LodPersonagens:** quem anda é promovido pela velocidade da raiz (`Deslocando`, `LodPersonagens.cs:233-240`). Com o idle trocado pela velocidade real, a promoção continua certa.
- **A mudança D (se for H1/H2)** fica só no GestosNpc. Afeta todos os gestos com objeto (celular e lata), e também o celular forçado de ObjetosNaBriga (`forcarCelular`).
