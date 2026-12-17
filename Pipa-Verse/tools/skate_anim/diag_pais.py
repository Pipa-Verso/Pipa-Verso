import bpy
G=bpy.data.objects['Genies']
for n in ('Spine','LeftUpLeg','LeftLeg','LeftFoot','LeftArm','LeftForeArm','LeftHand','Neck','Head'):
    b=G.data.bones[n]; print(n,'<-',b.parent.name if b.parent else None)
