"""Station break room. Coordinates below are metres in the seated Unity space."""
import bpy, bmesh, math
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi,tau
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path(__file__).resolve().parents[1]/'LastDeliveryBoris/Assets/Resources/Art/TeaRoom.fbx'
mat={}
def paint(name,rgb,metal=0,rough=.65):
    m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;mat[name]=m
for name,rgb in {'Pine':(.43,.28,.16),'Endgrain':(.25,.155,.095),'Birch':(.66,.49,.30),
    'Sage':(.16,.29,.26),'Trim':(.08,.15,.15),'Plaster':(.63,.59,.48),'Cream':(.86,.78,.56),
    'Jacket':(.22,.25,.19),'Rubber':(.052,.057,.051),'Label':(.80,.65,.40),'Red lid':(.41,.085,.045),
    'Door paint':(.20,.32,.34),'Door panel':(.22,.345,.36),'Door casing':(.56,.51,.39)}.items():paint(name,rgb)
for name,rgb,m,r in [('Enamel',(.74,.82,.77),.2,.23),('Rim',(.048,.16,.23),.36,.25),('Tea',(.31,.095,.023),.12,.14),
    ('Cranberry',(.38,.025,.048),.12,.23),('Preserve',(.18,.013,.024),.08,.22),('Jar neck',(.52,.61,.51),.31,.18),
    ('Steel',(.43,.47,.44),.68,.23),('Brass',(.50,.32,.13),.50,.27),('Shade',(.12,.25,.22),.34,.3)]:paint(name,rgb,m,r)
def xyz(p):return (-p[0],-p[2],p[1])
def assign(o,n,m):o.name=n;o.data.materials.append(mat[m]);return o
def box(n,p,s,m,b=.008):
    bpy.ops.mesh.primitive_cube_add(size=1,location=xyz(p));o=assign(bpy.context.object,n,m);o.dimensions=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if b:
        mod=o.modifiers.new('Corner radius','BEVEL');mod.width=min(b,min(s)*.22);mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return o
def skin(n,v,f,m,smooth=False):
    mesh=bpy.data.meshes.new(n);mesh.from_pydata([xyz(p) for p in v],[],f);mesh.update()
    o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o);assign(o,n,m)
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(mesh);bm.free()
    for face in mesh.polygons:face.use_smooth=smooth
    return o
def turned(n,x,y,z,profile,m,N=56,cap=True):
    v=[];f=[]
    for h,r in profile:
        for j in range(N):v.append((x+r*cos(tau*j/N),y+h,z+r*sin(tau*j/N)))
    for i in range(len(profile)-1):
        for j in range(N):
            a=i*N+j;b=i*N+(j+1)%N;f.append((a,b,b+N,a+N))
    if cap:f+=[tuple(reversed(range(N))),tuple((len(profile)-1)*N+j for j in range(N))]
    return skin(n,v,f,m,True)
def tube(n,pts,r,m,N=12):
    pts=[Vector(p) for p in pts];v=[];f=[]
    for i,p in enumerate(pts):
        along=(pts[min(len(pts)-1,i+1)]-pts[max(i-1,0)]).normalized()
        one=along.cross(Vector((0,0,1)) if abs(along.z)<.92 else Vector((1,0,0))).normalized();two=along.cross(one)
        for j in range(N):v.append(p+r*(one*cos(tau*j/N)+two*sin(tau*j/N)))
        if i:
            for j in range(N):
                a=(i-1)*N+j;b=(i-1)*N+(j+1)%N;f.append((a,b,b+N,a+N))
    f+=[tuple(reversed(range(N))),tuple((len(pts)-1)*N+j for j in range(N))]
    return skin(n,v,f,m,True)
def ball(n,p,s,m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=1,location=xyz(p));o=assign(bpy.context.object,n,m);o.scale=(s[0],s[2],s[1])
    for face in o.data.polygons:face.use_smooth=True
    return o
# Enclosed boarded room with an open, double-rebated window onto the instrument plot.
box('Floor',(0,-.078,-.13),(4.5,.15,3.8),'Endgrain')
for k in range(21):box('Waxed floorboard',(-2.10+k*.21,-.013,-.13),(.206,.034,3.75),'Pine')
box('Ceiling',(0,2.52,-.13),(4.5,.12,3.82),'Plaster')
for x in [-2.18,2.18]:box('Sidewall',(x,1.24,-.13),(.14,2.51,3.8),'Plaster')
door_x=-.97
opening_half=.492
opening_top=2.105
casing_inner=.462
casing_width=.080
casing_outer=casing_inner+casing_width
casing_back=-1.891
casing_face=-1.856
casing_bottom=.004
casing_head=2.058
def rear_wall_sides(name,half_width,opening,y,height,z,depth,finish):
    for left,right in [(-half_width,door_x-opening),(door_x+opening,half_width)]:
        box(name,((left+right)/2,y,z),(right-left,height,depth),finish,.002)
outline=[(-2.25,-.02),(door_x-opening_half,-.02),(door_x-opening_half,opening_top),
         (door_x+opening_half,opening_top),(door_x+opening_half,-.02),(2.25,-.02),(2.25,2.50),(-2.25,2.50)]
verts=[(x,y,z) for z in (-2.03,-1.89) for x,y in outline]
faces=[tuple(reversed(range(8))),tuple(range(8,16))]
faces.extend((i,(i+1)%8,(i+1)%8+8,i+8) for i in range(8))
skin('Plastered wall with door opening',verts,faces,'Plaster')
for name,x,y,w,h in [('Apron',0,.46,4.41,.92),('Lintel',0,2.34,4.41,.43),('Left pier',-2.045,1.52,.32,1.33),('Right pier',1.28,1.52,1.85,1.33)]:
    box(name,(x,y,1.66),(w,h,.16),'Plaster')
for x in [-2.09,2.09]:
    box('Painted wainscot',(x,.44,-.13),(.065,.87,3.65),'Sage')
    box('Cap rail',(x,.895,(-1.862+1.485)/2),(.097,.05,1.485+1.862),'Trim')
box('Painted wainscot',(0,.44,1.55),(4.18,.87,.065),'Sage')
rear_wall_sides('Rear wainscot',2.09,casing_outer,.44,.87,-1.882,.018,'Sage')
for y,h in [(.09,.15),(.895,.05)]:
    box('Rail',(0,y,1.525),(4.22,h,.08),'Trim')
    rear_wall_sides('Rear rail',2.11,casing_outer,y,h,-1.875,.026,'Trim')
for k in range(15):box('Panel bead',(-1.98+k*.28,.47,1.512),(.025,.69,.018),'Sage',.004)
for y in [.92,2.135]:box('Window casing',(-.76,y,1.558),(2.38,.092,.13),'Birch')
for x in [-1.895,.38]:box('Window casing',(x,1.52,1.558),(.094,1.20,.13),'Birch')
for x in [-1.825,-.86,.305]:box('Sash',(x,1.52,1.65),(.045,1.18,.078),'Cream')
for y in [.981,2.075]:box('Sash',(-.76,y,1.65),(2.16,.045,.078),'Cream')
box('Window sill',(-.76,.901,1.475),(2.48,.065,.36),'Birch',.018)
box('Window latch',(-.86,1.32,1.593),(.023,.092,.04),'Brass')
# Closed vestibule door. The chair is clear of the leaf's swing on the hinge side.
casing_z=(casing_back+casing_face)/2
casing_depth=casing_face-casing_back
for side in [-1,1]:
    box('Door jamb',(door_x+side*.469,1.032,-1.963),(.046,2.064,.162),'Door casing',.002)
    box('Jamb stop',(door_x+side*.441,1.028,-1.997),(.025,2.056,.022),'Trim',.002)
    box('Full height door casing',(door_x+side*(casing_inner+casing_width/2),(casing_bottom+casing_head)/2,casing_z),
        (casing_width,casing_head-casing_bottom,casing_depth),'Door casing',.0015)
box('Jamb head',(door_x,2.0845,-1.963),(.984,.041,.162),'Door casing',.002)
box('Head stop',(door_x,2.059,-1.997),(.894,.027,.022),'Trim',.002)
box('Door architrave',(door_x,casing_head+casing_width/2,casing_z),
    (2*casing_outer,casing_width,casing_depth),'Door casing',.0015)
box('Oak saddle',(door_x,.016,-1.93),(.899,.026,.186),'Birch',.006)
box('Threshold seal',(door_x,.029,-1.985),(.879,.012,.021),'Rubber',.002)
# Continuous core behind joined stiles and rails. Raised panel profiles are cut into the same paint.
box('Door core',(door_x,1.045,-1.965),(.879,2.026,.041),'Door paint',.002)
for side in [-1,1]:
    box('Door stile',(door_x+side*.378,1.045,-1.933),(.123,2.026,.027),'Door paint',.002)
for low,high in [(.032,.225),(.827,1.012),(1.926,2.058)]:
    box('Door cross rail',(door_x,(low+high)/2,-1.933),(.633,high-low,.027),'Door paint',.002)
box('Upper muntin',(door_x,1.469,-1.933),(.057,.914,.027),'Door paint',.002)
def raised_panel(center_x,bottom,top,width):
    verts=[];faces=[]
    for inset,z in [(0,-1.950),(0,-1.923),(.014,-1.937),(.024,-1.937),(.043,-1.925)]:
        for dx,y in [(-width/2+inset,bottom+inset),(width/2-inset,bottom+inset),
                     (width/2-inset,top-inset),(-width/2+inset,top-inset)]:
            verts.append((center_x+dx,y,z))
    for ring in range(4):
        for i in range(4):
            a=ring*4+i;b=ring*4+(i+1)%4;faces.append((a,b,b+4,a+4))
    faces.extend([(3,2,1,0),(16,17,18,19)])
    panel=skin('Moulded door panel',verts,faces,'Door paint')
    panel.data.materials.append(mat['Door panel']);panel.data.polygons[-1].material_index=1
raised_panel(door_x,.225,.827,.633)
for side in [-1,1]:raised_panel(door_x+side*.1725,1.012,1.926,.288)
# The latch spindle passes through the rose. Bent lever gives the hand space behind the grip.
latch=door_x+.363
box('Lock backplate',(latch,1.007,-1.915),(.044,.145,.010),'Brass',.004)
for height in [.947,1.067]:
    tube('Escutcheon screw',[(latch,height,-1.911),(latch,height,-1.908)],.003,'Steel',10)
tube('Latch boss',[(latch,1.032,-1.912),(latch,1.032,-1.894)],.017,'Brass',24)
tube('Return lever',[(latch,1.032,-1.896),(latch,1.032,-1.864),(latch-.008,1.032,-1.854),
                     (latch-.027,1.034,-1.851),(latch-.103,1.037,-1.851),(latch-.116,1.037,-1.860)],.009,'Brass',16)
tube('Key escutcheon',[(latch,.977,-1.911),(latch,.977,-1.908)],.008,'Rubber',16)
hinge=door_x-.443
for height in [.24,1.12,1.85]:
    box('Hinge leaf',(hinge+.019,height,-1.918),(.035,.076,.005),'Brass',.002)
    for i in [-1,0,1]:
        turned('Hinge knuckle',hinge,height+i*.025-.0115,-1.912,[(0,.006),(.023,.006)],'Brass',16)
    for dy in [-.023,.023]:
        tube('Hinge screw',[(hinge+.024,height+dy,-1.916),(hinge+.024,height+dy,-1.913)],.003,'Steel',10)
# Interior plaster starts at z=1.58. Leave a hand's breadth of wall beside the jamb.
box('Shift record backing',(1.18,1.59,1.56),(1.17,.59,.041),'Trim',.012)
for x in [.625,1.735]:
    for y in [1.328,1.852]:
        tube('Board screw',[(x,y,1.540),(x,y,1.536)],.008,'Brass',16)
# Table with apron, pegged legs and a cream linen runner.
for x in [-.73,.73]:
    for z in [.085,.90]:box('Tapered table leg',(x,.40,z),(.078,.80,.078),'Endgrain')
    box('Side apron',(x,.72,.49),(.053,.15,.87),'Pine')
for z in [.085,.9]:box('Apron',(0,.72,z),(1.54,.15,.065),'Pine')
for i in range(5):box('Honey pine tabletop',(0,.802,-.001+i*.247),(1.70,.065,.245),'Birch' if i in (0,3) else 'Pine',.009)
box('Woven runner',(.23,.839,.410),(.36,.009,1.07),'Label',.002)
for x in [.065,.080,.375,.39]:box('Woven red selvage',(x,.844,.410),(.006,.002,1.064),'Red lid',0)
for i in range(19):
    x=.066+i*.018
    tube('Linen fringe',[(x,.840,-.123),(x,.837,-.129),(x+.002,.811-.004*(i%3),-.132)],.0024,'Label',6)
# A blue-rimmed enamel mug with visible tea, loop handle and saucer.
x,z=-.23,.235
turned('Saucer',x,.837,z,[(0,.069),(.004,.091),(.013,.108),(.019,.108),(.012,.090),(.006,.066)],'Enamel')
turned('Cup',x,.846,z,[(0,.048),(.004,.055),(.018,.058),(.108,.070),(.128,.070),(.13,.067),(.123,.063),(.028,.052)],'Enamel')
turned('Blue rolled rim',x,.846,z,[(.122,.069),(.125,.072),(.130,.072),(.133,.069),(.132,.065),(.123,.065),(.122,.069)],'Rim',cap=False)
turned('Tea meniscus',x,.846,z,[(.112,.064),(.115,.065),(.113,.058)],'Tea')
tube('Cup ear',[(x-.062-.048*sin(pi*i/20),.920+.042*cos(pi*i/20),z) for i in range(21)],.009,'Enamel',18)
# Moulded glass surrounds the actual fill; the empty shoulder shows through above the preserve.
paint('Jar glass',(.55,.74,.68),.05,.14);paint('Berry skin',(.47,.039,.052),.07,.23)
x,z=.19,.375;y=.844
turned('Jar glass wall',x,y,z,[(0,.057),(.002,.069),(.008,.077),(.020,.081),(.121,.081),
       (.136,.077),(.149,.061),(.156,.054),(.179,.054),(.181,.058),(.185,.058),
       (.188,.055),(.188,.051),(.184,.050),(.155,.050),(.144,.060),(.133,.073),
       (.121,.077),(.021,.077),(.012,.068),(.011,.058)],'Jar glass',80)
turned('Preserve',x,y,z,[(.012,.063),(.022,.0765),(.120,.0765),(.132,.073),(.143,.060),
       (.146,.057),(.143,.050),(.141,.020)],'Preserve',80)
for i in range(25):
    a=i*2.399;r=.052*math.sqrt((i+.35)/25)
    ball('Lingonberry',(x+r*cos(a),y+.144+.002*sin(i),z+r*sin(a)),(.0075,.0055,.0072),
         'Cranberry' if i%3 else 'Berry skin')
helix=[(x+.055*cos(tau*i/64),y+.158+.020*i/104,z+.055*sin(tau*i/64)) for i in range(105)]
tube('Jar thread',helix,.0021,'Jar glass',10)
# A paper label wraps only the front of the jar. The inset rules follow the same curve.
def label_band(name,lower,upper,radius,half_angle,material):
    v=[];f=[]
    for i in range(41):
        a=-half_angle+2*half_angle*i/40
        edge=min(i,40-i);corner=.004*(1-min(1,edge/1.5))
        for height in [lower+corner,upper-corner] if upper-lower>.012 else [lower,upper]:
            v.append((x+radius*sin(a),y+height,z-radius*cos(a)))
        if i:f.append((2*i-2,2*i-1,2*i+1,2*i))
    skin(name,v,f,material)
label_band('Paper label',.043,.108,.0816,1.31,'Cream')
for lo in [.049,.100]:label_band('Printed rule',lo,lo+.0015,.082,1.20,'Red lid')
# Print directly around the cylindrical paper instead of floating a flat tag in front of it.
letters=bpy.data.curves.new('Preserve label type','FONT')
letters.font=bpy.data.fonts.load(str(out.parents[1]/'Fonts/Signage.ttf'))
letters.body='БРУСНИКА';letters.resolution_u=4
print_mesh=bpy.data.objects.new('Preserve label ink',letters);bpy.context.collection.objects.link(print_mesh)
bpy.ops.object.select_all(action='DESELECT');print_mesh.select_set(True);bpy.context.view_layer.objects.active=print_mesh
bpy.ops.object.convert(target='MESH');print_mesh.data.materials.append(mat['Rubber'])
vertices=print_mesh.data.vertices
min_x,max_x=min(v.co.x for v in vertices),max(v.co.x for v in vertices)
min_y,max_y=min(v.co.y for v in vertices),max(v.co.y for v in vertices)
scale=.101/(max_x-min_x)
for v in vertices:
    arc=(v.co.x-(min_x+max_x)/2)*scale/.083
    height=(v.co.y-(min_y+max_y)/2)*scale
    v.co=xyz((x+.083*sin(arc),y+.075+height,z-.083*cos(arc)))
print_mesh.data.update()
# Inverted twist-off lid with rolled lip, enamel liner, seal and four retaining lugs.
lx,lz=.378,.223;ly=.844
turned('Lid shell',lx,ly,lz,[(0,.045),(.001,.055),(.003,.060),(.011,.061),(.015,.061),
       (.017,.059),(.016,.057),(.006,.057),(.004,.054),(.003,.045)],'Red lid',80)
turned('Lacquered liner',lx,ly,lz,[(.004,.054),(.005,.054),(.006,.046),(.0045,.043)],'Cream',72)
turned('Lid gasket',lx,ly,lz,[(.005,.046),(.007,.048),(.0078,.053),(.006,.055)],'Label',72,cap=False)
for i in range(4):
    a=tau*i/4+.21
    tube('Lid retaining lug',[(lx+.055*cos(a+j*.046),ly+.011,lz+.055*sin(a+j*.046)) for j in range(6)],.0018,'Steel',8)
# Visible stool, an insulated carafe and lamp with a metal shade.
for x in [-.25,.25]:
    for zz in [-.75,-.33]:box('Chair leg',(x,.21,zz),(.047,.42,.047),'Endgrain')
    box('Chair upright',(x,.56,-.76),(.055,.84,.055),'Pine')
box('Chair seat',(0,.438,-.54),(.59,.06,.52),'Pine',.025)
box('Chair back',(0,.88,-.77),(.55,.17,.052),'Birch',.018)
turned('Thermal carafe',.68,.837,.92,[(0,.07),(.018,.079),(.235,.078),(.257,.061),(.273,.056)],'Shade')
turned('Thermos cap',.68,.837,.92,[(.267,.055),(.274,.061),(.328,.060),(.335,.053)],'Steel')
for y in [.88,1.05]:turned('Thermos band',.68,y,.92,[(0,.080),(.009,.080)],'Steel')
turned('Lamp foot',-.66,.84,.90,[(0,.112),(.015,.115),(.028,.085),(.037,.045)],'Shade')
tube('Bent reading lamp',[(-.66,.872,.90),(-.66,1.18,.90),(-.64,1.265,.87),(-.58,1.31,.84),(-.53,1.31,.81)],.012,'Brass')
turned('Lamp shade',-.52,1.158,.80,[(0,.131),(.012,.134),(.092,.079),(.144,.036),(.153,.026)],'Shade')
turned('Lamp diffuser',-.52,1.156,.80,[(0,.119),(.005,.126)],'Cream')
# Closed back and side views, including a coat rail and spare station logbooks.
box('Book ledge',(-2.008,1.29,-.06),(.22,.047,1.31),'Birch')
for i,m in enumerate(['Jacket','Red lid','Trim','Pine','Sage']):
    height=.29+.022*(i%2)
    box('Station logbook',(-2.016,1.3135+height/2,-.44+i*.077),(.18,height,.067),m)
box('Coat rail',(.48,1.66,-1.862),(1.17,.085,.061),'Birch')
for i in range(4):tube('Coat hook',[(.06+i*.27,1.66,-1.837),(.06+i*.27,1.62,-1.75),(.06+i*.27,1.66,-1.73)],.011,'Brass')
# Keep the imported room to one renderer per surface finish.
for key,m in mat.items():
    group=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.data.materials[0]==m]
    if not group:continue
    bpy.ops.object.select_all(action='DESELECT')
    for o in group:o.select_set(True)
    bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();group[0].name='Station '+key
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(out),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE')
