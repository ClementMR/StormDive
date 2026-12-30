"""SILLAGE | atelier du pilote. blender -b --factory-startup -P Tools/Pilot.py
Options après -- : preview, bb (réinitialise les modèles Blockbench), fbx.
Repère de conception en mètres, X droite Y haut Z avant, comme Unity.
"""
import base64, io, json, math, struct, sys, uuid, zlib
from pathlib import Path
import bpy, bmesh
from mathutils import Vector
from math import cos, sin, pi

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Sillage/Resources/Pilot'
ART = ROOT / 'ArtSource/Pilot'
for d in (OUT, ART):
    d.mkdir(exist_ok=True, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0

# Couleurs indexées. Les emplacements amber, rust, gold changent par équipage.
PALETTE = dict(
    night='102038', blue='1B344C', ink='0A1627', denim='355877',
    metal='84A7AF', white='FFF3DB', sand='D8BB91', leather='A25A36',
    amber='F9A12B', rust='C54825', gold='FFD565', red='FB4A37',
    petrol='176476', visor='1087A5', cyan='54E5EE', ice='DBFFF9',
    mint='2FC5A6', marine='236DA3', lime='C6DE64', stone='587889',
    shell='D8E6DD', grey='62617A', plum='8C5064', orange='FF822B',
)
COLORS = {name:bytes.fromhex(code) for name,code in PALETTE.items()}
IDX = list(COLORS).index
materials = []
for name, rgb in COLORS.items():
    material = bpy.data.materials.new(name)
    material.diffuse_color = [pow(i/255,2.2) for i in rgb] + [1]
    materials.append(material)
parts = {}
def B(v):
    x,y,z = v
    return Vector((x,z,y))

class Piece:
    def __init__(self, name, pivot):
        self.name, self.pivot = name, pivot
        self.mesh = bmesh.new()
        self.regions = []

    def shape(self, vertices, faces, color, bevel=0):
        obj = bmesh.new()
        verts = [obj.verts.new(B(v)) for v in vertices]
        for face in faces:
            obj.faces.new([verts[j] for j in face])
        bmesh.ops.recalc_face_normals(obj,faces=list(obj.faces))
        if bevel:
            bmesh.ops.bevel(obj, geom=list(obj.edges), offset=bevel, segments=1,
                            affect='EDGES', clamp_overlap=True)
        mapping = {v:self.mesh.verts.new(v.co) for v in obj.verts}
        for f in obj.faces:
            face = self.mesh.faces.new([mapping[v] for v in f.verts])
            face.material_index = IDX(color)
        obj.free()

    def commit(self):
        data = bpy.data.meshes.new(self.name)
        for mat in materials:
            data.materials.append(mat)
        self.mesh.normal_update()
        self.mesh.to_mesh(data)
        self.mesh.free()
        layer = data.uv_layers.new(name='Nuancier')
        for face in data.polygons:
            for loop in face.loop_indices:
                layer.data[loop].uv = ((face.material_index+.5)/len(COLORS),.5)
        data.update()
        assert not data.validate(verbose=True), self.name
        obj = bpy.data.objects.new(self.name, data)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = B(self.pivot)
        parts[self.name] = obj

def begin(name, pivot=(0,0,0)):
    global part
    part = Piece(name, pivot)

def box(center, size, color, bevel=.006, angle=0, axis=(1,0,0)):
    from mathutils import Quaternion
    q = Quaternion(axis, math.radians(angle))
    verts = [Vector(center) + q @ Vector((x*size[0]/2,y*size[1]/2,z*size[2]/2))
             for x,y,z in [(-1,-1,-1),(-1,1,-1),(1,1,-1),(1,-1,-1),
                           (-1,-1,1),(-1,1,1),(1,1,1),(1,-1,1)]]
    loft(verts, 4, color, min(bevel,min(size)*.4))

def loft(verts, sides, color, bevel=0):
    faces = [list(range(sides)),list(range(len(verts)-sides,len(verts)))]
    for start in range(0,len(verts)-sides,sides):
        for i in range(sides):
            a,b = start+i,start+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    part.shape(verts,faces,color,bevel)

def profile(rows, color, n=12, center=(0,0,0)):
    # hauteur, demi-largeur, profondeur, décalage longitudinal
    verts=[]
    for y,rx,rz,*z in rows:
        for i in range(n):
            angle = 2*pi*(i+.5)/n
            verts.append(Vector(center)+Vector((sin(angle)*rx,y,cos(angle)*rz+(z[0] if z else 0))))
    loft(verts,n,color)

def rod(start, end, r, color, n=8, r2=None):
    a,b = Vector(start),Vector(end)
    w=(b-a).normalized()
    u=w.orthogonal().normalized()
    v=w.cross(u)
    verts=[p+rad*(u*cos(2*pi*i/n)+v*sin(2*pi*i/n))
           for p,rad in ((a,r),(b,r2 if r2 is not None else r)) for i in range(n)]
    loft(verts,n,color)

def pilot():
    # L'origine locale de chaque segment est sa propre articulation.
    begin('Hips',(0,.91,0))
    profile([(-.105,.111,.089),(-.052,.18,.129),(.052,.185,.126),(.12,.15,.117)],'blue')
    profile([(.028,.196,.146),(.094,.191,.144)],'leather')
    box((0,.062,.141),(.11,.055,.022),'sand')
    box((0,.062,.155),(.046,.032,.01),'amber')
    for s in (-1,1):
        for z in (-.06,.035):
            box((.178*s,.028,z),(.078,.114,.084),'night')
            box((.213*s,.041,z),(.019,.059,.071),'denim')
            box((.222*s,.025,z),(.006,.013,.029),'metal',0)
    part.commit()




    begin('Body',(0,.94,0))
    profile([(0,.139,.104),(.111,.162,.116),(.28,.2,.143),(.402,.23,.147),
             (.47,.187,.116),(.53,.097,.075)],'petrol',14)
    # Veste matelassée, ceinture de flottaison et harnais.
    profile([(.086,.176,.13),(.178,.18,.14),(.34,.23,.164),(.441,.227,.157),
             (.477,.191,.126)],'amber',14)
    box((0,.282,.15),(.025,.338,.024),'night',.004,-5)
    box((0,.367,.168),(.014,.062,.014),'white',.003,-5)
    for s in (-1,1):
        rod((s*.128,.484,-.12),(s*.155,.481,.106),.033,'night')
        rod((s*.155,.481,.106),(s*.118,.206,.139),.027,'night')
        rod((s*.118,.206,.139),(s*.168,.116,.067),.027,'blue')
        box((s*.137,.336,.134),(.071,.058,.043),'metal')
        box((s*.137,.336,.159),(.053,.028,.016),'night')
        box((s*.074,.197,.138),(.098,.077,.038),'rust')
        box((s*.074,.217,.151),(.104,.023,.032),'gold')
    # Sac en cuir et génératrice turquoise.
    box((0,.288,-.162),(.304,.362,.137),'night',.036)
    box((0,.297,-.21),(.296,.339,.122),'leather',.029)
    box((0,.31,-.259),(.276,.246,.043),'sand',.019)
    box((0,.216,-.271),(.254,.111,.052),'leather',.017)
    for s in (-1,1):
        box((s*.113,.286,-.28),(.032,.316,.026),'blue')
        box((s*.113,.219,-.299),(.04,.04,.021),'metal')
        rod((s*.164,.133,-.182),(s*.164,.425,-.182),.04,'denim')
        rod((s*.164,.398,-.182),(s*.164,.43,-.182),.041,'shell')
        rod((s*.164,.142,-.182),(s*.164,.163,-.182),.042,'amber')
        rod((s*.164,.24,-.219),(s*.164,.362,-.219),.011,'cyan')
    for z,r,c in [(-.299,.106,'night'),(-.308,.094,'metal'),(-.315,.078,'petrol'),
                  (-.319,.072,'cyan'),(-.323,.055,'night'),(-.329,.025,'gold')]:
        rod((0,.319,z+.024),(0,.319,z),r,c,16)
    for i in range(6):
        a=i*pi/3
        rod((.068*cos(a),.319+.068*sin(a),-.325),
            (.098*cos(a+.19),.319+.098*sin(a+.19),-.324),.008,'night',5)
    profile([(.433,.141,.15),(.473,.165,.154),(.525,.13,.139)],'rust',14)
    profile([(.479,.153,.157),(.506,.157,.157),(.561,.121,.137)],'amber',14)
    profile([(.514,.15,.15),(.524,.149,.153)],'gold',14)
    part.commit()

    begin('Ribbon',(-.089,1.455,-.108))
    # Deux pointes dissymétriques du foulard déporté à gauche.
    for offset,length,c in [(0,.45,'amber'),(.036,.32,'rust')]:
        pts=[]
        for t,x,y in [(0,0,0),(.28,-.091,.066),(.63,-.18,.042),(1,-.28,-.009)]:
            center = Vector((x+offset,y-.25*t+offset,-t*length))
            pts += [center+Vector((w,h,0)) for w,h in
                    [(-.056,-.004),(.048,-.004),(.048,.008),(-.056,.008)]]
        loft(pts,4,c)
    part.commit()

    begin('Head',(0,1.49,0))
    # Coque ivoire à crête, masque sombre, visière panoramique et oreillettes.
    profile([(-.052,.078,.084),(.018,.089,.111),(.062,.12,.143),(.195,.145,.143),
             (.258,.106,.106)],'night',16)
    profile([(.085,.136,.154,-.012),(.185,.151,.163,-.012),(.23,.144,.146,-.014),
             (.283,.094,.112,-.014),(.304,.038,.045,-.012)],'white',16)
    profile([(.079,.138,.152,-.012),(.098,.14,.155,-.012)],'metal',16)
    # Masque en arc, plusieurs lamelles de dégradé sur la visière.
    def visor(lo,hi,depth,c):
        rows=[]
        for i in range(13):
            a = (i-6)*.195
            for y,d in ((lo,depth-.037),(lo,depth),(hi,depth),(hi,depth-.037)):
                rows.append((sin(a)*d*.89,y+.032*(1-cos(a)),d*cos(a)+.008))
        loft(rows,4,c)
    visor(.074,.21,.188,'ink')
    visor(.088,.185,.194,'petrol')
    visor(.129,.182,.197,'visor')
    visor(.155,.178,.199,'cyan')
    visor(.176,.184,.198,'ice')
    for s in (-1,1):
        for x,r,c in [(.157,.071,'blue'),(.17,.057,'amber'),(.176,.034,'night'),(.181,.021,'cyan')]:
            rod((s*(x-.034),.109,-.013),(s*x,.109,-.013),r,c,12)
        rod((s*.115,.078,.029),(s*.077,.026,.13),.017,'metal')
        box((s*.072,.173,-.157),(.031,.04,.028),'night',.004)
        box((s*.072,.177,-.172),(.019,.016,.009),'cyan',.002)
    for a,b in [((0,.204,.128),(0,.291,.072)),((0,.291,.072),(0,.311,-.028)),
                ((0,.311,-.028),(0,.27,-.11)),((0,.27,-.11),(0,.208,-.165))]:
        rod(a,b,.022,'amber',6)
    box((0,.152,-.172),(.093,.066,.029),'blue')
    box((0,.155,-.188),(.052,.019,.005),'gold',.001)
    part.commit()

    begin('Thigh',(.101,.91,0))
    profile([(-.423,.074,.073),(-.32,.081,.082),(-.148,.104,.116),
             (-.052,.108,.116),(.045,.094,.088)],'blue',10)
    profile([(-.294,.096,.098),(-.271,.096,.1)],'night',10)
    profile([(-.155,.109,.123),(-.122,.11,.123)],'leather',10)
    box((.087,-.211,.008),(.057,.147,.106),'denim')
    box((.119,-.164,.008),(.026,.05,.106),'metal')
    box((.128,-.198,.008),(.019,.029,.03),'gold')
    part.commit()
    begin('Shin',(.101,.5,0))
    profile([(-.417,.058,.064),(-.239,.071,.077),(-.125,.087,.089),(.029,.074,.08)],'denim',10)
    box((0,-.013,.064),(.132,.137,.064),'night',.024)
    box((0,-.014,.099),(.102,.103,.04),'shell',.013)
    profile([(-.38,.074,.077),(-.27,.079,.081),(-.229,.084,.085)],'night',10)
    profile([(-.259,.086,.087),(-.224,.086,.089)],'amber',10)
    part.commit()
    begin('Boot',(.101,.09,0))
    box((0,-.063,.045),(.159,.054,.27),'ink',.016)
    box((0,-.032,.044),(.156,.026,.271),'sand',.009)
    box((0,.008,.048),(.152,.091,.258),'leather',.023)
    box((0,.044,-.007),(.154,.143,.151),'night',.019)
    box((0,.014,.143),(.149,.067,.078),'blue',.015)
    box((0,.046,-.081),(.059,.034,.032),'amber')
    part.commit()
    begin('Upper',(.233,1.355,0))
    profile([(-.309,.065,.066),(-.217,.073,.079),(-.077,.092,.093),
             (.038,.084,.087),(.075,.054,.061)],'petrol',10)
    profile([(-.113,.101,.109),(-.034,.112,.119),(.046,.103,.099),(.093,.047,.052)],'white',10)
    profile([(-.116,.104,.111),(-.093,.108,.116)],'sand',10)
    profile([(-.178,.09,.092),(-.139,.091,.096)],'amber',10)
    box((.103,-.022,0),(.02,.054,.079),'night')
    box((.116,-.024,0),(.008,.022,.051),'cyan')
    part.commit()
    begin('Lower',(.233,1.045,0))
    profile([(-.276,.053,.054),(-.212,.064,.061),(-.063,.077,.075),(.043,.056,.064)],'blue',10)
    profile([(-.218,.069,.069),(-.108,.08,.08),(-.083,.078,.078)],'metal',10)
    profile([(-.255,.065,.064),(-.195,.071,.071)],'leather',10)
    profile([(-.208,.073,.073),(-.189,.074,.074)],'gold',10)
    box((.056,-.128,0),(.043,.108,.095),'night')
    box((.077,-.127,0),(.014,.067,.066),'cyan')
    part.commit()
    begin('Hand',(.233,.782,0))
    box((0,-.038,.017),(.105,.142,.112),'night',.021)
    box((-.039,-.019,.067),(.057,.078,.047),'leather',.012)
    box((.042,-.052,.028),(.031,.078,.084),'denim')
    part.commit()
    # La seconde moitié, réfléchie dans Blender, conserve des normales sortantes.
    for name in ['Thigh','Shin','Boot','Upper','Lower','Hand']:
        src = parts[name]
        obj = src.copy()
        obj.name = name+'L'
        obj.data = src.data.copy()
        obj.location.x *= -1
        for vert in obj.data.vertices:
            vert.co.x *= -1
        obj.data.flip_normals()
        bpy.context.scene.collection.objects.link(obj)
        parts[obj.name] = obj


def wing():
    begin('Sail',(0,2.29,-.026))
    def rib(s,t):
        x=s*2.35*t
        z=.71-t*.99
        y=.12-.55*t*t+max(0,t-.86)*2.12
        chord=1.28*(1-.79*t*t)
        r=[]
        for f,dy in [(0,0),(.27,.118),(.7,.061),(1,0),(1,-.017),(.67,.006),(.21,.024),(0,-.021)]:
            r.append((x,y+dy*(1-t*.58),z-f*chord))
        return r
    spans=[0,.09,.282,.299,.462,.59,.63,.663,.793,.847,.89,.954,1]
    panels=['rust','amber','gold','amber','orange','white','rust','amber','white','rust','petrol','cyan']
    for s in (-1,1):
        for i,col in enumerate(panels):
            a,b=rib(s,spans[i]),rib(s,spans[i+1])
            loft(a+b,len(a),col)
            rod(a[0],b[0],.037,'night',7,.03)
            rod(a[3],b[3],.019,'blue',6)
            if i in (0,1,3,4,8,10):
                for j in (0,1,2):
                    rod(a[j],a[j+1],.011,'gold',6)
        for t in (.28,.84):
            a=rib(s,t)
            rod(a[0],a[4],.028,'blue')
            rod((s*.48,-.4,.16),a[0],.012,'blue')
            rod((s*.113,-.23,-.27),a[4],.009,'blue')
        rod((s*.11,-.29,-.29),(s*.46,-.39,.16),.024,'metal')
        rod((s*.46,-.39,.16),rib(s,.347)[0],.027,'night')
        rod((s*.46,-.44,.16),(s*.46,-.32,.16),.031,'leather')
        rod((s*.138,.115,.616),(s*.12,-.36,-.279),.029,'night')
        rod((s*.12,-.36,-.279),(s*.125,-.904,-.181),.028,'metal')
        rod((s*.125,-.904,-.181),(s*.125,-.94,-.167),.038,'amber')
        # Ailerons et nacelles.
        fin=[]
        for x in (2.315,2.345):
            for y,z in [(-.137,-.28),(.191,-.602),(.12,-.71),(-.158,-.74)]:
                fin.append((x*s,y,z))
        loft(fin,4,'rust')
        for z,r,c in [(-.34,.116,'blue'),(-.67,.096,'white'),(-.77,.102,'amber'),
                      (-.856,.107,'night'),(-.89,.083,'cyan'),(-.9,.05,'ice')]:
            rod((s*.536,-.007,z+.126),(s*.536,-.007,z),r,c,12)
        rod((s*.536,-.007,-.71),(s*.536,-.007,-.06),.097,'night',12)
    box((0,.109,.084),(.203,.167,1.336),'white',.055)
    box((0,.178,.121),(.093,.066,1.058),'rust')
    box((0,.133,-.591),(.153,.121,.047),'night')
    box((0,.133,-.619),(.097,.058,.022),'cyan')
    part.commit()

def weapons():
    # z=0 sur la poignée, axe du canon +z, y=0.
    for i,(muzzle,color) in enumerate(((.515,'amber'),(.591,'rust'),(.724,'petrol'))):
        begin('Prop'+str(i),(1.2,.9+i*.48,.18))
        box((0,-.008,-.181),(.067,.098,.212),'blue',.018)
        box((0,-.021,-.251),(.075,.085,.081),color,.012)
        box((0,-.019,-.304),(.085,.157,.041),'night',.012)
        box((0,-.087,-.023),(.062,.156,.078),'night',.012,17)
        box((0,-.012,.063),(.096,.126,.337),'night',.015)
        box((0,.026,.076),(.103,.061,.356),color,.011)
        box((0,.065,.09),(.06,.029,.343),'metal',.007)
        box((0,-.052,.049),(.015,.051,.022),'gold')
        box((0,-.082,.031),(.027,.016,.105),'metal',.004)
        rod((0,.006,.192),(0,.006,muzzle),.024 if i!=1 else .034,'ink',10)
        rod((0,.006,muzzle-.097),(0,.006,muzzle),.035 if i!=1 else .041,'denim',10)
        rod((0,.006,muzzle-.063),(0,.006,muzzle-.045),.039 if i!=1 else .043,color,10)
        rod((0,.006,muzzle-.003),(0,.006,muzzle+.002),.021,'ink',10)
        if i==0:
            box((0,-.12,.139),(.061,.177,.084),'denim',.008,-9)
            box((0,-.192,.15),(.067,.047,.093),'gold',.008,-9)
            box((0,.109,.016),(.06,.065,.083),'night')
            box((0,.109,-.029),(.043,.043,.012),'cyan')
            box((0,.001,.278),(.087,.096,.167),'denim',.013)
            for k in range(5):
                box((0,.004,.219+k*.029),(.095,.076,.011),'ink',.003)
        elif i==1:
            rod((0,-.056,.106),(0,-.056,.512),.032,'metal',10)
            box((0,-.062,.314),(.112,.075,.24),'leather',.012)
            for k in range(5):
                box((0,-.062,.224+k*.04),(.119,.086,.016),'rust',.004)
            for k in range(4):
                z=-.083+k*.043
                rod((.053,-.046,z),(.053,.038,z),.018,'red')
                rod((.053,.026,z),(.053,.049,z),.019,'gold')
        else:
            box((0,-.079,.115),(.066,.099,.094),'blue')
            box((0,.092,.057),(.057,.071,.128),'night')
            rod((0,.126,-.094),(0,.126,.221),.043,'denim',12)
            for z in (-.115,.159):
                rod((0,.126,z),(0,.126,z+.101),.058,'night',12)
                rod((0,.126,z+.019),(0,.126,z+.032),.061,'amber',12)
            rod((0,.126,-.12),(0,.126,-.112),.047,'cyan',12)
            box((0,-.035,.304),(.081,.054,.271),'petrol')
            box((0,.011,.429),(.061,.069,.043),'denim')
        part.commit()
    begin('Prop5',(1.72,.59,.09))
    rod((0,-.32,0),(0,.492,0),.026,'leather',10)
    rod((0,-.08,0),(0,.136,0),.029,'night',10)
    for y in (-.323,.12,.333,.462):
        rod((0,y,0),(0,y+.031,0),.033,'amber')
    # Piolet léger en forme de crochet de marin.
    pts=[]
    for x in (-.031,.031):
        for y,z in [(.402,-.191),(.507,-.214),(.492,-.035),(.499,.159),(.335,.295),(.399,.094)]:
            pts.append((x,y,z))
    loft(pts,6,'metal',.008)
    box((0,.449,0),(.095,.107,.116),'rust')
    rod((-.057,.449,0),(.057,.449,0),.032,'gold')
    part.commit()
    begin('Prop4',(1.38,0,0))
    profile([(0,.086,.086),(.032,.119,.119),(.26,.119,.119),(.32,.08,.08),(.361,.08,.08)],'visor',12)
    for y,r,t,c in [(0,.106,.024,'night'),(.024,.121,.034,'shell'),(.076,.124,.021,'cyan'),
                    (.233,.124,.026,'cyan'),(.265,.118,.026,'shell'),(.346,.087,.049,'night')]:
        rod((0,y,0),(0,y+t,0),r,c,12)
    for s in (-1,1):
        box((0,.169,s*.119),(.083,.083,.012),'ice',.003,45,(0,0,1))
        box((0,.169,s*.128),(.038,.038,.011),'visor',.002,45,(0,0,1))
    part.commit()

def blocks(index):
    """Sources cubiques, coordonnées en mètres. Les modifications cubiques dans
    Blockbench sont conservées et utilisées au prochain export Blender."""
    def cube(name,p,d,c):
        lo,hi = [(Vector(p)+Vector(d)*k)*16 for k in (-.5,.5)]
        return dict(name=name, type='cube', box_uv=False, uv_offset=[0,0],
                    origin=list(Vector(p)*16), uuid=str(uuid.uuid5(uuid.NAMESPACE_URL,str((index,p,c)))),
                    faces={f:dict(uv=[IDX(c)+.2,.2,IDX(c)+.8,.8],texture=0)
                           for f in ('up','down','north','south','east','west')},
                    **{'from':list(lo),'to':list(hi)})
    if index==6:
        yield cube('Corps',(0,.318,0),(1,.487,.626),'petrol')
        yield cube('Joint',(0,.544,0),(1.01,.058,.641),'night')
        yield cube('Capot',(0,.627,0),(1.046,.135,.673),'amber')
        yield cube('Socle',(0,.053,0),(1.049,.106,.651),'blue')
        for s in (-1,1):
            yield cube('Charnière',(s*.378,.363,0),(.082,.717,.7),'night')
            yield cube('Cerclage',(s*.378,.4,0),(.055,.661,.711),'metal')
            yield cube('Bande',(0,.377,s*.317),(.658,.054,.014),'gold')
            yield cube('Serrure',(0,.478,s*.341),(.204,.238,.063),'night')
            yield cube('Témoin',(0,.471,s*.375),(.107,.094,.029),'cyan')
            yield cube('Poignée',(s*.514,.354,0),(.058,.134,.21),'sand')
            for d in (-1,1):
                yield cube('Coin',(s*.486,.127,d*.303),(.102,.176,.09),'metal')
                yield cube('Coin',(s*.486,.612,d*.303),(.102,.198,.09),'white')
    elif index==3:
        yield cube('Sac',(0,.16,0),(.438,.298,.218),'red')
        yield cube('Couvercle',(0,.294,0),(.449,.066,.226),'white')
        yield cube('Poignée',(0,.362,0),(.141,.026,.047),'night')
        for s in (-1,1):
            yield cube('Pontet',(s*.066,.329,0),(.027,.071,.046),'night')
            yield cube('Symbole',(0,.161,s*.112),(.177,.055,.016),'white')
            yield cube('Symbole',(0,.161,s*.112),(.055,.177,.017),'white')
            yield cube('Sangle',(s*.159,.165,0),(.034,.326,.237),'blue')
    elif index==7:
        yield cube('Étui',(0,.077,0),(.355,.151,.208),'blue')
        yield cube('Bande',(0,.131,0),(.366,.04,.22),'amber')
        for i in range(-2,3):
            yield cube('Charge',(i*.059,.181,0),(.04,.099,.046),'gold')
            yield cube('Ogive',(i*.059,.246,0),(.03,.033,.034),'rust')
    elif index==8:
        for i in range(3):
            yield cube('Planche',((i%2)*.049,.04+i*.089,0),(.613,.08,.216),'sand' if i!=1 else 'leather')
        for s in (-1,1):
            yield cube('Lien',(s*.185,.132,0),(.038,.269,.231),'blue')

def bbmodel(index, pivot):
    path=ART/f'Prop{index}.bbmodel'
    if not path.exists() or 'bb' in sys.argv:
        def chunk(name,data):
            return struct.pack('>I',len(data))+name+data+struct.pack('>I',zlib.crc32(name+data))
        w=len(COLORS)
        png = bytes.fromhex('89504e470d0a1a0a') + chunk(b'IHDR',struct.pack('>IIBBBBB',w,1,8,2,0,0,0))
        png += chunk(b'IDAT',zlib.compress(bytes(1)+b''.join(COLORS.values()))) + chunk(b'IEND',b'')
        cubes=list(blocks(index))
        doc=dict(meta=dict(format_version='4.10',model_format='free',box_uv=False),
                 name='Sillage '+str(index),resolution=dict(width=w,height=1),
                 elements=cubes,outliner=[c['uuid'] for c in cubes],
                 textures=[dict(name='Sillage.png',id='0',mode='bitmap',internal=True,
                                source='data:image/png;base64,'+base64.b64encode(png).decode())])
        path.write_text(json.dumps(doc,indent=2),encoding='utf8')
    begin('Prop'+str(index),pivot)
    doc=json.loads(path.read_text(encoding='utf8'))
    for el in doc['elements']:
        if el.get('type')!='cube' or not el.get('export',True):
            continue
        a,b=[Vector(el[k])/16 for k in ('from','to')]
        color=list(COLORS)[int(min(el['faces']['up']['uv'][0::2]))]
        box((a+b)*.5,b-a,color,.011)
    part.commit()


def pack():
    # Géométrie locale, normale et indice du nuancier par sommet.
    # Bascule de Y et Z = réflexion, donc ordre des triangles inversé.
    dest=OUT/'Atelier.bytes'
    total=0
    with io.BytesIO() as stream:
        put=stream.write
        put(bytes([len(COLORS)]))
        put(b''.join(COLORS.values()))
        put(bytes([len(parts)]))
        for name,obj in parts.items():
            data=obj.data
            data.calc_loop_triangles()
            lut={}
            ids=[]
            for tri in data.loop_triangles:
                n=B(tri.normal)
                assert .99<n.length<1.01, (name,n)
                for v in reversed(tri.vertices):
                    co=B(data.vertices[v].co)
                    row=struct.pack('<ffffffB',*co,*n,tri.material_index)
                    if row not in lut:
                        lut[row]=len(lut)
                    ids.append(lut[row])
            assert len(lut)<65535
            put(bytes([len(name)])+name.encode('ascii'))
            put(struct.pack('<II',len(lut),len(ids)))
            put(b''.join(lut.keys()))
            put(struct.pack('<'+'H'*len(ids),*ids))
            total+=len(ids)//3
        blob=stream.getvalue()
    if not dest.exists() or dest.read_bytes()!=blob:
        dest.write_bytes(blob)
    print('Packed',len(parts),'parts /',total,'triangles in',dest.stat().st_size,'bytes')

def rig():
    # Les objets restent modifiables individuellement, avec leurs origines
    # aux pivots anatomiques et deux chaînes articulées de chaque côté.
    chains=[['Hips','Body','Head'],['Body','Ribbon'],['Body','Sail']]
    for suffix in ('','L'):
        chains.append(['Hips','Thigh'+suffix,'Shin'+suffix,'Boot'+suffix])
        chains.append(['Body','Upper'+suffix,'Lower'+suffix,'Hand'+suffix])
    for chain in chains:
        for parent,child in zip(chain,chain[1:]):
            obj=parts[child]
            mat=obj.matrix_world.copy()
            obj.parent=parts[parent]
            obj.matrix_world=mat
            bpy.context.view_layer.update()
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active
                space.shading.color_type='MATERIAL'
                space.region_3d.view_distance=4.5
                space.region_3d.view_location=(0,0,1.08)
                space.overlay.show_relationship_lines=False

def pose_arms(glide):
    # Épreuve d'assemblage hors Unity. Positions de la crosse et des poignées
    # reprises de PilotVisual.Pose à la pose de référence sans respiration.
    from mathutils import Matrix
    def pose(name,p,q):
        parts[name].matrix_world = Matrix.Translation(B(p)) @ q.to_matrix().to_4x4()
        bpy.context.view_layer.update()
    def xyz(x=0,y=0,z=0):
        def q(axis,a):
            return Matrix.Rotation(math.radians(-a),3,axis).to_quaternion()
        return q('Z',y) @ q('X',x) @ q('Y',z)
    chest=Vector((0,.935,0))
    body=xyz(4,0 if glide else 18)
    pose('Body',chest,body)
    pose('Head',chest+B(body @ B((0,.544,0))),xyz(0,0 if glide else -5,0 if glide else -4))
    pose('Ribbon',chest+B(body @ B((-.097,.523,-.115))),xyz(-22))
    sail=Vector((0,2.238,-.026))
    pose('Sail',sail,xyz(0,0,3))
    mount=chest+B(body @ B((.181,.477,.112)))+Vector((0,0,.244))
    pose('Prop0',mount,xyz())
    parts['Prop0'].hide_render=glide
    parts['Sail'].hide_render=not glide
    for side,suffix in [(1,''),(-1,'L')]:
        root=chest+B(body @ B((side*.225,.415,0)))
        if glide:
            grip=sail+B(xyz(0,0,3) @ B((.46*side,-.39,.16)))
        else:
            grip=mount+Vector((.008,-.069,-.016) if side==1 else (-.039,-.086,.223))
        target=root.lerp(grip,.94)
        pole=Vector((.63*side,-1,-.73))
        axis=(target-root).normalized()
        d=min(.592,(target-root).length)
        end=root+d*axis
        along=(.306**2-.287**2+d*d)/(2*d)
        h=math.sqrt(max(0,.306**2-along**2))
        joint=root+along*axis+h*(pole-axis*pole.dot(axis)).normalized()
        down=B((0,-1,0))
        pose('Upper'+suffix,root,down.rotation_difference(B(joint-root)))
        pose('Lower'+suffix,joint,down.rotation_difference(B(end-joint)))
        hand=xyz(155 if glide else -73,12*side)
        pose('Hand'+suffix,end,hand)
        center=end+B(hand @ B((0,-.038,.017)))
        print('Grip',glide,suffix,round((grip-center).length,4),'m')

def preview():
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.render.resolution_x=1200
    scene.render.resolution_y=900
    scene.world=bpy.data.worlds.new('Studio')
    scene.world.color=(.5,.57,.67)
    scene.view_settings.view_transform='Standard'
    data=bpy.data.cameras.new('Studio')
    camera=bpy.data.objects.new('Studio',data)
    scene.collection.objects.link(camera)
    scene.camera=camera
    data.type='ORTHO'
    data.ortho_scale=2.52
    def point(obj,loc,target):
        obj.location=B(loc)
        obj.rotation_euler=(B(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    for pos,power in [((-3,5,4),490),((2,4,-4),600)]:
        data=bpy.data.lights.new('Softbox','AREA')
        data.energy=power
        data.shape='DISK'
        data.size=3
        light=bpy.data.objects.new('Softbox',data)
        scene.collection.objects.link(light)
        point(light,pos,(0,.9,0))
    def render(name,pos,target,width):
        point(camera,pos,target)
        camera.data.ortho_scale=width
        scene.render.filepath=str(ART/(name+'.png'))
        bpy.ops.render.render(write_still=True)
    parts['Sail'].hide_render=True
    render('Atelier',(2.85,2.4,6),(.1,.9,.03),4.12)
    for name,obj in parts.items():
        if name.startswith('Prop'):
            obj.hide_render=True
    pose_arms(False)
    render('Prise',(3.4,2.3,4),(.05,1.265,.23),1.75)
    pose_arms(True)
    render('Voile',(-2,4,-7),(0,1.35,0),5.5)

pilot()
wing()
weapons()
for item,pos in [(3,(.915,0,0)),(6,(-1.26,0,0)),(7,(1.83,0,0)),(8,(-1.3,0,.62))]:
    bbmodel(item,pos)
bpy.context.view_layer.update()
pack()
rig()
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Pilote.blend'),compress=True)
if 'fbx' in sys.argv:
    bpy.ops.export_scene.fbx(filepath=str(ART/'Pilote.fbx'),object_types={'MESH'},
                             axis_forward='-Z',axis_up='Y',bake_anim=False)
if 'preview' in sys.argv:
    preview()
