# SKI Skin Picker

**English** · [ภาษาไทย](README.th.md)　 / 　[Download Windows x64 · v2.0.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.1/dbd-skin-picker-v2.0.1-win-x64.zip)　 / 　[Blender Add-on · v1.3.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.1/dbd_skin_importer.py)

[Settings tutorial](#setup) · [Mapping (.usmap) ↗](https://github.com/masusder/FModel-DbdMappings/tree/main/Mappings) · [Discord #faq ↗](https://discord.gg/EqpJYj5NbX)

Choose a Dead by Daylight outfit and bring its meshes and textures into Blender with one manifest.

| File | Where it goes |
| --- | --- |
| `SKI Skin Picker.exe` | Run on Windows to choose and export a skin |
| `dbd_skin_importer.py` | Install once in Blender Preferences |
| `*.manifest.json` | Created by SKI after export. Open it in Blender’s SKI tab |

**Guide** · [Download](#download) · [First launch](#setup) · [Choose & export](#export) · [Blender](#blender) · [Make a thumbnail](#thumbnail) · [Troubleshooting](#help)

**Before you start** · Use a Windows x64 PC with Dead by Daylight installed and [Blender 4.5.16 LTS · Windows MSI](https://download.blender.org/release/Blender4.5/blender-4.5.16-windows-x64.msi). SKI reads the local game files. Blender turns the exported model into a still image. The SKI ZIP includes one of the two required add-ons. Download the other in step 7.

Requires Blender 4.2 or newer. Screenshots use Blender 4.5. Click any image to enlarge it.

<a id="download"></a>

## Download & setup

### 1. Download the Windows ZIP

Under **Assets**, choose `dbd-skin-picker-v2.0.1-win-x64.zip`. The Blender add-on is included. Right-click the ZIP and choose **Extract All… → Extract**.

![Download the Windows ZIP](docs/images/download.png)

### 2. Start SKI

Run `SKI Skin Picker.exe` from the extracted folder. Keep it running while you use the browser. The `blender-addon` folder holds the file for step 7.

![Start SKI](docs/images/app.png)

<a id="setup"></a>

### First launch · Settings

If **Ready** shows a character count, skip to step 3. Otherwise open **⚙ Settings** and fill the fields from top to bottom.

1. **.usmap file (Mapping)** → This file tells SKI how to read the skin tables. Check the patch number on the game title screen. Open [GitHub → Mappings](https://github.com/masusder/FModel-DbdMappings/tree/main/Mappings) and choose the matching folder. For example, `10.2.2` is a live patch. Folders ending in `_ptb` are for the Public Test Build.
   - Click the file ending in `.usmap` → **Download raw file** (down arrow). Save it in a `mappings` folder beside the EXE. Create the folder if needed.
   - Click **Choose file** in Settings and pick the `.usmap` file, or right-click the file → **Copy as path** and paste the full path including the filename into SKI. Example after renaming the file → `C:\SKI\mappings\DBD-10.2.2.usmap`
2. **AES key** → This unlocks the game files. SKI ships with a built-in key, so you can leave it blank. If the game changes its key, paste the new one (check `#faq` in [Dead By Daylight Rendering on Discord](https://discord.gg/EqpJYj5NbX)).
3. **Paks folder** → Click **Choose folder** and pick `DeadByDaylight\Content\Paks`, or let **Auto detect** fill it in.
4. **UE version** → Use the value from **Auto detect** or keep the current value.
5. Click **Save and reload** → wait for **Ready** and a character count above zero. **Close** only closes the settings window.

**Auto detect** fills only the **Paks folder** and the **UE version** (it looks in Steam, Epic and game folders on this computer). It never touches the `.usmap` field: download the mapping from the GitHub link yourself, then click **Choose file** or paste the path.

**Load latest mapping** (beside **Choose file**) downloads the newest mapping listed on the [GitHub index](https://masusder.github.io/FModel-DbdMappings/index.json) into the `mappings` folder beside the EXE, checks it with the same reader SKI uses for mappings, and fills the `.usmap` field with it. It does not save or reload by itself: check that the version shown matches your game, then click **Save and reload**. The newest entry can be a PTB build. If a different file with the same name is already in `mappings`, the new file is saved under a name with a short hash so the mapping you are using stays untouched until you save. If the download fails or the file is broken, your previous file, field value and saved settings stay as they were.

**After a game update**, click **Load latest mapping** (or download a `.usmap` from the GitHub link above) and check the version, then click **Save and reload**. If the newest mapping is not the right patch for your game, pick the matching file from GitHub and click **Save and reload** instead. SKI downloads a mapping only when you click **Load latest mapping**, and applies it only when you click **Save and reload**.

Keep `dbd-extract.config.json` private. It can contain the saved key. Share only the error message when asking for help.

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

You need two add-ons. The PSK importer reads the 3D parts. SKI reads the manifest and connects those parts to their materials.

1. Download the [PSK importer ZIP for this walkthrough](https://github.com/Frutto-Hub/blender3d_import_psk_psa/archive/17c17064b85f8465cce3b2f1f6cabe6b6678ab4a.zip). Keep this ZIP compressed.
2. In Blender, open **Edit → Preferences → Add-ons → ▾ → Install from Disk…**. Select the PSK ZIP, search for **PSK** and enable **Import Unreal Skeleton Mesh**.
3. Repeat **Install from Disk…** with `blender-addon/dbd_skin_importer.py` from the extracted SKI folder. Enable **SKI Skin import Manifest**.
4. Start a new **General** scene. Select only the default cube and press **X → Delete**. Keep the camera and light. Save the project with **Ctrl+Shift+S**.

![Set up Blender once](docs/images/addons.png)

### 8. Import the character

Hover over the 3D Viewport and press **N**. Open **SKI → Import Skin Manifest (.json)**. Select the `.manifest.json` from step 6 and click the blue import button.

![Import the character](docs/images/import.png)

### 9. Check the result

Press **Z → Material Preview**. This example imports four meshes for Sable Ward. To try another outfit, repeat steps 3–6 and 8.

![Check the result](docs/images/blender.png)

<a id="thumbnail"></a>

## Make your first 16:9 thumbnail

### Frame the character

1. In **Output Properties → Format**, set **1920 × 1080** at **100%**. For a quick test, use **50%**.
2. In the 3D Viewport, select the torso and choose **View → Frame Selected**. Drag the middle mouse button to orbit, scroll to zoom and use **Shift + middle drag** to pan. Frame the face and shoulders on one side, leaving room for a title.
3. Choose **View → Align View → Align Active Camera to View** (**Ctrl+Alt+Numpad 0**). Only the area inside the camera frame renders. For fine adjustments, open **N → View → View Lock → Camera to View**, adjust the framing, then turn the lock off.
4. Optional pose · Save a copy first. Select the relevant armature in the Outliner, switch to **Pose Mode**, select a bone and press **R** to rotate. **Alt+R** clears that rotation. Return to **Object Mode**. If the outfit separates, undo and use the original pose for your first image.

### Light, render and save

1. Switch to **Z → Rendered** to check the actual scene lighting. Material Preview can use studio lights that disappear in the final render.
2. Select **Light** in the Outliner. In **Light Data Properties**, choose **Area**. Try **500 W** and **3 m** size as a starting point. Move it in front of the face, slightly above and to one side. Aim it at the face with **R**. Adjust power until skin details are visible.
3. For a cutout, enable **Render Properties → Film → Transparent**. For a solid background, leave it off and choose a **World Properties → Surface → Color**.
4. Restore **100%**, press **F12** and wait for the render. In the result window choose **Image → Save As**, select **PNG** and **RGBA** for transparency, then click **Save As Image**. **Ctrl+S** in the main window saves the editable `.blend` project separately.
5. Place the PNG on a 16:9 canvas in your image editor. Add a background behind the cutout and a short title in the empty space. Zoom out to phone size to check the face and title, then export the finished cover as JPG or PNG.

[Blender camera controls](https://docs.blender.org/manual/en/4.5/editors/3dview/navigate/camera_view.html)

<a id="help"></a>

## Troubleshooting

- **No SKI tab** → Hover over the 3D Viewport, press **N** and check both add-ons in step 7.
- **Missing model or textures** → Re-export with PNG and JSON enabled. Select the file ending in `.manifest.json`, keeping the whole export folder together.
- **Dark or empty render** → Check the camera frame with **Numpad 0**, then check the light in **Rendered** view.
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
