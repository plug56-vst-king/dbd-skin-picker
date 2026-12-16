# DBD Skin Picker

เลือกสกิน Dead by Daylight → แตกไฟล์ → เปิดใน Blender

**[⬇ ดาวน์โหลด Windows 64-bit (.zip)](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v1.3.0/dbd-skin-picker-v1.3.0-win-x64.zip)** · [ไปที่ Blender](#5-blender) · [English](#english)

### 1. เปิดแอป

แตก ZIP → เปิด `dbd-extract.exe` ค้างไว้ → ใช้ต่อในเบราว์เซอร์

### 2. เลือกตัวละคร

พิมพ์ชื่อหรือรหัส เช่น `S41` → กดรูป **Sable Ward**

![ช่องค้นหาอยู่เหนือรูปตัวละคร ปุ่มตั้งค่าอยู่ขวาบน](docs/images/characters.png)

### 3. เลือกสกิน

เลือก **หัว → ลำตัว → ขา** อย่างละชิ้น → กด **ถัดไป: ตรวจสอบไฟล์** ขวาล่าง

![หมวดที่เลือกแล้วมีเครื่องหมายถูก กดรูปเดิมซ้ำเพื่อยกเลิก](docs/images/skins.png)

### 4. แตกไฟล์

เว้นช่องปลายทางว่าง → ติ๊ก **PNG + JSON** → กด **แตกไฟล์ลงโฟลเดอร์** → **เปิดโฟลเดอร์**

จำชื่อไฟล์ท้าย `.manifest.json` ไว้ใช้ใน Blender

![ดูชื่อไฟล์ที่บรรทัด Manifest ใต้ปุ่มแตกไฟล์](docs/images/export.png)

### 5. Blender

<details>
<summary>ยังไม่มีแท็บ DBD? กดดูวิธีติดตั้ง</summary>

1. ใช้ Blender 4.2 ขึ้นไป → ติดตั้งและเปิด `blender3d_import_psk_psa` ก่อน
2. **Edit → Preferences → Add-ons → ▾ → Install from Disk…**
3. เลือก `blender-addon/dbd_skin_importer.py` จาก ZIP → เปิด **SKI Skin import Manifest**

</details>

ชี้เมาส์ในช่อง 3D → กด **N** → แท็บ **DBD** ด้านขวา → **Import Skin Manifest (.json)**

เลือกไฟล์ `.manifest.json` → กด **Z → Material Preview** เพื่อดูสี

![ปุ่ม Import Skin Manifest อยู่ด้านบนของแถบ DBD ข้างโมเดล Sable Ward](docs/images/blender.png)

<details>
<summary>เว็บไม่เปิด / ไม่เจอตัวละคร / สีเพี้ยน</summary>

- **เว็บไม่เปิด** → เปิด `http://127.0.0.1:5678/` บนเครื่องที่รันแอป
- **ไม่เจอตัวละคร** → ⚙ ตั้งค่า → ตรวจโฟลเดอร์ Paks, ไฟล์ .usmap และคีย์ AES ของคุณ → บันทึกและโหลดใหม่
- **สีเพี้ยน** → เก็บไฟล์ที่แตกไว้ด้วยกัน ตรวจคำเตือนใต้ Manifest ถ้าหาวัสดุไม่เจอ บางชิ้นจะใช้สีพื้นฐาน

</details>

### English

<details>
<summary>Windows setup & Blender import</summary>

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

</details>

<details>
<summary>v1.3.0 · Build · CLI · ข้อจำกัด / License</summary>

## What's new in v1.3.0

- Mesh-driven material slot resolution and `materialOverrides` in manifest schema 2.
- ActorX `.psk` export without bone sockets (`ESocketFormat.None`), matching FModel's socket setting for skeleton-fusing workflows.
- Named manifests: `<itemId>.manifest.json`, `<code>_<name>_<N>items.manifest.json`, or `DBD_<N>chars_<N>items.manifest.json`.
- TH/EN web interface with language saved locally, and a fix for cross-character DLC folders such as Aurora (The Twins and Élodie).
- Blender addon: **SKI Skin import Manifest**.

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

### ข้อจำกัดและสิทธิ์

การจับคู่ใช้ชื่อไฟล์ ควรตรวจ warnings และผลสกัด โดยเฉพาะสกินเปลี่ยนสี สกินเก่าบางชุดมีชื่อวัสดุ A/B ไม่ตรง slot อาจต้องแก้เอง การส่งออกหลายรายการที่มีตัวละครและจำนวนชิ้นเท่ากันจะใช้ชื่อ manifest ซ้ำ และการส่งออกชื่อหรือ asset ซ้ำลงโฟลเดอร์เดิมอาจทับไฟล์เก่า หากต้องเก็บแยกให้ใช้คนละโฟลเดอร์

เผยแพร่ภายใต้ [MIT License](LICENSE) ไม่มี AES key, `.usmap` หรือไฟล์เกมใน repo และ release โปรดใช้เฉพาะข้อมูลเกมที่มีสิทธิ์ใช้งาน โปรเจกต์นี้เป็นอิสระและไม่เกี่ยวข้องกับ Behaviour Interactive

</details>
