"""30/11: WorkerThreadPool centralizado em U.tarefa/U.tarefa_grupo para o Laco esperar tudo na saída do jogo."""
import glob, os
R = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\scripts"
u = os.path.join(R, "nucleo", "u.gd")
s = open(u, encoding="utf-8").read()
if "static func tarefa(" not in s:
    s += '''


# ------------------------------------------------------------------ tarefas em threads (WorkerThreadPool)
## 30/11: toda tarefa do WorkerThreadPool passa por aqui para ser esperada na saída do jogo.
static var _tarefas: Array[int] = []
static var _grupos: Array[int] = []

static func tarefa(c: Callable, alta := false, nome := "") -> int:
	var id := WorkerThreadPool.add_task(c, alta, nome)
	_tarefas.append(id)
	return id


static func tarefa_grupo(c: Callable, n: int, threads := -1, alta := false, nome := "") -> int:
	var id := WorkerThreadPool.add_group_task(c, n, threads, alta, nome)
	_grupos.append(id)
	return id


## Quem esperou a tarefa por conta própria avisa aqui (o WorkerThreadPool não deixa esperar duas vezes).
static func tarefa_esperada(id: int) -> void:
	_tarefas.erase(id)


static func grupo_esperado(id: int) -> void:
	_grupos.erase(id)


## Espera todas as tarefas ainda pendentes. Chamado pelo Laco na saída.
static func esperar_tarefas() -> void:
	for id in _tarefas:
		WorkerThreadPool.wait_for_task_completion(id)
	for id in _grupos:
		WorkerThreadPool.wait_for_group_task_completion(id)
	_tarefas.clear()
	_grupos.clear()
'''
    open(u, "w", encoding="utf-8").write(s)
n = 0
for f in glob.glob(os.path.join(R, "**", "*.gd"), recursive=True):
    if os.path.normpath(f) == os.path.normpath(u):
        continue
    t = open(f, encoding="utf-8").read()
    t2 = t.replace("WorkerThreadPool.add_task(", "U.tarefa(").replace("WorkerThreadPool.add_group_task(", "U.tarefa_grupo(")
    t2 = t2.replace("WorkerThreadPool.wait_for_task_completion(", "U.esperar_tarefa(").replace("WorkerThreadPool.wait_for_group_task_completion(", "U.esperar_grupo(")
    if t2 != t:
        open(f, "w", encoding="utf-8").write(t2)
        n += 1
s = open(u, encoding="utf-8").read()
if "static func esperar_tarefa(" not in s:
    s += '''


## WorkerThreadPool.wait_for_task_completion que também tira a tarefa da lista da saída.
static func esperar_tarefa(id: int) -> Error:
	_tarefas.erase(id)
	return WorkerThreadPool.wait_for_task_completion(id)


static func esperar_grupo(id: int) -> void:
	_grupos.erase(id)
	WorkerThreadPool.wait_for_group_task_completion(id)
'''
    open(u, "w", encoding="utf-8").write(s)
print("arquivos alterados:", n)
