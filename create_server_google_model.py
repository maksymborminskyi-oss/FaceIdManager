import bpy
import math
from pathlib import Path

# --------------------------------------------------
# Scene
# --------------------------------------------------

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)

scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'

# Building root with FaceIdManager metadata.
root = bpy.data.objects.new("ServerGoogleBuilding", None)
scene.collection.objects.link(root)

root["fim_building_code"] = "GOOLE_SERVER"
root["fim_building_name"] = "Server Google"
root["fim_schema_version"] = 1

# --------------------------------------------------
# Materials
# --------------------------------------------------

def material(name, color, metallic=0.0, roughness=0.65):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True

    principled = mat.node_tree.nodes.get("Principled BSDF")
    principled.inputs["Base Color"].default_value = (*color, 1.0)
    principled.inputs["Metallic"].default_value = metallic
    principled.inputs["Roughness"].default_value = roughness

    return mat

floor_mat = material("Floor | Concrete", (0.32, 0.35, 0.39))
wall_mat = material("Walls | Light Gray", (0.67, 0.70, 0.73))
door_mat = material("Doors | Blue Steel", (0.12, 0.25, 0.38), 0.65)
frame_mat = material("Door Frames | Metal", (0.40, 0.45, 0.50), 0.7)
rack_mat = material("Server Racks | Dark Metal", (0.08, 0.11, 0.15), 0.8)
accent_mat = material("Equipment | Blue", (0.08, 0.35, 0.65), 0.5)
desk_mat = material("Furniture | Graphite", (0.25, 0.28, 0.31))

# --------------------------------------------------
# Geometry helpers
# --------------------------------------------------

def cube(name, location, dimensions, mat, parent=root):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions

    bpy.ops.object.transform_apply(
        location=False,
        rotation=False,
        scale=True
    )

    obj.parent = parent

    if mat:
        obj.data.materials.append(mat)

    return obj


def door(name, code, display_name, location, dimensions):
    node = bpy.data.objects.new(name, None)
    scene.collection.objects.link(node)

    node.parent = root
    node.location = location

    # Metadata required by GlbParser.
    node["fim_type"] = "access_point"
    node["fim_code"] = code
    node["fim_name"] = display_name
    node["fim_floor"] = 1
    node["fim_enabled"] = True

    # Visible door geometry is a child of the metadata node.
    cube(
        name + "_Visual",
        (0, 0, 0),
        dimensions,
        door_mat,
        parent=node
    )

    return node


# --------------------------------------------------
# Building dimensions: 12 x 10 x 3.2 metres
# --------------------------------------------------

cube(
    "BuildingFloor",
    (0, 0, -0.1),
    (12, 10, 0.2),
    floor_mat
)

# External walls. Main entrance opening is in the front wall.
cube("FrontWallLeft", (-3.6, -5, 1.6), (4.8, 0.2, 3.2), wall_mat)
cube("FrontWallRight", (3.6, -5, 1.6), (4.8, 0.2, 3.2), wall_mat)

cube("BackWall", (0, 5, 1.6), (12, 0.2, 3.2), wall_mat)
cube("LeftWall", (-6, 0, 1.6), (0.2, 10, 3.2), wall_mat)
cube("RightWall", (6, 0, 1.6), (0.2, 10, 3.2), wall_mat)

# Internal wall between office and restricted area.
cube("MainPartitionLeft", (-4.4, 0, 1.6), (3.2, 0.2, 3.2), wall_mat)
cube("MainPartitionRight", (2.4, 0, 1.6), (7.2, 0.2, 3.2), wall_mat)

# Server room partition with an opening.
cube("ServerPartitionFront", (2.5, 0.75, 1.6), (0.2, 1.5, 3.2), wall_mat)
cube("ServerPartitionBack", (2.5, 3.85, 1.6), (0.2, 2.3, 3.2), wall_mat)

# --------------------------------------------------
# Access points
# --------------------------------------------------

door(
    "MainEntranceDoor",
    "SERVER_MAIN_ENTRANCE",
    "Main Entrance",
    (0, -5, 1.1),
    (1.8, 0.12, 2.2)
)

door(
    "ControlRoomDoor",
    "SERVER_CONTROL_ROOM",
    "Control Room",
    (-2, 0, 1.1),
    (1.4, 0.12, 2.2)
)

door(
    "EquipmentRoomDoor",
    "SERVER_EQUIPMENT_ROOM",
    "Equipment Room",
    (2.5, 2.1, 1.1),
    (0.12, 1.2, 2.2)
)

# --------------------------------------------------
# Door frames
# --------------------------------------------------

def frame(name, center, width, depth, rotation=0):
    x, y, z = center

    for side in (-1, 1):
        obj = cube(
            name + "_Side_" + str(side),
            (x + side * width / 2, y, z),
            (0.12, depth, 2.3),
            frame_mat
        )
        obj.rotation_euler.z = rotation

    cube(
        name + "_Top",
        (x, y, z + 1.15),
        (width + 0.12, depth, 0.12),
        frame_mat
    )


frame("MainEntranceFrame", (0, -4.85, 1.1), 1.8, 0.18)
frame("ControlRoomFrame", (-2, -0.15, 1.1), 1.4, 0.18)
frame("EquipmentRoomFrame", (2.35, 2.1, 1.1), 1.2, 0.18)

# --------------------------------------------------
# Server racks
# --------------------------------------------------

for index, y in enumerate((3.0, 4.0)):
    rack = cube(
        f"ServerRack_{index + 1}",
        (4.2, y, 1.15),
        (0.85, 0.75, 2.3),
        rack_mat
    )

    cube(
        f"ServerRackPanel_{index + 1}",
        (3.76, y, 1.15),
        (0.04, 0.55, 1.9),
        accent_mat
    )

    for level in range(4):
        cube(
            f"RackIndicator_{index + 1}_{level + 1}",
            (3.735, y - 0.15, 0.5 + level * 0.4),
            (0.025, 0.06, 0.06),
            accent_mat
        )

# --------------------------------------------------
# Office furniture
# --------------------------------------------------

cube("OfficeDesk", (-4.2, 2.0, 0.75), (2.2, 1.0, 0.12), desk_mat)
cube("OfficeDeskLegs", (-4.2, 2.0, 0.37), (0.12, 0.85, 0.75), frame_mat)

cube("ControlDesk", (-4.0, -2.0, 0.75), (2.5, 0.9, 0.12), desk_mat)
cube("ControlDeskLegs", (-4.0, -2.0, 0.37), (0.12, 0.75, 0.75), frame_mat)

# --------------------------------------------------
# Export
# --------------------------------------------------

output = Path.cwd() / "ServerGoogleBuilding.glb"

bpy.ops.object.select_all(action='SELECT')

bpy.ops.export_scene.gltf(
    filepath=str(output),
    export_format='GLB',
    export_extras=True,
    export_apply=True,
    export_yup=True
)

print("=" * 60)
print("SERVER GOOGLE MODEL EXPORTED")
print(f"File: {output}")
print(f"Size: {output.stat().st_size} bytes")
print("Building code: GOOLE_SERVER")
print("Schema version: 1")
print("Access points: 3")
print("=" * 60)
