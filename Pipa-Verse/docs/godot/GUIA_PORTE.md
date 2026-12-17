# Guia do porte C# (Unity) → GDScript (Godot 4.7) — Pipa Verse

Referência única para quem porta código. Plano geral: `docs/PLANO_MIGRACAO_GODOT.md`.
Projeto Godot: `PipaVerse-Godot/`. Origem (NUNCA editar): `PipaVerse-Unity63/Assets/PipaVerse/Scripts/`.

## 0. Regras de ouro
1. **Porte fiel**: mesma lógica, mesmos números, mesmos nomes (em português, como no C#). Não "melhorar", não resumir,
   não deixar TODO no lugar de lógica. Comentários de data/motivo do C# (ex.: `// 20/10/2026 (60 fps): ...`) são mantidos.
2. **Nome e caminho de cada tipo** vêm de `tools/godot/registro_tipos.tsv` (coluna `class_name` e `caminho_gd`,
   relativo a `PipaVerse-Godot/`). Use esses nomes para referenciar outros tipos, mesmo os que ainda não existem.
3. Um tipo de topo = um arquivo `.gd` com `class_name`. Tipos aninhados (classe/struct/enum dentro de outro) viram
   classe interna (`class Nome:`) ou `enum` dentro do mesmo arquivo; acesso de fora: `Externo.Interno`.
4. **Classes parciais** (`Jogo`, `Pipa`, `Inventario`, `CorpoAtivo`): cada arquivo .cs vira um FRAGMENTO `.gdpart`
   (caminho no registro). Fragmento = só membros (var/const/func/class/enum/signal), SEM `extends`/`class_name`,
   indentação de topo (coluna 0). O fragmento cujo arquivo .cs tem o nome da classe (`Jogo.cs` → `jogo.gdpart`)
   começa com as linhas `class_name X` e `extends Y`. `tools/godot/juntar_parciais.py` junta tudo no `.gd`.
5. Lei do Eduardo (CLAUDE.md): limites de junta/biomecânica do C# são portados exatamente; nada de relaxar limite.
6. GDScript tipado sempre que possível (`var x: float`, `-> void`). Sem `await` dentro de `_process`.

7. **Contratos entre arquivos (todos seguem igual):**
   - Identificadores EXATAMENTE como no C# (métodos `PascalCase`, campos `camelCase`, constantes como estão). Só os
     ganchos do Unity mudam (`start`, `_process`, `late_update`, `on_destroy`...).
   - Propriedade C# (`public bool X => ...` / `{ get; set; }`) → `var X: get: ... set(v): ...` — quem chama usa SEM parênteses.
   - Parâmetros `out`/`ref` → a função devolve Array `[retorno, out1, out2, ...]` (sem retorno: `[out1, ...]`).
   - Sobrecargas C# → uma função que decide pelo tipo/quantidade de argumentos; se impossível, sufixo descritivo (`# PORTE:`).
   - Namespaces somem: `Mundo.StreamingSetores` → `StreamingSetores` (o nome vem do registro).
   - Enum de topo: `NomeEnum.Valor` (arquivo próprio com `enum` sem nome dentro). Enum aninhado: `Classe.NomeEnum.Valor`.
   - `event`/`Action` assinados com `+=` → `signal` (assinar com `.connect`).
   - `IEnumerator`/corrotina passada para filas (ex.: FilaCarga) → `Callable` de função async.

## 1. Eixos (o ponto mais perigoso)
O mundo no Godot é o do Unity **espelhado em X** (igual ao Three.js original do jogo e ao glTF). As cenas, malhas e
pontos exportados JÁ estão espelhados. Todo número de posição/direção escrito no código C# precisa da mesma conversão:

| C# (Unity) | GDScript (Godot) |
|---|---|
| `new Vector3(x, y, z)` posição, direção, deslocamento (mundo OU local) | `Vector3(-x, y, z)` (ou `U.v(x, y, z)`) |
| tamanhos/escalas (`localScale`, tamanho de caixa, raio) | sem mudança |
| `Quaternion(x, y, z, w)` literal | `Quaternion(x, -y, -z, w)` (`U.q`) |
| `Quaternion.Euler(x, y, z)` / `eulerAngles` | `U.euler(x, y, z)` (nega y e z); ler ângulo Y: `-rad_to_deg(rotation.y)` |
| `Quaternion.AngleAxis(g, eixo)` | `U.angle_axis(g, eixo_godot)` |
| `Quaternion.LookRotation(f, up)` | `U.look_rotation(f, up)` (+Z aponta para f) |
| `transform.forward` / `up` / `right` | `U.frente(go)` (=basis.z) / `U.cima(go)` / `U.direita(go)` (= −basis.x) |
| `Vector3.forward/back/up/down` | `Vector3(0,0,1)/(0,0,-1)/UP/DOWN` (Godot `Vector3.FORWARD` é −Z: NÃO usar como forward do Unity) |
| `Vector3.right` / `left` | `Vector3(-1,0,0)` / `Vector3(1,0,0)` |
| `Vector3.Cross(a, b)` | `U.cross(a, b)` (= −a.cross(b)) |
| `Vector3.SignedAngle(a, b, eixo)` | `U.signed_angle(a, b, eixo)` |
| `Mathf.Atan2(d.x, d.z)` (rumo/yaw) | `-atan2(d.x, d.z)` em graus/rad conforme o C# (ou seja: rumo Unity θ ↔ rotation.y = −θ) |
| dados lidos de JSON do Three.js com `new Vector3(-(float)t[0], ...)` (ex.: `Jogo.Pos`) | **sem** o menos: `Vector3(t[0], t[1], t[2])` (Godot = espaço do Three.js) |
| UV / coordenada de textura | sem mudança |
| `Camera.WorldToScreenPoint` (y de baixo p/ cima) | `U.mundo_para_tela` (y de CIMA p/ baixo) |

Câmera: no Godot a câmera olha para −Z. Uma câmera posicionada com "olhar para frente +Z do Unity" usa
`look_at_from_position(pos, alvo)` normalmente (o alvo já espelhado) — não gire 180° à mão.

## 2. MonoBehaviour e GameObject
- `class X : MonoBehaviour` → `class_name X` + `extends Componente` (`scripts/nucleo/componente.gd`).
  O Componente é um nó FILHO do GameObject (Node3D pai em `go`). `transform`, `gameObject` → `go`.
- Ciclo: `Awake` → `func awake()`, `Start` → `func start()`, `Update` → `func _process(dt)`,
  `FixedUpdate` → `func _physics_process(dt)`, `LateUpdate` → `func late_update(dt)`,
  `OnEnable/OnDisable/OnDestroy` → `on_enable/on_disable/on_destroy`. `enabled` existe igual.
- `GetComponent<T>()` → `get_comp(T)`; `GetComponentInChildren<T>(true)` → `get_comp_filhos(T, true)`;
  `GetComponentsInChildren` → `get_comps_filhos`; `GetComponentInParent` → `get_comp_pai`; `AddComponent<T>()` → `add_comp(T)`.
  Para outro GameObject: `U.get_comp(no, T)`, `U.add_comp(no, T)`.
- `GameObject.Find("x")` → `U.achar("x")`; `FindObjectsByType<T>` / `FindObjectOfType<T>` → `U.achar_todos(T)` / `U.achar_um(T)`.
- `new GameObject("n")` → `U.novo_go("n", pai)`; `Instantiate(prefab, pai)` → `U.instanciar(packed_scene, pai)`;
  `Destroy(x)` → `U.destruir(x)`; `SetActive(b)` → `U.set_active(no, b)`; `activeSelf/activeInHierarchy` → `U.active_self/active_hierarchy`.
- `transform.position/rotation` → `go.global_position` / `go.global_basis.get_rotation_quaternion()` (`go.quaternion` é local);
  `localPosition` → `go.position`; `localScale` → `go.scale`; `SetParent(p, mundo)` → `go.reparent(p, mundo)`;
  `TransformPoint(p)` → `go.global_transform * p`; `InverseTransformPoint` → `go.global_transform.affine_inverse() * p`;
  `TransformDirection(d)` → `go.global_basis * d`. `transform.Find("a/b")` → `go.get_node_or_null("a/b")`.
- `[SerializeField]`/campos públicos configurados em cena → `@export var`. Valores vêm da cena convertida.
  Se o campo exportado é Vector3/Quaternion de POSIÇÃO/DIREÇÃO no espaço do Unity, liste-o em
  `const ESPELHAR := ["campo1", ...]` no topo do script (o montador espelha esses valores ao aplicar a cena).
- Classe C# comum / struct / static class → `extends RefCounted` (struct: copie ao atribuir quando o C# dependia de cópia por valor — use `.duplicate()` ou construa de novo).
- `ScriptableObject` → `extends Resource`.
- Eventos C# (`event Action`, delegates) → `signal` ou `Callable`/`Array[Callable]`.
- Coroutines: `StartCoroutine(F())` → chamar `F()` (função `async` com `await`); `yield return null` → `await get_tree().process_frame`;
  `WaitForSeconds(t)` → `await get_tree().create_timer(t).timeout`; `StopCoroutine` → use uma flag/contador de geração.

## 2b. Componentes nativos do Unity nas cenas convertidas (o montador cria assim)
- GameObject com `Rigidbody` → o próprio nó é `RigidBody3D` (formas de colisão direto nele): `go as RigidBody3D`.
- GameObject com `CharacterController` → o próprio nó é `CharacterBody3D` (cápsula filha): `go as CharacterBody3D`.
- `AudioSource` → filho `AudioStreamPlayer3D` chamado `"AudioSource"`: `go.get_node_or_null("AudioSource")`.
- `NavMeshAgent` → filho `NavigationAgent3D` chamado `"NavMeshAgent"`.
- `Camera` → filho `Camera3D` chamado `"Camera"` (a câmera principal: `U.camera()`).
- `Collider` sem Rigidbody → filho `StaticBody3D` `"Colisor"` (ou `Area3D` `"Gatilho"` se isTrigger) com as formas.
- Scripts do jogo (MonoBehaviour) → filho `Componente` com o nome da classe; campos `@export` preenchidos da cena.
Quando o código CRIA esses componentes em tempo de jogo (`AddComponent<Rigidbody>()` etc.), crie o equivalente acima.

## 3. Unity API → Godot
| Unity | Godot |
|---|---|
| `Time.deltaTime` | parâmetro `dt` do `_process` (ou `get_process_delta_time()`) |
| `Time.fixedDeltaTime` | `1.0 / Engine.physics_ticks_per_second` |
| `Time.time` / `unscaledTime` / `frameCount` | `U.tempo()` / `U.tempo_real()` / `U.quadro()` |
| `Time.timeScale` | `Engine.time_scale` |
| `Mathf.*` | builtins (`clampf, lerpf, absf, signf, sqrt, sin...`) + `U.clamp01, move_towards, smooth_damp, delta_angle, inverse_lerp, smooth_step, ping_pong, repeat` |
| `Mathf.Lerp` (limita t) | `lerpf(a, b, U.clamp01(t))`; `LerpUnclamped` → `lerpf` |
| `Vector3.Lerp/Slerp`, `Quaternion.Slerp` | `a.lerp(b, clamp)` / `a.slerp(b, t)` |
| `Random.Range(int,int)` (máx. exclusivo) / `(float,float)` | `U.range_i(a,b)` / `randf_range(a,b)` |
| `Debug.Log/LogWarning/LogError` | `print` / `push_warning` / `push_error` |
| `Physics.Raycast(o, d, out hit, dist, mask)` | `var hit := U.raycast(o, d, dist, mask)`; `if not hit.is_empty(): hit.ponto, hit.normal, hit.go` |
| `Physics.OverlapSphere` / `SphereCast` | `U.overlap_sphere` / `U.sphere_cast` |
| LayerMask / camada Unity n | MESMOS bits (`1 << n`). `collision_layer`/`collision_mask` |
| `Rigidbody` | `RigidBody3D` (velocity → `linear_velocity`; `AddForce(f, ForceMode.Impulse)` → `apply_central_impulse`) |
| `CharacterController.Move(m)` | `CharacterBody3D`: `velocity = m / dt; move_and_slide()`; `isGrounded` → `is_on_floor()` |
| `NavMeshAgent` / `NavMesh.SamplePosition/CalculatePath` | `NavigationAgent3D` / `NavigationServer3D.map_get_closest_point/map_get_path` |
| `Animator` (variável/`GetComponentInChildren<Animator>`) | `Animador.de(no)` (`scripts/nucleo/animador.gd`): `.is_human`, `.human_scale`, `.speed`, `.enabled`, `.esqueleto`, `.pose_repouso()` (Rebind) |
| `animator.GetBoneTransform(HumanBodyBones.X)` | `animador.osso("X")` → `Osso` (`scripts/nucleo/osso.gd`) ou null |
| Transform de osso: `.position/.rotation/.localPosition/.localRotation/.forward/.up/.right/.parent/.TransformPoint` | `Osso`: `.position/.rotation/.local_position/.local_rotation/.frente()/.cima()/.direita()/.pai()/.transform_point()` (mesmas regras de eixo) |
| `transform.Find("mixamorig:X")` num rig | `animador.osso_por_nome("mixamorig:X")` |
| `AnimationClip`, `PlayableGraph`, `AnimationMixerPlayable` (tocar clipes) | `AnimationPlayer` + `Animation` (clipes convertidos ficam em `res://animacoes/<nome>.res`; o Personagem cria a AnimationLibrary) |
| `AudioSource` / `AudioClip` | `AudioStreamPlayer3D` (ou `AudioStreamPlayer` 2D) / `AudioStream` |
| `Resources.Load<T>("x")` | `Recursos.carregar("x")` |
| `TextAsset.text` | `String` (`Recursos.carregar` já devolve o texto) |
| `JObject.Parse` / `JsonUtility` | `JSON.parse_string` (→ Dictionary/Array; números são float: use `int()`) |
| `PlayerPrefs` | `ConfigFile` em `user://prefs.cfg`, SEMPRE na seção `"prefs"` (todos os arquivos leem/gravam a mesma seção) |
| `Application.persistentDataPath` | `"user://"` |
| `Material` / `Shader.Find("Universal Render Pipeline/Lit")` | `StandardMaterial3D` (Unlit → `shading_mode = UNSHADED`) |
| `MeshRenderer`/`MeshFilter` | `MeshInstance3D` (`mesh`, `material_override`, `set_surface_override_material`) |
| `LineRenderer` | `MeshInstance3D` com `ImmediateMesh` (faixa voltada à câmera) |
| UGUI (`Canvas`, `Image`, `Text`, `Button`, `RectTransform`) | `CanvasLayer` + `Control` (`TextureRect`, `Label`, `Button`, anchors/offsets) |
| `Input` (teclado/mouse) | `Input.is_key_pressed(KEY_X)`, `Input.is_mouse_button_pressed`, ações em `project.godot` |
| `Cursor.lockState` | `Input.mouse_mode = Input.MOUSE_MODE_CAPTURED` |
| `SceneManager.LoadScene("Quarto")` | `get_tree().change_scene_to_file("res://cenas/unity/Cenas/Quarto.tscn")` |
| `Application.targetFrameRate` / `QualitySettings` | `Engine.max_fps` / config de render |
| `Profiler`/`ProfilerMarker` | remover (sem efeito) |
| `#if UNITY_EDITOR` | remover o bloco do editor |
| **Símbolos de compilação ATIVOS no jogo (Standalone)** | `GENIES_SDK` está **LIGADO**: MANTER todo código dentro de `#if GENIES_SDK` (é código nosso, roda no jogo) e descartar `#if !GENIES_SDK`. `GENIES_PACOTE` está DESLIGADO: descartar `#if GENIES_PACOTE`, manter `#if !GENIES_PACOTE`. `UNITY_WEBGL`/`PV_OTIMIZADO`: ramo de PC. |

## 4. Arquivos de dados
- Arquivos `.json/.txt` usados pelo jogo (TextAsset): `res://dados/unity/<caminho relativo a Assets/PipaVerse>`.
  Ler com `Recursos.texto_de_asset("Assets/PipaVerse/Mundo/reelo_city.json")`.
- Save do Unity: `%USERPROFILE%/AppData/LocalLow/Pipa Verse/Pipa Verse/save/` → Godot `user://save/` (mesmo JSON).

## 5. Entrega de cada porte
- Escrever os `.gd`/`.gdpart` nos caminhos do registro. Não tocar em arquivos de outros agentes nem no Unity.
- Ao terminar: rodar `python tools/godot/juntar_parciais.py` (se mexeu em parciais) e o checador:
  `"C:/Program Files/Godot/Godot_v4.7.2-stable_win64_console.exe" --headless --path PipaVerse-Godot --import` e depois
  `... --headless --path PipaVerse-Godot --script res://ferramentas/checar.gd -- res://scripts/<sua_pasta>`.
  Erros por classe de OUTRO grupo que ainda não existe são aceitáveis; erros de sintaxe nos seus arquivos não.
- Relatório: arquivos escritos, o que ficou aproximado (e por quê), APIs que faltaram no núcleo (para eu acrescentar).
