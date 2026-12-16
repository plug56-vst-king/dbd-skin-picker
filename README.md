# DBD Skin Picker

A Windows skin picker and asset exporter for Dead by Daylight, with an optional Blender importer. [ภาษาไทย](#ภาษาไทย)

[Download for Windows x64 · ดาวน์โหลด](https://github.com/plug56-vst-king/dbd-skin-picker/releases/tag/v1.3.0) · [Blender](#4-blender) · [CLI](#build-from-source-and-cli)

## Quick start · จากแอปถึง Blender

### 1. Windows

แตก ZIP แล้วดับเบิลคลิก `dbd-extract.exe` เปิดหน้าต่างโปรแกรมทิ้งไว้ระหว่างใช้เว็บ ถ้าเบราว์เซอร์ไม่เปิดเอง เข้า `http://127.0.0.1:5678/` บนเครื่องเดียวกัน

ถ้ายังไม่ขึ้น **พร้อม** ให้กด **⚙ ตั้งค่า** มุมขวาบน ตรวจโฟลเดอร์ Paks, ไฟล์ .usmap และคีย์ AES ของคุณ แล้วบันทึกและโหลดใหม่ เมื่อพร้อม พิมพ์ `S41` ในช่องค้นหาแล้วคลิก **Sable Ward**

Extract the ZIP and run `dbd-extract.exe`. Keep it running. If the browser does not open, visit `http://127.0.0.1:5678/` on the same PC. Use **TH / EN** at the top right to switch languages. If the catalog does not load, check [Settings](#windows-setup). Search for `S41` and click **Sable Ward**.

![หน้าเลือกตัวละคร มีปุ่มตั้งค่าด้านขวาบนและช่องค้นหาเหนือรูปตัวละคร / Character search and Settings](docs/images/characters.png)

### 2. Skin selection · เลือกสกิน

เลือกได้หนึ่งชิ้นต่อหมวด กดรูปเดิมซ้ำเพื่อยกเลิก เครื่องหมาย ✓ บอกหมวดที่เลือกแล้ว ตัวอย่างนี้เลือก **หัว ลำตัว ขา** ตรวจยอด 3 ชิ้นที่แถบล่าง แล้วกด **ถัดไป: ตรวจสอบไฟล์ →**

Pick one item per category. Click again to deselect. To follow the example, search for each ID below, select its card, then clear the search. Check the count at the bottom and click the red button to review the files.

| Head · หัว | Torso · ลำตัว | Legs · ขา |
| --- | --- | --- |
| `S41_Head01_01` | `S41_Torso015` | `S41_Legs006_01` |

![เครื่องหมายถูกสามหมวดและปุ่มตรวจสอบไฟล์ขวาล่าง / Three selected categories and the review button](docs/images/skins.png)

### 3. Export · ส่งออก

เลื่อนลงท้ายหน้าสรุป เว้นปลายทางว่างเพื่อสร้างโฟลเดอร์ใหม่ใน `exports` ติ๊ก PNG และ JSON ตามภาพ กด **แตกไฟล์ลงโฟลเดอร์** → **เปิดโฟลเดอร์** มองหาชื่อหลังคำว่า **Manifest** เก็บไฟล์ทั้งหมดไว้ด้วยกัน

Scroll to the bottom of the review. Leave the destination blank for a new folder under `exports`. Keep PNG and JSON checked, click the red export button, then open the folder. Keep the meshes and textures with the file listed beside **Manifest**.

![ผลส่งออก แสดงตำแหน่งไฟล์ manifest และคำเตือน / Export controls, manifest path and warnings](docs/images/export.png)

> **คำเตือน 4 รายการในภาพ** หมายถึงหาวัสดุบางรุ่นไม่เจอ โมเดลยังเข้า Blender ได้ แต่สีอาจต่างจากในเกม ตรวจผม เสื้อ และรองเท้าใน Material Preview
>
> **The four warnings** concern missing material variants. This example still imports, but some colours may fall back to defaults. Check the hair, shirt and boots in Material Preview.

### 4. Blender

1. **ติดตั้งครั้งแรก** เปิดใช้ `blender3d_import_psk_psa` ก่อน จากนั้นไปที่ **Edit → Preferences → Add-ons → เมนู ▾ → Install from Disk…** เลือก `blender-addon/dbd_skin_importer.py` แล้วเปิด **SKI Skin import Manifest** · [English installation steps](#blender-addon)
2. **เปิดแถบขวา** วางเมาส์บนพื้นที่ 3D กด **N** แล้วคลิกแท็บแนวตั้ง **DBD** ในภาพอยู่ล่างขวาของพื้นที่ 3D · Hover over the 3D Viewport, press **N** and choose the vertical **DBD** tab.
3. **นำเข้า** กด **Import Skin Manifest (.json)** ด้านบนของแถบ เลือก `S41_Sable Ward_3items.manifest.json` เพียงไฟล์เดียว · Click **Import Skin Manifest (.json)** and select the file ending in `.manifest.json`. The importer loads the parts together.
4. **ดูผล** กด **Z → Material Preview** เพื่อดูสี ดูชิ้นส่วนใน Outliner มุมขวาบน · Use **Z → Material Preview** for textures. The Outliner at the top right lists the imported parts under `DBD_S41_Sable Ward`.

![Sable Ward ใน Material Preview พร้อมแท็บ DBD และปุ่ม Import Skin Manifest / Blender sidebar and imported character](docs/images/blender.png)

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
