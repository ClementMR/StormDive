"""SILLAGE. Atelier des variantes, depuis le projet Unity.
blender -b --factory-startup --python-exit-code 1 --python Tools/Looks.py
Mêmes repères, articulations et format de maillage que Tools/Pilot.py.
"""
import io, struct, math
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


def pack():
    # Géométrie locale, normale et indice du nuancier par sommet.
    # Bascule de Y et Z = réflexion, donc ordre des triangles inversé.
    dest=OUT/('Tenue'+str(variant)+'.bytes')
    total=0
    with io.BytesIO() as stream:
        put=stream.write
        put(bytes([len(COLORS)]))
        put(b''.join(bytes.fromhex(c) for c in pigments))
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



# Ordre indexé identique à la tenue de base. La première, la deuxième
# et la troisième rangée règlent respectivement la coque, le tissu et le verre.
palettes = [
    """092537 124551 071421 205765 C29B67 EDB66C FEDB9A 754138
       20C8B2 137D77 9FFCE6 FF6556 145169 2393AC 81FDE1 EBFFF7
       60E4BA 236DA3 C6DE64 32647A FBD599 62617A 8C5064 57EDC5""",
    """180F22 302535 140F1B 3F3745 D99270 382735 F2C090 522132
       F34D57 9F203A FFA050 FF7F22 572034 B22832 FF9F40 FFF0A8
       F37059 531931 FFED73 71505A FFD099 8D4A67 8C5064 FFB521""",
    """25274A 534977 130F2C 989CD6 B1C6EC E2F4FF B29FE8 554981
       AD85FF 674CCA F6DAFF FF5FA8 403E7B 6055D2 66F3FD FBFFFF
       9FFBE7 6091CB F8BCED 685DB8 FFFBFF 62617A D477C4 F277D9"""
]


def tube(points, size, tint):
    for a,b in zip(points,points[1:]):
        rod(a,b,size,tint)


def feather(start,tip,half,tint,axis=(0,0,1)):
    # Nervure centrale et extrémité effilée en relief.
    a,b=Vector(start),Vector(tip)
    u=Vector(axis).cross(b-a).normalized()
    v=(b-a).normalized().cross(u)
    rings=[]
    for t,r in [(0,.33),(.37,1),(.72,.65),(1,.025)]:
        rings += [a.lerp(b,t)+(u*x+v*y)*half*r
                  for x,y in [(-1,0),(0,.35),(1,0),(0,-.17)]]
    loft(rings,4,tint)


def mask():
    begin('Mask',(0,1.49,0))
    if variant==1:
        # Hublot circulaire à rivets et soupape supérieure.
        profile([(-.021,.115,.118),(.061,.192,.189),(.183,.211,.202),
                 (.27,.179,.17),(.323,.117,.127),(.349,.066,.062)],'white',20)
        profile([(.005,.134,.132),(.046,.179,.168)],'night',20)
        for z,r,c in [(.191,.168,'leather'),(.21,.156,'sand'),(.216,.135,'night'),
                      (.222,.123,'petrol'),(.228,.107,'visor')]:
            rod((0,.155,z-.055),(0,.155,z),r,c,24)
        for i in range(10):
            a=2*pi*i/10
            x,y=.145*cos(a),.155+.145*sin(a)
            rod((x,y,.208),(x,y,.217),.008,'blue')
        for s in (-1,1):
            box((.061*s,.154,.231),(.012,.173,.016),'white',.003)
            rod((s*.161,.142,-.013),(s*.214,.142,-.013),.086,'blue',14)
            rod((s*.215,.142,-.013),(s*.225,.142,-.013),.067,'metal',12)
            rod((s*.218,.142,-.013),(s*.232,.142,-.013),.041,'cyan')
        box((0,.161,.232),(.245,.014,.014),'white',.002)
        rod((0,.329,0),(0,.37,0),.067,'night')
        rod((0,.366,0),(0,.377,0),.047,'amber')
        for j in range(3):
            box((0,.106+j*.033,-.2),(.129,.017,.025),'blue')
    elif variant==2:
        # Crête double recourbée vers l'arrière, masque thermique.
        for s in (-1,1):
            for i,(y,z) in enumerate([(.411,.085),(.469,-.076),(.428,-.22),(.324,-.307)]):
                feather((.034*s,.23,.118-i*.063),(.067*s,y,z),.065,
                        ['gold','amber','red','rust'][i],(1,0,0))
            feather((s*.09,.207,.12),(s*.225,.276,-.209),.063,'amber',(1,0,0))
            box((.095*s,.201,.166),(.18,.044,.057),'amber',.012,16*s,(0,0,1))
            tube([(.164*s,.101,.038),(.119*s,.048,.155),(.053*s,.034,.18)],.021,'metal')
            box((.045*s,.056,.174),(.052,.085,.043),'night',.01)
            for i in range(3):
                box((.044*s,.031+.021*i,.196),(.034,.009,.009),'gold',.002)
        box((0,.071,.18),(.035,.081,.043),'rust')
    else:
        # Aigrettes en cristal, diadème et goutte suspendue.
        for s in (-1,1):
            for j in range(3):
                feather((.146*s,.121,-.03),((.20+.054*j)*s,.445-.074*j,-.12-.071*j),
                        .067,['white','amber','cyan'][j])
            feather((0,.193,.195),(.17*s,.241,.124),.033,'shell')
            feather((s*.097,.074,.164),(s*.19,.112,.028),.03,'sand')
            rod((s*.145,.111,-.016),(s*.189,.111,-.016),.056,'shell')
            rod((s*.183,.111,-.016),(s*.199,.111,-.016),.037,'cyan',6)
        profile([(.165,.008,.01),(.22,.038,.024),(.291,.003,.003)],
                'cyan',6,(0,0,.187))
        for s in (-1,1):
            feather((0,.194,-.186),(.128*s,.248,-.126),.024,'cyan')
    part.commit()


def vest():
    begin('Coat',(0,.94,0))
    if variant==1:
        box((0,.281,-.287),(.322,.40,.119),'night',.029)
        for s in (-1,1):
            x=s*.133
            profile([(.065,.042,.042),(.102,.089,.092),(.392,.089,.092),
                     (.442,.069,.069),(.455,.034,.034)],'amber',12,(x,0,-.325))
            for y in (.113,.353,.406):
                rod((x,y,-.325),(x,y+.033,-.325),.097,'sand',12)
            rod((x,.429,-.325),(x,.484,-.325),.029,'white')
            tube([(x,.474,-.325),(s*.174,.51,-.188),(s*.173,.506,.102),
                  (s*.19,.404,.173),(s*.151,.275,.205),(s*.076,.232,.208)],.024,'night')
            for i in range(3):
                box((s*.133,.19+i*.045,-.416),(.076,.015,.008),'cyan')
        rod((0,.238,.14),(0,.238,.228),.097,'white',12)
        rod((0,.238,.221),(0,.238,.239),.076,'night',12)
        rod((0,.238,.236),(0,.238,.248),.048,'cyan',12)
    elif variant==2:
        profile([(.222,.177,.153),(.31,.22,.187),(.388,.241,.18),(.421,.227,.157)],
                'blue',10)
        for s in (-1,1):
            feather((0,.29,.184),(s*.228,.447,.113),.047,'amber')
            feather((0,.26,.184),(s*.178,.361,.153),.016,'gold')
            for j in range(3):
                feather((s*.064,.281-j*.055,-.321),(s*(.237+j*.056),.505-j*.067,-.38),
                        .047,['rust','amber','red'][j])
            rod((s*.13,.097,-.331),(s*.13,.416,-.331),.062,'night',10)
            rod((s*.13,.078,-.331),(s*.13,.138,-.331),.065,'gold',10)
        box((0,.314,-.34),(.115,.122,.039),'amber',.014,45,(0,0,1))
        box((0,.314,-.364),(.077,.081,.024),'gold',.009,45,(0,0,1))
    else:
        profile([(.42,.159,.178),(.467,.239,.196),(.522,.195,.162),
                 (.588,.152,.156)],'shell',14)
        profile([(.433,.192,.183),(.467,.245,.199)],'amber',14)
        for s in (-1,1):
            for j in range(3):
                x=(.067+j*.054)*s
                feather((x,.511,-.155),(s*(.16+.092*j),-.17+.115*j,-.424),.095,
                        ['sand','amber','white'][j])
            feather((0,.209,.201),(s*.183,.408,.138),.033,'white')
        profile([(.142,.006,.003),(.235,.062,.03),(.33,.006,.006)],'cyan',6,(0,0,.179))
        profile([(.086,.004,.004),(.292,.108,.061),(.466,.005,.005)],'cyan',6,(0,0,-.35))
    part.commit()


def armour():
    begin('Pauldron',(.233,1.355,0))
    if variant==1:
        profile([(-.109,.117,.126),(-.052,.133,.141),(.04,.12,.128),(.094,.059,.067)],
                'white',12)
        profile([(-.102,.122,.131),(-.073,.132,.138)],'night',12)
    elif variant==2:
        for i in range(3):
            profile([(-.13+.055*i,.14,.142),(-.087+.055*i,.127,.134),
                     (-.04+.055*i,.079,.084)],['rust','amber','white'][i],8)
    else:
        profile([(-.096,.125,.129),(.056,.116,.118),(.102,.037,.047)],'amber',8)
        profile([(-.066,.13,.133),(-.018,.127,.134)],'shell',8)
    part.commit()
    begin('Cuff',(.101,.50,0))
    if variant==1:
        profile([(-.365,.086,.093),(-.266,.092,.096),(-.179,.085,.088)],'white',10)
        for y in (-.318,-.265):
            profile([(y,.094,.1),(y+.029,.099,.098)],'blue',10)
    else:
        box((0,-.151,.081),(.127,.219,.044),'white',.02)
        feather((0,-.264,.107),(0,-.05,.121),.047,'amber')
        box((0,-.015,.116),(.088,.09,.019),'gold' if variant==2 else 'cyan',.008,45,(0,0,1))
    part.commit()


def surface(sign, ribs, colors, wire, ribbed=True):
    # Chaque nervure est décrite par l'envergure, la hauteur, le bord
    # d'attaque et le bord de fuite. Dessus bombé, intrados légèrement creux.
    sections=[]
    for x,y,z,back in ribs:
        chord=z-back
        section=[(sign*x,y+h*min(1,chord),z-chord*t) for t,h in
                 [(0,0),(.28,.11),(.72,.058),(1,.006),(1,-.018),(.7,.018),(.23,.05),(0,-.027)]]
        sections.append(section)
    for i,c in enumerate(colors):
        a,b=sections[i],sections[i+1]
        loft(a+b,8,c)
        rod(a[0],b[0],.025,wire,7)
        rod(a[3],b[3],.019,'blue',6)
        if ribbed and i%2==1:
            for j in range(3):
                rod(a[j],a[j+1],.012,'gold',5)


def glider():
    begin('Wing',(0,2.238,-.026))
    for s in (-1,1):
        # Ces trois coordonnées sont communes à toutes les prises en vol.
        grip=(s*.46,-.39,.16)
        rod((s*.46,-.453,.16),(s*.46,-.317,.16),.034,'night')
        rod(grip,(s*.117,-.27,-.294),.024,'metal')
        rod((s*.117,-.27,-.294),(s*.12,-.895,-.183),.022,'metal')
        rod((s*.117,-.27,-.294),(s*.067,.057,.52),.029,'night')
        anchor=(s*.77,.078,.47)
        rod(grip,anchor,.029,'blue')
        rod((s*.12,-.27,-.294),(s*.71,.045,-.38),.017,'metal')
        if variant==1:
            surface(s, [(0,.12,.87,-.93),(.18,.09,.83,-.78),(.53,.07,.63,-.58),
                       (.81,.026,.55,-.49),(.88,-.012,.548,-.47),(1.2,-.141,.51,-.563),
                       (1.45,-.19,.416,-.60),(1.59,-.183,.342,-.64),(1.81,-.116,.239,-.75),
                       (1.93,-.079,.163,-.81),(2.18,.023,-.01,-.936),(2.38,.19,-.37,-1.03),
                       (2.54,.423,-1.05,-1.113)],
                    ['night','petrol','amber','gold','amber','mint','white','petrol','cyan',
                     'amber','blue','gold'],'sand')
            tube([(s*.11,.104,-.79),(s*.22,.119,-1.31),(s*.36,.206,-1.68),
                  (s*.69,.252,-1.98)],.021,'cyan')
            rod(grip,(s*1.94,-.081,.162),.012,'night',6)
            for x in (.47,.64):
                rod((s*x,.027,.52),(s*x,.078,.76),.082,'blue',10,.052)
                rod((s*x,.078,.76),(s*x,.084,.782),.048,'cyan',10)
        elif variant==2:
            surface(s, [(0,.047,1.04,-.34),(.24,.084,.91,-.399),(.74,.026,.62,-.52),
                       (.98,.0,.49,-.58),(1.18,.0,.29,-.62),(1.41,.03,.13,-.7),
                       (1.56,.044,-.029,-.759),(2.26,.158,-.586,-.933),
                       (2.34,.174,-.643,-.99),(2.446,.199,-.746,-1.018)],
                    ['night','amber','gold','blue','amber','gold','rust','amber','night'],'metal',False)
            for z0,z1,r,r2,c in [(.69,.46,.046,.16,'gold'),(.46,.29,.16,.196,'white'),
                     (.29,-.64,.196,.235,'rust'),(-.64,-.81,.234,.192,'night'),
                     (-.81,-.88,.192,.197,'metal'),(-.88,-.924,.197,.16,'night'),
                     (-.924,-.938,.138,.136,'gold'),(-.938,-.947,.087,.085,'ice')]:
                rod((s*.988,.032,z0),(s*.988,.032,z1),r,c,14,r2)
            for j in range(10):
                a=j*pi/5
                rod((s*.988+.198*cos(a),.032+.198*sin(a),.21),
                    (s*.988+.235*cos(a),.032+.235*sin(a),-.618),.019,'blue',5)
            feather((s*.988,.178,.1),(s*1.30,.654,-.85),.222,'amber',(1,0,0))
            feather((s*1.07,.21,.076),(s*1.32,.594,-.857),.081,'gold',(1,0,0))
            rod(grip,(s*.988,-.082,.27),.019,'metal')
            rod(grip,(s*1.499,.016,-.181),.01,'gold')
        else:
            surface(s,[(0,.035,.67,-.23),(.41,.013,.591,-.09),(.76,.044,.582,-.08),
                       (1.17,.179,.657,-.116),(1.47,.226,.734,-.114),(1.67,.281,.824,-.051),
                       (2.12,.335,.952,.093),(2.433,.404,.946,.32),(2.65,.498,.832,.748)],
                    ['white','sand','amber','lime','amber','sand',
                     'white','cyan'],'white')
            surface(s,[(0,.062,-.24,-.47),(.39,.052,-.188,-.56),(.708,.055,-.171,-.566),
                       (1.12,-.03,-.249,-.694),(1.359,-.064,-.323,-.811),(1.69,-.047,-.532,-.982),
                       (1.954,.05,-.764,-1.04),(2.09,.148,-1.026,-1.067)],
                    ['white','blue','cyan','sand','amber','orange','cyan'],'cyan')
            rod(grip,(s*1.49,.222,.73),.013,'white')
            rod(grip,(s*1.684,-.049,-.543),.012,'night')
            feather((s*.066,.097,.601),(s*.409,.39,.994),.093,'cyan',(0,1,0))
            feather((s*.061,.09,-.395),(s*.313,.236,-1.081),.097,'amber',(0,1,0))
    rod((0,.091,.78),(0,.061,-.491),.101,'blue',10,.161)
    rod((0,.061,-.483),(0,.061,-.623),.164,'metal',10,.128)
    rod((0,.061,-.614),(0,.061,-.661),.114,'cyan',10,.091)
    part.commit()


for variant in (1,2,3):
    pigments=palettes[variant-1].split()
    assert len(pigments)==len(materials)
    for color,mat in zip(pigments,materials):
        mat.diffuse_color=[pow(i/255,2.2) for i in bytes.fromhex(color)]+[1]
    mask()
    vest()
    armour()
    glider()
    bpy.context.view_layer.update()
    pack()
    for name,obj in parts.items():
        obj.name=f'{name}_{variant}'
        obj.location.x+=(variant-2)*5.75
    parts.clear()
    materials=[m.copy() for m in materials]
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Variantes.blend'),compress=True)


