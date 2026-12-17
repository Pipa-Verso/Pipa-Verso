// agente C2 (setores-2): um passo do percurso em Play na CÓPIA — teleporta o jogador para (X, Z) e mede o estado dos setores.
if (!UnityEditor.EditorApplication.isPlaying) return "parado";
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
float x = __X__f, z = __Z__f;
float y = UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x, 300, z), UnityEngine.Vector3.down, out var h, 600, ~0, UnityEngine.QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
if (!float.IsNaN(y) && __TP__) j.Teleportar(new UnityEngine.Vector3(x, y + 0.1f, z));
var p = j.Posicao;
bool chao = UnityEngine.Physics.Raycast(p + UnityEngine.Vector3.up * 1.5f, UnityEngine.Vector3.down, out var h2, 6f, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
var conts = UnityEngine.Object.FindObjectsByType<PipaVerse.Mundo.SetorConteudo>(UnityEngine.FindObjectsSortMode.None);
var nomes = new System.Collections.Generic.List<string>(); int dup = 0;
foreach (var c in conts) { if (nomes.Contains(c.endereco)) dup++; nomes.Add(c.endereco); }
int cenas = UnityEngine.SceneManagement.SceneManager.sceneCount;
int buracoVisual = 0;  // célula sob o jogador: perto e com o detalhe pronto?
foreach (var s in UnityEngine.Object.FindObjectsByType<PipaVerse.Mundo.SetorCidade>(UnityEngine.FindObjectsSortMode.None)) if (s.Distancia(p) < 1f && (!s.Perto || !s.DetalhePronto)) buracoVisual++;
long mem = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576;
return $"pos=({p.x:F0},{p.y:F1},{p.z:F0}) chao={chao}({(chao ? h2.collider.name : "-")}) {PipaVerse.Mundo.StreamingSetores.Estado} cenas={cenas} conteudos={conts.Length} dup={dup} celulaSobPesSemDetalhe={buracoVisual} mem={mem}MB [{string.Join(",", nomes)}]";
