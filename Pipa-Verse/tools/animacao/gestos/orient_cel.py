import bpy, math
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene; cel = bpy.data.objects['Celular']
arm.animation_data.action = bpy.data.actions['gesto_celular']
for f in (0, 60, 120):
    sc.frame_set(f); bpy.context.view_layer.update()
    R = cel.matrix_world.to_3x3().normalized(); X, Y, Z = R.col[0], R.col[1], R.col[2]
    up = (arm.matrix_world.to_3x3() @ (P['Neck'].head - P['Hips'].head)).normalized()
    olhos = arm.matrix_world @ ((P['Head'].head + P['Head'].tail) / 2)
    para_olhos = (olhos - cel.matrix_world.translation).normalized()
    print(f, "comprido·cima", round(Y.dot(up), 2), "largura·cima", round(X.dot(up), 2), "tela·olhos", round(Z.dot(para_olhos), 2))
sc.frame_set(0); bpy.context.view_layer.update()
olhos = arm.matrix_world @ ((P['Head'].head + P['Head'].tail) / 2); c = cel.matrix_world.translation
print("celular→olhos (mundo):", tuple(round(x, 2) for x in (olhos - c)), "dist", round((olhos - c).length, 2), "| Head head/tail", tuple(round(x,2) for x in arm.matrix_world @ P['Head'].head), tuple(round(x,2) for x in arm.matrix_world @ P['Head'].tail))
