import bpy, math
sc = bpy.context.scene; cam = bpy.data.objects["Cam_foto"]
sc.render.resolution_x, sc.render.resolution_y = 1920, 760
cam.location = (-0.45, -9.9, 1.80); cam.rotation_euler = (math.radians(90), 0, 0); cam.data.lens = 40
