# NPCs sem deslizar: correção 2 (04/12/2026)

Fonte das medidas (Play, só leitura):
- `tools/ue/rs/ep6_pe_caso.cs` → `pe_caso.txt`: os 8 NPCs seguidos quadro a quadro por 120 s: pés no mundo e no referencial da raiz, chão sob cada pé (raio), raiz, clipe atual e anterior, tempo, pesos do mixer, modo do grafo, `seatPhase`, `rotaPropria`, RecolherNoite, AgendaNpc, PesNoChaoNpc e LOD. O mesmo script grava `pe_ocultos.txt`.
- `tools/ue/rs/ep6_pe_apoio.cs` v2 (medidor corrigido) → `pe_apoio.txt`.
- `tools/ue/rs/ep6_congelado36.cs` → `congelado36.txt`.

Escala dos 8: `humanScale` ≈ 0,8175, então `CLIPE_FRENTE` × hs = **0,663 m**. Esse é o salto de raiz que aparece em todos os eventos de cadeira.

---

## 1. Diagnóstico por NPC

Critério de deslize real: pé apoiado andando a mais de 0,25 m/s em 2 ou mais janelas seguidas de 0,25 s, sem ser salto de um quadro.

| NPC | O que o medidor v1 disse | O que é de verdade (números de pe_caso.txt) | Classe |
|---|---|---|---|
| Mãe no piquenique 3 | cadeira_levantar 2,84 m/s | **SALTO.** No fim do levantar (62,90 s → 62,97 s) a raiz pula 66,3 cm para a frente num quadro e o pé vai junto: 72,5 cm no mundo, só 6,8 cm no referencial da raiz. No quadro seguinte a pose idle_peso entra e o pé esquerdo fica **+24…28 cm**, o direito −8 cm, longe de onde o levantar o deixou. No começo do sentar (34,8 s) a raiz volta 66,3 cm e o pé erra 9 cm. | REAL (salto, não escorregão) |
| Mãe no piquenique 2 | idle_peso 2,04 m/s | **SALTO.** Na troca idle_peso → cadeira_sentar (25,39 s), a raiz volta 66,3 cm e o pé anda 66,8 cm no mundo, mas **0,7 cm** no referencial da raiz: é um quadro com a pose idle velha na raiz nova. A raiz ainda desce 12 cm porque `RaizDaCadeira` usa o `Progresso` do idle (0,91). Depois os pés erram 17–24 cm. O rótulo "idle_peso" é artefato do v1 (clipe do começo da janela). No fim do levantar (51,33 s) o salto é de 74,9 cm, e o centro dos pés erra **−14 cm**, não os +8 cm da Mãe 3. | REAL (salto) + rótulo errado |
| Pai no piquenique 2 | cadeira_sentar 0,28 m/s (2/2) | Os mesmos saltos: 76,9 / 78,3 cm no fim do levantar e 19,5 / 20,2 cm no começo do sentar. Os 0,26–0,28 m/s em 1 janela vêm do **próprio clipe cadeira_sentar**: no começo, os dois pés juntos andam 8–12 cm no referencial da raiz, a 8,8 cm do chão. É o clipe do Digo; não se mexe por código. | salto REAL; 0,28 = clipe, 1 janela (não conta) |
| Morador 31 | cadeira_sentado 1,69 / 0,44 | Não se repetiu em 120 s, num ciclo inteiro sentar → sentado → levantar. Só sobram 2 inícios de caminhada: 0,66 m/s em 3 janelas (68,6 s) e 0,32 m/s em 1, com o corpo **girando parado** e a pose do LOD velha (ver Morador 92). O "cadeira_sentado" do v1 é rótulo do começo da janela, em cima do salto de entrada no banco. | artefato do v1 + giro (real, pequeno) |
| Morador 96 | cadeira_sentado 0,44 | **ESCORREGÃO REAL na chegada ao banco** (68,86 s → 69,19 s): no cadeira_sentar, a raiz vai de `raiz0` a `Raiz(lugar)` em `MISTURA_RAIZ` = 0,25 s (879,19 → 879,57, cerca de **38 cm**). Os dois pés no chão andam **32 cm em 0,25 s = 1,3 m/s**. Junto vem 1 quadro de salto com giro (a guinada vira `lugar.olhar` de uma vez). Também: 0,61–0,78 m/s em 2–4 janelas nos inícios de caminhada (giro parado). | REAL |
| Morador 94 | idle_peso 1,25 m/s | **SALTO** na entrada do banco (25,21 s): raiz 53 cm, pé 61,5 cm no mundo e 10,3 cm no referencial da raiz. Pose velha por 1 quadro depois de `Reposicionar(raiz0)` + `Tocar(cadeira_sentar, 0)`. Nos inícios de caminhada há 0,33–0,50 m/s em 1–2 janelas (giro). | REAL (salto) + giro |
| Morador 36 | andar_natural 1,13 m/s | **SALTO** no fim do levantar do banco (103,9 s): raiz 76 cm, pé 82,9 cm. Inícios de caminhada: 0,58–0,69 m/s em 1–2 janelas (giro). No medidor v2 apareceu também um trecho de ~2 s com **a pose parada e a raiz andando a 1,21 m/s** (29 janelas seguidas, pé no referencial = 0). Um minuto depois, `congelado36.txt` o mostrou animando normal (Manual, tocando, `cada` 2–4, `maxDt` 0,05). É transitório; a causa não fechei (ver §4). | REAL (salto) + congelamento transitório |
| Morador 92 | andar_natural 0,30 m/s | **GIRO PARADO** (82,49 s → 83,46 s): a raiz anda 0,3 cm enquanto os pés giram em volta dela, 40 cm em 11 janelas (até 1,05 m/s). O pé fica **fixo no referencial da raiz** (local idêntico por 0,6 s): o LOD conta "parado" (`vel` < 0,15) e a pose só sai a cada 0,25 s. Ao mesmo tempo, `NavegacaoNpc` gira a guinada a 8/s porque `ag.velocity` > 0,15 antes de o corpo andar. No levantar do banco (0,4–1,7 s): **os dois pés juntos voltam 31 cm no referencial da raiz** com a raiz parada, de 0,28 a 0,79 do clipe. Provável causa: a `frente` do AssentoNpc (até +30 cm, aplicada no quadril) voltando a 0 com `Sentar(…, 1 − kLev)`. Não medi `pes.frente`; falta confirmar. | REAL (giro) + REAL provável (frente) |

**Resumo:**
- **Salto na troca de clipe da cadeira e do banco**: nos 8 NPCs. É o que o v1 via como "2–3 m/s". Duas causas somadas:
  - (a) Um quadro com a pose velha na raiz nova. A raiz muda de referencial no mesmo quadro, mas no LOD manual a pose nova só sai no quadro seguinte. No Morador da cadeira, o `Tocar` do clipe novo só acontece no quadro seguinte.
  - (b) A constante `CLIPE_FRENTE` (0,663 m) não bate com onde o clipe deixa os pés: o centro dos pés erra +8 cm (Mãe 3), −14 cm (Mãe 2) e +13 cm (Pai 2). Por cima disso, a pose do idle é escalonada (±16–22 cm) e a do levantar tem os pés paralelos.
- **Escorregão real de 1,3 m/s ao sentar no banco** (`MISTURA_RAIZ`): Morador 96. Vale para todo banco em que o NavMesh puxou a chegada.
- **Giro parado com pose velha**: Morador 92 e os inícios de caminhada do 31, 36, 94 e 96. Fora da tela, 0,3–1,05 m/s.
- **Pés juntos andando dentro dos clipes cadeira_sentar e cadeira_levantar** (8–12 cm, 1 janela): é do clipe. Não se corrige por código, e não conta (só 1 janela).
- No momento da medida, **nenhum** desses NPCs estava na tela: a câmera do jogo não desenhava nenhum NPC com malha (0 de 0 visíveis em todas as rodadas). O piquenique fica a 39–42 m.

---

## 2. Correções dos casos reais (código, fora de PipaJogabilidade, AjustesPipaJogador e AvatarJogador, sem quadril solto)

### C1. Troca sem salto: avalia já e põe a raiz pelos pés (corrige o salto nos 8)

**`Assets/PipaVerse/Scripts/Mundo/AssentoNpc.cs`**: acrescentar logo depois de `public static float MISTURA_RAIZ = 0.25f;`

```csharp
        /// <summary>04/12/2026 (ep. 6, ninguém desliza — Mãe/Pai do piquenique e bancos: pé pulando 20–75 cm na troca cadeira_levantar→idle_peso
        /// e idle_peso/andar→cadeira_sentar, medido em pe_caso.txt): centro dos dois pés (mundo) agora.</summary>
        public static bool CentroPes(Personagem p, out Vector3 c)
        {
            c = default; var an = p != null ? p.Animator : null;
            var L = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            var R = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightFoot) : null;
            if (L == null || R == null) return false;
            c = (L.position + R.position) * 0.5f; return true;
        }
        /// <summary>04/12/2026 (ep. 6): troca SEM mistura com a raiz mudando de referencial. Toca <paramref name="clipe"/> e avalia o grafo JÁ
        /// neste quadro (TocarAgora; no LOD manual a pose nova só vinha no quadro seguinte, com a raiz já no lugar novo = 1 quadro com o pé
        /// 66 cm adiante) e devolve a raiz em que o CENTRO DOS PÉS da pose nova cai onde estava <paramref name="centroAntes"/> (lido dos ossos;
        /// a constante CLIPE_FRENTE errava o centro em +8…−14 cm conforme o corpo). Chamar com o transform já na guinada final.</summary>
        public static Vector3 RaizSemSalto(Personagem p, string clipe, Vector3 centroAntes, float chaoY)
        {
            var raiz = p.transform.position;
            p.TocarAgora(clipe);
            if (!CentroPes(p, out var depois)) return new Vector3(raiz.x, chaoY, raiz.z);
            var r = raiz + (centroAntes - depois); r.y = chaoY;
            return r;
        }
```

**`Assets/PipaVerse/Scripts/Morador.cs`** (piquenique: Mãe 2, Mãe 3, Pai 2).

(1) Campo novo, junto de `bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; …` (linha 63):

```csharp
        // 04/12/2026 (ep. 6, ninguém desliza): raiz em pé tirada dos pés no fim do cadeira_levantar (AssentoNpc.RaizSemSalto)
        Vector3 raizDePe; bool temRaizDePe;
```

(2) Em `RaizDaCadeira()`, trecho antigo:

```csharp
            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
            return new Vector3(p.x, basePos.y, p.z);
```

Novo:

```csharp
            // 04/12/2026 (ep. 6): em pé, onde o levantar deixou os pés (medido na troca); a constante só antes da 1ª troca
            if (temRaizDePe) return new Vector3(raizDePe.x, basePos.y, raizDePe.z);
            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
            return new Vector3(p.x, basePos.y, p.z);
```

(3) Em `AtualizarCadeira`, fase "levantar". Antigo:

```csharp
                if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
```

Novo:

```csharp
                if (seatT >= d)
                {
                    seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 3: pé 72 cm adiante num quadro): o idle entra JÁ (avaliado) e a raiz em pé sai dos pés
                    if (cc && temRaizSentada && AssentoNpc.CentroPes(m, out var c0)) { raizDePe = AssentoNpc.RaizSemSalto(m, "idle_peso", c0, basePos.y); temRaizDePe = true; }
                }
```

(4) Fase "de_pe". Antigo:

```csharp
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
```

Novo:

```csharp
                // 04/12/2026 (ep. 6, Mãe no piquenique 2: 1 quadro com o idle na raiz do assento, pé 67 cm atrás e raiz 12 cm abaixo pelo Progresso
                // do idle): o cadeira_sentar entra e é avaliado no mesmo quadro em que a raiz volta ao referencial da cadeira
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; if (cc) { m.TocarAgora("cadeira_sentar"); temRaizDePe = false; } }
```

O `m.Tocar(cl, 0f)` da fase "sentar" e o `m.Tocar("idle_peso", 0f)` da fase "de_pe" pedem o mesmo clipe que já está tocando, então não reiniciam (Personagem.Tocar só acerta a velocidade). Resta o erro entre o começo do sentar e o fim do levantar no referencial da raiz: 0,844 contra 0,807 na Mãe 2, cerca de 4 cm de salto. O resto (a pose escalonada do idle contra os pés paralelos do clipe de cadeira) é diferença de pose entre clipes.

**`Assets/PipaVerse/Scripts/Mundo/AgendaNpc.cs`** (bancos: Morador 31, 36, 92, 94, 96).

(5) Em `Chegar()`, caso Sentar. Antigo:

```csharp
                    if (AssentoNpc.Clipes(p)) { raiz0 = AssentoNpc.RaizDe(transform.position, Tri.YawDe(lugar.olhar), p); m.Reposicionar(raiz0, Tri.YawDe(lugar.olhar)); p.Tocar("cadeira_sentar", 0f); }
```

Novo:

```csharp
                    // 04/12/2026 (ep. 6, Morador 94: pé 61 cm num quadro na entrada do banco): a pose do cadeira_sentar é avaliada já e a raiz sai dos pés
                    if (AssentoNpc.Clipes(p))
                    {
                        float yo = Tri.YawDe(lugar.olhar); bool temC = AssentoNpc.CentroPes(p, out var c0);
                        raiz0 = AssentoNpc.RaizDe(transform.position, yo, p); m.Reposicionar(transform.position, yo);
                        if (temC) raiz0 = AssentoNpc.RaizSemSalto(p, "cadeira_sentar", c0, transform.position.y); else p.TocarAgora("cadeira_sentar");
                        m.Reposicionar(raiz0, yo);
                    }
```

(6) Em `Levantar()`. Antigo:

```csharp
                if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, levYaw, p), levYaw); }   // v3: onde o clipe deixou o corpo, sem mistura
```

Novo:

```csharp
                // 04/12/2026 (ep. 6, Morador 36: pé 83 cm num quadro): idle avaliado já, raiz onde o levantar deixou os pés (era a constante EmPe)
                if (AssentoNpc.Clipes(p)) m.Reposicionar(AssentoNpc.CentroPes(p, out var c0) ? AssentoNpc.RaizSemSalto(p, "idle_peso", c0, levDe.y) : AssentoNpc.EmPe(levDe, levYaw, p), levYaw);
```

**`Assets/PipaVerse/Scripts/Mundo/RecolherNoite.cs`**

(7) Em `Passo`, fase Levantando. Antigo:

```csharp
                        if (cc) { m.model.Tocar("idle_peso", 0f); var e = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); m.Reposicionar(new Vector3(e.x, p.pos.y, e.z), p.yaw); }
```

Novo:

```csharp
                        // 04/12/2026 (ep. 6): idle avaliado já e raiz pelos pés (o mesmo salto do Morador/AgendaNpc)
                        if (cc) { Vector3 e; if (AssentoNpc.CentroPes(m.model, out var c0)) e = AssentoNpc.RaizSemSalto(m.model, "idle_peso", c0, p.pos.y); else { m.model.Tocar("idle_peso", 0f); e = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); } m.Reposicionar(new Vector3(e.x, p.pos.y, e.z), p.yaw); }
```

Prova esperada: o SALTO do medidor v2 sai dos 8, e o passo do pé na troca fica ≤ 5 cm. O que sobra é a diferença de pose entre clipes.

### C2. Sentar no banco sem escorregar 38 cm (Morador 96; todo banco em que o NavMesh puxou a chegada)

**Causa:** `AssentoNpc.Chegada` puxa o ponto em pé ideal para o NavMesh (`SamplePosition` até 0,4 m, porque o banco recorta a malha). O NPC para até 0,4 m fora, e `Fazer()` leva a raiz de `raiz0` a `Raiz(lugar)` em `MISTURA_RAIZ` = 0,25 s com os dois pés no chão.

**`AgendaNpc.cs`**: campos e métodos novos (junto de `float DurSentar`):

```csharp
        /// <summary>04/12/2026 (ep. 6, ninguém desliza — Morador 96: pés a 1,3 m/s no começo do cadeira_sentar): o ponto em pé ideal do banco é
        /// puxado para o NavMesh (até 0,4 m) e o que faltava ia no MISTURA_RAIZ (0,25 s) com os dois pés no chão. Agora o que falta é ANDADO,
        /// fora do NavMesh, com o clipe de andar no ritmo da velocidade; só então o cadeira_sentar começa.</summary>
        public static float APROX_VEL = 0.6f, APROX_MIN = 0.03f, APROX_MAX = 0.6f;
        bool aproximando; Vector3 aproxAlvo;
        bool ComecarAproximar()
        {
            if (atv != Atividade.Sentar || lugar == null || !AssentoNpc.Clipes(p)) return false;
            var e = AssentoNpc.EmPe(AssentoNpc.Raiz(lugar, p), Tri.YawDe(lugar.olhar), p); e.y = transform.position.y;
            var d = e - transform.position; d.y = 0f;
            if (d.magnitude <= APROX_MIN || d.magnitude > APROX_MAX) return false;
            nav.AgendaAnima = true; nav.Suspender(true);
            aproximando = true; aproxAlvo = e; return true;
        }
        void Aproximar()
        {
            float dt = Time.deltaTime; var pos = transform.position; var d = aproxAlvo - pos; d.y = 0f; float passo = APROX_VEL * dt, yaw = m.Yaw;
            if (d.magnitude <= passo) { pos = new Vector3(aproxAlvo.x, pos.y, aproxAlvo.z); aproximando = false; }
            else { pos += d * (passo / d.magnitude); yaw = Tri.DampAngle(yaw, Tri.YawDe(d), 8f, dt); }
            m.Reposicionar(pos, yaw);
            string a = m.info != null && !string.IsNullOrEmpty(m.info.andar) ? m.info.andar : "andar";
            if (aproximando) p.TocarLocomocao(APROX_VEL, 0f, a, "correr", 99f, 0.2f, 0.2f); else Chegar();
        }
```

Em `Update()`, `case Fase.Indo:`. Antigo:

```csharp
                    if (nav.Chegou) Chegar();
```

Novo:

```csharp
                    if (aproximando) Aproximar();                                  // 04/12/2026 (ep. 6): o resto até o banco a pé
                    else if (nav.Chegou) { if (!ComecarAproximar()) Chegar(); }
```

Em `Liberar()`, acrescentar no começo: `aproximando = false;   // 04/12/2026 (ep. 6)`. Isso cobre `Desistir` (à noite) e `SoltarParaGrupo`.

Com o C1 junto, o `MISTURA_RAIZ` passa a mover só os poucos cm entre o centro dos pés e o referencial ideal.

**Fica em aberto (decisão do dono, não inventei):** a guinada vira `lugar.olhar` (de costas para o banco) de uma vez na entrada do sentar. É um giro de até 180° num quadro, com os pés girando em volta do centro. Não existe clipe de virar no lugar. As opções são: virar durante a aproximação a pé, andando de lado no último passo, ou pedir um clipe de virar.

### C3. Giro parado com pose velha (Morador 92: 40 cm, até 1,05 m/s; inícios de caminhada do 31, 36, 94 e 96)

**Causa:** em `NavegacaoNpc.cs` (bloco "gira para onde anda"), a guinada vai à direção de `ag.velocity` a 8/s assim que o agente passa de 0,15 m/s, antes de o corpo andar (`vReal` ≈ 0) e com o idle tocando. O LOD (`Deslocando` só olha a posição) conta "parado" e avalia a pose a cada 0,25 s. Resultado: os pés giram rígidos em volta da raiz.

(a) **`Assets/PipaVerse/Scripts/Mundo/LodPersonagens.cs`**, em `Deslocando`. Antigo:

```csharp
            if (posAndar.TryGetValue(an.a, out var u)) { float dt = t - u.w; if (dt > 0.01f) { float dx = p.x - u.x, dz = p.z - u.z; vel = Mathf.Sqrt(dx * dx + dz * dz) / dt; veloz = vel > 0.15f; } }
            posAndar[an.a] = new Vector4(p.x, p.y, p.z, t);
```

Novo (o giro conta como deslocamento do pé: meia base, 0,2 m × ω):

```csharp
            // 04/12/2026 (ep. 6, Morador 92 girando parado com a pose de 0,25 s atrás: pés a 1,05 m/s): o giro da raiz também arrasta o pé
            // (raio ≈ meia base, GIRO_RAIO_PE m): conta como velocidade, e o maxDt encolhe enquanto gira
            float guin = an.a.transform.eulerAngles.y;
            if (posAndar.TryGetValue(an.a, out var u)) { float dt = t - u.w; if (dt > 0.01f) { float dx = p.x - u.x, dz = p.z - u.z; vel = Mathf.Sqrt(dx * dx + dz * dz) / dt;
                if (guinAndar.TryGetValue(an.a, out var g0)) vel += Mathf.Abs(Mathf.DeltaAngle(g0, guin)) * Mathf.Deg2Rad / dt * GIRO_RAIO_PE; veloz = vel > 0.15f; } }
            posAndar[an.a] = new Vector4(p.x, p.y, p.z, t); guinAndar[an.a] = guin;
```

Mais o campo `readonly Dictionary<Animator, float> guinAndar = new Dictionary<Animator, float>(); public static float GIRO_RAIO_PE = 0.2f;`. Também `if (posAndar.Count > 4000) { posAndar.Clear(); guinAndar.Clear(); }`.

(b) **`NavegacaoNpc.cs`**: girar só com o corpo andando, para os pés darem passo no giro. Antigo:

```csharp
            if (vel > 0.15f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f)) * Mathf.Deg2Rad;
```

Novo:

```csharp
            // 04/12/2026 (ep. 6, Morador 92: corpo girando parado com o idle, pés rodando em volta da raiz): o giro por quadro fica limitado pelo
            // deslocamento real (raio de giro RAIO_GIRO m); sem o corpo andar, não gira no lugar
            if (vel > 0.15f)
            {
                float alvo = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f));
                float giroMax = Mathf.Max(vReal, GIRO_V_MIN) / RAIO_GIRO * dt * Mathf.Rad2Deg;
                yaw = (yaw * Mathf.Rad2Deg + Mathf.Clamp(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, alvo), -giroMax, giroMax)) * Mathf.Deg2Rad;
            }
```

Com `public static float RAIO_GIRO = 0.35f, GIRO_V_MIN = 0.1f;`.

**Risco do (b), testar antes:** se o NavMeshAgent move o corpo numa direção diferente da que ele olha, nos primeiros passos ele anda meio de lado. Se isso aparecer, fica só o (a) e se discute um clipe de virar.

### C4. Levantar do banco: os dois pés voltam 31 cm (Morador 92), a confirmar

Hipótese: no `Levantar()`, `AssentoNpc.Sentar(gameObject, lugar, 1f - kLev)` leva `pes.frente` (até +30 cm, aplicada no quadril com o corpo inteiro) a 0 enquanto o clipe tem os pés no chão. Antes de corrigir, falta uma medida: `pes.FrenteAplicada` no levantar. Basta acrescentar `pes[…]` ao `ep6_pe_caso.cs`.

Correção proposta, se a medida confirmar: em `ComecarLevantar()`, passar a frente aplicada para a raiz (`levDe = transform.position + Tri.Frente(m.Yaw) * asn.Frente`), zerar `pes.frente` no mesmo quadro e chamar `AssentoNpc.Sentar` no `Levantar()` sem a frente. Corpo e pés ficam onde estão, e o clipe levanta a partir da raiz certa.

---

## 3. Artefatos do medidor v1 e o que mudou (`tools/ue/rs/ep6_pe_apoio.cs`, já editado)

1. **"Apoiado" pela menor altura de pé da gravação inteira.** Com o pé ora no chão ora num degrau, ou o corpo sentando, quase não sobrava janela válida: 0 janelas pelo critério v1 em 120 s nos 8 casos. As que sobravam eram justamente as da troca de clipe. **v2:** tornozelo ≤ (menor altura tornozelo–chão do próprio corpo, chão por raio sob o pé) + 3 cm, com teto de 13 cm.
2. **Salto contado como deslize de 2–3 m/s.** **v2:** é SALTO quando ≥ 70 % do deslocamento da janela cai num único passo de amostra e esse passo passa de 5 cm. Sai numa linha à parte, com o par de clipes da troca.
3. **Rótulo de clipe do começo da janela** ("idle_peso" no começo do sentar, "cadeira_sentado" no Morador 31). **v2:** grava o clipe do passo maior.
4. **Uma janela isolada contava como NPC deslizando.** **v2:** DESLIZA só com ≥ 2 janelas seguidas. A janela isolada sai como "isolada" (exemplo: o 0,26 m/s do clipe cadeira_sentar do Pai 2).
5. **Teletransporte** (empinador reposicionado pela missão, esqueleto levado por outro sistema: Empinador_Igor a 141 m/s, Caio 84 m) virava deslize. **v2:** raiz ou pé pulando > 1 m num quadro quebra a janela.
6. **v2 grava raiz e pé no referencial da raiz** da janela pior. Pé local ≈ 0 com raiz andando = pose parada. Raiz ≈ 0 com pé andando = clipe ou IK.
7. **"Na tela"** agora exige `renderer.isVisible` além do frustum.

Primeira rodada do v2 (04:48): DESLIZA 2 (Morador 34: 0,67 m/s em 2 janelas, início de caminhada; Morador 36: o congelamento transitório), SALTO 1. Na tela 0 de 0. Antes, Empinador_Caio também apareceu andando a 2,40 m/s com o pé no referencial = 0, pose parada; é o caso que a sessão principal investiga com o `ep6_congelado.cs`.

---

## 4. Pendências

- **Congelamento transitório (Morador 36, Empinador_Caio):** a pose fica parada enquanto o corpo anda, por cerca de 2 s. Quando sondei, já animava. Próxima medida: deixar um sensor de 60 s só nele, gravando `ModoManual`, a `acc` do LOD, `quadroGrafo`, remontagem do corpo e a guarda do Personagem, e pegar o momento.
- Guinada instantânea na entrada do banco (C2, em aberto).
- C4 depende da medida de `pes.FrenteAplicada`.

## 5. Os 62–66 "ocultos" (`pe_ocultos.txt`)

Única câmera ligada: `CameraPrincipal` (é a `Camera.main`). Ocultos a menos de 400 m: 62 na leitura das 04:40, 64–66 nas seguintes.
- **60 sem SkinnedMeshRenderer nenhum**, a 237–391 m (mediana 355 m): corpo **desmontado** pela desmontagem por distância do `NpcsGenies` (raio de montagem + 30 m de histerese, 10 s seguidos longe; nunca desmonta quem está na tela a menos de 40 m). Nas leituras seguintes a faixa foi de 72–126 até 400 m, conforme a câmera.
- **2 com o renderer desligado**, a 71 e 186 m: `AgendaNpc` em casa (`Atividade.Casa` → `Mostrar(false)`).
- **Nenhum** dos ocultos tem renderer ligado com `isVisible` = true, em nenhuma câmera, inclusive sombra e Scene. Ninguém os desenha. O pé deles não pode ser visto deslizando e o medidor faz bem em pulá-los.

---

# v2 — 04/12/2026 (refeita depois da reprovação do avaliador)

> **Estado das medidas:** o Unity **caiu às ~04:52** — crash em `tools/ue/rs/ep6_limpo.cs:12` (`GameObject.Find` dentro de corrotina; script
> da sessão principal, Editor.log, "Crash!!!") — e o **disco D: está 100 % cheio (0 bytes livres)**. Não reabri o Unity (regra). Os dois
> scripts novos (`ep6_congela_causa.cs` — já em tools/ue/rs; `ep6_pe_objeto.cs` — ficou no scratchpad, o D: recusou a gravação) estão
> prontos e NÃO rodaram. Tudo abaixo que não cita arquivo de medida é **dedução pelo código** + os quadros já gravados em `pe_caso.txt`.

## P0 (PRIORIDADE). Congelamento: corpo andando, pernas paradas — Morador 92, Morador 36, Empinador_Caio

### Os números (pe_caso.txt, Morador 92)
q36005–q36024 (≈ 1,4 s): `Lloc` do pé esquerdo (−0,134; −0,037…−0,035; 0,188) e do direito (0,179; −0,037; −0,167) **idênticos em 20
quadros**, enquanto: o clipe troca idle_peso → andar_natural (q36014), o peso do mixer vai 0,21 → 0,41 → 0,64 → 0,87 → 1, o tempo do
andar vai 0,00 → 0,24 → 0,32 → … → 0,71 (o grafo É avaliado todo quadro: LOD `maxDt` 0,069/0,058), a raiz anda 0,6 m. Em q36025 a pose
destrava de uma vez (Lloc salta para (−0,052; 0,054; −0,281)) e o ajuste do PesNoChaoNpc vai de 1 para −93 mm (ele também estava
lendo a pose velha). Morador 36 (medidor v2): 29 janelas seguidas, raiz 1,21 m/s, pé local 0. Empinador_Caio: raiz 2,40 m/s, pé local 0.

### Causa (pelo código; a peça que falta medir está no fim)
`PoseCalculadaGenies` (`[DefaultExecutionOrder(20000)]`) faz, a cada quadro:
- `LateUpdate`: com uma fonte de pose ativa, `CapturarPoseAnimada` guarda os ossos ("pose animada") num snapshot e aplica a pose
  calculada por cima com `Slerp(rotAnim, alvo, c.perna[i] ? peso * pesoPernas : peso)`;
- `Update` (linha 253): `RestaurarPoseAnimada()` devolve o snapshot aos ossos — para o Animator do quadro seguinte partir da pose limpa.

Isso só funciona se a animação for aplicada **depois** do `Update` dela. No grafo em tempo de jogo é assim (o Unity anima depois de todos
os Update). Mas no **modo manual do LodPersonagens** o `AvaliarManual` (graph.Evaluate) roda no `LodPersonagens.Update`, ordem **0**, ANTES
do `PoseCalculadaGenies.Update`, ordem **20000** → a ordem do quadro vira:
1. `LodPersonagens.Update` (0): Evaluate → ossos com a pose NOVA (andar t = 0,32…);
2. `PoseCalculadaGenies.Update` (20000): **restaura o snapshot do quadro anterior por cima** → ossos com a pose VELHA;
3. `PoseCalculadaGenies.LateUpdate`: captura de novo essa pose velha como "animada" e aplica a pose calculada.

Nas **pernas** o peso é `peso × pesoPernas`, e as fontes dos NPCs que andam põem as pernas em ZERO:
- `GestosNpc.PosePesoPernas => 0f` ("só da cintura para cima") — o gesto (celular/beber) de quem passeia (Morador 92 e 36: "Passear Fazendo");
- `EmpinarComoJogador`: `pernas → 0` quando anda (`andandoPeloCorpo && pernasAndam`, linha 187) — o Empinador_Caio.

Com peso 0 a perna fica = snapshot = a pose de quando o gesto começou → **pernas congeladas** enquanto a raiz anda, por todo o gesto,
só no NPC com o LOD em manual (de 35 m para lá; `cada` ≥ 2). Destrava quando o gesto acaba (PoseAtiva falso → restaura uma última vez e
`temSnapshot = false`) — o q36025 do Morador 92. Bate também com o tronco: o tronco segue o gesto (peso 1) e só as pernas param.

### Correção exata
**`Assets/PipaVerse/Scripts/Personagem.cs`** — marcar o quadro em que o grafo manual foi avaliado:
- campo novo, junto de `int quadroGrafo = -10;`:
```csharp
        /// <summary>04/12/2026 (ep. 6, pernas congeladas no LOD manual): quadro em que o grafo foi avaliado à mão (AvaliarManual/ModoManual/TocarAgora)
        /// — o PoseCalculadaGenies não devolve o snapshot velho por cima de uma pose avaliada neste quadro.</summary>
        public int QuadroAvaliado { get; private set; } = -1;
```
- em `AvaliarManual`, antigo `graph.Evaluate(dt);` → novo `graph.Evaluate(dt); QuadroAvaliado = Time.frameCount;   // 04/12/2026`
- em `ModoManual`, antigo `graph.Evaluate(0f);` → novo `graph.Evaluate(0f); QuadroAvaliado = Time.frameCount;   // 04/12/2026`
- em `TocarAgora`, antigo `if (graph.IsValid()) graph.Evaluate(0f);` → novo `if (graph.IsValid()) { graph.Evaluate(0f); QuadroAvaliado = Time.frameCount; }   // 04/12/2026`

**`Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs`** — antigo (linha 253):
```csharp
        void Update() => RestaurarPoseAnimada();
```
novo:
```csharp
        // 04/12/2026 (ep. 6, Morador 92/36 e Empinador_Caio: pernas paradas 1,4 s com o corpo andando 0,6 m): no LOD manual o Evaluate do
        // LodPersonagens.Update (ordem 0) roda ANTES deste Update (20000); devolver o snapshot aqui apagava a pose recém-avaliada e o LateUpdate
        // recapturava a pose velha — com pernas a peso 0 (GestosNpc, EmpinarComoJogador andando) elas ficavam congeladas. Pose avaliada
        // neste quadro = o snapshot é velho: descarta. Sem avaliação neste quadro (grafo em tempo de jogo, ou vez pulada do LOD): restaura como antes.
        Personagem personagem; bool personagemBuscado;
        void Update()
        {
            if (!personagemBuscado) { personagem = GetComponentInParent<Personagem>(); personagemBuscado = true; }
            if (personagem != null && personagem.QuadroAvaliado == Time.frameCount) { temSnapshot = false; return; }
            RestaurarPoseAnimada();
        }
```
(no `Configurar` acrescentar `personagemBuscado = false;` — troca de corpo).

**Alternativa de uma linha (se preferirem):** `[DefaultExecutionOrder(20001)]` no `LodPersonagens` — o Evaluate manual passa para depois do
restauro (fica com a mesma ordem do grafo em tempo de jogo) e, de quebra, o "trocou" do LOD já vê no mesmo quadro as trocas de clipe
feitas nos Update do Morador/AgendaNpc. Mais abrangente (muda o momento de tudo que o LOD faz); por isso a principal é a de cima.

**Prova (pronta, não rodou):** `tools/ue/rs/ep6_congela_causa.cs` — 75 s, todo personagem a até 200 m: no 1º congelamento grava alvo da
saída do grafo × `LOD.a` × `p.Animator`, `animator.enabled`, `avatar.isValid`, `hasBoundPlayables`, modo/tocando do grafo, comps de pose
ligados e — a peça decisiva — `PoseCalculadaGenies on / temSnapshot / fonte / PoseAtiva / peso / pernas`. Esperado: fonte GestosNpc ou
EmpinarComoJogador, PoseAtiva = true, pernas = 0,00, temSnapshot = true, alvo == p.Animator == LOD.a, enabled/isValid = true. Depois da
correção: 0 congelamentos em 75 s e o DESLIZA do medidor v2 sem as linhas "pé no referencial da raiz 0,00".

## C1 v2. Troca de clipe com raiz mudando: mistura de F = 0,25 s com a raiz levada junto (substitui o C1)

**Por que o v1 não bastava:** o centro dos pés fica em ≤ 4 cm, mas cada pé pula 15–25 cm num quadro (Mãe 2 q35564→q35567: pé E
(767,26; 46,61) → (767,36; 46,78), pé D (767,35; 46,50) → (767,27; 46,30); q35279→q35281; Morador 36 q36313→q36315) — a pose do
idle é escalonada (±16–22 cm) e a do clipe de cadeira tem os pés paralelos.

**Como fica:** troca com mistura `F = AssentoNpc.MISTURA_TROCA = 0,25 s` e a raiz levada em linha reta da antiga (R0) para a nova (R1)
com **o mesmo peso do mixer** `k = fadeT / fadeDur` (Personagem.AplicarPesos, Personagem.cs:567). Com R = R0 + k·(R1 − R0), cada pé no
mundo = R0 + k·Δ + (1−k)·f_velho + k·f_novo, que vai **em linha reta** da posição do clipe velho (k = 0) à do novo (k = 1): sem salto.
**Honestidade sobre o resultado:** o pé que precisa ir 15–25 cm vai em 0,25 s = 0,6–1,0 m/s numa janela só (o medidor não conta: < 2
janelas). É o mínimo sem um clipe de passo; para ficar ≤ 0,25 m/s seria F = 0,6–1,0 s (fica mole). Proponho F = 0,25 s ajustável.

R1 sem avaliar o clipe novo: R1 = (centro dos pés no mundo agora, da pose velha) − giro × (centro local dos pés do clipe novo em t = 0).
O centro local de cada clipe é medido **uma vez por corpo** (na 1ª vez que o clipe está com peso 1 e t < 0,05 s) e guardado; até lá vale
a constante lida em pe_caso.txt.

**`Personagem.cs`** — novo, junto de `public float Progresso`:
```csharp
        /// <summary>04/12/2026 (ep. 6): peso do clipe atual no mixer (0 → 1 na mistura; o mesmo k do AplicarPesos). Quem leva a raiz junto na troca usa este peso.</summary>
        public float PesoMistura => fadeDur > 0f ? Mathf.Clamp01(fadeT / fadeDur) : 1f;
```

**`AssentoNpc.cs`** — substitui o `RaizSemSalto` do v1 (depois de `MISTURA_RAIZ`):
```csharp
        /// <summary>04/12/2026 (ep. 6): s da mistura na troca com a raiz mudando de referencial (idle↔cadeira_*), com a raiz levada junto pelo peso do mixer.</summary>
        public static float MISTURA_TROCA = 0.25f;
        /// <summary>04/12/2026: centro local (referencial da raiz, × 1/humanScale) dos pés no 1º quadro de cada clipe — valores de pe_caso.txt
        /// (Mãe 2/3: idle_peso (0,02; 0,004); cadeira_sentar (0; 0,84/0,8175 → 1,03)); trocados pela medida de cada corpo (CentroLocal).</summary>
        public static readonly Dictionary<string, Vector2> CENTRO_INICIO = new Dictionary<string, Vector2> { { "idle_peso", new Vector2(0.024f, 0.005f) }, { "cadeira_sentar", new Vector2(0f, 1.03f) } };
        static readonly Dictionary<(int, string), Vector3> centroMedido = new Dictionary<(int, string), Vector3>();
        /// <summary>Centro dos dois pés (mundo) agora.</summary>
        public static bool CentroPes(Personagem p, out Vector3 c) { /* igual ao v1 */ }
        /// <summary>Chamar todo quadro de quem usa as trocas: na 1ª vez que <paramref name="clipe"/> está sozinho (peso 1) e com t &lt; 0,05 s, mede o centro local dos pés dele neste corpo.</summary>
        public static void MedirInicio(Personagem p, string clipe)
        {
            if (p == null || p.ClipeReal != clipe || p.PesoMistura < 1f || p.Tempo > 0.05f || centroMedido.ContainsKey((p.GetInstanceID(), clipe))) return;
            if (CentroPes(p, out var c)) centroMedido[(p.GetInstanceID(), clipe)] = p.transform.InverseTransformPoint(c);
        }
        /// <summary>04/12/2026 (ep. 6): raiz em que o 1º quadro de <paramref name="clipe"/> põe o centro dos pés onde ele está agora (sem avaliar o clipe novo).
        /// Salvaguarda: corpo sem ossos de pé, ou resultado a mais de 0,25 m da <paramref name="reserva"/> (a constante antiga) → a reserva.</summary>
        public static Vector3 RaizPelosPes(Personagem p, string clipe, float yaw, float chaoY, Vector3 reserva)
        {
            if (!CentroPes(p, out var c)) return reserva;
            Vector3 loc;
            if (!centroMedido.TryGetValue((p.GetInstanceID(), clipe), out loc))
            { if (!CENTRO_INICIO.TryGetValue(clipe, out var k)) return reserva; loc = new Vector3(k.x, 0f, k.y) * Hs(p); }
            var r = c - Tri.Rot(yaw) * new Vector3(loc.x, 0f, loc.z); r.y = chaoY;
            var d = r - reserva; d.y = 0f;
            return d.magnitude > 0.25f ? reserva : r;
        }
```
(`Hs` já existe; `using System.Collections.Generic` já está no arquivo.) A salvaguarda pedida "se `p.Animacao != clipe`" vale para o v1
(avaliava o clipe); aqui o clipe novo NÃO é avaliado, então a checagem equivalente é a do `centroMedido` só gravar com `ClipeReal == clipe`.

**`Morador.cs`** (piquenique):
- campos: `Vector3 raizDePe, trocaDe, trocaPara; bool temRaizDePe, trocando;   // 04/12/2026 (ep. 6): raiz em pé e a troca com mistura`
- em `RaizDaCadeira()`, primeira linha depois do `if (rotaPropria …) return basePos;`:
```csharp
            // 04/12/2026 (ep. 6, mistura de troca): a raiz vai de trocaDe a trocaPara com o peso do mixer (pés em linha reta, sem salto)
            if (trocando) { float k = model.PesoMistura; if (k >= 1f) trocando = false; return Vector3.Lerp(trocaDe, trocaPara, k); }
```
  e no ramo em pé (antes do cálculo com `CADEIRA_CLIPE_FRENTE`): `if (temRaizDePe) return new Vector3(raizDePe.x, basePos.y, raizDePe.z);`
- fase "levantar", antigo `if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }` → novo:
```csharp
                if (seatT >= d)
                {
                    seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 3/2: pé 72–75 cm num quadro e cada pé 15–25 cm): idle_peso com mistura MISTURA_TROCA e a raiz
                    // levada junto, da raiz do assento até onde o idle põe os pés onde o levantar os deixou
                    if (cc && temRaizSentada)
                    {
                        float hs = m.Animator != null && m.Animator.isHuman ? m.Animator.humanScale : 1f;
                        var reserva = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs); reserva.y = basePos.y;
                        trocaDe = transform.position; raizDePe = AssentoNpc.RaizPelosPes(m, "idle_peso", yaw, basePos.y, reserva); temRaizDePe = true;
                        trocaPara = raizDePe; trocando = true; m.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA);
                    }
                }
```
- fase "de_pe", antigo `m.Tocar("idle_peso", cc ? 0f : 0.3f);` → novo `if (!trocando) m.Tocar("idle_peso", cc ? AssentoNpc.MISTURA_TROCA : 0.3f);   // 04/12/2026` e
  antigo `if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }` → novo:
```csharp
                if (seatT > seatNext)
                {
                    seatPhase = "sentar"; seatT = 0f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 2: 1 quadro com o idle na raiz do assento, pé 67 cm, e depois 17–24 cm): sentar com mistura e a raiz
                    // levada junto da raiz em pé até a do assento (a do assento é fixa: a cadeira manda)
                    if (cc && temRaizSentada) { trocaDe = transform.position; trocaPara = new Vector3(raizSentada.x, basePos.y, raizSentada.z); trocando = true; temRaizDePe = false; m.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
                }
```
- fase "sentar", antigo `m.Tocar(cl, cc ? 0f : 0.2f);` → novo `if (!trocando || !cc) m.Tocar(cl, cc ? AssentoNpc.MISTURA_TROCA : 0.2f);   // 04/12/2026`
  (o mesmo clipe não reinicia; e enquanto `trocando` o `w` de altura da `RaizDaCadeira` usa o Lerp acima: some o "raiz 12 cm abaixo pelo
  Progresso do idle").
- no começo de `AtualizarCadeira`: `AssentoNpc.MedirInicio(m, "idle_peso"); AssentoNpc.MedirInicio(m, "cadeira_sentar");   // 04/12/2026`

**`AgendaNpc.cs`** (banco) — `Chegar()`, antigo `if (AssentoNpc.Clipes(p)) { raiz0 = AssentoNpc.RaizDe(transform.position, Tri.YawDe(lugar.olhar), p); m.Reposicionar(raiz0, Tri.YawDe(lugar.olhar)); p.Tocar("cadeira_sentar", 0f); }` → novo:
```csharp
                    // 04/12/2026 (ep. 6, Morador 94: pé 61 cm num quadro): cadeira_sentar com mistura MISTURA_TROCA; a raiz vai da posição atual até a do
                    // clipe junto com o peso (Fazer: trocaDe→raiz0 por PesoMistura e depois raiz0→assento no MISTURA_RAIZ)
                    if (AssentoNpc.Clipes(p)) { float yo = Tri.YawDe(lugar.olhar); trocaDe = transform.position; raiz0 = AssentoNpc.RaizPelosPes(p, "cadeira_sentar", yo, transform.position.y, AssentoNpc.RaizDe(transform.position, yo, p)); p.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
```
  campo `Vector3 trocaDe;` e em `Fazer()` (Sentar), antigo `var pos = AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : …` → novo
  `var pos = AssentoNpc.Clipes(p) ? (p.PesoMistura < 1f ? Vector3.Lerp(trocaDe, raiz0, p.PesoMistura) : Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01((tFase - AssentoNpc.MISTURA_TROCA) / AssentoNpc.MISTURA_RAIZ))) : …   // 04/12/2026`
  (a guinada para `lugar.olhar` continua de uma vez — item em aberto do v1).
- `Levantar()`, antigo `if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, levYaw, p), levYaw); }` → novo (com o `else p.Tocar("idle_peso", 0f)` pedido):
```csharp
                // 04/12/2026 (ep. 6, Morador 36: pé 83 cm num quadro): raiz em pé pelos pés (reserva = a constante antiga); a mistura de saída é a do NavegacaoNpc
                if (AssentoNpc.Clipes(p)) { var e = AssentoNpc.RaizPelosPes(p, "idle_peso", levYaw, levDe.y, AssentoNpc.EmPe(levDe, levYaw, p)); m.Reposicionar(e, levYaw); p.Tocar("idle_peso", 0f); }
                else { p.Tocar("idle_peso", 0f); m.Reposicionar(levPara, levYaw); }
```
  Aqui a troca fica sem mistura de propósito: o `Terminar()` devolve o corpo ao NavMesh no mesmo quadro (sem dono para levar a raiz por
  0,25 s); o salto que resta é a diferença de pose (15–25 cm por pé). Se quiserem a mistura aqui também: manter a fase Saindo por mais
  `MISTURA_TROCA` s levando a raiz de levDe a e por `p.PesoMistura` e só então `Terminar()`.

**`RecolherNoite.cs`** — fase Levantando, antigo `if (cc) { m.model.Tocar("idle_peso", 0f); var e = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); m.Reposicionar(new Vector3(e.x, p.pos.y, e.z), p.yaw); }` → novo:
```csharp
                        // 04/12/2026 (ep. 6): raiz em pé pelos pés (reserva = constante antiga)
                        if (cc) { var res = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); var e = AssentoNpc.RaizPelosPes(m.model, "idle_peso", p.yaw, p.pos.y, new Vector3(res.x, p.pos.y, res.z)); m.model.Tocar("idle_peso", 0f); m.Reposicionar(e, p.yaw); }
```

**`GTA4/Populacao/OcupanteCenario.cs`** — o mesmo salto:
- linha 65, antigo `if (AssentoNpc.Clipes(p)) raiz0 = AssentoNpc.RaizDe(transform.position, yawAlvo, p); p?.Tocar(AssentoNpc.Nome(p, "sentar"), AssentoNpc.Clipes(p) ? 0f : 0.25f);` → novo
  `if (AssentoNpc.Clipes(p)) { trocaDe = transform.position; raiz0 = AssentoNpc.RaizPelosPes(p, "cadeira_sentar", yawAlvo, transform.position.y, AssentoNpc.RaizDe(transform.position, yawAlvo, p)); } p?.Tocar(AssentoNpc.Nome(p, "sentar"), AssentoNpc.Clipes(p) ? AssentoNpc.MISTURA_TROCA : 0.25f);   // 04/12/2026 (ep. 6)`
  e linha 134, antigo `Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ))` → novo
  `(p.PesoMistura < 1f ? Vector3.Lerp(trocaDe, raiz0, p.PesoMistura) : Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01((tFase - AssentoNpc.MISTURA_TROCA) / AssentoNpc.MISTURA_RAIZ)))`; campo `Vector3 trocaDe;` na linha 25.
- linha 102, antigo `if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, yawAlvo, p), yawAlvo); }   // v3` → novo
  `if (AssentoNpc.Clipes(p)) { var e = AssentoNpc.RaizPelosPes(p, "idle_peso", yawAlvo, levDe.y, AssentoNpc.EmPe(levDe, yawAlvo, p)); p.Tocar("idle_peso", 0f); m.Reposicionar(e, yawAlvo); }   // 04/12/2026 (ep. 6): raiz pelos pés`

**`LodPersonagens.cs`** — `AnimarPorDistancia`, antigo `an.p.AvaliarManual(an.acc); an.acc = 0f; AvaliacoesManuais++;` → novo:
```csharp
                // 04/12/2026 (ep. 6): na troca de clipe o tempo somado (até 0,25 s) ia todo para o clipe NOVO — o 1º quadro dele já saía 0,24 s adiante
                // (Morador 92: t 0,02 → 0,24 num quadro) e a mistura de 0,25 s pulava; na troca avança só o quadro
                an.p.AvaliarManual(trocou ? Mathf.Min(an.acc, dt) : an.acc); an.acc = 0f; AvaliacoesManuais++;
```

**PÉ×OBJETO (lei 5) — a raiz em pé pelos pés fica 7–15 cm mais perto do assento que a constante** (Mãe 3: +8 cm; Pai 2: +13 cm;
Morador 36): script `ep6_pe_objeto.cs` (malha do pé assada × colisor de malha da cadeira/banco, paridade de cascas, profundidade e folga
em mm, por fase; FALHA se > 1 mm). **Não rodou** (Unity caído). Se der FALHA na Mãe 3 ou no Morador 36 com a raiz nova: a correção é
afastar só a raiz em pé o que falta (a fase em pé não tem clipe preso ao assento) — `raizDePe += Tri.Frente(yaw) * (pen + 0,001)` — e nunca
encostar o pé por dentro do objeto. Precisa ser medido ANTES de aplicar o C1 v2 (com a constante) e DEPOIS.

## C2 v2. Sentar no banco andando o resto (Morador 96) — com o que o avaliador pediu

Sobre o C2 do v1 (`ComecarAproximar`/`Aproximar`), mais:
- **linha 68** do AgendaNpc, antigo
  `if (nav == null || !nav.Ativa && fase != Fase.Fazendo && fase != Fase.Saindo) return;` → novo
  `if (nav == null || !nav.Ativa && fase != Fase.Fazendo && fase != Fase.Saindo && !aproximando) return;   // 04/12/2026 (ep. 6): a navegação fica suspensa na aproximação a pé`
- **`Liberar()`** — no começo: `if (aproximando) { aproximando = false; nav.AgendaAnima = false; nav.Suspender(false); }   // 04/12/2026 (ep. 6): religa a navegação`
- **Interrupção** (bloco `if (Interrompido)`): acrescentar antes do `else return;`
  `else if (aproximando) { }   // 04/12/2026: a ≤ 0,6 m do banco segue andando e senta (a conversa/irritação pega depois); briga → Liberar() religa`
  e no `EmBriga`: `if (aproximando && EmBriga) { Liberar(); return; }`
- **Não andar de lado** — em `Aproximar()`, antigo `float passo = APROX_VEL * dt` → novo
  `float dYaw = Mathf.DeltaAngle(m.Yaw * Mathf.Rad2Deg, Tri.YawDe(d) * Mathf.Rad2Deg); float vAprox = APROX_VEL * Mathf.Max(0f, Mathf.Cos(dYaw * Mathf.Deg2Rad)); float passo = vAprox * dt;`
  e o andar tocado com `vAprox` (`p.TocarLocomocao(vAprox, …)`; com `vAprox` < 0,08 vira o giro parado do C3 abaixo: idle, ≤ 72°/s).
- **Obstáculo** — em `ComecarAproximar()`, antes de `aproximando = true`:
```csharp
            // 04/12/2026: nada no caminho até o ponto em pé (perna de banco, lixeira, outra pessoa): esfera de 0,15 m a 0,3 m do chão
            var o = transform.position + Vector3.up * 0.3f;
            if (Physics.SphereCast(o, 0.15f, d.normalized, out _, d.magnitude, Tri.MascaraCenario | (1 << Tri.CamadaMoradores), QueryTriggerInteraction.Ignore)) return false;
```
  (sem caminho livre: senta como hoje, pelo `MISTURA_RAIZ`.)

## C3 v2. Giro (substitui C3a e C3b, retirados)

**`NavegacaoNpc.cs`**, bloco "gira para onde anda" (linhas ~437–439), antigo:
```csharp
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            if (vel > 0.15f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f)) * Mathf.Deg2Rad;
```
novo:
```csharp
            // 04/12/2026 (ep. 6, Morador 92: corpo girando parado com o idle, pés rodando 40 cm em volta da raiz): (1) a translação é freada por cos Δ
            // (Δ = entre para onde olha e para onde o agente quer ir; > 90° = não anda) — o corpo não anda de lado nem de costas; (2) parado (corpo a
            // < 0,15 m/s) gira no máximo GIRO_PARADO_GRAUS/s: com o pé a ~0,2 m do eixo, 72°/s = 0,25 m/s, o limite do deslize
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            var quer = ag.desiredVelocity; quer.y = 0f;
            if (quer.sqrMagnitude > 0.0001f)
            {
                float dYaw = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(quer) * Mathf.Rad2Deg);
                ag.speed = velocidade * Mathf.Max(0f, Mathf.Cos(dYaw * Mathf.Deg2Rad));
                float alvo = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(quer) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f));
                float passo = Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, alvo);
                if (vReal < 0.15f) passo = Mathf.Clamp(passo, -GIRO_PARADO_GRAUS * dt, GIRO_PARADO_GRAUS * dt);
                yaw = (yaw * Mathf.Rad2Deg + passo) * Mathf.Deg2Rad;
            }
```
com `public static float GIRO_PARADO_GRAUS = 72f;`. Cuidado: `ag.speed` é escrito também pela fuga/rota (linhas 230/233/248) — aqui
só no ramo normal (sem `fuga`), e `DefinirVelocidade` continua sendo a velocidade-base (`velocidade`). Com o LOD em manual a pose do giro
parado continua a cada `maxDt` (0,25 s): a 72°/s o pé anda 6 cm entre avaliações, no limite; para ficar abaixo, contar o giro no
`Deslocando` do LOD (o C3a antigo) — deixo como opcional, o avaliador mandou tirar.

## Ordem para aplicar (quando houver Unity e espaço em disco)
1. **P0** (Personagem.QuadroAvaliado + PoseCalculadaGenies.Update) — rodar `ep6_congela_causa.cs` antes (confirma a causa) e depois (0 congelamentos).
2. C1 v2 + LOD `trocou` — `ep6_pe_objeto.cs` antes/depois na Mãe 3 e no Morador 36; `ep6_pe_apoio.cs` v2 (SALTO some).
3. C2 v2, C3 v2 — `ep6_pe_apoio.cs` v2.

---

# v3 — 04/12/2026 (código final; P0 já aplicado pela sessão principal: `[DefaultExecutionOrder(20001)]` no LodPersonagens + `OnDisable() => RestaurarPoseAnimada()` no PoseCalculadaGenies)

Substitui C1/C2/C3 da v2 (reprovados). Tudo antigo → novo, comentário datado 04/12/2026. Nada em PipaJogabilidade, AjustesPipaJogador,
AvatarJogador; sem quadril solto. Constantes novas ficam no `AssentoNpc` (MISTURA_TROCA, CENTRO_INICIO) e no `NavegacaoNpc` (GIRO_PARADO_GRAUS).

## C1 v3 — troca de clipe com a raiz mudando de referencial: mistura de 0,25 s e raiz levada pelo peso do mixer

### C1.1 `Personagem.cs` — peso da mistura legível em qualquer ponto do quadro

(a) campos, antigo (linha 69):
```csharp
        float fadeDur, fadeT;
```
novo:
```csharp
        float fadeDur, fadeT;
        int quadroFade = -1;   // 04/12/2026 (ep. 6): quadro em que o Update já somou o dt em fadeT (PesoMistura lido antes ou depois do Update dá o mesmo k)
```
(b) `Update`, antigo (linha 633):
```csharp
            fadeT += Time.deltaTime;
```
novo:
```csharp
            fadeT += Time.deltaTime; quadroFade = Time.frameCount;   // 04/12/2026 (ep. 6)
```
(c) novo, logo depois de `public float Progresso => …;` (linha 495):
```csharp
        /// <summary>04/12/2026 (ep. 6, NPCs sem deslizar): peso do clipe atual no mixer NESTE quadro (o mesmo k = fadeT/fadeDur do AplicarPesos).
        /// Quem lê antes do Update deste Personagem recebe o fadeT já com o dt do quadro. Quem troca de clipe com a raiz mudando de
        /// referencial leva a raiz junto com este peso.</summary>
        public float PesoMistura => fadeDur > 0f ? Mathf.Clamp01((fadeT + (quadroFade == Time.frameCount ? 0f : Time.deltaTime)) / fadeDur) : 1f;
```

### C1.2 `LodPersonagens.cs` — não pular avaliação enquanto mistura

antigo (linhas 233–235):
```csharp
                bool trocou = an.p != null && clipeAgora != an.clipe;
                // 04/12/2026 (ep. 6): além da vez em quadros, avalia quando o tempo somado chega ao máximo em segundos (maxDt)
                if (!trocou && (q + an.fase) % an.cada != 0 && an.acc + dt <= an.maxDt) continue;   // avalia já se o próximo quadro passaria do limite
```
novo:
```csharp
                bool trocou = an.p != null && clipeAgora != an.clipe;
                // 04/12/2026 (ep. 6): enquanto o mixer mistura dois clipes a raiz pode estar sendo levada junto (troca idle↔cadeira_*): pose todo quadro,
                // senão os pés ficam parados 2–4 quadros e pulam
                bool misturando = an.p != null && an.p.PesoMistura < 1f;
                // 04/12/2026 (ep. 6): além da vez em quadros, avalia quando o tempo somado chega ao máximo em segundos (maxDt)
                if (!trocou && !misturando && (q + an.fase) % an.cada != 0 && an.acc + dt <= an.maxDt) continue;   // avalia já se o próximo quadro passaria do limite
```
e antigo (linha 239):
```csharp
                an.p.AvaliarManual(an.acc); an.acc = 0f; AvaliacoesManuais++;
```
novo:
```csharp
                // 04/12/2026 (ep. 6): na troca o tempo somado (até 0,25 s) ia todo para o clipe NOVO (Morador 92: t 0,02 → 0,24 num quadro) e a mistura pulava
                an.p.AvaliarManual(trocou ? Mathf.Min(an.acc, dt) : an.acc); an.acc = 0f; AvaliacoesManuais++;
```

### C1.3 `AssentoNpc.cs` — constantes e raiz pelos pés (sem MedirInicio)

novo, logo depois de `public static float MISTURA_RAIZ = 0.25f;`:
```csharp
        /// <summary>04/12/2026 (ep. 6, Mãe/Pai do piquenique, bancos: pé pulando 20–75 cm na troca cadeira_levantar→idle_peso e idle/andar→cadeira_sentar):
        /// s da mistura na troca com a raiz mudando de referencial; a raiz vai da antiga à nova com o peso do mixer (Personagem.PesoMistura) e cada pé
        /// vai em linha reta da posição do clipe velho à do novo. Quem testa "ainda na troca" usa o tempo da fase &lt; MISTURA_TROCA (nunca PesoMistura &lt; 1,
        /// que vale para QUALQUER troca: o Tocar(sentado, 0,3) levaria o corpo sentado de volta).</summary>
        public static float MISTURA_TROCA = 0.25f;
        /// <summary>04/12/2026 (ep. 6): centro dos dois pés no 1º quadro de cada clipe, no referencial da raiz e dividido pelo humanScale (x = lado, y = frente),
        /// lido em pe_caso.txt (Mãe no piquenique 2 e 3, hs 0,8175): idle_peso (0,017…0,0245; 0,003…0,0045) e cadeira_sentar (0; 0,844).</summary>
        public static readonly Dictionary<string, Vector2> CENTRO_INICIO = new Dictionary<string, Vector2>
        { { "idle_peso", new Vector2(0.025f, 0.005f) }, { "cadeira_sentar", new Vector2(0f, 1.032f) } };
        /// <summary>04/12/2026: centro dos dois pés (mundo) agora.</summary>
        public static bool CentroPes(Personagem p, out Vector3 c)
        {
            c = default; var an = p != null ? p.Animator : null;
            var L = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            var R = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.RightFoot) : null;
            if (L == null || R == null) return false;
            c = (L.position + R.position) * 0.5f; return true;
        }
        /// <summary>04/12/2026 (ep. 6): raiz em que o 1º quadro de <paramref name="clipe"/> põe o centro dos pés onde ele está AGORA (pose do clipe velho),
        /// sem avaliar o clipe novo. Salvaguarda: sem ossos de pé, clipe sem constante ou resultado a mais de 0,25 m da <paramref name="reserva"/>
        /// (a conta antiga com CLIPE_FRENTE) → a reserva.</summary>
        public static Vector3 RaizPelosPes(Personagem p, string clipe, float yaw, float chaoY, Vector3 reserva)
        {
            reserva.y = chaoY;
            if (!CentroPes(p, out var c) || !CENTRO_INICIO.TryGetValue(clipe, out var k)) return reserva;
            var r = c - Tri.Rot(yaw) * (new Vector3(k.x, 0f, k.y) * Hs(p)); r.y = chaoY;
            var d = r - reserva; d.y = 0f;
            return d.magnitude > 0.25f ? reserva : r;
        }
```
(`Hs` e `using System.Collections.Generic` já existem no arquivo.)

### C1.4 `Morador.cs` — piquenique (Mãe 2, Mãe 3, Pai 2)

(a) campos, antigo (linha 63):
```csharp
        bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; float cotoveloFora = 0.30f;
```
novo:
```csharp
        bool usaClipesCadeira, sentarCongelado, temRaizSentada; Vector3 raizSentada; float cotoveloFora = 0.30f;
        // 04/12/2026 (ep. 6, ninguém desliza): raiz em pé tirada dos pés no fim do cadeira_levantar e a troca com mistura (de → para, pelo peso do mixer)
        Vector3 raizDePe, trocaDe, trocaPara; bool temRaizDePe, trocando;
```
(b) `RaizDaCadeira()`, antigo:
```csharp
            if (rotaPropria || !usaClipesCadeira || !temRaizSentada) return basePos;   // rotaPropria: outro componente move (RecolherNoite, varredor)
```
novo:
```csharp
            if (rotaPropria || !usaClipesCadeira || !temRaizSentada) return basePos;   // rotaPropria: outro componente move (RecolherNoite, varredor)
            // 04/12/2026 (ep. 6): nos primeiros MISTURA_TROCA s da fase, com o clipe da troca tocando, a raiz vai de trocaDe a trocaPara com o peso do mixer
            if (trocando && seatT < AssentoNpc.MISTURA_TROCA) return Vector3.Lerp(trocaDe, trocaPara, model.PesoMistura);
            if (trocando) { trocando = false; if (seatPhase == "sentar") return new Vector3(trocaPara.x, Mathf.Lerp(basePos.y, raizSentada.y, Tri.SmoothStep(model.Progresso, CADEIRA_PICO_SENTAR, 1f)), trocaPara.z); }
```
e antigo (ramo em pé, fim do método):
```csharp
            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
            return new Vector3(p.x, basePos.y, p.z);
```
novo:
```csharp
            if (temRaizDePe) return new Vector3(raizDePe.x, basePos.y, raizDePe.z);   // 04/12/2026 (ep. 6): onde o levantar deixou os pés
            float hs = model != null && model.Animator != null && model.Animator.isHuman ? model.Animator.humanScale : 1f;
            var p = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
            return new Vector3(p.x, basePos.y, p.z);
```
(c) `AtualizarCadeira`, fase "levantar", antigo:
```csharp
                if (seatT >= d) { seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f; }
```
novo:
```csharp
                if (seatT >= d)
                {
                    seatPhase = "de_pe"; seatT = 0f; seatNext = 6f + Random.value * 6f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 3/2: pé 72–75 cm num quadro, depois cada pé 15–25 cm): idle_peso com mistura MISTURA_TROCA e a raiz
                    // levada junto, da raiz do assento até onde o idle põe o centro dos pés onde o levantar os deixou
                    if (cc && temRaizSentada)
                    {
                        float hs = m.Animator != null && m.Animator.isHuman ? m.Animator.humanScale : 1f;
                        var reserva = raizSentada + Tri.Frente(yaw) * (CADEIRA_CLIPE_FRENTE * hs);
                        trocaDe = transform.position; raizDePe = AssentoNpc.RaizPelosPes(m, "idle_peso", yaw, basePos.y, reserva); temRaizDePe = true;
                        trocaPara = raizDePe; trocando = true; m.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA);
                    }
                }
```
(d) fase "de_pe", antigo:
```csharp
                m.Tocar("idle_peso", cc ? 0f : 0.3f);   // com os clipes de cadeira a raiz muda de referencial aqui: troca sem mistura (sem deslizar)
                if (seatT > seatNext) { seatPhase = "sentar"; seatT = 0f; }
```
novo:
```csharp
                m.Tocar("idle_peso", cc ? AssentoNpc.MISTURA_TROCA : 0.3f);   // 04/12/2026 (ep. 6): já é o idle da troca (mesmo clipe não reinicia)
                if (seatT > seatNext)
                {
                    seatPhase = "sentar"; seatT = 0f;
                    // 04/12/2026 (ep. 6, Mãe no piquenique 2: 1 quadro com o idle na raiz do assento, pé 67 cm, e 17–24 cm por pé depois): sentar com
                    // mistura e a raiz levada junto da raiz em pé até a do assento (a do assento é fixa: a cadeira manda)
                    if (cc && temRaizSentada) { trocaDe = transform.position; trocaPara = new Vector3(raizSentada.x, basePos.y, raizSentada.z); trocando = true; temRaizDePe = false; m.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
                }
```
(e) fase "sentar", antigo:
```csharp
                m.Tocar(cl, cc ? 0f : 0.2f);   // idem: a raiz volta ao referencial da cadeira, sem mistura
```
novo:
```csharp
                m.Tocar(cl, cc ? AssentoNpc.MISTURA_TROCA : 0.2f);   // 04/12/2026 (ep. 6): o mesmo clipe da troca (não reinicia)
```
Nota: `trocando` + `seatT < MISTURA_TROCA` isola a troca pelo TEMPO da fase (`seatT` zera na mudança de fase; nenhum outro Tocar com raiz
nos 0,25 s seguintes) — nunca por `PesoMistura < 1`. A troca devolve o Lerp antes do cálculo com `w`, então some o "raiz 12 cm abaixo pelo
Progresso do idle" (Mãe 2 q35279).

### C1.5 `AgendaNpc.cs` — banco: sentar e levantar com mistura

(a) campos, antigo (linha 28):
```csharp
        Vector3 levDe, levPara, raiz0; float levYaw;   // 22/11/2026 (T29): levantar do banco — do assento até a chegada, à frente do banco
```
novo:
```csharp
        Vector3 levDe, levPara, raiz0; float levYaw;   // 22/11/2026 (T29): levantar do banco — do assento até a chegada, à frente do banco
        Vector3 trocaDe, levEmPe; float tSaidaMist = -1f;   // 04/12/2026 (ep. 6): troca com mistura (sentar: trocaDe→raiz0; levantar: levDe→levEmPe)
```
(b) `Chegar()`, antigo:
```csharp
                    if (AssentoNpc.Clipes(p)) { raiz0 = AssentoNpc.RaizDe(transform.position, Tri.YawDe(lugar.olhar), p); m.Reposicionar(raiz0, Tri.YawDe(lugar.olhar)); p.Tocar("cadeira_sentar", 0f); }
```
novo:
```csharp
                    // 04/12/2026 (ep. 6, Morador 94: pé 61 cm num quadro): cadeira_sentar com mistura MISTURA_TROCA; a raiz vai daqui até a do clipe (pelos pés)
                    // com o peso do mixer (Fazer) e depois ao assento no MISTURA_RAIZ
                    if (AssentoNpc.Clipes(p)) { float yo = Tri.YawDe(lugar.olhar); trocaDe = transform.position; raiz0 = AssentoNpc.RaizPelosPes(p, "cadeira_sentar", yo, transform.position.y, AssentoNpc.RaizDe(transform.position, yo, p)); m.Reposicionar(trocaDe, yo); p.Tocar("cadeira_sentar", AssentoNpc.MISTURA_TROCA); }
```
(c) `Fazer()` (Sentar), antigo:
```csharp
                        var pos = AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : Vector3.Lerp(lugar.chegada, alvo, u);   // v3: sem deslize até o assento
```
novo:
```csharp
                        // 04/12/2026 (ep. 6): nos primeiros MISTURA_TROCA s (pelo tempo da fase, nunca por PesoMistura < 1: o Tocar(sentado, 0,3) adiante é outra troca)
                        // a raiz vai de trocaDe a raiz0 com o peso do mixer; depois raiz0 → assento no MISTURA_RAIZ, como antes
                        var pos = !AssentoNpc.Clipes(p) ? Vector3.Lerp(lugar.chegada, alvo, u)
                                : tFase < AssentoNpc.MISTURA_TROCA ? Vector3.Lerp(trocaDe, raiz0, p.PesoMistura)
                                : Vector3.Lerp(raiz0, AssentoNpc.Raiz(lugar, p), Mathf.Clamp01((tFase - AssentoNpc.MISTURA_TROCA) / AssentoNpc.MISTURA_RAIZ));
```
(d) `ComecarLevantar()`, antigo:
```csharp
            fase = Fase.Saindo; tFase = 0f;
```
novo:
```csharp
            fase = Fase.Saindo; tFase = 0f; tSaidaMist = -1f;   // 04/12/2026 (ep. 6)
```
(e) `Levantar()`, antigo:
```csharp
            m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, levPara, kLev), levYaw);   // v3: a raiz fica; o passo é do clipe
            AssentoNpc.Sentar(gameObject, lugar, 1f - kLev);   // 23/11/2026 (P04): o ajuste do assento sai junto com o levantar
            if (vida != null) vida.olharPadrao = null;
            if (tFase >= d)
            {
                if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, levYaw, p), levYaw); }   // v3: onde o clipe deixou o corpo, sem mistura
                else m.Reposicionar(levPara, levYaw);
                Terminar();
            }
```
novo:
```csharp
            // 04/12/2026 (ep. 6, Morador 36: pé 83 cm num quadro, depois 15–25 cm por pé): no fim do levantar, idle_peso com mistura MISTURA_TROCA e a raiz
            // levada de levDe até onde o idle põe o centro dos pés onde o levantar os deixou; só depois devolve à navegação
            if (tSaidaMist >= 0f)
            {
                tSaidaMist += Time.deltaTime;
                m.Reposicionar(Vector3.Lerp(levDe, levEmPe, p.PesoMistura), levYaw);
                if (tSaidaMist >= AssentoNpc.MISTURA_TROCA) { m.Reposicionar(levEmPe, levYaw); tSaidaMist = -1f; Terminar(); }
                return;
            }
            m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, levPara, kLev), levYaw);   // v3: a raiz fica; o passo é do clipe
            AssentoNpc.Sentar(gameObject, lugar, 1f - kLev);   // 23/11/2026 (P04): o ajuste do assento sai junto com o levantar
            if (vida != null) vida.olharPadrao = null;
            if (tFase >= d)
            {
                if (AssentoNpc.Clipes(p)) { levEmPe = AssentoNpc.RaizPelosPes(p, "idle_peso", levYaw, levDe.y, AssentoNpc.EmPe(levDe, levYaw, p)); p.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA); tSaidaMist = 0f; return; }
                else { p.Tocar("idle_peso", 0f); m.Reposicionar(levPara, levYaw); }   // 04/12/2026 (ep. 6): sem os clipes de cadeira também volta ao idle
                Terminar();
            }
```

### C1.6 `RecolherNoite.cs` — fim do levantar com mistura

(a) `class Pessoa`, antigo (linha 53):
```csharp
            public Estado estado; public float t, tSair, dur; public Vector3[] caminho; public int trecho; public Vector3 pos; public float yaw;
```
novo:
```csharp
            public Estado estado; public float t, tSair, dur; public Vector3[] caminho; public int trecho; public Vector3 pos; public float yaw;
            public Vector3 emPe; public float tMist = -1f;   // 04/12/2026 (ep. 6): fim do levantar com mistura (pos → emPe pelo peso do mixer)
```
(b) `Passo`, fase Levantando, antigo:
```csharp
                    if (p.t >= p.dur)
                    {
                        if (cc) { m.model.Tocar("idle_peso", 0f); var e = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model); m.Reposicionar(new Vector3(e.x, p.pos.y, e.z), p.yaw); }
                        p.pos = m.transform.position; ComecarAndar(p);
                    }
```
novo:
```csharp
                    // 04/12/2026 (ep. 6): idle_peso com mistura MISTURA_TROCA e a raiz levada junto até onde o idle põe os pés onde o levantar os deixou
                    if (p.tMist >= 0f)
                    {
                        p.tMist += dt;
                        m.Reposicionar(Vector3.Lerp(p.pos, p.emPe, m.model.PesoMistura), p.yaw);
                        if (p.tMist >= AssentoNpc.MISTURA_TROCA) { m.Reposicionar(p.emPe, p.yaw); p.tMist = -1f; p.pos = p.emPe; ComecarAndar(p); }
                        break;
                    }
                    if (p.t >= p.dur)
                    {
                        if (cc)
                        {
                            var res = AssentoNpc.EmPe(m.transform.position, p.yaw, m.model);
                            p.pos = m.transform.position; p.emPe = AssentoNpc.RaizPelosPes(m.model, "idle_peso", p.yaw, p.pos.y, new Vector3(res.x, p.pos.y, res.z));
                            m.model.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA); p.tMist = 0f; break;
                        }
                        p.pos = m.transform.position; ComecarAndar(p);
                    }
```
(c) em `ComecarAndar` e `Sumir`, primeira linha: `p.tMist = -1f;   // 04/12/2026`

### C1.7 `GTA4/Populacao/OcupanteCenario.cs`

(a) campos, antigo (linha 25):
```csharp
        Vector3 chegada, levDe, raiz0; bool sentou;   // levDe: 22/11/2026 (T29) de onde levanta (assento) até a chegada
```
novo:
```csharp
        Vector3 chegada, levDe, raiz0; bool sentou;   // levDe: 22/11/2026 (T29) de onde levanta (assento) até a chegada
        Vector3 trocaDe, levEmPe; float tSaidaMist = -1f;   // 04/12/2026 (ep. 6): trocas com mistura (sentar e fim do levantar)
```
(b) `Chegar()`, linha 65, antigo:
```csharp
            if (tipo.tarefa == TarefaCenario.Sentado) { nav.Suspender(true); if (AssentoNpc.Clipes(p)) raiz0 = AssentoNpc.RaizDe(transform.position, yawAlvo, p); p?.Tocar(AssentoNpc.Nome(p, "sentar"), AssentoNpc.Clipes(p) ? 0f : 0.25f); }   // P04 SENTAR v3
```
novo:
```csharp
            // 04/12/2026 (ep. 6): sentar com mistura MISTURA_TROCA, raiz pelos pés (reserva = RaizDe antigo) levada pelo peso do mixer (Fazer)
            if (tipo.tarefa == TarefaCenario.Sentado) { nav.Suspender(true); if (AssentoNpc.Clipes(p)) { trocaDe = transform.position; raiz0 = AssentoNpc.RaizPelosPes(p, "cadeira_sentar", yawAlvo, transform.position.y, AssentoNpc.RaizDe(transform.position, yawAlvo, p)); } p?.Tocar(AssentoNpc.Nome(p, "sentar"), AssentoNpc.Clipes(p) ? AssentoNpc.MISTURA_TROCA : 0.25f); }   // P04 SENTAR v3
```
(c) `Fazer()`, linha 134, antigo:
```csharp
                m.Reposicionar(AssentoNpc.Clipes(p) ? Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01(tFase / AssentoNpc.MISTURA_RAIZ)) : Vector3.Lerp(chegada, assento, u), yawAlvo);   // v3: sem deslize até o assento
```
novo:
```csharp
                // 04/12/2026 (ep. 6): troca pelo tempo da fase (o Tocar(…, 0,3) do sentado adiante é outra troca: PesoMistura < 1 levaria o corpo sentado de volta)
                m.Reposicionar(!AssentoNpc.Clipes(p) ? Vector3.Lerp(chegada, assento, u)
                    : tFase < AssentoNpc.MISTURA_TROCA ? Vector3.Lerp(trocaDe, raiz0, p.PesoMistura)
                    : Vector3.Lerp(raiz0, AssentoNpc.Raiz(assento, chegada.y, yawAlvo, p), Mathf.Clamp01((tFase - AssentoNpc.MISTURA_TROCA) / AssentoNpc.MISTURA_RAIZ)), yawAlvo);   // v3: sem deslize até o assento
```
(d) linha 167 (começo do levantar), antigo `levDe = transform.position; estado = Estado.Saindo; tFase = 0f; return;` → novo
`levDe = transform.position; estado = Estado.Saindo; tFase = 0f; tSaidaMist = -1f; return;   // 04/12/2026`
(e) `Update`, caso Saindo, antigo:
```csharp
                        if (tipo.tarefa == TarefaCenario.Sentado) { m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar(gameObject, ponto != null ? ponto.lugar : null, 1f - kLev); }   // P04
                        if (tFase >= d)
                        {
                            if (tipo.tarefa == TarefaCenario.Sentado)
                            {
                                if (AssentoNpc.Clipes(p)) { p.Tocar("idle_peso", 0f); m.Reposicionar(AssentoNpc.EmPe(levDe, yawAlvo, p), yawAlvo); }   // v3
                                else m.Reposicionar(chegada, yawAlvo);
                            }
                            Encerrar(true);
                        }
```
novo:
```csharp
                        // 04/12/2026 (ep. 6): fim do levantar com mistura MISTURA_TROCA (pé não pula 15–25 cm), raiz levDe → levEmPe pelo peso do mixer
                        if (tSaidaMist >= 0f)
                        {
                            tSaidaMist += Time.deltaTime;
                            m.Reposicionar(Vector3.Lerp(levDe, levEmPe, p.PesoMistura), yawAlvo);
                            if (tSaidaMist >= AssentoNpc.MISTURA_TROCA) { m.Reposicionar(levEmPe, yawAlvo); tSaidaMist = -1f; Encerrar(true); }
                            break;
                        }
                        if (tipo.tarefa == TarefaCenario.Sentado) { m.Reposicionar(AssentoNpc.Clipes(p) ? levDe : Vector3.Lerp(levDe, chegada, kLev), yawAlvo); AssentoNpc.Sentar(gameObject, ponto != null ? ponto.lugar : null, 1f - kLev); }   // P04
                        if (tFase >= d)
                        {
                            if (tipo.tarefa == TarefaCenario.Sentado)
                            {
                                if (AssentoNpc.Clipes(p)) { levEmPe = AssentoNpc.RaizPelosPes(p, "idle_peso", yawAlvo, levDe.y, AssentoNpc.EmPe(levDe, yawAlvo, p)); p.Tocar("idle_peso", AssentoNpc.MISTURA_TROCA); tSaidaMist = 0f; break; }
                                else m.Reposicionar(chegada, yawAlvo);
                            }
                            Encerrar(true);
                        }
```

**Resultado esperado do C1:** SALTO some no medidor v2. Cada pé vai em linha reta da posição velha à nova em 0,25 s (15–25 cm → 0,6–1,0 m/s
numa janela só, que o medidor não conta). Ficar abaixo de 0,25 m/s exigiria um clipe de passo.
**PÉ×OBJETO antes de aplicar:** `tools/ue/rs/ep6_pe_objeto.cs` (pronto, não rodou: Unity fechado) na Mãe 3 e no Morador 36 antes e
depois — a raiz em pé pelos pés fica 7–15 cm mais perto do assento. FALHA (> 1 mm) → afastar só `raizDePe`/`levEmPe` o que faltar.

## C2 v3 — sentar no banco andando o resto (Morador 96: 32 cm em 0,25 s = 1,3 m/s)

`AgendaNpc.cs`:

(a) campos e métodos novos, logo depois de `float DurLevantar => …;`:
```csharp
        /// <summary>04/12/2026 (ep. 6, ninguém desliza — Morador 96): o ponto em pé ideal do banco é puxado para o NavMesh (até 0,4 m; o banco recorta a
        /// malha) e o resto ia no MISTURA_RAIZ (0,25 s) com os dois pés no chão. Agora o que falta (APROX_MIN…APROX_MAX m) é ANDADO fora do NavMesh,
        /// com o andar no ritmo da velocidade, freado por cos Δ (sem andar de lado) e girando parado no máximo NavegacaoNpc.GIRO_PARADO_GRAUS/s.</summary>
        public static float APROX_VEL = 0.6f, APROX_MIN = 0.03f, APROX_MAX = 0.6f;
        bool aproximando; Vector3 aproxAlvo;
        bool ComecarAproximar()
        {
            if (atv != Atividade.Sentar || lugar == null || !AssentoNpc.Clipes(p)) return false;
            var e = AssentoNpc.EmPe(AssentoNpc.Raiz(lugar, p), Tri.YawDe(lugar.olhar), p); e.y = transform.position.y;
            var d = e - transform.position; d.y = 0f;
            if (d.magnitude <= APROX_MIN || d.magnitude > APROX_MAX) return false;
            // nada no caminho (perna de banco, lixeira, outra pessoa): esfera de 0,15 m a 0,3 m do chão, parando 0,15 m antes do ponto
            var o = transform.position + Vector3.up * 0.3f;
            if (Physics.SphereCast(o, 0.15f, d.normalized, out _, Mathf.Max(0f, d.magnitude - 0.15f), Tri.MascaraCenario | (1 << Tri.CamadaMoradores), QueryTriggerInteraction.Ignore)) return false;
            nav.AgendaAnima = true; nav.Suspender(true);
            aproximando = true; aproxAlvo = e; return true;
        }
        void Aproximar()
        {
            float dt = Time.deltaTime; var pos = transform.position; var d = aproxAlvo - pos; d.y = 0f;
            float yawGraus = m.Yaw * Mathf.Rad2Deg;
            float dYaw = Mathf.DeltaAngle(yawGraus, Tri.YawDe(d) * Mathf.Rad2Deg);
            float c = Mathf.Cos(dYaw * Mathf.Deg2Rad), vAprox = APROX_VEL * Mathf.Max(0f, c) * Mathf.Max(0f, c);   // cos² (mesmo freio do NavegacaoNpc)
            float passo = vAprox * dt;
            float giro = Mathf.DeltaAngle(yawGraus, Mathf.LerpAngle(yawGraus, yawGraus + dYaw, 1f - Mathf.Exp(-dt * 8f)));
            if (vAprox < 0.15f) giro = Mathf.Clamp(giro, -NavegacaoNpc.GIRO_PARADO_GRAUS * dt, NavegacaoNpc.GIRO_PARADO_GRAUS * dt);   // parado: pé ≤ 0,25 m/s
            if (d.magnitude <= passo) { pos = new Vector3(aproxAlvo.x, pos.y, aproxAlvo.z); aproximando = false; }
            else pos += d * (passo / Mathf.Max(1e-4f, d.magnitude));
            m.Reposicionar(pos, (yawGraus + giro) * Mathf.Deg2Rad);
            if (!aproximando) { Chegar(); return; }
            string a = m.info != null && !string.IsNullOrEmpty(m.info.andar) ? m.info.andar : "andar";
            if (vAprox < 0.08f) p.Tocar("idle_peso", 0.2f); else p.TocarLocomocao(vAprox, 0f, a, "correr", 99f, 0.2f, 0.2f);
        }
```
(b) `Update`, antigo (linha 68):
```csharp
            if (nav == null || !nav.Ativa && fase != Fase.Fazendo && fase != Fase.Saindo) return;
```
novo:
```csharp
            if (nav == null || !nav.Ativa && fase != Fase.Fazendo && fase != Fase.Saindo && !aproximando) return;   // 04/12/2026 (ep. 6): na aproximação a navegação está suspensa
```
(c) `Update`, bloco `if (Interrompido)`, antigo:
```csharp
            if (Interrompido)
            {
```
novo:
```csharp
            if (Interrompido)
            {
                if (aproximando && EmBriga) { Desistir(); return; }   // 04/12/2026 (ep. 6): briga na aproximação larga o banco (Liberar religa a navegação)
                if (aproximando) { }                                  // 04/12/2026: conversa/irritação a ≤ 0,6 m do banco: segue andando e senta
                else
```
(o `if (fase == Fase.Fazendo && …)` seguinte vira o corpo desse `else`, a cadeia de `else if` continua igual)
(d) `case Fase.Indo:`, antigo:
```csharp
                    if (nav.Chegou) Chegar();
```
novo:
```csharp
                    if (aproximando) Aproximar();                                   // 04/12/2026 (ep. 6): o resto até o banco a pé
                    else if (nav.Chegou) { if (!ComecarAproximar()) Chegar(); }
```
(e) `Liberar()`, antigo:
```csharp
        void Liberar() { AssentoNpc.Sentar(gameObject, null, 0f); if (lugar != null) { … } if (par != null) { par.par = null; par = null; } }
```
novo (começo do corpo):
```csharp
        void Liberar() { if (aproximando) { aproximando = false; nav.AgendaAnima = false; nav.Suspender(false); }   // 04/12/2026 (ep. 6): religa a navegação
                         AssentoNpc.Sentar(gameObject, null, 0f); if (lugar != null) { lugar.ocupado = Mathf.Max(0, lugar.ocupado - 1); lugar = null; } if (par != null) { par.par = null; par = null; } }
```
(f) `Chegar()` não muda (já chama `nav.Suspender(true)`); com o C1 junto, o `MISTURA_RAIZ` move só os poucos cm entre o centro dos pés e
o referencial ideal. Fica em aberto (decisão do dono): a guinada para `lugar.olhar` de uma vez na entrada do sentar.

## C3 v3 — giro: freio da translação por cos² e giro parado ≤ 45°/s

`NavegacaoNpc.cs`:
(a) constante nova junto de `CORRER_ACIMA`:
```csharp
        /// <summary>04/12/2026 (ep. 6, ninguém desliza): giro máximo (°/s) com o corpo parado (&lt; 0,15 m/s). Pés a 0,23–0,31 m do eixo: 0,25 m/s ÷ 0,31 m = 46°/s.</summary>
        public static float GIRO_PARADO_GRAUS = 45f;
```
(b) bloco "gira para onde anda" (ramo normal), antigo:
```csharp
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            if (vel > 0.15f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(v) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 8f)) * Mathf.Deg2Rad;
```
novo:
```csharp
            // 04/12/2026 (ep. 6, Morador 92: girando parado com o idle, pés rodando 40 cm em volta da raiz): a direção é a do próximo canto do caminho
            // (steeringTarget); a translação é freada por cos² Δ (Δ = olhar × caminho; ≥ 90° = não anda, mas segue girando: nunca trava) e, com o
            // corpo parado (vReal < 0,15), o giro fica em GIRO_PARADO_GRAUS/s (pé ≤ 0,25 m/s). Sem caminho: velocidade de sempre.
            var v = ag.velocity; v.y = 0f; float vel = v.magnitude;
            var quer = ag.steeringTarget - transform.position; quer.y = 0f;
            if (ag.hasPath && quer.sqrMagnitude > 0.0004f)
            {
                float yawGraus = yaw * Mathf.Rad2Deg, yawQuer = Tri.YawDe(quer) * Mathf.Rad2Deg;
                float c = Mathf.Max(0f, Mathf.Cos(Mathf.DeltaAngle(yawGraus, yawQuer) * Mathf.Deg2Rad));
                ag.speed = velocidade * c * c;
                float giro = Mathf.DeltaAngle(yawGraus, Mathf.LerpAngle(yawGraus, yawQuer, 1f - Mathf.Exp(-dt * 8f)));
                if (vReal < 0.15f) giro = Mathf.Clamp(giro, -GIRO_PARADO_GRAUS * dt, GIRO_PARADO_GRAUS * dt);
                yaw = (yawGraus + giro) * Mathf.Deg2Rad;
            }
            else ag.speed = velocidade;
```
(só neste ramo: fuga/alvo (linhas 230/233) e `DefinirVelocidade` (248) continuam donos de `ag.speed` nos deles; `velocidade` segue sendo a
base.) Com o P0 aplicado e o LOD avaliando a cada `maxDt` (0,25 s parado), a 45°/s o pé anda ≤ 6 cm entre avaliações.

## Ordem para aplicar e provar
1. (P0 já aplicado) rodar `ep6_congela_causa.cs`: 0 congelamentos em 75 s.
2. `ep6_pe_objeto.cs` (Mãe 3, Morador 36) com o código de hoje → aplicar C1.1–C1.7 → `ep6_pe_objeto.cs` de novo (≤ 1 mm) e `ep6_pe_apoio.cs` v2 (SALTO 0).
3. C2 e C3 → `ep6_pe_apoio.cs` v2 (DESLIZA 0 nos inícios de caminhada e no banco).

---

# v4 Bento — 04/12/2026 (Play, depois da v3 + P0 aplicados)

## Medida (só leitura: ep6_bento.cs → bento.txt, ep6_bento2.cs → bento2.txt, ep6_tempo_gt.cs → tempo_gt.txt)
- Empinador_Bento 2, 23 m da câmera, LOD `cada1 meu=False`, grafo **GameTime, tocando = True**, saída 0 com peso 1 e alvo = `AvatarJogador#-725824` = `p.Animator` (ligado, avatar `EsqueletoAvatar_Humanoide` válido, humano, `hasBoundPlayables` = True), clipe atual `vel = 1`, estado Playing, mixer Playing, `Time.timeScale = 1`.
- MAS o **tempo do clipe fica em 0,000 em todos os quadros e em todos os clipes** (andar_natural, pipa_parado, puxar_linha: cada troca cria um playable novo em 0 e ele não anda), e o pé E (−0,107; 0,104; 0,160) e o quadril (0,010; 0,676; −0,018) no referencial da raiz ficam **idênticos em 60 quadros** — também quando o clipe troca de andar para pipa_parado. O grafo não é avaliado: os ossos guardam a última pose de antes.
- Não é a pose calculada: `EmpinarComoJogador.pernas = 1`, `peso = 0`, `PoseAtiva = False`; PoseCalculadaGenies sem snapshot. Não são dois Animators: o outro (`jogador_menino_2(Clone)`) está desligado, sem avatar, sem playables, e não é o dono dos ossos. Quem move a raiz é o PersonagemMovel (`Andando = True`, `PernasAndando = True`, vReal 0,43–0,80 m/s) — ele toca o andar, mas o andar não roda.
- Censo de todos os grafos válidos (tempo agora × 20 quadros depois): **GameTime andando 3, GameTime PARADO 1 (só o Bento 2), Manual 307.** O Bento (o outro) em Manual anda normal (t 3,173).

## Causa
`Personagem.ModoManual(false)` (Personagem.cs:201–205). Desde 26/11 (t02) o grafo em **Manual também fica tocando** (`Play` + `Evaluate`). Quando o LOD devolve o NPC ao tempo de jogo (`cada` → 1: o Bento 2 virou o alvo da Cena 4, perto da câmera), `ModoManual(false)` faz só `SetTimeUpdateMode(GameTime)` e chama `Play()` **apenas se `!IsPlaying()`** — e o grafo já estava tocando (do manual). Trocar o modo de atualização de um grafo que está tocando não o recoloca no laço do tempo de jogo do Director: ele fica "tocando" e GameTime, mas ninguém mais o avança nem o avalia (o LOD também não, porque agora ele é `meu = False`). O NPC fica com a última pose manual, e a raiz anda pelo PersonagemMovel → pé no referencial da raiz = 0,00 m/s, 31 janelas a 0,80 m/s. O SALTO de 39 cm em `pipa_parado→pipa_parado` vem do mesmo congelamento (pose velha + raiz reposicionada). Só aparece em quem passou Manual → GameTime estando tocando — por isso 1 de 4 GameTime e nenhum manual. (Os outros 3 GameTime nasceram perto, nunca foram manuais.)

## Correção exata — `Assets/PipaVerse/Scripts/Personagem.cs`, `ModoManual`
antigo (linhas 201–205):
```csharp
            graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
            // 25/11/2026 (P04 SENTAR, banco; só NPC: quem chama é o LodPersonagens, que pula o jogador): no modo manual o grafo fica sem tocar
            // (censo: IsPlaying falso em 18 de 18 manuais) e voltava ao tempo do jogo PARADO — NPC que vinha de longe virava estátua com o
            // tempo do clipe em 0,000 (sonda do banco: 827 e 782 quadros). Ao voltar, toca de novo.
            if (!manual && !graph.IsPlaying()) graph.Play();
```
novo:
```csharp
            // 04/12/2026 (ep. 6, Empinador_Bento 2 — o alvo da Cena 4 — andando com a pose parada: grafo GameTime "tocando" com o tempo do clipe em
            // 0,000 em todos os clipes, pé e quadril idênticos por 60 quadros; censo: 1 de 4 GameTime parado, o único que veio do manual): desde 26/11
            // o grafo manual também TOCA, e trocar o modo de um grafo que está tocando não o devolve ao laço do tempo de jogo. Para, troca e toca de novo
            // (Stop não zera o tempo dos clipes).
            if (graph.IsPlaying()) graph.Stop();
            graph.SetTimeUpdateMode(manual ? DirectorUpdateMode.Manual : DirectorUpdateMode.GameTime);
            // 25/11/2026 (P04 SENTAR, banco; só NPC: quem chama é o LodPersonagens, que pula o jogador): no modo manual o grafo fica sem tocar
            // (censo: IsPlaying falso em 18 de 18 manuais) e voltava ao tempo do jogo PARADO — NPC que vinha de longe virava estátua com o
            // tempo do clipe em 0,000 (sonda do banco: 827 e 782 quadros). Ao voltar, toca de novo.
            if (!manual) graph.Play();   // 04/12/2026: sempre (o Stop acima)
```
(o ramo `if (manual) { if (!graph.IsPlaying()) graph.Play(); graph.Evaluate(0f); }` logo abaixo fica igual: depois do Stop ele dá o Play.)

**Prova** (depois de compilar, no Play): `ep6_tempo_gt.cs` → "GameTime PARADO 0"; `ep6_bento.cs` → tempo do clipe andando e `Lloc` mudando; `ep6_pe_apoio.cs` v2 → sem a linha DESLIZA do Bento 2 ("pé no referencial da raiz 0,00").
**Para destravar o Bento 2 já** (sem compilar; é escrita no Play, só com ordem): `graph.Stop(); graph.Play();` no grafo dele, ou levá-lo para longe e trazer de volta não resolve (ele volta a passar pelo mesmo ModoManual).
**Não confirmado por teste direto** (não executei Stop/Play: só leitura). A explicação bate com todos os números acima, mas o teste de verdade é a prova depois de compilar.

---

# v5 — 04/12/2026 (Play com v3 + P0 + v4; medidor: DESLIZA 0, SALTO 2)

Medidas (só leitura): `ep6_salto.cs` → `salto.txt` (50 s, quadro a quadro, captureFramerate 24 = 0,042 s), `ep6_clipinfo.cs` → `clipinfo.txt`.

## Empinador_Caio — REAL: a emenda do ciclo do andar perde um quadro (o pé de apoio anda junto com a raiz)

- Caio andando a 2,40 m/s com `andar_jogador` (GameTime, LOD cada 1, ECJ pernas 1 peso 0, sem guarda, PersonagemMovel andando). `andar_jogador`: **len 0,5667 s, isLooping = True**, 34 quadros a 60 fps.
- q21382 → q21383: o tempo do clipe vai de **0,600 para 0,034**, e a pose fica **idêntica** (Lloc E (−0,065; 0,082; 0,205) e D (0,058; 0,154; −0,345) nos dois quadros). A raiz anda 10,0 cm, e o pé de apoio (E, o mais baixo) anda **10,0 cm no mundo com 0,0 cm no referencial da raiz**. É um quadro de pose parada com o corpo andando, em todo ciclo: a cada 0,567 s ÷ ritmo.
- **Causa:** `Personagem.Update` (Personagem.cs:648–651 e 652–657) faz `atual.SetTime(t % len)` quando `t ≥ len`. O `SetTime` de um playable faz o quadro seguinte sair **sem o avanço do dt** (o tempo vai de 0,600 ≡ 0,0333 para 0,034, quando deveria ir para 0,075). Num clipe com isLooping = True o Unity já dá a volta sozinho, e o `SetTime` só serve para perder um quadro na emenda.
- O SALTO de 13 cm em `idle_peso→andar_natural` (1 janela isolada a 1,80 m/s com andar_jogador) que o medidor marcou é o mesmo tipo de quadro duplicado. Com captureFramerate 24 e 2,4 m/s, um quadro perdido dá 10 cm, mais o recuo do pé no clipe. Os outros "PASSOS" do salto.txt (q21375, q21381, q21388: 12–20 cm, com o pé ainda descendo, y 0,577 → 0,568 e 0,110 → 0,090) são o pé **pousando**, ainda no fim do balanço, que fica sendo o mais baixo por 1 quadro. Esses não são deslize. No medidor, um pé que ainda desce mais de 1 cm no quadro não deve contar como apoio (correção do medidor abaixo).

### Correção — `Assets/PipaVerse/Scripts/Personagem.cs`

antigo (linhas 643–657, no `Update`):
```csharp
            var t = atual.GetTime();
            if (atualUmaVez)
            {
                if (t > len) atual.SetTime(len);
            }
            else if (t >= len && len > 0)
            {
                atual.SetTime(t % len);
            }
            if (temAnterior)
            {
                var lenA = anterior.GetAnimationClip().length;
                var ta = anterior.GetTime();
                if (ta >= lenA && lenA > 0) anterior.SetTime(ta % lenA);
            }
```
novo:
```csharp
            var t = atual.GetTime();
            // 04/12/2026 (ep. 6, Empinador_Caio a 2,4 m/s: na emenda do andar_jogador o tempo foi de 0,600 a 0,034 e a pose ficou IGUAL num quadro —
            // o pé de apoio andou 10 cm junto com a raiz, todo ciclo): SetTime faz o quadro seguinte sair sem o avanço do dt. Clipe com isLooping já dá a
            // volta sozinho: não se mexe no tempo dele (só depois de 1000 voltas, pela precisão do float). Quem lê o tempo usa Tempo/Progresso (com Repeat).
            if (atualUmaVez)
            {
                if (t > len) atual.SetTime(len);
            }
            else if (t >= len && len > 0 && (!AtualLoop || t >= len * 1000.0))
            {
                atual.SetTime(t % len);
            }
            if (temAnterior)
            {
                var clA = anterior.GetAnimationClip(); var lenA = clA.length;
                var ta = anterior.GetTime();
                if (ta >= lenA && lenA > 0 && (!clA.isLooping || ta >= lenA * 1000.0)) anterior.SetTime(ta % lenA);   // 04/12/2026: idem
            }
```
antigo (linha 448):
```csharp
        public float Tempo => temAtual ? (float)atual.GetTime() : 0f;
```
novo:
```csharp
        // 04/12/2026 (ep. 6): clipe em laço não tem mais o tempo enrolado no Update (perdia um quadro na emenda): o tempo lido é dentro do ciclo
        public float Tempo => !temAtual ? 0f : AtualLoop && lenAtual > 0f ? Mathf.Repeat((float)atual.GetTime(), lenAtual) : (float)atual.GetTime();
        /// <summary>04/12/2026: o clipe atual é isLooping (o Unity dá a volta sozinho).</summary>
        bool AtualLoop => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var cLoop) && cLoop != null && cLoop.isLooping && !atualUmaVez;
```
antigo (a linha do `Progresso`, ~496):
```csharp
        public float Progresso => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var clp) && clp.length > 0f ? Mathf.Clamp01((float)atual.GetTime() / clp.length) : 0f;
```
novo:
```csharp
        public float Progresso => temAtual && nomeReal != null && porNome.TryGetValue(nomeReal, out var clp) && clp.length > 0f ? (AtualLoop ? Mathf.Repeat((float)atual.GetTime(), clp.length) / clp.length : Mathf.Clamp01((float)atual.GetTime() / clp.length)) : 0f;   // 04/12/2026: Repeat no laço
```
Quem chama `DefinirTempo`/`SetTime` de fora (Morador `rand() * 6`, Jogador, ReacaoNpc, CorpoAtivo, MaoDireitaNoInstante) continua igual: `SetTime` com qualquer valor num clipe em laço vale como `t % len`. Os clipes de cadeira (isLooping = False) não mudam.
**Prova:** rodar `ep6_salto.cs` de novo. Na emenda do andar o tempo deve ir de ≈ 0,56 para ≈ 0,04 com a pose mudando, sem PASSO com "pé no referencial 0,0 cm".

## Pai no piquenique 3 — salto de 5 cm: deslize curto REAL, causado pela pose dos clipes; o rótulo de "apoio" é limiar do medidor

- q21821 → q21822: começo do `cadeira_levantar` (fade 0,2 s; o Morador não mudou: o levantar não troca de raiz, a raiz fica parada, 0,0 cm). No referencial da raiz, os pés vão de **(±0,06; 0,334; 0,482), juntos** (fim do `cadeira_sentado`) para (−0,036; 0,330; 0,595) e (0,039; 0,360; 0,651) no 1º quadro do levantar. Depois andam 4–7 cm por quadro até q21826 (0,552, juntos). Total: 10–17 cm em 0,2 s (≈ 0,6–0,8 m/s, 1 janela).
- **Causa:** os pés do fim do `cadeira_sentado` (juntos, a 0,48 m à frente da raiz) não batem com os do 1º quadro do `cadeira_levantar` (0,60/0,65, separados). A mistura de 0,2 s leva um ao outro. É diferença de pose entre os clipes do jogador; com a raiz parada não há conta de raiz que corrija.
- **Limiar do medidor:** o Pai ficou sentado quase a gravação inteira, então a "altura de apoio do próprio corpo + 3 cm" (hMin) virou a altura dos pés **sentado**. O tornozelo a 0,33 m acima da raiz, num corpo sentado, passou como "apoiado". Sentado, o pé carrega pouco peso, mas fica visível no chão. Não dá para saber, só pelos números, se o pé encosta no chão.
- **Correção (sem mexer no clipe):** começar o `cadeira_levantar` no instante em que os pés dele batem com os do sentado, em vez de t = 0. Em `Morador.AtualizarCadeira`, fase "levantar", trocar `m.Tocar(cl, 0.2f);` por:
```csharp
                // 04/12/2026 (ep. 6, Pai no piquenique 3: pés 10–17 cm na mistura sentado→levantar, raiz parada): começa o levantar com a mistura mais
                // longa (0,45 s ≈ 17 cm a ≤ 0,4 m/s); a pose do fim do sentado (pés juntos a 0,48 m) e a do 1º quadro do levantar (0,60/0,65) não batem
                m.Tocar(cl, cc ? MISTURA_LEVANTAR : 0.2f);
```
  com `public static float MISTURA_LEVANTAR = 0.45f;` junto de `USAR_CLIPES_CADEIRA`. Isso reduz a velocidade, mas não zera. Zerar exige o clipe com a pose de saída igual à do sentado (Blender, só com ordem do dono).
- **Correção do medidor (`tools/ue/rs/ep6_pe_apoio.cs`, fora de Assets):** (1) `hMin` passa a ser o **mínimo entre** a altura de apoio do corpo e 0,10 m. Um corpo que ficou sentado a gravação inteira não define "apoio" pela altura sentado. (2) Pé que desce mais de 1 cm no passo (pousando) não conta como apoio naquela janela.
