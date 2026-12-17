# SKI Skin Picker

[English](README.md) · **ภาษาไทย**　 / 　[ดาวน์โหลด Windows x64 · v2.0.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd-skin-picker-v2.0.0-win-x64.zip)　 / 　[Blender Add-on · v1.3.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd_skin_importer.py)

เลือกสกินจาก Dead by Daylight แล้วนำโมเดลพร้อมพื้นผิวเข้า Blender ผ่านไฟล์ Manifest ไฟล์เดียว

| ไฟล์ | ใช้ที่ไหน |
| --- | --- |
| `SKI Skin Picker.exe` | เปิดใน Windows เพื่อเลือกและส่งออกสกิน |
| `dbd_skin_importer.py` | ติดตั้งครั้งแรกใน Blender Preferences |
| `*.manifest.json` | สร้างหลังส่งออก เลือกในแท็บ SKI ของ Blender |

**เริ่มใช้งาน** · [ดาวน์โหลด](#download) · [เลือกและส่งออก](#export) · [นำเข้า Blender](#blender) · [แก้ปัญหา](#help)

ใช้ Blender 4.2 ขึ้นไป ภาพตัวอย่างเป็นเมนูอังกฤษใน Blender 4.5 คลิกรูปเพื่อขยาย

<a id="download"></a>

## ดาวน์โหลดและเปิดแอป

### 1. ดาวน์โหลด ZIP สำหรับ Windows

ใน **Assets** เลือก `dbd-skin-picker-v2.0.0-win-x64.zip` มี Add-on อยู่ในชุดแล้ว คลิกขวาที่ ZIP → **Extract All… → Extract**

![ดาวน์โหลด ZIP สำหรับ Windows](docs/images/download.png)

### 2. เปิด SKI

เปิด `SKI Skin Picker.exe` จากโฟลเดอร์ที่แตกแล้ว เปิดค้างไว้ระหว่างใช้งานผ่านเบราว์เซอร์ ส่วน `blender-addon` เก็บไฟล์สำหรับขั้น 7

![เปิด SKI](docs/images/app.png)

<a id="export"></a>

## เลือกและส่งออกสกิน

### 3. ค้นหา Sable Ward

กด **EN / TH** เพื่อใช้ภาษาไทย รอขึ้น **พร้อม** → พิมพ์ `S41` → คลิกรูป **Sable Ward** ถ้ารายการว่าง ดูวิธีตั้งค่าท้ายหน้า

![ค้นหา Sable Ward](docs/images/characters.png)

### 4. เลือกชุด

เลือก **ชุด → S41_outfit_006** หรือเลือกหัว ลำตัว และขาแยกชิ้น แล้วกด **ถัดไป: ตรวจสอบไฟล์**

![เลือกชุด](docs/images/skins.png)

### 5. ส่งออกโมเดลและพื้นผิว

เว้น **โฟลเดอร์ปลายทาง** ว่างเพื่อใช้ `exports` ติ๊กทั้ง **PNG** และ **JSON** → กด **แตกไฟล์ลงโฟลเดอร์** → **เปิดโฟลเดอร์**

![ส่งออกโมเดลและพื้นผิว](docs/images/export.png)

### 6. หาไฟล์ Manifest

หา **`S41_outfit_006.manifest.json`** ถ้าส่งออกหลายตัว ให้เปิดโฟลเดอร์ของแต่ละตัว เก็บโฟลเดอร์ `DeadByDaylight` และไฟล์ `.props.json` ไว้ข้าง Manifest ตามเดิม เพื่อให้ Add-on หาไฟล์ครบ

![หาไฟล์ Manifest](docs/images/manifest.png)

<a id="blender"></a>

## นำเข้า Blender

### 7. ติดตั้ง Add-on ใน Blender ครั้งแรก

ติดตั้งและเปิด [PSK importer](https://github.com/Befzz/blender3d_import_psk_psa) ก่อน จากนั้นไปที่ **Edit → Preferences → Add-ons → ▾ → Install from Disk…** เลือก `blender-addon/dbd_skin_importer.py` แล้วติ๊ก **SKI Skin import Manifest**

![ติดตั้ง Add-on ใน Blender ครั้งแรก](docs/images/addons.png)

### 8. นำเข้าตัวละคร

ชี้เมาส์ในหน้าต่าง 3D → กด **N** → แท็บ **SKI** ด้านขวา → **Import Skin Manifest (.json)** เลือก `.manifest.json` จากขั้น 6 แล้วกดปุ่มนำเข้าสีน้ำเงิน

![นำเข้าตัวละคร](docs/images/import.png)

### 9. ตรวจสีและชิ้นส่วน

กด **Z → Material Preview** เพื่อดูสี ตัวอย่าง Sable Ward นี้นำเข้าได้ 4 ชิ้น ถ้าจะเปลี่ยนชุด ให้ทำขั้น 3–6 และ 8 ซ้ำ

![ตรวจสีและชิ้นส่วน](docs/images/blender.png)

<a id="help"></a>

## แก้ปัญหา

- **เว็บไม่เปิด** → เปิด [SKI บนเครื่องนี้](http://127.0.0.1:5678/) ขณะโปรแกรมทำงาน
- **ไม่พบตัวละคร** → เปิด **ตั้งค่า** ตรวจโฟลเดอร์ Paks, ไฟล์ `.usmap` และคีย์ AES ของคุณ แล้วกด **บันทึกและโหลดใหม่**
- **สีเพี้ยน** → อัปเดตแอปและ Add-on คู่กัน ส่งออกลงโฟลเดอร์ใหม่ แล้วตรวจคำเตือนใต้ Manifest

[ประวัติรุ่น วิธีบิลด์ และข้อจำกัด](README.md#reference) · [สัญญาอนุญาต MIT](LICENSE)
