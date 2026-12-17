# SKI Skin Picker

**English** · [ภาษาไทย](README.th.md)　 / 　[Download Windows x64 · v2.0.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd-skin-picker-v2.0.0-win-x64.zip)　 / 　[Blender Add-on · v1.3.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd_skin_importer.py)

Choose a Dead by Daylight outfit and bring its meshes and textures into Blender with one manifest.

| File | Where it goes |
| --- | --- |
| `SKI Skin Picker.exe` | Run on Windows to choose and export a skin |
| `dbd_skin_importer.py` | Install once in Blender Preferences |
| `*.manifest.json` | Created by SKI after export. Open it in Blender’s SKI tab |

**Guide** · [Download](#download) · [Choose & export](#export) · [Blender](#blender) · [Troubleshooting](#help)

Requires Blender 4.2 or newer. Screenshots use Blender 4.5. Click any image to enlarge it.

<a id="download"></a>

## Download & setup

### 1. Download the Windows ZIP

Under **Assets**, choose `dbd-skin-picker-v2.0.0-win-x64.zip`. The Blender add-on is included. Right-click the ZIP and choose **Extract All… → Extract**.

![Download the Windows ZIP](docs/images/download.png)

### 2. Start SKI

Run `SKI Skin Picker.exe` from the extracted folder. Keep it running while you use the browser. The `blender-addon` folder holds the file for step 7.

![Start SKI](docs/images/app.png)

<a id="export"></a>

## Choose & export

### 3. Find Sable Ward

Click **TH / EN** for English. Wait for **Ready**, then search for `S41` and click **Sable Ward**. If the list is empty, check the setup notes below.

![Find Sable Ward](docs/images/characters.png)

### 4. Pick an outfit

Click **Outfit → S41_outfit_006**. For a custom look, pick **Head**, **Torso** and **Legs** individually. Click **Next: review files**.

![Pick an outfit](docs/images/skins.png)

### 5. Export the files

Leave **Output folder** blank to use `exports`. Check **Include PNG textures** and **Include JSON properties**. Click **Export files**, then **Open folder**.

![Export the files](docs/images/export.png)

### 6. Find the manifest

Look for **`S41_outfit_006.manifest.json`**. For multiple characters, open each character’s folder. Keep `DeadByDaylight` and the `.props.json` files beside the manifest so the importer can find the assets.

![Find the manifest](docs/images/manifest.png)

<a id="blender"></a>

## Import into Blender

### 7. Set up Blender once

Install and enable the [PSK importer](https://github.com/Befzz/blender3d_import_psk_psa) first. In **Edit → Preferences → Add-ons → ▾ → Install from Disk…**, select `blender-addon/dbd_skin_importer.py`. Enable **SKI Skin import Manifest**.

![Set up Blender once](docs/images/addons.png)

### 8. Import the character

Hover over the 3D Viewport and press **N**. Open **SKI → Import Skin Manifest (.json)**. Select the `.manifest.json` from step 6 and click the blue import button.

![Import the character](docs/images/import.png)

### 9. Check the result

Press **Z → Material Preview**. This example imports four meshes for Sable Ward. To try another outfit, repeat steps 3–6 and 8.

![Check the result](docs/images/blender.png)

<a id="help"></a>

## Troubleshooting

- **No browser tab** → Open [SKI on this PC](http://127.0.0.1:5678/) while the app is running.
- **Empty catalog** → Open **Settings**, check your Paks folder, `.usmap` and AES key, then choose **Save and reload**.
- **Wrong colors** → Update the app and add-on together, export to a fresh folder and check the warnings below Manifest.

<a id="reference"></a>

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
