"""Export the Blender pistol or double barrel as a skinned first-person FBX. Run only in background mode.

Blender's armature uses Preserve Volume skinning. Each cuff ring and each finger
cross section has shared weights, so fit one rigid bone per group to the evaluated
vertices. This preserves the shape in Unity even with ordinary linear skinning.
"""
import bpy
import numpy as np
import sys
from collections import defaultdict
from mathutils import Matrix, Vector
from pathlib import Path

PARTS = {
    'Pistol': ['Arm.R', 'Main gun', 'Barrel + Cylinder', 'Hammer', 'Hinge pin', 'Trigger', 'Trigger Guard'],
    'Loader': ['Arm.L', 'Speedloader', 'Release knob'],
    'Cartridges': ['Round %02d' % i for i in range(1, 7)],
}
# Clip endpoints include return keys after the manual Blender playback ranges.
CLIPS = [('Ready', 2), ('Deploy', 54), ('Fire', 22), ('Reload', 135)]
scene = bpy.context.scene
shotgun = 'Shoot' in bpy.data.actions and '01   Shoot' in bpy.data.scenes
if shotgun:
    scene = bpy.data.scenes['01   Shoot']
    bpy.context.window.scene = scene
    scene.frame_set(1)
    PARTS = {
        'Arms': ['Arm.R', 'Arm.L'],
        'Shotgun': ['Double Barrel Shotgun', 'Twin Barrels', 'Fore-end', 'Trigger Guard',
                    'Front Trigger', 'Rear Trigger'],
        'Chambers': ['Twin chamber rims'],
        'Spent': ['Spent | Left', 'Spent | Right'],
        'Fresh': ['Fresh | Left', 'Fresh | Right'],
    }
    CLIPS = [('Ready', 2), ('Deploy', 40), ('Fire', 42), ('Reload', 112)]
# Identify the animated rig even if its display name changes.
rig, = (obj for obj in scene.objects if obj.type == 'ARMATURE'
        and ('Shotgun' if shotgun else 'Revolver') in obj.pose.bones and 'Muzzle' in obj.pose.bones)
action_data = rig.animation_data
assert bpy.app.background and scene.render.fps == 60
# At the origin the exported camera points down -Y with +Z up.
# Convert (camera right, up, back) to (-right, back, up).
view = Matrix(((-1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1))) @ scene.camera.matrix_world.inverted()
rest = {}
sections = defaultdict(list)
reference = {}
meshes = {}
pivots = {}
tracks = defaultdict(list)
max_error = 0.

def show(name, frame):
    if shotgun and name in ('Ready', 'Fire'):
        if name == 'Ready':
            frame = 1
        name = 'Shoot'
    a = bpy.data.actions[name]
    if action_data.action != a:
        action_data.action = a
        action_data.action_slot = a.slots[0]
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    return bpy.context.evaluated_depsgraph_get()

def points(obj):
    mat = view @ obj.matrix_world
    return np.array([mat @ v.co for v in obj.data.vertices], dtype=float)

def hinge_matrix(obj):
    # Keep the static scale in the mesh.
    m = view @ obj.matrix_world
    return Matrix.LocRotScale(m.translation, m.to_quaternion(), None)

def collect(part, objects):
    if part in ('Loader', 'Cartridges', 'Fresh'):
        dep = show('Reload', 46)
    else:
        dep = show('Ready', 1)
    vertices, faces, colors, uvs = [], [], [], []
    weights = {}
    for name in objects:
        src = bpy.data.objects[name]
        obj = src.evaluated_get(dep)
        assert not obj.hide_render, name
        data = obj.data
        xyz = points(obj)
        base = len(vertices)
        vertices.extend(xyz.tolist())
        data.calc_loop_triangles()
        # Copy evaluated loop UVs to keep seams and the boolean chamber walls.
        layer = data.uv_layers.active
        if layer is None and part != 'Chambers':
            raise ValueError(f"{name} needs a UV map for Player-Pistol-PSX.png")
        for tri in data.loop_triangles:
            faces.append(tuple(base+i for i in tri.vertices))
            if part == 'Chambers':
                # Palette bands used by HunterMetal for the steel rings and dark wells.
                band = (1, 3, 0)[tri.material_index]
                uvs.extend([((band + .5) / 16, .5)] * 3)
            else:
                uvs.extend(tuple(layer.data[i].uv) for i in tri.loops)
            colors.append(tuple(data.materials[tri.material_index].diffuse_color))
        if name.startswith('Arm.'):
            # Store a separate track for each unique weight combination.
            buckets = defaultdict(list)
            for vertex in src.data.vertices:
                key = tuple(sorted((g.group,round(g.weight,6)) for g in vertex.groups if g.weight > 0))
                buckets[key].append(vertex.index)
            for i,(key, indices) in enumerate(buckets.items()):
                source = src.vertex_groups[max(key,key=lambda pair: pair[1])[0]].name
                bone = 'Skin_%s_%02d' % (source, i)
                centre = xyz[indices].mean(axis=0)
                rest[bone] = Matrix.Translation(Vector(centre))
                sections[name].append((bone, indices, xyz[indices]-centre, source))
                weights[bone] = [base+j for j in indices]
                reference[bone] = rig.pose.bones[source].matrix.to_quaternion().inverted()
        else:
            bone = 'Part_'+name.replace(' | ', '_').replace(' ','_')
            pivots[name] = bone
            rest[bone] = hinge_matrix(obj)
            weights[bone] = list(range(base, base+len(xyz)))
    meshes[part] = (vertices,faces,colors,weights,uvs)

def muzzle():
    return view @ rig.matrix_world @ rig.pose.bones['Muzzle'].matrix

def sample(action, frame):
    global max_error
    dep = show(action, frame)
    tracks['Muzzle'].append(muzzle())
    for part,names in PARTS.items():
        for name in names:
            obj = bpy.data.objects[name].evaluated_get(dep)
            if name in pivots:
                bone = pivots[name]
                # The shotgun hides shell pairs with zero scale. Keep the last valid
                # rotation while the renderer is disabled in the game.
                if obj.hide_render or obj.matrix_world.to_scale().length < .001:
                    mat = tracks[bone][-1] if tracks[bone] else rest[bone]
                else:
                    mat = hinge_matrix(obj)
                tracks[bone].append(mat)
                continue
            if obj.hide_render:
                for bone, *_ in sections[name]:
                    tracks[bone].append(rest[bone])
                continue
            xyz = points(obj)
            for bone, indices, local, source in sections[name]:
                live = xyz[indices]
                centre = live.mean(axis=0)
                if len(indices) >= 3 and np.linalg.matrix_rank(local,tol=1.e-6) >= 2:
                    u, _, vt = np.linalg.svd((live-centre).T @ local)
                    rot = u @ vt
                    if np.linalg.det(rot) < 0:
                        u[:, -1] *= -1
                        rot = u @ vt
                else:
                    q = view.to_quaternion()
                    rot = np.array((q @ rig.pose.bones[source].matrix.to_quaternion()
                                    @ reference[bone] @ q.inverted()).to_matrix())
                err = np.max(np.abs(local @ rot.T + centre - live))
                if err > .0003:
                    raise ValueError((action,frame,bone,len(indices),float(err)))
                max_error = max(max_error,float(err))
                mat = Matrix(rot.tolist()).to_4x4()
                mat.translation = Vector(centre)
                tracks[bone].append(mat)

def export(path):
    for part,objects in PARTS.items():
        collect(part,objects)
    show('Ready',1)
    rest['Muzzle'] = muzzle()
    visibility = {}
    for action, count in CLIPS:
        for frame in range(1,count+1):
            sample(action,frame)
            if action == 'Reload' and not shotgun:
                for n in ['Arm.L','Speedloader','Round 01']:
                    if not bpy.data.objects[n].hide_render:
                        visibility.setdefault(n,[]).append(frame)
    print('Visibility', [(n,min(fs),max(fs)) for n,fs in visibility.items()])
    print('Largest fitted vertex error in metres:', max_error)
    if shotgun:
        for source, suffix in [('T_DoubleBarrelShotgun.png', '-PSX.png'), ('T_Shells.png', '-Shells.png')]:
            path.with_name(path.stem + suffix).write_bytes(bpy.data.images[source].packed_file.data)
    # Build a clean export in memory. Nothing is saved to the source .blend.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ctx = bpy.context
    ctx.scene.render.fps = 60
    ctx.scene.frame_start = 0
    ctx.scene.frame_end = sum(n for _,n in CLIPS)-1
    label = 'Shotgun' if shotgun else 'Pistol'
    data = bpy.data.armatures.new(label + ' rig')
    arm = bpy.data.objects.new(label + 'Rig',data)
    ctx.collection.objects.link(arm)
    ctx.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    root = data.edit_bones.new('View')
    root.head = (0,0,0)
    root.tail = (0,.04,0)
    for name,mat in rest.items():
        bone = data.edit_bones.new(name)
        bone.parent = root
        bone.head = mat.translation
        bone.tail = mat.translation + Vector((0,.02,0))
    bpy.ops.object.mode_set(mode='OBJECT')
    for part,(vertices,faces,colors,weights,uvs) in meshes.items():
        mesh = bpy.data.meshes.new(part)
        mesh.from_pydata(vertices,[],faces)
        mesh.update()
        assert len(uvs) == len(mesh.loops)
        uv = mesh.uv_layers.new(name='UVMap')
        uv.data.foreach_set('uv',np.asarray(uvs,dtype=np.float32).ravel())
        col = mesh.color_attributes.new(name='Paint',type='BYTE_COLOR',domain='CORNER')
        for face,color in zip(mesh.polygons,colors):
            for i in face.loop_indices:
                col.data[i].color = color
        obj = bpy.data.objects.new(part,mesh)
        ctx.collection.objects.link(obj)
        obj.parent = arm
        for bone, ids in weights.items():
            obj.vertex_groups.new(name=bone).add(ids,1,'REPLACE')
        obj.modifiers.new('Armature','ARMATURE').object = arm
    for name,matrices in tracks.items():
        bone = arm.pose.bones[name]
        origin = rest[name].translation
        inv = rest[name].to_quaternion().inverted()
        last = None
        for frame,mat in enumerate(matrices):
            q = mat.to_quaternion() @ inv
            if last is not None and q.dot(last)<0:
                q.negate()
            bone.location = mat.translation - origin
            bone.rotation_quaternion = q
            last = q
            bone.keyframe_insert('location',frame=frame)
            bone.keyframe_insert('rotation_quaternion',frame=frame)
    ctx.scene.frame_set(0)
    assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(path),object_types={'ARMATURE','MESH'},
        apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=True,
        bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,
        bake_anim_step=1.0,colors_type='SRGB',use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y')

if __name__ == '__main__':
    export(Path(sys.argv[sys.argv.index('--')+1]))
