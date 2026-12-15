# DBD Skin Picker

A Windows skin picker and asset exporter for Dead by Daylight, with an optional Blender importer. [ภาษาไทย](#ภาษาไทย)

## What's new in v1.3.0

- Mesh-driven material slot resolution and `materialOverrides` in manifest schema 2.
- ActorX `.psk` export without bone sockets (`ESocketFormat.None`), matching FModel's socket setting for skeleton-fusing workflows.
- Named manifests: `<itemId>.manifest.json`, `<code>_<name>_<N>items.manifest.json`, or `DBD_<N>chars_<N>items.manifest.json`.
- TH/EN web interface with language saved locally, and a fix for cross-character DLC folders such as Aurora (The Twins and Élodie).
- Blender addon: **SKI Skin import Manifest**.

## Windows setup

1. Download `dbd-skin-picker-v1.3.0-win-x64.zip` from [GitHub Releases](https://github.com/plug56-vst-king/dbd-skin-picker/releases), extract it and run `dbd-extract.exe`.
2. The app tries to detect FModel settings or a Steam/Epic game installation. In **Settings**, check the Paks folder and mapping, use **Sync latest .usmap** if needed, and enter your own AES key. Click **Save and reload**. The app may need internet access to download the mapping and compression libraries.
3. Switch TH/EN at the top right. Select a character and skins, review matches, and export to a folder. Keep the app open while using the browser page.

## Blender addon

Requires Blender 4.2 or newer (tested on 4.5.16), and the separate `blender3d_import_psk_psa` addon enabled first (provides `bpy.ops.import_scene.psk`).

1. Obtain `blender-addon/dbd_skin_importer.py` from the release ZIP or this repository.
2. In Blender, choose **Edit > Preferences > Add-ons > Install from Disk...**, select the file and enable **Import-Export: SKI Skin import Manifest**. On versions with the legacy addon installer, use the install-from-disk option in the Add-ons preferences menu.
3. Export your skin using DBD Skin Picker. In Blender choose **File > Import > SKI Skin import Manifest (.json)**, or press **N** in the 3D Viewport, open **DBD**, and select **Import Skin Manifest (.json)**. Choose the exported `*.manifest.json`.
4. To hide bones, use **Viewport Overlays > Bones**. Select a model and press **Numpad .** to frame it. A separate Fuse Skeletons addon can be used for merging skeletons.

## Build from source and CLI

With the .NET 10 SDK installed:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

```powershell
.\dbd-extract.exe --help
.\dbd-extract.exe info
.\dbd-extract.exe search "S53" --limit 10
.\dbd-extract.exe export "<asset path>" --out "C:\Exports\DBD"
.\dbd-extract.exe sync-map
.\dbd-extract.exe ui --port 5678 --no-browser
```

## Limitations and license

Matching uses asset names; inspect warnings and output, especially recolours. Some older skins use A/B material names that do not match mesh slots and may need manual work. Different multi-item selections with the same character and item count have the same manifest name, and re-exporting the same name or assets into one folder can overwrite previous files: use separate folders to preserve them.

[MIT License](LICENSE). Neither the repository nor release contains AES keys, `.usmap` mappings or game assets. Use only game data you are entitled to access. This independent project is not affiliated with Behaviour Interactive.

---

## ภาษาไทย

โปรแกรมเลือกและสกัดสกิน Dead by Daylight บน Windows พร้อม Addon เสริมสำหรับ Blender

### ของใหม่ใน v1.3.0

- จับคู่วัสดุจาก slot ของโมเดล และบันทึก `materialOverrides` ใน manifest schema 2
- ส่งออก `.psk` โดยไม่รวม Bone Sockets (`ESocketFormat.None`) ตามการตั้งค่า FModel เพื่อใช้กับ workflow รวมโครงกระดูก
- ชื่อ manifest ตามรายการ เช่น `<itemId>.manifest.json`, `<code>_<name>_<N>items.manifest.json` หรือ `DBD_<N>chars_<N>items.manifest.json`
- หน้าเว็บสลับ TH/EN และจำภาษา พร้อมแก้การจัดหมวด DLC ที่มีหลายตัวละคร เช่น Aurora (The Twins และ Élodie)
- แถม Blender Addon **SKI Skin import Manifest**

### ติดตั้งและใช้งานแอป Windows

1. ดาวน์โหลด `dbd-skin-picker-v1.3.0-win-x64.zip` จาก [GitHub Releases](https://github.com/plug56-vst-king/dbd-skin-picker/releases) แตกไฟล์แล้วเปิด `dbd-extract.exe`
2. แอปจะลองตรวจการตั้งค่า FModel หรือเกม Steam/Epic อัตโนมัติ เปิด **Settings** ตรวจโฟลเดอร์ Paks และ mapping กด **Sync latest .usmap** หากจำเป็น ใส่ AES key ของตัวเอง แล้วกดบันทึกและโหลดใหม่ การดาวน์โหลด mapping และไลบรารีบีบอัดอาจต้องใช้อินเทอร์เน็ต
3. กด TH/EN มุมขวาบนเพื่อสลับภาษา เลือกตัวละครและสกิน ตรวจรายการแล้วส่งออกลงโฟลเดอร์ เปิดแอปค้างไว้ระหว่างใช้งานหน้าเว็บ

### ติดตั้งและใช้งาน Blender Addon

ต้องมี Blender 4.2 ขึ้นไป (ทดสอบ 4.5.16) และติดตั้งพร้อมเปิด Addon แยก `blender3d_import_psk_psa` ก่อน ซึ่งเพิ่มคำสั่ง `bpy.ops.import_scene.psk`

1. ใช้ไฟล์ `blender-addon/dbd_skin_importer.py` จาก ZIP หรือ repo
2. ใน Blender ไปที่ **Edit > Preferences > Add-ons > Install from Disk...** เลือกไฟล์ แล้วเปิด **Import-Export: SKI Skin import Manifest** หากใช้ตัวติดตั้ง legacy ให้เลือกคำสั่งติดตั้งจากดิสก์ในเมนู Add-ons
3. สกัดสกินจากแอป แล้วใน Blender เลือก **File > Import > SKI Skin import Manifest (.json)** หรือกด **N** ใน 3D Viewport เปิดแท็บ **DBD** แล้วกด **Import Skin Manifest (.json)** จากนั้นเลือก `*.manifest.json`
4. ซ่อนกระดูกผ่าน **Viewport Overlays > Bones** เลือกโมเดลแล้วกด **Numpad .** เพื่อซูมไปยังชิ้นนั้น และใช้ Addon Fuse Skeletons แยกต่างหากเพื่อรวมโครงกระดูกได้

### Build และ CLI

ติดตั้ง .NET 10 SDK แล้วใช้คำสั่ง `dotnet publish` และคำสั่ง CLI ทั้งหมดตามตัวอย่างในหัวข้อ **Build from source and CLI** ด้านบน

### ข้อจำกัดและสิทธิ์

การจับคู่ใช้ชื่อไฟล์ ควรตรวจ warnings และผลสกัด โดยเฉพาะสกินเปลี่ยนสี สกินเก่าบางชุดมีชื่อวัสดุ A/B ไม่ตรง slot อาจต้องแก้เอง การส่งออกหลายรายการที่มีตัวละครและจำนวนชิ้นเท่ากันจะใช้ชื่อ manifest ซ้ำ และการส่งออกชื่อหรือ asset ซ้ำลงโฟลเดอร์เดิมอาจทับไฟล์เก่า หากต้องเก็บแยกให้ใช้คนละโฟลเดอร์

เผยแพร่ภายใต้ [MIT License](LICENSE) ไม่มี AES key, `.usmap` หรือไฟล์เกมใน repo และ release โปรดใช้เฉพาะข้อมูลเกมที่มีสิทธิ์ใช้งาน โปรเจกต์นี้เป็นอิสระและไม่เกี่ยวข้องกับ Behaviour Interactive
