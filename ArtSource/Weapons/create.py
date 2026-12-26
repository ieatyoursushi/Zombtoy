"""Generate the original toy gun models. Coordinates in metres, +Y towards muzzle."""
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

def flame():
    handle('red')
    block(0,.094,.018,.235,.49,.212,'ink',r=.052)
    block(0,.046,.063,.247,.316,.139,'red',r=.04)
    for s in (-1,1):
        x=s*.135
        tube(.1,-.066,.46,.079,'amber',x=x)
        for y in (-.11,-.035,.243,.33): tube(y,-.066,.032,.084,'ink',x=x)
        tube(.36,-.066,.058,.048,'copper',x=x)
        for i in range(3): block(s*.124,.002+i*.062,.081,.012,.029,.083,'amber',angle=-.4)
    tube(.464,.03,.427,.089,'steel')
    tube(.497,.03,.318,.068,'copper')
    for i in range(5): tube(.352+i*.055,.03,.028,.106,'ink')
    tube(.68,.03,.135,.128,'red')
    tube(.751,.03,.037,.136,'ink')
    tube(.773,.03,.017,.102,'amber','Power')
    tube(.787,.03,.019,.064,'ink')
    block(0,.063,.156,.095,.215,.041,'steel')
    block(0,.071,.181,.054,.116,.02,'amber','Power')

def sniper():
    handle('teal')
    block(0,-.239,.024,.126,.431,.138,'teal',angle=.08,r=.03)
    block(0,-.439,.021,.133,.048,.198,'ink')
    block(0,-.189,-.072,.08,.375,.04,'steel',angle=-.37)
    block(0,.169,.035,.176,.59,.182,'pearl',r=.036)
    block(0,.205,.111,.183,.524,.061,'cobalt')
    tube(.82,.075,.774,.046,'ink')
    tube(1.118,.075,.194,.072,'steel')
    for i in range(3): tube(1.06+i*.061,.075,.018,.076,'teal')
    block(0,.528,.001,.133,.361,.09,'teal')
    for s in (-1,1):
        for i in range(4): block(.088*s,.21+i*.055,.036,.02,.026,.079,'ink',angle=.37)
    for y in (0,.25):
        block(0,y,.176,.095,.078,.109,'steel')
    tube(.109,.235,.48,.063,'ink')
    for y,r in [(-.1,.085),(.33,.088),(.397,.104)]:
        tube(y,.235,.094,r,'teal')
    tube(.45,.235,.012,.083,'ice','Power')
    tube(-.155,.235,.018,.062,'ice')
    tube(.065,.08,.26,.026,'steel',cross=True)
    block(.14,.065,.079,.043,.062,.055,'cobalt')

def katana():
    tube(-.042,0,.433,.053,'ink')
    for i in range(9):
        tube(-.224+i*.043,0,.022,.056,'red')
        block(.051,-.224+i*.043,0,.014,.016,.024,'amber',angle=.71)
    tube(-.267,0,.044,.065,'amber')
    tube(.163,0,.045,.149,'ink')
    tube(.181,0,.018,.152,'amber')
    block(0,.228,0,.061,.095,.119,'copper')
    # Layer the steel, keen edge and dark spine along a shallow curve.
    for i in range(12):
        f=i/11
        y=.318+i*.087
        z=.108*f*f
        h=.099-.021*f-.041*max(0,(f-.88)/.12)
        a=.21*f
        block(0,y,z,.036,.097,h,'steel',angle=a,r=.003)
        block(0,y,z-h*.43,.038,.098,.024,'ice',angle=a,r=.002)
        block(0,y,z+.018,.039,.098,h*.43,'pearl',angle=a,r=.002)
    block(0,1.316,.133,.026,.101,.019,'ice',angle=.41,r=.002)

for index,(name,make) in enumerate([('Shotgun',shotgun),('Launcher',launcher),('Cryo',cryo),
                                     ('Flame',flame),('Sniper',sniper),('Katana',katana)]):
    if '--' in sys.argv and name not in sys.argv[sys.argv.index('--')+1:]: continue
    b.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()
    img=b.data.images.new(name+'Finish',128,128)
    rng=Random(72+index)
    pixels=[]
    for j in range(128):
        for i in range(128):
            signal=[sin(.68*j+1.5*sin(.08*i)+sin(.25*j)),cos(.2*(i+j))*cos(.2*(i-j)),sin(.45*(i+j)),
                    cos(.38*i)*sin(.09*j),sin(.19*(i-j)),cos(.45*j+.08*i)][index]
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
