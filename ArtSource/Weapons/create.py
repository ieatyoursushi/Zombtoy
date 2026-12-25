"""Generate the three original toy gun models. Coordinates in metres, +Y towards muzzle."""
from pathlib import Path
from math import pi, sin, cos
from random import Random
import bpy as b
import sys

out = Path(__file__).parent
palette = dict(ink='192033', steel='536580', pearl='e4ebee', copper='ff8643',
               wood='a14428', amber='ffc354', teal='208789', ice='4df9ff',
               cobalt='3753bb', olive='56704a', lime='ccfc65', red='e54931')
parts = {}

def paint(obj, color, group):
    obj.data.materials.append(b.data.materials[color])
    parts.setdefault(group, []).append(obj)

def block(x,y,z,w,d,h,color,group='Body',angle=0,r=.014):
    b.ops.mesh.primitive_cube_add(size=1, location=(x,y,z))
    ob=b.context.object
    ob.dimensions=(w,d,h)
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler.x=angle
    if r:
        mod=ob.modifiers.new('Rounded seams','BEVEL')
        mod.width=min(r,min(w,d,h)*.28)
        mod.segments=2
        b.ops.object.modifier_apply(modifier=mod.name)
    paint(ob,color,group)

def tube(y,z,length,radius,color,group='Body',x=0,cross=False):
    b.ops.mesh.primitive_cylinder_add(vertices=16,radius=radius,depth=length,
        rotation=(0,pi/2,0) if cross else (pi/2,0,0),location=(x,y,z))
    paint(b.context.object,color,group)

def handle(color):
    block(0,-.015,-.135,.112,.133,.26,'ink',angle=-.23)
    block(0,-.017,-.153,.118,.103,.15,color,angle=-.23)
    for i in range(3):
        block(0,-.026+i*.009,-.19+i*.035,.121,.081,.009,'ink',angle=-.23)
    block(0,.104,-.142,.045,.17,.026,'steel')
    block(0,.172,-.10,.046,.03,.11,'steel',angle=-.27)
    block(0,.09,-.087,.034,.032,.078,'amber',angle=.36)

def shotgun():
    handle('wood')
    block(0,-.224,-.016,.139,.405,.175,'wood',angle=.17,r=.037)
    block(0,-.421,-.05,.154,.054,.22,'ink',angle=.17)
    block(0,-.27,.063,.13,.21,.048,'copper',angle=.17)
    block(0,.12,0,.18,.416,.211,'steel',r=.027)
    block(0,.125,.09,.195,.42,.058,'ink')
    block(0,.16,.124,.09,.26,.017,'amber')
    tube(.537,.036,.592,.077,'ink')
    tube(.538,-.064,.49,.041,'steel')
    for y in (.365,.752,.818): tube(y,.036,.038,.086,'copper' if y==.752 else 'steel')
    tube(.839,.036,.009,.065,'ink')
    block(0,.766,.127,.035,.05,.041,'red')
    block(0,.532,-.052,.187,.285,.149,'wood','Pump',r=.038)
    for i in range(7):
        block(0,.409+i*.041,-.046,.2,.022,.148,'copper','Pump',r=.02)
    for s in (-1,1):
        block(.09*s,.13,.024,.018,.245,.076,'ink')
        block(.1*s,.16,.024,.009,.127,.043,'amber')
        for y in (-.03,.285): tube(y,-.036,.194,.014,'pearl',cross=True)

def launcher():
    handle('olive')
    tube(.189,.09,1.324,.15,'olive')
    for y,r,w,c in [(-.46,.205,.077,'ink'),(-.398,.184,.06,'amber'),(-.264,.167,.125,'steel'),
                    (.005,.159,.06,'ink'),(.397,.165,.056,'ink'),(.634,.16,.11,'amber'),
                    (.752,.179,.09,'steel'),(.851,.201,.12,'ink'),(.914,.206,.032,'copper')]:
        tube(y,.09,w,r,c)
    tube(.933,.09,.012,.175,'ink')
    tube(.94,.09,.01,.11,'steel')
    tube(.947,.09,.006,.087,'ink')
    tube(-.505,.09,.018,.157,'steel')
    block(0,.173,.245,.116,.37,.101,'ink')
    tube(.171,.328,.343,.059,'steel')
    tube(-.01,.328,.04,.069,'ink')
    tube(-.032,.328,.008,.054,'lime')
    block(0,.42,-.137,.12,.115,.22,'ink',angle=.24)
    for s in (-1,1):
        block(s*.146,.17,.09,.034,.35,.14,'ink')
        for i in range(3):
            block(s*.167,.07+i*.087,.09,.009,.049,.097,'lime','Power',angle=-.38)
        block(s*.16,-.262,.102,.035,.138,.105,'copper')
    for i in range(6):
        a=i*pi/3
        tube(.53,.09+.144*sin(a),.13,.024,'ink',x=.144*cos(a))

def cryo():
    handle('cobalt')
    block(0,.155,.012,.195,.538,.135,'cobalt',r=.035)
    block(0,.176,.084,.167,.495,.083,'ink')
    block(0,-.067,.094,.203,.119,.192,'pearl',r=.025)
    tube(.157,.122,.292,.085,'ice','Power')
    for y in (.016,.11,.205,.288): tube(y,.122,.019,.09,'teal')
    block(0,.36,.09,.202,.133,.215,'pearl')
    tube(.472,.078,.114,.09,'steel')
    tube(.514,.078,.046,.095,'ice','Power')
    tube(.552,.078,.052,.082,'ink')
    tube(.581,.078,.01,.044,'ice','Power')
    for s in (-1,1):
        block(s*.103,.161,.002,.018,.313,.061,'pearl')
        for i in range(3): block(s*.111,.307+i*.038,.097,.014,.019,.079,'teal',angle=.32)
    block(0,-.04,.202,.082,.048,.039,'ice','Power')

for index,(name,make) in enumerate([('Shotgun',shotgun),('Launcher',launcher),('Cryo',cryo)]):
    if '--' in sys.argv and name not in sys.argv[sys.argv.index('--')+1:]: continue
    b.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    img=b.data.images.new(name+'Finish',128,128)
    rng=Random(72+index)
    pixels=[]
    for j in range(128):
        for i in range(128):
            signal=[sin(.68*j+1.5*sin(.08*i)+sin(.25*j)),cos(.2*(i+j))*cos(.2*(i-j)),sin(.45*(i+j))][index]
            v=min(1,.915+.055*signal+rng.uniform(-.04,.04))
            pixels.extend([v,v,v,1])
    img.pixels[:]=pixels
    img.filepath_raw=str(out/(name+'Finish.png'))
    img.file_format='PNG'
    img.save()
    img.pack()
    for key,hexcolor in palette.items():
        mat=b.data.materials.new(key)
        mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(hexcolor))+(1,)
    make()
    for group,objects in parts.items():
        b.ops.object.select_all(action='DESELECT')
        for ob in objects: ob.select_set(True)
        b.context.view_layer.objects.active=objects[0]
        b.ops.object.join()
        ob=b.context.object
        ob.name=group
        b.ops.object.transform_apply(location=True,rotation=True,scale=True)
        print(name,group,len(ob.data.polygons),tuple(round(v,3) for v in ob.dimensions))
    b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
    b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH'},bake_anim=False,
        bake_space_transform=True,add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL')
