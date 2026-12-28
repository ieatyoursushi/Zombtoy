"""M7.95 rigid toy parts. Metres, +Y forward, origin at socket/ground/shot."""
from pathlib import Path
from math import pi, cos, sin
import bpy

out = Path(__file__).parent
bpy.ops.wm.read_factory_settings(use_empty=True)
pieces = []
colors = dict(Launcherink='192033', Launcherolive='56704a', Launcheramber='ffc354',
              Launchercopper='ff8643', Launcherlime='ccfc65', Launchersteel='536580',
              Shotgunred='e54931', Cryoice='4df9ff', Cryopearl='e4ebee', Cryocobalt='3753bb')
for name, rgb in colors.items():
    bpy.data.materials.new(name).diffuse_color = tuple((v/255)**2.2 for v in bytes.fromhex(rgb))+(1,)

def add(color):
    obj = bpy.context.object
    obj.data.materials.append(bpy.data.materials[color])
    pieces.append(obj)

def box(x, y, z, w, d, h, color, angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x,y,z), rotation=(0,0,angle))
    obj = bpy.context.object
    obj.scale = w,d,h
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if color in ('Cryoice','Cryopearl') and z == 0:
        # Tiny snowflake branches need a crisp silhouette at gameplay scale.
        add(color)
        return
    mod = obj.modifiers.new('Soft edge','BEVEL')
    mod.width = min(.012,min(w,d,h)*.18)
    bpy.ops.object.modifier_apply(modifier=mod.name)
    add(color)

def taper(a,b,r,s,color,upright=False,x=0,z=0):
    center = (x,0,(a+b)/2) if upright else (x,(a+b)/2,z)
    bpy.ops.mesh.primitive_cone_add(vertices=16,radius1=r,radius2=s,depth=b-a,
        location=center,rotation=(0 if upright else -pi/2,0,0))
    add(color)

def join(name):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in pieces:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=pieces[0]
    bpy.ops.object.join()
    obj=bpy.context.object
    obj.name=obj.data.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    print(name,tuple(round(v,3) for v in obj.dimensions),len(obj.data.polygons))
    pieces.clear()

ink='Launcherink'
lime='Launcherlime'
gold='Launcheramber'
# Clockwork pressure pad, scalloped bumper, wind-up teeth and a crooked grin.
for a,b,r,s,col in [(0,.065,.39,.46,ink),(.065,.12,.45,.41,'Launcherolive'),
                     (.12,.15,.34,.32,ink),(.15,.185,.288,.265,gold)]:
    taper(a,b,r,s,col,True)
for i in range(8):
    t=i*pi/4
    for r,h,w,d,c in [(.405,.10,.225,.17,ink),(.42,.15,.154,.10,lime if i%2 else 'Shotgunred')]:
        box(r*sin(t),r*cos(t),h,w,d,.063,c,-t)
for x in [-.093,.093]:
    box(x,.085,.188,.059,.105,.014,ink)
    box(x-.009,.104,.198,.019,.023,.009,'Cryopearl')
for i in range(-3,4):
    box(i*.043,-.100+i*i*.009,.188,.047,.055,.014,ink)
for x in [-.09,.045]:
    box(x,-.076,.197,.036,.033,.012,'Cryopearl')
join('GrinMine')
# A flared olive warhead with a hazard stripe and embossed angry eyes.
for a,b,r,s,col in [(-.31,.06,.081,.081,'Launchersteel'),(0,.056,.118,.118,ink),
    (.056,.14,.111,.173,'Launcherolive'),(.133,.176,.173,.178,gold),
    (.176,.202,.18,.18,ink),(.202,.32,.179,.16,'Launcherolive'),
    (.32,.49,.16,.067,'Launcherolive'),(.49,.534,.069,.054,'Launchercopper'),(.534,.56,.055,.046,ink)]:
    taper(a,b,r,s,col)
for side in (-1,1):
    box(.067*side,.258,.155,.108,.074,.027,ink,.32*side)
    box(.067*side,.258,.17,.079,.04,.012,lime,.32*side)
    box(.055*side,.263,.18,.026,.033,.012,ink)
join('Round')
# Asymmetric comet with two tapered side streaks and a white-hot centre.
taper(-.43,0,.003,.135,'Cryocobalt')
taper(-.22,.04,.07,.135,'Cryoice')
taper(.04,.132,.135,.044,'Cryopearl')
for side in (-1,1):
    taper(-.43+.1*side,-.04,.002,.042,'Cryoice',x=.11*side)
join('Comet')
for i in range(6):
    t=i*pi/3
    box(.065*sin(t),.065*cos(t),0,.023,.137,.014,'Cryopearl',-t)
    for s in (-1,1):
        angle=t+s*.79
        box(.078*sin(t)+.023*sin(angle),.078*cos(t)+.023*cos(angle),0,
            .019,.058,.017,'Cryoice',-angle)
join('Flake')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Ordnance.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Ordnance.fbx'),object_types={'MESH'},bake_anim=False,
    bake_space_transform=True,add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL')
