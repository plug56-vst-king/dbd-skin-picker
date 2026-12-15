# DBD Skin Picker & Extractor

A local, three-step skin picker and CLI extractor powered by CUE4Parse. Browse characters and skin icons from your own Dead by Daylight installation, copy asset paths, and export meshes (`.psk`/`.pskx`), textures (`.png`), properties and a `manifest.json`. One tested game installation contained 100 characters and 9,295 skin items; counts depend on your game files and mappings.

## Windows download and setup

1. Download `dbd-skin-picker-v1.2.0-win-x64.zip` from [GitHub Releases](https://github.com/plug56-vst-king/dbd-skin-picker/releases).
2. Extract the zip to a writable folder and run `dbd-extract.exe`. The local page opens in your browser. Keep the program running while using it.
3. Select a character, select one item per category, then review paths and export or copy them.

If FModel is configured for Dead by Daylight, the app attempts to read its Paks path, AES key and mapping automatically. Otherwise, v1.1.0 searches common Steam and Epic game folders and downloads the latest .usmap on first launch when available. Enter your own AES key in **Settings**. If detection or download fails, enter the Paks folder or use **Sync .usmap** manually. The key is stored in a local config file next to the executable. First-time mapping and compression library downloads require internet. A compatible game installation, key and mapping are required.

Select skins across multiple characters and export them together into separate character folders.

## CLI

```powershell
.\dbd-extract.exe --help
.\dbd-extract.exe info
.\dbd-extract.exe search "S53" --limit 10
.\dbd-extract.exe export "<asset path>" --out "C:\Exports\DBD"
.\dbd-extract.exe sync-map
.\dbd-extract.exe ui --port 5678 --no-browser
```

Matching skin icons to models uses filename patterns and may miss a variant or match an unintended asset. Review the listed paths and warnings before export; materials or colours may require manual work. The repository and release do not include AES keys, mappings or game assets. Only use game data you are entitled to access. This is an independent project, not affiliated with Behaviour Interactive.


## ภาษาไทย

เลือกสกินข้ามหลายตัวละครและส่งออกพร้อมกันโดยแยกโฟลเดอร์ย่อยตามตัวละครได้

ตัวช่วยเลือกและแตกไฟล์สกิน Dead by Daylight แบบ 3 ขั้นตอน: เลือกตัวละคร → เลือกสกินทีละส่วน → ตรวจสอบ path แล้วก๊อปหรือแตกไฟล์ `.psk`, เท็กซ์เจอร์ `.png` และ `manifest.json` ลงโฟลเดอร์ พร้อมโหมด CLI ในตัวเดียวกัน จำนวนตัวละครและสกินขึ้นอยู่กับไฟล์เกมและ mapping ในเครื่อง

ดาวน์โหลดไฟล์ ZIP จาก [GitHub Releases](https://github.com/plug56-vst-king/dbd-skin-picker/releases) แตกไฟล์แล้วเปิด `dbd-extract.exe` แอพจะลองค้นหาเกม Steam/Epic และดาวน์โหลด .usmap ล่าสุดให้อัตโนมัติเมื่อเปิดครั้งแรก หากมี FModel แอพจะลองอ่านค่าจาก FModel หากไม่มี FModel ให้วาง AES key ใน Settings แล้วกดบันทึก หากค้นหาเกมหรือดาวน์โหลดไม่สำเร็จ ให้ระบุโฟลเดอร์ Paks หรือกด Sync .usmap ด้วยตนเอง การดาวน์โหลด mapping และไลบรารีบีบอัดครั้งแรกต้องใช้อินเทอร์เน็ต

ระบบจับคู่โมเดลจากชื่อไฟล์ โปรดตรวจสอบรายการไฟล์และคำเตือนก่อนแตกไฟล์ โดยเฉพาะสกินรีคัลเลอร์ รีโพและไฟล์ปล่อยนี้ไม่มี AES key, mapping หรือไฟล์เกมใดๆ เป็นโปรเจกต์อิสระ ไม่เกี่ยวข้องกับ Behaviour Interactive
