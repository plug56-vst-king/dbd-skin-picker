# SKI Skin Picker

Pick a Dead by Daylight skin → Export files → Open in Blender

**[Download for Windows 64-bit (v2.0.0)](https://github.com/plug56-vst-king/dbd-skin-picker/releases/latest)** · [ภาษาไทย](#ภาษาไทย)

Update the app and the bundled add-on together. Re-export to a fresh folder. Older screenshots show DBD instead of SKI.

### 1. Start the app

Unzip → Run `SKI Skin Picker.exe` → Keep it open. In the browser, click **TH / EN** at the top right for English.

### 2. Choose a character

Search by name or code. Try `S41` → Click **Sable Ward**.

![Character search above the portraits, language switch at the top right](docs/images/characters.png)

### 3. Pick your skins

Pick a full outfit or **Head → Torso → Legs** → Click **Next: review files** at the bottom right.

![Check marks show selected categories. Click a skin again to deselect it.](docs/images/skins.png)

### 4. Export files

Leave **Output folder** blank → Check **PNG + JSON** → **Export files** → **Open folder**.

Open each character’s folder for its `.manifest.json`. The SKI add-on also imports older combined files side by side.

![The Manifest line below the export button shows the filename](docs/images/export.png)

### 5. Blender

<details>
<summary>Missing the SKI tab? Install the add-ons</summary>

1. In Blender 4.2 or newer, install and enable `blender3d_import_psk_psa` first.
2. **Edit → Preferences → Add-ons → ▾ → Install from Disk…**
3. Select `blender-addon/dbd_skin_importer.py` from the ZIP → Enable **SKI Skin import Manifest**.

</details>

Hover over the 3D Viewport → Press **N** → **SKI** on the right → **Import Skin Manifest (.json)**.

Select the `.manifest.json` file → Press **Z → Material Preview** to see the colours.

![Import Skin Manifest in the DBD sidebar next to the imported Sable Ward model](docs/images/blender.png)

<details>
<summary>Browser won’t open, empty catalog or wrong colours?</summary>

- **No browser tab** → Open `http://127.0.0.1:5678/` on the PC running the app.
- **Empty catalog** → ⚙ Settings → Check your Paks folder, .usmap and AES key → Save and reload.
- **Wrong colours** → Keep the exported files together. Check the warnings below Manifest for missing materials.

</details>

---

## ภาษาไทย

เลือกสกิน Dead by Daylight → แตกไฟล์ → เปิดใน Blender

**[ดาวน์โหลด Windows 64-bit (v2.0.0)](https://github.com/plug56-vst-king/dbd-skin-picker/releases/latest)** · [English](#ski-skin-picker)

อัปเดตแอปและ Addon ใน ZIP พร้อมกัน แล้วส่งออกลงโฟลเดอร์ใหม่ ภาพเก่าใช้ชื่อ DBD ตอนนี้ใช้ SKI

### 1. เปิดแอป

แตก ZIP → เปิด `SKI Skin Picker.exe` ค้างไว้ → ใช้ต่อในเบราว์เซอร์

### 2. เลือกตัวละคร

พิมพ์ชื่อหรือรหัส เช่น `S41` → กดรูป **Sable Ward**

![ช่องค้นหาอยู่เหนือรูปตัวละคร ปุ่มตั้งค่าอยู่ขวาบน](docs/images/characters.png)

### 3. เลือกสกิน

เลือกชุดเต็ม หรือ **หัว → ลำตัว → ขา** → กด **ถัดไป: ตรวจสอบไฟล์** ขวาล่าง

![หมวดที่เลือกแล้วมีเครื่องหมายถูก กดรูปเดิมซ้ำเพื่อยกเลิก](docs/images/skins.png)

### 4. แตกไฟล์

เว้นช่องปลายทางว่าง → ติ๊ก **PNG + JSON** → กด **แตกไฟล์ลงโฟลเดอร์** → **เปิดโฟลเดอร์**

แยกไฟล์ `.manifest.json` ตามตัวละคร ส่วนไฟล์รวมเก่า เปิดด้วย SKI ได้ ตัวละครจะยืนข้างกัน

![ดูชื่อไฟล์ที่บรรทัด Manifest ใต้ปุ่มแตกไฟล์](docs/images/export.png)

### 5. Blender

<details>
<summary>ยังไม่มีแท็บ SKI? กดดูวิธีติดตั้ง</summary>

1. ใช้ Blender 4.2 ขึ้นไป → ติดตั้งและเปิด `blender3d_import_psk_psa` ก่อน
2. **Edit → Preferences → Add-ons → ▾ → Install from Disk…**
3. เลือก `blender-addon/dbd_skin_importer.py` จาก ZIP → เปิด **SKI Skin import Manifest**

</details>

ชี้เมาส์ในช่อง 3D → กด **N** → แท็บ **SKI** ด้านขวา → **Import Skin Manifest (.json)**

เลือกไฟล์ `.manifest.json` → กด **Z → Material Preview** เพื่อดูสี

![ปุ่ม Import Skin Manifest อยู่ด้านบนของแถบ DBD ข้างโมเดล Sable Ward](docs/images/blender.png)

<details>
<summary>เว็บไม่เปิด / ไม่เจอตัวละคร / สีเพี้ยน</summary>

- **เว็บไม่เปิด** → เปิด `http://127.0.0.1:5678/` บนเครื่องที่รันแอป
- **ไม่เจอตัวละคร** → ⚙ ตั้งค่า → ตรวจโฟลเดอร์ Paks, ไฟล์ .usmap และคีย์ AES ของคุณ → บันทึกและโหลดใหม่
- **สีเพี้ยน** → เก็บไฟล์ที่แตกไว้ด้วยกัน ตรวจคำเตือนใต้ Manifest ถ้าหาวัสดุไม่เจอ บางชิ้นจะใช้สีพื้นฐาน

</details>

<details>
<summary>v2.0.0 · Build · CLI · ข้อจำกัด / License</summary>

## What's new in v2.0.0

- **Game-table matching:** skin parts come from in-game customization/outfit tables first (item DB, outfit DB, blueprints), with filenames as fallback. 9,310 of 9,311 skins matched; material warnings 2,819 → 12.
- **Progress bars:** loading shows the current step and %; export shows `% · done/total` counted from real models, materials and manifests.
- **Manifest slots match the PSK:** only material slots used by active LOD0 sections are written, so slot numbers line up with the exported `.psk`.
- **Blender add-on v1.3.0:** `Blood Dirt Emissive` glow (`EM Color` × blue mask, `EM Intensity`), root/tip hair and beard colours from each skin's JSON, masked alpha from `MaskFromOtherPart`, and no materials created for unused slots.
- **อัปเดตหลัก v2.0.0:** จับคู่สกินจากตารางในเกม (ตรง 9,310/9,311) มี % ตอนเปิดและตอนแตกไฟล์ เลข slot ใน Manifest ตรงไฟล์ PSK และ Addon v1.3.0 รองรับแสงเรือง สีเคราไล่โคน-ปลาย และ Alpha แบบ Masked

## v1.4.0

- **Version-first & special skins (+146 skins fixed):** supports newer `*_V01_*` naming (K44, K45, S54, S55), bare `/Models/` meshes without `SKM_`, single-set plugin folder numbers, and legacy special IDs (`CV01–04`, `Peng`, `DG_01`, `OhmWrecker`, `Swift`, `Marth88`), while excluding `*_REF` preview meshes.
- **Hair alpha & V01 base heads:** fixes HairLibrary alpha masks (`ID RootTip Mask`) when diffuse isn't a height map, and attaches V01 base heads (`_V01_001_Head`) automatically for `_HAcc`-only survivor skins.
- **Cleaner warnings & UI:** removes all 124 redundant variant warnings, clearly labels icon-only entries (disabling Export when none have a 3D mesh), and fixes corrupted Thai slot warning text.
- **อัปเดตหลัก v1.4.0:** รองรับชื่อโมเดลแบบใหม่และรหัสพิเศษเพิ่ม 146 สกิน แก้ Alpha เส้นผมและใบหน้าพื้นฐานตัวละครรุ่นใหม่ ตัดคำเตือนซ้ำซ้อนเหลือ 0 แยกสกินเฉพาะไอคอนชัด และแก้ข้อความภาษาไทยเพี้ยน

## v1.3.0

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
& ".\SKI Skin Picker.exe" --help
& ".\SKI Skin Picker.exe" info
& ".\SKI Skin Picker.exe" search "S53" --limit 10
& ".\SKI Skin Picker.exe" export "<asset path>" --out "C:\Exports\DBD"
& ".\SKI Skin Picker.exe" sync-map
& ".\SKI Skin Picker.exe" ui --port 5678 --no-browser
```

## Limitations and license

Matching uses game tables first, then asset names; inspect warnings and output, especially recolours. Some older skins use A/B material names that do not match mesh slots and may need manual work. On `main`, exporting to a nonempty folder creates a new subfolder. With v1.3.0, choose a fresh folder to avoid overwriting files.

[MIT License](LICENSE). Neither the repository nor release contains AES keys, `.usmap` mappings or game assets. Use only game data you are entitled to access. This independent project is not affiliated with Behaviour Interactive.

### ข้อจำกัดและสิทธิ์

การจับคู่ใช้ตารางในเกมก่อน แล้วค่อยใช้ชื่อไฟล์ ควรตรวจ warnings และผลสกัด โดยเฉพาะสกินเปลี่ยนสี สกินเก่าบางชุดมีชื่อวัสดุ A/B ไม่ตรง slot อาจต้องแก้เอง รุ่น `main` สร้างโฟลเดอร์ย่อยใหม่เมื่อปลายทางมีไฟล์อยู่แล้ว ส่วน v1.3.0 ให้เลือกโฟลเดอร์ว่างเพื่อกันไฟล์ทับ

เผยแพร่ภายใต้ [MIT License](LICENSE) ไม่มี AES key, `.usmap` หรือไฟล์เกมใน repo และ release โปรดใช้เฉพาะข้อมูลเกมที่มีสิทธิ์ใช้งาน โปรเจกต์นี้เป็นอิสระและไม่เกี่ยวข้องกับ Behaviour Interactive

</details>
