var g = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd").transform;
var sb = new System.Text.StringBuilder();
var alvos = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (UnityEngine.Transform t in g) alvos.Add(t.gameObject);
Foto("L_todos", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105), 640, 400);
int k = 0;
foreach (var a in alvos) { var b = a.GetComponent<UnityEngine.Renderer>().bounds; if (b.max.z < 100 || b.min.x > 40 || b.max.x < -40) continue; a.SetActive(false); Foto("L_sem_" + a.name, new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105), 640, 400); a.SetActive(true); sb.AppendLine(a.name + " " + b.min + " " + b.max); k++; }
return sb.ToString();
