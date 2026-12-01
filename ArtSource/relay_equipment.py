"""Build the editable relay station and battery pack and export their Unity FBXs."""
import math
from pathlib import Path
import bpy
from mathutils import Vector

source = Path(__file__).resolve().parent
art = source.parent / "LastDeliveryBoris/Assets/Game/Art/Models"
bpy.ops.wm.read_factory_settings(use_empty=True)
palette = {}
for name, color, metal in [
    ("Galvanized", (.38,.46,.49), .38), ("Old primer", (.39,.105,.065), .2),
    ("Frost enamel", (.62,.69,.66), .2), ("Slate green", (.12,.24,.22), .23),
    ("Dark seam", (.035,.052,.061), .14), ("Roof metal", (.22,.29,.32), .45),
    ("Packed snow", (.68,.77,.8), 0), ("Weathered concrete", (.28,.30,.28), 0),
    ("Amber grip", (.70,.34,.095), .12), ("Smoked glass", (.085,.16,.19), .35)
]:
    m=bpy.data.materials.new(name)
    m.diffuse_color=(*color,1)
    m.use_nodes=True
    bs=m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=(*color,1)
    bs.inputs["Metallic"].default_value=metal
    bs.inputs["Roughness"].default_value=.67
    palette[name]=m

def xyz(p):
    return Vector((p[0],-p[2],p[1]))

def finish(obj,name,material):
    obj.name=name
    obj.data.materials.append(palette[material])
    for c in list(obj.users_collection): c.objects.unlink(obj)
    group.objects.link(obj)
    return obj

def box(name,p,s,mat,bevel=.018):
    bpy.ops.mesh.primitive_cube_add(size=1,location=xyz(p))
    obj=bpy.context.object
    obj.dimensions=(s[0],s[2],s[1])
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=obj.modifiers.new("Folded edges","BEVEL")
        mod.width=min(bevel,min(s)*.22)
        mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(obj,name,mat)

def pipe(name,a,b,radius,mat,sides=10):
    delta=xyz(b)-xyz(a)
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides,radius=radius,depth=delta.length,location=(xyz(a)+xyz(b))*.5)
    obj=bpy.context.object
    obj.rotation_euler=delta.to_track_quat("Z","Y").to_euler()
    return finish(obj,name,mat)

def battery():
    box("Sealed steel case",(0,-.025,0),(1.03,.65,.79),"Slate green",.04)
    for x in [-.35,.35]: box("Base skid",(x,-.341,0),(.16,.068,.78),"Dark seam")
    box("Gasket",(0,.288,0),(1.055,.04,.813),"Dark seam")
    box("Stamped cover",(0,.323,0),(1.08,.062,.83),"Frost enamel")
    box("Lifting pad",(0,.378,0),(.32,.062,.31),"Galvanized")
    for x in [-.46,.46]:
        for z in [-.33,.33]:
            pipe("Cover bolt",(x,.348,z),(x,.367,z),.027,"Galvanized",6)
        for y in [-.16,.04,.17]:
            box("Pressed rib",(x*.82,y,0),(.09,.03,.81),"Slate green")
    for s in [-1,1]:
        for z in [-.13,.13]:
            box("Carry handle lug",(s*.509,.115,z),(.043,.09,.055),"Galvanized")
            pipe("Folding handle side",(s*.529,.11,z),(s*.538,-.025,z),.013,"Galvanized")
        pipe("Carry handle",(s*.538,-.025,-.13),(s*.538,-.025,.13),.021,"Amber grip")
    box("Front data plate",(0,0,-.402),(.52,.19,.025),"Dark seam")
    for x in [-.21,.21]:
        for y in [-.066,.066]:
            pipe("Plate rivet",(x,y,-.415),(x,y,-.421),.012,"Galvanized",8)

def shelter():
    # Door faces local -Z, with a genuine break in the external corrugations.
    box("Slab",(0,.08,0),(6.55,.36,4.35),"Weathered concrete",.05)
    box("Insulated module",(0,1.69,0),(6.3,2.9,4.05),"Slate green",.06)
    for side in [-1,1]:
        for i in range(32):
            x=-3.04+i*.196
            if side<0 and abs(x)<.78: continue
            box("Panel fold",(x,1.68,side*2.037),(.048,2.80,.054),"Slate green",.008)
        for i in range(21):
            z=-1.9+i*.19
            box("End wall fold",(side*3.158,1.68,z),(.052,2.8,.045),"Slate green",.008)
        for x in [-3.13,3.13]:
            box("Corner flashing",(x,1.67,side*2.035),(.11,2.88,.085),"Galvanized")
    box("Door seal",(0,1.39,-2.058),(1.49,2.32,.09),"Dark seam")
    box("Electrical room door",(0,1.39,-2.116),(1.34,2.19,.07),"Frost enamel")
    box("Lettering panel",(0,1.73,-2.162),(.85,.32,.025),"Slate green")
    box("Latch",(.47,1.16,-2.19),(.22,.055,.085),"Galvanized")
    for y in [.55,2.16]: box("Hinge",(-.65,y,-2.15),(.08,.17,.065),"Galvanized")
    box("Entry step",(0,.115,-2.35),(1.66,.22,.70),"Weathered concrete")
    box("Drip hood",(0,2.66,-2.34),(1.85,.10,.76),"Roof metal")
    for x in [-1.94,2.12]:
        box("Louvre lip",(x,1.71,-2.09),(.94,.78,.13),"Galvanized")
        box("Louvre shadow",(x,1.71,-2.164),(.83,.67,.045),"Dark seam")
        for j in range(7): box("Louvre blade",(x,1.42+j*.095,-2.205),(.84,.045,.1),"Roof metal",.009)
    box("Roof fascia",(0,3.13,0),(6.56,.19,4.39),"Roof metal",.035)
    box("Settled roof snow",(0,3.245,0),(6.48,.13,4.32),"Packed snow",.05)
    for x in [-2.55,2.55]:
        pipe("Roof vent",(x,3.21,.9),(x,3.84,.9),.15,"Galvanized",16)
        pipe("Rain cap",(x,3.82,.9),(x,3.90,.9),.22,"Roof metal",16)

def mast():
    corners=[(-1,-1),(1,-1),(1,1),(-1,1)]
    def point(i,j):
        spread=1.75-j*.205
        x,z=corners[i%4]
        return (x*spread,.51+2.5*j,z*spread)
    for i,(sx,sz) in enumerate(corners):
        box("Pier",(sx*1.75,.21,sz*1.75),(.79,.65,.79),"Weathered concrete")
        box("Base flange",(sx*1.75,.54,sz*1.75),(.59,.09,.59),"Galvanized")
        for j in range(7):
            a,b=point(i,j),point(i,j+1)
            paint="Old primer" if j in (2,3,6) else "Frost enamel"
            pipe("Upright",a,b,.10-.006*j,paint)
            pipe("Horizontal girt",a,point(i+1,j),.07-.004*j,paint)
            pipe("Web diagonal",a,point(i+1,j+1),.05-.003*j,paint,8)
            pipe("Web diagonal",point(i+1,j),b,.05-.003*j,paint,8)
    box("Beacon base",(0,18.02,0),(.79,.16,.79),"Dark seam")
    for x in [-.23,.23]:
        pipe("Ladder rail",(x,.35,-1.82),(x,17.94,-.374),.027,"Galvanized")
    for j in range(47):
        y=.68+j*.36
        z=-1.82+(y-.35)*1.446/17.59
        pipe("Ladder rung",(-.23,y,z),(.23,y,z),.021,"Galvanized",8)
    # A shallow, solid paraboloid with a folded rim, facing the approach.
    cx,cy,cz=0,11.35,-1.78
    verts=[];faces=[];n=40
    for rad,depth in [(0,0),(.32,.045),(.67,.17),(1.02,.38),(1.04,.35),(.67,.12),(.30,-.01),(0,-.07)]:
        for k in range(n):
            ang=2*math.pi*k/n
            verts.append(xyz((cx+rad*math.cos(ang),cy+rad*math.sin(ang),cz-depth)))
    for j in range(7):
        for k in range(n): faces.append((j*n+k,(j+1)*n+k,(j+1)*n+(k+1)%n,j*n+(k+1)%n))
    mesh=bpy.data.meshes.new("Microwave reflector");mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new("Microwave reflector",mesh);group.objects.link(obj);obj.data.materials.append(palette["Frost enamel"])
    for poly in mesh.polygons:poly.use_smooth=True
    for k in range(3):
        ang=2*math.pi*k/3
        pipe("Feed arm",(.93*math.cos(ang),cy+.93*math.sin(ang),cz-.33),(0,cy,cz-.88),.028,"Galvanized")
    pipe("Feed horn",(0,cy,cz-.99),(0,cy,cz-.77),.09,"Dark seam")
    pipe("Dish bracket",(0,cy,-.65),(0,cy,cz+.03),.14,"Galvanized")

for i,(name,make) in enumerate([("RelayBattery",battery),("RelayShelter",shelter),("RelayMast",mast)]):
    group=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(group)
    make()
    bpy.ops.object.select_all(action="DESELECT")
    for obj in group.objects: obj.select_set(True)
    bpy.context.view_layer.objects.active=list(group.objects)[0]
    # A mesh per asset keeps distant equipment inexpensive to draw in stereo.
    bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.export_scene.fbx(filepath=str(art/(name+".fbx")),use_selection=True,object_types={"MESH"},
                             axis_forward="-Z",axis_up="Y",apply_unit_scale=True,bake_anim=False,add_leaf_bones=False)
    obj.location.x+=i*10
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(source/"RelayEquipment.blend"))
