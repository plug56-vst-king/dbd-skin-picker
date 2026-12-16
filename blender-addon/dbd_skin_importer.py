bl_info = {
    "name": "SKI Skin import Manifest",
    "author": "OpenBot",
    "version": (1, 1, 0),
    "blender": (4, 2, 0),
    "location": "File > Import; View3D > Sidebar > SKI",
    "category": "Import-Export",
}

import json
import os
import re
from pathlib import Path

import bpy
from mathutils import Vector
from bpy.props import StringProperty
from bpy_extras.io_utils import ImportHelper


class FileIndex:
    def __init__(self, root):
        self.root = Path(root)
        self.paths = {}
        self.names = {}
        for path in self.root.rglob("*"):
            if path.is_file() and path.suffix.lower() in {".png", ".json", ".psk", ".pskx"}:
                rel = path.relative_to(self.root).as_posix().lower()
                self.paths[rel] = path
                self.names.setdefault(path.name.lower(), []).append(path)

    def find(self, value):
        if not value:
            return None
        value = str(value).replace("\\", "/")
        key = value.lstrip("/").lower()
        if key in self.paths:
            return self.paths[key]
        marker = key.find("deadbydaylight/")
        if marker >= 0 and key[marker:] in self.paths:
            return self.paths[key[marker:]]
        # Unreal object paths use /Game/... or /Plugin/... instead of file paths.
        parts = key.split("/", 1)
        suffix = parts[1] if len(parts) > 1 else parts[0]
        matches = [p for k, p in self.paths.items() if k.endswith("/" + suffix)]
        if len(matches) == 1:
            return matches[0]
        matches = self.names.get(key.rsplit("/", 1)[-1], [])
        return matches[0] if len(matches) == 1 else None


def texture_path(value):
    if not isinstance(value, dict):
        return None
    path = value.get("ObjectPath", "").split(".")[0]
    if not path:
        name = value.get("ObjectName", "")
        match = re.search(r"'([^']+)'", name)
        path = match.group(1) if match else name
    return path + ".png" if path else None


def build_material(path, index, cache, issues):
    key = str(path.resolve()).lower()
    if key in cache:
        return cache[key]
    with path.open(encoding="utf-8-sig") as file:
        data = json.load(file)
    name = path.stem
    material = bpy.data.materials.new(name)
    material["dbd_json_path"] = key
    material.use_nodes = True
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links
    output = nodes.new("ShaderNodeOutputMaterial")
    output.location = (900, 0)
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (600, 0)
    links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    textures = {str(k).lower(): v for k, v in (data.get("Textures") or {}).items()}

    def image_node(keys, noncolor, y):
        value = next((textures[k.lower()] for k in keys if k.lower() in textures), None)
        texture = index.find(texture_path(value))
        if not texture:
            if value:
                issues.append(f"Texture not found or ambiguous: {texture_path(value)}")
            return None
        try:
            image = bpy.data.images.load(str(texture), check_existing=True)
            if noncolor:
                image.colorspace_settings.name = "Non-Color"
            else:
                image.colorspace_settings.name = "sRGB"
            node = nodes.new("ShaderNodeTexImage")
            node.image = image
            node.label = "/".join(keys)
            node.location = (-800, y)
            return node
        except (RuntimeError, OSError) as ex:
            issues.append(f"Cannot load texture {texture}: {ex}")
            return None

    # Hair library materials use ID RootTip Mask for alpha; their diffuse may be a plain color map.
    diffuse = texture_path(textures.get("pm_diffuse") or textures.get("diffuse")) or ""
    hair = "id roottip mask" in textures
    if hair:
        color = image_node(("Color :: Root Hair Color", "Color :: Tip Hair Color", "Color :: Hair Color"), False, 500)
        if not color and not re.search(r"hei(?:ght|gth)", diffuse, re.I):
            color = image_node(("PM_Diffuse", "Diffuse", "BaseColor", "Albedo"), False, 500)
        if textures.get("color :: root hair color") != textures.get("color :: tip hair color"):
            issues.append(f"{name}: hair gradient approximated with one color")
    else:
        color = image_node(("PM_Diffuse", "Diffuse", "BaseColor", "Albedo"), False, 500)
    # Older hair assets provide linear root/tip colors instead of a diffuse map.
    if not color and "roottip_mask" in textures:
        colors = {k.lower(): v for k, v in (data.get("Colors") or {}).items()}
        ends = [colors.get(k) for k in ("root color", "tip color")]
        ramp = image_node(("RootTip_Mask",), True, 500)
        if ramp and all(isinstance(v, dict) and all(isinstance(v.get(k), (float, int)) for k in "RGB") for v in ends):
            color = nodes.new("ShaderNodeMixRGB")
            color.location = (-300, 500)
            links.new(ramp.outputs["Color"], color.inputs["Fac"])
            for socket, value in zip(("Color1", "Color2"), ends):
                color.inputs[socket].default_value = tuple(value[k] for k in "RGB") + (1.0,)
    if not color:
        issues.append(f"{name}: no usable base color")
    if color:
        links.new(color.outputs["Color"], bsdf.inputs["Base Color"])
    orm = image_node(("AORoughnessMetallic", "PM_SpecularMasks"), True, 200)
    if orm:
        separate = nodes.new("ShaderNodeSeparateColor")
        separate.location = (-350, 200)
        links.new(orm.outputs["Color"], separate.inputs["Color"])
        links.new(separate.outputs["Green"], bsdf.inputs["Roughness"])
        links.new(separate.outputs["Blue"], bsdf.inputs["Metallic"])
    normal = image_node(("PM_Normals", "Normal"), True, -100)
    if normal:
        separate = nodes.new("ShaderNodeSeparateColor")
        separate.location = (-500, -100)
        invert = nodes.new("ShaderNodeMath")
        invert.operation = "SUBTRACT"
        invert.inputs[0].default_value = 1.0
        invert.location = (-300, -200)
        combine = nodes.new("ShaderNodeCombineColor")
        combine.location = (-100, -100)
        normal_map = nodes.new("ShaderNodeNormalMap")
        normal_map.location = (200, -100)
        links.new(normal.outputs["Color"], separate.inputs["Color"])
        links.new(separate.outputs["Red"], combine.inputs["Red"])
        links.new(separate.outputs["Green"], invert.inputs[1])
        links.new(invert.outputs[0], combine.inputs["Green"])
        links.new(separate.outputs["Blue"], combine.inputs["Blue"])
        links.new(combine.outputs["Color"], normal_map.inputs["Color"])
        links.new(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    alpha = image_node(("Alpha_Mask", "OpacityMask", "Opacity"), True, -500)
    channel = "Color"
    if not alpha and hair:
        alpha = image_node(("ID RootTip Mask",), True, -500)
        if alpha and alpha.image.channels == 4:
            channel = "Alpha"
        else:
            alpha = None
    if not alpha:
        alpha = image_node(("Alpha mask",), True, -500)
    if alpha:
        links.new(alpha.outputs[channel], bsdf.inputs["Alpha"])
    elif hair:
        issues.append(f"{name}: missing hair opacity mask")
    props = (data.get("Properties") or {}).get("BasePropertyOverrides") or {}
    blend = props.get("BlendMode", data.get("BlendMode", 0))
    if alpha or (blend not in (None, 0, "0", "EBlendMode::BLEND_Opaque", "BLEND_Opaque")):
        if hasattr(material, "surface_render_method"):
            material.surface_render_method = "DITHERED"
        elif hasattr(material, "blend_method"):
            material.blend_method = "HASHED"
    emissive = image_node(("PM_Emissive", "Emissive"), False, -800) if data.get("HasTopEmissive") is True else None
    if emissive:
        links.new(emissive.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 1.0
    if props.get("TwoSided"):
        material.use_backface_culling = False
    cache[key] = material
    return material


def x_bounds(collection):
    xs = [(obj.matrix_world @ Vector(corner)).x for obj in collection.objects
          if obj.type == "MESH" for corner in obj.bound_box]
    return (min(xs), max(xs)) if xs else None


def place_beside_imports(context, collection):
    context.view_layer.update()
    bounds = x_bounds(collection)
    if not bounds:
        return
    left, right = bounds
    for other in context.scene.collection.children:
        if other == collection or not other.name.startswith("DBD_"):
            continue
        previous = x_bounds(other)
        if previous:
            left = max(left, previous[1] + (right - bounds[0]) * 0.1)
    for obj in collection.objects:
        if not obj.parent:
            obj.location.x += left - bounds[0]
    context.view_layer.update()


class IMPORT_OT_dbd_manifest(bpy.types.Operator, ImportHelper):
    bl_idname = "import_scene.dbd_manifest"
    bl_label = "SKI Skin import Manifest"
    bl_options = {"REGISTER", "UNDO"}
    filename_ext = ".json"
    filter_glob: StringProperty(default="*.manifest.json;manifest.json", options={"HIDDEN"})

    def execute(self, context):
        try:
            bpy.ops.import_scene.psk.get_rna_type()
        except (AttributeError, RuntimeError, KeyError):
            self.report({"ERROR"}, "Enable the blender3d_import_psk_psa addon first")
            return {"CANCELLED"}
        try:
            manifest_path = Path(self.filepath).resolve()
            with manifest_path.open(encoding="utf-8-sig") as file:
                manifest = json.load(file)
            root = manifest_path.parent
            characters = manifest.get("character") or [{}]
            if isinstance(characters, dict):
                characters = [characters]
            entries = [entry for item in manifest.get("selectedItems", []) for entry in item.get("materialOverrides", [])]
            files = (manifest.get("exportedFiles") or {}).get("psk", [])
            issues = []
            count = applied = 0
            for char in characters:
                folder, slots, paths = root, entries, files
                if len(characters) > 1:
                    # Legacy batches store one directory per character under a shared manifest.
                    prefix = str(char["code"]).lower() + "_"
                    folders = [p for p in root.iterdir() if p.is_dir() and p.name.lower().startswith(prefix)]
                    if len(folders) != 1:
                        issues.append(f"Missing or ambiguous folder for {char['code']}")
                        continue
                    folder = folders[0]
                    def belongs(value):
                        return folder.name.lower() in str(value).replace("\\", "/").lower().split("/")
                    slots = [entry for entry in entries if belongs(entry.get("pskFile"))]
                    paths = [path for path in files if belongs(path)]
                meshes, assigned = self.import_character(context, folder, char, slots, paths, issues)
                count += meshes
                applied += assigned
            warning_count = len(manifest.get("warnings") or [])
            for issue in issues:
                print("DBD importer warning:", issue)
            if not count:
                self.report({"ERROR"}, "No exported PSK files found. Check the manifest and character folders.")
                return {"CANCELLED"}
            summary = f"Imported {count} meshes, assigned {applied} slots"
            if issues or warning_count:
                detail = issues[0] if issues else manifest["warnings"][0]
                self.report({"WARNING"}, f"{summary}. {len(issues) + warning_count} warning(s): {detail}")
            else:
                self.report({"INFO"}, summary)
            return {"FINISHED"}
        except (OSError, ValueError, TypeError, RuntimeError, KeyError) as ex:
            self.report({"ERROR"}, f"DBD import failed: {ex}")
            return {"CANCELLED"}

    def import_character(self, context, root, char, entries, files, issues):
        index = FileIndex(root)
        requested = [entry["pskFile"] for entry in entries if entry.get("pskFile")] + files
        psks = []
        for value in requested:
            path = index.find(value)
            if path and path.suffix.lower() in {".psk", ".pskx"}:
                if path not in psks:
                    psks.append(path)
            else:
                issues.append(f"Mesh not found or ambiguous: {value}")
        # Older exports added Head00 even when the outfit supplied a complete head.
        if any(re.search(r"(?:_Head_?0*[1-9]\d*[A-Z]?$|_0*[1-9]\d*_Head$)", p.stem, re.I) for p in psks):
            psks = [p for p in psks if not re.search(r"_Head0{2,3}$", p.stem, re.I)]
        # Version-first base heads (_V01_001_Head) are only redundant next to another named full head.
        if any((m := re.search(r"_V\d+_(\d+)(?:_[A-Za-z0-9]+)?_Head$", p.stem, re.I)) and int(m.group(1)) > 1 for p in psks):
            psks = [p for p in psks if not re.search(r"_V\d+_00[01]_Head$", p.stem, re.I)]
        if not psks:
            issues.append(f"No meshes for {root.name}")
            return 0, 0
        name = "DBD_" + "_".join(str(v) for v in (char.get("code"), char.get("name")) if v) if char else "DBD_" + root.name
        collection = bpy.data.collections.new(name)
        context.scene.collection.children.link(collection)
        layer_collection = context.view_layer.layer_collection.children.get(collection.name)
        if layer_collection:
            context.view_layer.active_layer_collection = layer_collection
        imported = {}
        for path in psks:
            before = set(bpy.data.objects)
            result = bpy.ops.import_scene.psk(filepath=str(path))
            if "FINISHED" not in result:
                issues.append(f"PSK import failed: {path}")
                continue
            new_objects = set(bpy.data.objects) - before
            for obj in new_objects:
                if collection not in obj.users_collection:
                    collection.objects.link(obj)
                for previous in list(obj.users_collection):
                    if previous != collection:
                        previous.objects.unlink(obj)
            imported[str(path.resolve()).lower()] = [obj for obj in new_objects if obj.type == "MESH"]
        cache = {}
        applied = 0
        original = {obj: [re.sub(r"\.\d+$", "", m.name).lower() if m else "" for m in obj.data.materials] for meshes in imported.values() for obj in meshes}
        assigned = {obj: set() for obj in original}
        candidates = {obj: [] for obj in original}
        for entry in entries:
            path = index.find(entry.get("pskFile"))
            if not path:
                continue
            # Older manifests sometimes assigned the garment to both garment and skin.
            default = entry.get("defaultMaterial") or ""
            override = entry.get("overrideMaterial")
            if (override and re.search(r"(?:Torso|Legs|Body)0{2,3}$", Path(default).stem, re.I)
                    and any(other.get("pskFile") == entry.get("pskFile")
                            and other.get("defaultMaterial") != default
                            and other.get("overrideMaterial") == override for other in entries)):
                issues.append(f"{Path(default).stem}: ignored duplicate clothing override, using skin")
                entry = dict(entry, overrideMaterial=None, overrideMaterialJson=None)
            material_path = index.find(entry.get("overrideMaterialJson"))
            if not material_path and not entry.get("overrideMaterial"):
                material_path = index.find(re.sub(r"\.uasset$", ".json", default, flags=re.I))
            if not material_path:
                issues.append(f"Material missing or ambiguous: {entry.get('slotName') or default}")
                continue
            material = build_material(material_path, index, cache, issues)
            default_name = Path((entry.get("defaultMaterial") or "").replace("\\", "/")).stem.lower()
            expected = {default_name, (entry.get("slotName") or "").lower()} - {""}
            for obj in imported.get(str(path.resolve()).lower(), []):
                slots = obj.data.materials
                slot = entry.get("slotIndex")
                names = original[obj]
                candidates[obj].append((expected, material))
                if isinstance(slot, int) and 0 <= slot < len(slots) and (not expected or names[slot] in expected or not names[slot]):
                    matches = [slot]
                else:
                    matches = [i for i, name in enumerate(names) if i not in assigned[obj] and name in expected]
                for i in matches:
                    slots[i] = material
                    assigned[obj].add(i)
                    applied += 1
        for obj, names in original.items():
            for i, name in enumerate(names):
                if i in assigned[obj] or not name:
                    continue
                match = next((material for expected, material in candidates[obj] if name in expected), None)
                if match is not None:
                    obj.data.materials[i] = match
                    assigned[obj].add(i)
                    applied += 1
                else:
                    issues.append(f"{obj.name}: no material matched slot {i} ({name})")
        count = sum(len(meshes) for meshes in imported.values())
        place_beside_imports(context, collection)
        return count, applied


class VIEW3D_PT_dbd_manifest(bpy.types.Panel):
    bl_label = "SKI Skin import Manifest"
    bl_idname = "VIEW3D_PT_dbd_manifest"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "SKI"

    def draw(self, context):
        self.layout.operator(IMPORT_OT_dbd_manifest.bl_idname, text="Import Skin Manifest (.json)")


def menu_import(self, context):
    self.layout.operator(IMPORT_OT_dbd_manifest.bl_idname, text="SKI Skin import Manifest (.json)")


def register():
    bpy.utils.register_class(IMPORT_OT_dbd_manifest)
    bpy.utils.register_class(VIEW3D_PT_dbd_manifest)
    bpy.types.TOPBAR_MT_file_import.append(menu_import)


def unregister():
    bpy.types.TOPBAR_MT_file_import.remove(menu_import)
    bpy.utils.unregister_class(VIEW3D_PT_dbd_manifest)
    bpy.utils.unregister_class(IMPORT_OT_dbd_manifest)


if __name__ == "__main__":
    register()
