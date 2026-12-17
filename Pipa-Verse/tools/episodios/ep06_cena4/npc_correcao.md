# NPCs deslizando — causa pela conta e edições propostas (04/12/2026)

Nada foi gravado em Assets, nada compilado, nada rodado no Unity. São 2 arquivos: `Mundo/LodPersonagens.cs` e `Personagem.cs`.
Base de tudo: `Assets/PipaVerse/Scripts/`.

## 0. Números de partida (lidos do código, dos .anim e das medidas)

| Dado | Valor | Fonte |
|---|---|---|
| andar_natural: ciclo (2 passos) | 1,333 s (40 quadros a 30 fps), laço, sem raiz (KeepOriginalPositionXZ=1) | `andar_natural.anim` m_StopTime 1.3333334 |
| andar_natural: velocidade natural | 0,88 m/s × escala → passada de 0,88 × 1,333 = **1,17 m por ciclo** (0,59 m por passo) | `Jogador.VEL_CLIPE_ANDAR_NATURAL` (curvas: pé no apoio recua 1,20 u/s × humanScale 0,745) |
| ritmo do pedestre | v / (0,88 × esc): 1,1 m/s, esc 0,93–1,05 → **1,19–1,34**; 1,45 m/s → 1,57–1,77 | Morador/NavegacaoNpc → TocarLocomocao |
| ciclo real tocado | 1,333 / ritmo = **0,75–1,12 s**; 1/8 do ciclo = **0,094–0,14 s** | conta |
| quadro no Play medido | 2 quadros por amostra de 0,1 s e o clipe andando 0,29 s a cada 4 quadros a 1× (cadeira_sentado) → **~72 ms/quadro (~14 fps)** | npc_anim.txt |
| passo do clipe por avaliação | andar_natural 0,278→0,696→1,040 = **0,42 s** por avaliação = 0,42 × 1,44 (ritmo) / 1,333 = **31 % do ciclo** | npc_anim.txt |
| cadeira_sentado | ciclo 4,0 s, laço | `cadeira_sentado.anim` |
| amarelinha (motor antigo) | trecho 1,84 s, `velocidade_natural 0.0`, pulo 9 cm → clipe NO LUGAR | `Npcs/menina_1/menina_1.json` |

## 1. Causas

### 1A. LOD manual que pula (Morador 32 e quase todos os "andando" a ~1–1,4 m/s)
`LodPersonagens.AnimarPorDistancia` avalia o grafo manual a cada `cada` **quadros** (2/3/4). Entre duas avaliações a pose fica
congelada no espaço do NPC, mas o corpo (raiz) continua andando todo quadro → o pé de apoio anda junto com o corpo, **na
velocidade do corpo**, e salta de volta na avaliação seguinte. É exatamente o medido: pé a 1,1–1,45 m/s = velocidade do pedestre.

Conta: o intervalo em segundos é `cada × dt`. A 60 fps: 4 × 16,7 = 67 ms (7–9 % do ciclo; pé arrasta 1,2 × 0,067 = 8 cm e volta).
No Play medido (72 ms/quadro): 4 × 72 = **0,29 s = 26–39 % do ciclo; o pé arrasta 1,2 × 0,29 = 35 cm** e pula. Como a janela de
medida (0,25 s) é menor que o intervalo, quase toda janela cai inteira dentro de uma pose parada → "153/153 janelas". O intervalo
em quadros fica arbitrariamente grande quando o quadro fica lento (editor, cena pesada, PC fraco) — é o erro de lógica.

O moço com o cachorro andando pela agenda a 36 m: `Perto` = 35 m, então ele já é LOD. Se estiver na tela da câmera do jogo e
andando, `cada` = 1 (GameTime) e não pula; o `isVisible` do pe_apoio conta também a câmera da Scene view/sombra, então o mais
provável é que, para a câmera do jogo, ele estava fora do quadro (`cada` = 4 → 0,29 s por pose). Nos dois casos a correção 1A
cobre: o intervalo passa a ser limitado em SEGUNDOS pela fração do ciclo, esteja ou não na tela.

### 1B. Moço com o cachorro sentado (cadeira_sentado) — o salto de ~0,65 m é só referencial, MAS pode virar 1 quadro de pulo no LOD
`AgendaNpc.Chegar` faz `m.Reposicionar(AssentoNpc.RaizDe(...))` (raiz recua `CLIPE_FRENTE × humanScale` ≈ 0,81 × 0,745 = 0,60 m;
mais a mistura `MISTURA_RAIZ` 0,25 s até `AssentoNpc.Raiz`) e no MESMO quadro `Tocar("cadeira_sentar", 0f)`; o 1º quadro do clipe
põe o corpo 0,772 × humanScale à frente da raiz (RootT.z do .anim). Corpo = raiz nova + clipe novo = mesmo lugar → **o corpo NÃO
salta**, o transform é só referencial (peLocal z ≈ 1,1 m sentado confirma: pé muito à frente da raiz).
Porém, em modo MANUAL, o clipe novo só é aplicado na próxima avaliação: se o `LodPersonagens.Update` já rodou neste quadro (ordem
de Update não definida entre LodPersonagens e AgendaNpc), o quadro é desenhado com a raiz já 0,60 m atrás e a pose antiga (em
pé) → **1 quadro com o corpo 0,6 m deslocado**. O mesmo no fim do levantar (`Tocar("idle_peso", 0f)` + `Reposicionar(EmPe)`).
Em GameTime não acontece (o Animator avalia depois de todos os Update). Correção 1B: troca sem mistura (fade 0) em modo manual
avalia na hora.

### 1C. Crianças da amarelinha (0,5–0,7 m/s) e vendedores "conversar" (0,4–0,5 m/s), vendedora idle_peso (0,42)
São personagens no rig ANTIGO (o `ClipeReal` é "amarelinha"/"conversar": no NPC Genies esses nomes viram idle_peso pela
`Classificar`; o corpo deles não anda — `kind` "parado"). `Personagem.LateUpdate` trava **o quadril em X/Z na posição de repouso**
para todo rig não humanoideDireto, em TODO clipe ("o código de movimento é quem desloca"). Nos clipes NO LUGAR (amarelinha com
`velocidade_natural 0.0`, conversar, idle com troca de peso) quem leva o corpo de um pé ao outro É o quadril: travado, o quadril
fica e as pernas (filhas dele) carregam o pé de apoio no chão na velocidade com que o quadril deveria ter ido — o pé "escorrega"
na velocidade da oscilação do quadril (pulo de amarelinha ~0,5–0,7 m/s; troca de peso do conversar ~0,4–0,5 m/s; poucas
janelas, 8–22 de 48–236, porque só escorrega nas fases em que o quadril oscila). Correção 1C: travar o quadril só em clipe de
deslocamento (onde o código move a raiz); no clipe no lugar, o quadril é do clipe.

### 1D. Fora do escopo visual (registrado, sem mudança)
Moradores 15/30/86 (2,3–3,3 m/s) e outros com `peLocal = 0` a 279–388 m: motor antigo invisível (avatar Genies desmontado), com
o `Morador.PassoFixo` andando a cada 4 passos de física (`passoCada` = 4 além de 120 m: corpo anda aos saltos) mais o LOD. Não
aparecem na tela; a 1A também limita a pose deles. "Pai no piquenique 1" sentado (4/4 janelas a 0,77 m/s) é o assento do
piquenique, não é locomoção — não mexi (regra "uma correção por vez").

## 2. Edições

### Edição 1 — `Mundo/LodPersonagens.cs`, classe `Anim` (linha 44): intervalo máximo em segundos

ANTIGO
```csharp
        class Anim { public Animator a; public AnimatorCullingMode original; public int cada = 1, fase; public float acc; public bool meu, digo; public Demo.PersonagemMovel movel; public Personagem p; public string clipe; public bool fixo => Fixo(digo, movel); }
```
NOVO
```csharp
        // 04/12/2026 (ep. 6, Eduardo: "nenhum NPC deslizando"): maxDt = intervalo MÁXIMO em segundos entre duas avaliações manuais
        // (DecidirAnimacao); com o quadro lento (editor a 72 ms) "cada 4 quadros" virava 0,29 s = 1/3 do ciclo do andar
        class Anim { public Animator a; public AnimatorCullingMode original; public int cada = 1, fase; public float acc, maxDt = 0.25f; public bool meu, digo; public Demo.PersonagemMovel movel; public Personagem p; public string clipe; public bool fixo => Fixo(digo, movel); }
```

### Edição 2 — `Mundo/LodPersonagens.cs`, constantes (logo acima de `void AnimarPorDistancia()`, linha 204)

ANTIGO
```csharp
        void AnimarPorDistancia()
        {
            float dt = Time.deltaTime; int q = Time.frameCount;
```
NOVO
```csharp
        /// <summary>04/12/2026 (ep. 6, ninguém desliza): no modo manual a pose fica parada entre avaliações e o corpo anda — o pé de apoio
        /// anda junto, na velocidade do corpo, e volta na avaliação seguinte. Quem se desloca é avaliado no máximo a cada
        /// FRACAO_CICLO_ANDAR do ciclo tocado (ciclo = duração do clipe / ritmo). andar_natural (1,333 s) a ritmo 1,2–1,8 → ciclo 0,75–1,12 s
        /// → no máximo 0,094–0,14 s; a 1,2 m/s o pé arrasta ≤ 1,2 × 0,14 = 17 cm antes de voltar e, numa janela de 0,25 s, a pose já foi
        /// renovada ≥ 2 vezes. A 60 fps "cada" 2–4 = 33–67 ms já é menor: nada muda na build; só quando o quadro fica lento.</summary>
        public static float FRACAO_CICLO_ANDAR = 0.125f;
        /// <summary>04/12/2026: intervalo máximo (s) para quem NÃO se desloca (idle, sentado, conversar): sem corpo andando não há arrasto
        /// de pé; só limita a pose "travada" quando o quadro fica lento (4 quadros a 72 ms = 0,29 s).</summary>
        public static float DT_MAX_PARADO = 0.25f;

        void AnimarPorDistancia()
        {
            float dt = Time.deltaTime; int q = Time.frameCount;
```

### Edição 3 — `Mundo/LodPersonagens.cs`, `AnimarPorDistancia` (linha 218): a vez também vence pelo tempo somado

ANTIGO
```csharp
                if (!trocou && (q + an.fase) % an.cada != 0) continue;
```
NOVO
```csharp
                // 04/12/2026 (ep. 6): além da vez em quadros, avalia quando o tempo somado chega ao máximo em segundos (maxDt)
                if (!trocou && (q + an.fase) % an.cada != 0 && an.acc < an.maxDt) continue;
```

### Edição 4 — `Mundo/LodPersonagens.cs`, `DecidirAnimacao` (linhas 258–261): calcula o maxDt de cada um

ANTIGO
```csharp
                bool andaNaTela = AndandoSemprePose && naTela && Deslocando(an, p);
                int cada = an.fixo || d < Perto ? 1 : !naTela ? 4 : andaNaTela ? (d < Medio ? 1 : 2) : d < Medio ? 2 : 3;
                if (andaNaTela && d >= Perto) promovidosAgora++;
                if (cada == an.cada) continue;
```
NOVO
```csharp
                // 04/12/2026 (ep. 6): Deslocando é perguntado para todos (dentro e fora da tela) — o limite em segundos vale também fora
                // da tela (corte de câmera do episódio, NPC entrando no quadro). Custo: 1 TryGetValue + 1 escrita no dicionário por
                // personagem a cada 0,2 s.
                bool desloca = Deslocando(an, p);
                bool andaNaTela = AndandoSemprePose && naTela && desloca;
                int cada = an.fixo || d < Perto ? 1 : !naTela ? 4 : andaNaTela ? (d < Medio ? 1 : 2) : d < Medio ? 2 : 3;
                if (andaNaTela && d >= Perto) promovidosAgora++;
                an.maxDt = desloca ? an.p.CicloSegundos * FRACAO_CICLO_ANDAR : DT_MAX_PARADO;
                if (cada == an.cada) continue;
```
(`an.p` aqui nunca é nulo: a linha 252 já pulou `an.p == null`.)

### Edição 5 — `Personagem.cs`: ciclo tocado em segundos (logo abaixo de `public float Tempo => ...`, linha 446)

ANTIGO
```csharp
        /// <summary>Tempo (s) dentro do clipe atual.</summary>
        public float Tempo => temAtual ? (float)atual.GetTime() : 0f;
```
NOVO
```csharp
        /// <summary>Tempo (s) dentro do clipe atual.</summary>
        public float Tempo => temAtual ? (float)atual.GetTime() : 0f;

        /// <summary>04/12/2026 (ep. 6): duração (s) de um ciclo do clipe atual no ritmo em que toca = duração / velocidade do playable
        /// (andar_natural 1,333 s a ritmo 1,3 → 1,03 s). Sem clipe: 1 s. Parado (velocidade 0): 1 s (não há passo a acompanhar).</summary>
        public float CicloSegundos
        {
            get
            {
                if (!temAtual || lenAtual <= 0f) return 1f;
                float s = Mathf.Abs((float)atual.GetSpeed());
                return s > 1e-3f ? lenAtual / s : 1f;
            }
        }
```
(`lenAtual` é atualizado em `AplicarPesos`, chamado por todo `Tocar` de clipe novo; a troca de ritmo do mesmo clipe só muda a
velocidade, que é lida na hora.)

### Edição 6 — `Personagem.cs`, `Tocar` (linhas 549–550): troca sem mistura em modo manual aplica no mesmo quadro (causa 1B)

ANTIGO
```csharp
            fadeDur = Mathf.Max(0f, fade);
            fadeT = 0f;
            AplicarPesos();
        }
```
NOVO
```csharp
            fadeDur = Mathf.Max(0f, fade);
            fadeT = 0f;
            AplicarPesos();
            // 04/12/2026 (ep. 6): troca SEM mistura (cadeira_sentar no Chegar do banco, idle_peso no fim do levantar) vem junto com a raiz
            // mudando de referencial (AssentoNpc.RaizDe: 0,81 × humanScale ≈ 0,6 m). No GameTime o Animator aplica o clipe novo depois de todos
            // os Update; no modo MANUAL (LodPersonagens) só na próxima avaliação — se o LodPersonagens já tinha rodado neste quadro, um
            // quadro saía com a raiz nova e a pose velha (corpo 0,6 m fora do lugar). Avaliar com dt 0 só aplica a pose (não avança o tempo).
            if (fadeDur <= 0f && graph.GetTimeUpdateMode() == DirectorUpdateMode.Manual) graph.Evaluate(0f);
        }
```

### Edição 7 — `Personagem.cs`, `LateUpdate` (linhas 873–880): quadril travado só em clipe de deslocamento (causa 1C)

ANTIGO
```csharp
            // Trava o quadril no lugar: o código de movimento é quem desloca o personagem.
            if (!humanoideDireto && quadril != null)
            {
```
NOVO
```csharp
            // Trava o quadril no lugar: o código de movimento é quem desloca o personagem.
            // 04/12/2026 (ep. 6, pe_apoio.txt: amarelinha 0,5–0,7 m/s, conversar 0,4–0,5 m/s, idle_peso 0,42 m/s com o corpo parado): só nos
            // clipes em que o código move a raiz (ClipeDeslocamento: andar, correr, escada, sentar…) e no levantar. Nos clipes NO LUGAR
            // (amarelinha: velocidade_natural 0,0 no meta; conversar; idle) quem leva o corpo de um pé ao outro é o quadril do clipe —
            // travado, as pernas carregavam o pé de apoio pelo chão na velocidade da oscilação do quadril.
            if (!humanoideDireto && quadril != null && TravaQuadril(nomeReal))
            {
```
e, logo depois do método `ClipeDeslocamento` (depois da linha 774), acrescentar:
```csharp
        /// <summary>04/12/2026 (ep. 6): o quadril do rig antigo fica travado em X/Z neste clipe? Sim nos de deslocamento e no levantar (o
        /// Morador/AgendaNpc movem a raiz junto com eles); não nos clipes no lugar (o quadril é do clipe). Sem clipe: trava, como antes.</summary>
        static bool TravaQuadril(string real)
        {
            if (string.IsNullOrEmpty(real)) return true;
            return ClipeDeslocamento(real) || real.IndexOf("levant", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
```

## 3. Custo de CPU (conta)

- Edições 3/4/5: a 60 fps nada muda — o limite de 1/8 do ciclo (≥ 94 ms) é maior que `cada` 4 × 16,7 = 67 ms, então nenhuma
  avaliação a mais. As avaliações extras só aparecem com o quadro lento: a 72 ms/quadro, quem anda passa de 1 avaliação a cada
  4 quadros para 1 a cada 2 (0,094–0,14 s ÷ 0,072 s); parados passam de 1 a cada 4 para 1 a cada 4 (0,25 s ÷ 0,072 = 3,5 → a cada
  4) — sem mudança. Avaliação de 1 rig humanoide Genies ≈ 0,02–0,05 ms (estimativa, não medida). Com ~25 pedestres em manual,
  quadro lento: +12 avaliações por quadro ≈ **+0,25–0,6 ms só nos quadros que já estão a 14 fps**, nada a 60 fps.
  A conta é conferível em Play pelo contador que já existe, `LodPersonagens.AvaliacoesManuais`.
- Deslocando para todos: ~115 personagens × (1 TryGetValue + 1 escrita) a cada 0,2 s ≈ 575 operações/s → < 0,01 ms por quadro.
- `CicloSegundos`: 1 GetSpeed por personagem a cada 0,2 s → desprezível.
- Edição 6: um `Evaluate(0)` só na troca sem mistura (raríssima: chegar/sair do banco) → desprezível.
- Edição 7: 1 consulta no dicionário de nomes por personagem de rig antigo por quadro (já é cache) → desprezível.

## 4. Como conferir depois de aplicar (fora do Play → Play)
1. `tools/ue/rs/ep6_pe_apoio.cs` de novo: esperado 0 NPC com "andar*" acima de 0,25 m/s; amarelinha/conversar/idle_peso limpos.
2. `tools/ue/rs/ep6_npc_anim.cs`: o tClipe do Morador 32 deve andar em passos ≤ 0,14 s × ritmo, nunca 0,42 s.
3. Risco a observar: com o quadril solto, a criança da amarelinha passa a pular de verdade no lugar (o clipe tem `velocidade_natural`
   0,0, então volta ao ponto a cada laço); se algum clipe "no lugar" do rig antigo tiver deriva no fim do laço, ela aparece como
   um passinho na emenda do laço — avisar e reavaliar só esse clipe.
