# SKI Skin Picker

[English](README.md) · **ภาษาไทย**　 / 　[ดาวน์โหลด Windows x64 · v2.0.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd-skin-picker-v2.0.0-win-x64.zip)　 / 　[Blender Add-on · v1.3.0](https://github.com/plug56-vst-king/dbd-skin-picker/releases/download/v2.0.0/dbd_skin_importer.py)

[คู่มือตั้งค่า](#setup) · [Mapping (.usmap) ↗](https://github.com/masusder/FModel-DbdMappings/tree/main/Mappings) · [Discord #faq ↗](https://discord.gg/EqpJYj5NbX)

เลือกสกินจาก Dead by Daylight แล้วนำโมเดลพร้อมพื้นผิวเข้า Blender ผ่านไฟล์ Manifest ไฟล์เดียว

| ไฟล์ | ใช้ที่ไหน |
| --- | --- |
| `SKI Skin Picker.exe` | เปิดใน Windows เพื่อเลือกและส่งออกสกิน |
| `dbd_skin_importer.py` | ติดตั้งครั้งแรกใน Blender Preferences |
| `*.manifest.json` | สร้างหลังส่งออก เลือกในแท็บ SKI ของ Blender |

**เริ่มใช้งาน** · [ดาวน์โหลด](#download) · [ตั้งค่าครั้งแรก](#setup) · [เลือกและส่งออก](#export) · [นำเข้า Blender](#blender) · [ทำภาพปก](#thumbnail) · [แก้ปัญหา](#help)

**ก่อนเริ่ม** · ใช้ Windows x64 ที่ติดตั้ง Dead by Daylight และ [Blender 4.5.16 LTS · Windows MSI](https://download.blender.org/release/Blender4.5/blender-4.5.16-windows-x64.msi) ไว้แล้ว SKI อ่านไฟล์เกมในเครื่อง ส่วน Blender ใช้จัดฉากและสร้างภาพนิ่ง ใน ZIP มี Add-on ของ SKI ส่วนตัวอ่าน PSK ดาวน์โหลดในขั้น 7

ใช้ Blender 4.2 ขึ้นไป ภาพตัวอย่างเป็นเมนูอังกฤษใน Blender 4.5 คลิกรูปเพื่อขยาย

<a id="download"></a>

## ดาวน์โหลดและเปิดแอป

### 1. ดาวน์โหลด ZIP สำหรับ Windows

ใน **Assets** เลือก `dbd-skin-picker-v2.0.0-win-x64.zip` มี Add-on อยู่ในชุดแล้ว คลิกขวาที่ ZIP → **Extract All… → Extract**

![ดาวน์โหลด ZIP สำหรับ Windows](docs/images/download.png)

### 2. เปิด SKI

เปิด `SKI Skin Picker.exe` จากโฟลเดอร์ที่แตกแล้ว เปิดค้างไว้ระหว่างใช้งานผ่านเบราว์เซอร์ ส่วน `blender-addon` เก็บไฟล์สำหรับขั้น 7

![เปิด SKI](docs/images/app.png)

<a id="setup"></a>

### ตั้งค่า SKI ครั้งแรก

ถ้าขึ้น **พร้อม** และเห็นตัวละครแล้ว ไปขั้น 3 ได้เลย ถ้ายัง ให้เปิด **⚙ ตั้งค่า** แล้วไล่จากบนลงล่าง เก็บค่าเดิมที่ถูกต้องไว้

1. **โฟลเดอร์ Paks** → ใน Steam คลิกขวา Dead by Daylight → **Manage → Browse local files** ถ้าใช้ Epic ให้เปิดโฟลเดอร์ที่ติดตั้งเกม เข้า `DeadByDaylight\Content\Paks` คลิกแถบที่อยู่ใน Explorer แล้วคัดลอกมาวางทั้งโฟลเดอร์
2. **AES key** → ใช้เปิดไฟล์เกม ดูคำแนะนำที่ [Discord Rendering → #faq](https://discord.gg/EqpJYj5NbX) วางคีย์ที่คุณมีสิทธิ์ใช้กับเกมรุ่นนี้ ถ้าเคยบันทึกแล้วให้เว้นว่าง
3. **ตำแหน่ง usmap** → ไฟล์นี้บอก SKI ว่าจะอ่านตารางสกินยังไง ดูเลขแพตช์บนหน้าเปิดเกม แล้วเข้า [GitHub → Mappings](https://github.com/masusder/FModel-DbdMappings/tree/main/Mappings) เลือกโฟลเดอร์เลขเดียวกัน เช่น `10.2.2` สำหรับเกมปกติ ส่วน `_ptb` ท้ายชื่อโฟลเดอร์ใช้สำหรับเซิร์ฟเวอร์ทดสอบ
   - คลิกไฟล์ที่ลงท้ายด้วย `.usmap` → **Download raw file** (ลูกศรลง) → เก็บไว้ในโฟลเดอร์ `mappings` ข้าง EXE สร้างโฟลเดอร์นี้ได้ถ้ายังไม่มี
   - คลิกขวาไฟล์ → **Copy as path** → วางในช่อง usmap ให้ครบถึงชื่อไฟล์ ลบเครื่องหมาย `"` หัวท้าย ตัวอย่างหลังเปลี่ยนชื่อไฟล์ `C:\SKI\mappings\DBD-10.2.2.usmap`
4. **เวอร์ชัน UE** → ใช้ค่าเดิมที่ SKI ใส่ให้ ช่องนี้คือรุ่นของ Unreal Engine ส่วนช่อง **แพตช์เกม** จะโผล่เฉพาะตอนที่ยังไม่ได้วางไฟล์ `.usmap` (ให้ SKI ดาวน์โหลด mapping เอง) ให้ใส่เลขจากหน้าเปิดเกม
5. กด **บันทึกและโหลดใหม่** → รอขึ้น **พร้อม** และเห็นจำนวนตัวละครมากกว่า 0

**หลังเกมอัปเดต** ให้เช็กเลขแพตช์แล้วทำข้อ 3 อีกครั้ง ถ้ายังไม่มีไฟล์ตรงรุ่น ให้รอชุมชนอัปเดต ปุ่ม **Sync .usmap ล่าสุด** ใน v2.0.0 อาจดึงไฟล์ทดสอบมาได้ ถ้าใส่ที่อยู่ไฟล์เองแล้วให้กดบันทึกได้เลย

เก็บ `dbd-extract.config.json` ไว้ส่วนตัว เพราะไฟล์นี้อาจมีคีย์ที่บันทึกไว้ เวลาขอความช่วยเหลือให้ส่งเฉพาะข้อความผิดพลาด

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

ใช้ Add-on สองตัว ตัวอ่าน PSK เปิดชิ้นส่วนโมเดล 3D ส่วน SKI อ่าน Manifest เพื่อประกอบชิ้นส่วนและใส่วัสดุ

1. ดาวน์โหลด [PSK importer ที่ใช้ในตัวอย่าง](https://github.com/Frutto-Hub/blender3d_import_psk_psa/archive/17c17064b85f8465cce3b2f1f6cabe6b6678ab4a.zip) เก็บเป็น ZIP ไว้ทั้งไฟล์
2. ใน Blender เปิด **Edit → Preferences → Add-ons → ▾ → Install from Disk…** เลือก ZIP ของ PSK ค้นหา **PSK** แล้วติ๊ก **Import Unreal Skeleton Mesh**
3. กด **Install from Disk…** อีกครั้ง เลือก `blender-addon/dbd_skin_importer.py` ในโฟลเดอร์ SKI ที่แตกแล้ว ติ๊ก **SKI Skin import Manifest**
4. เริ่มฉากใหม่แบบ **General** เลือกเฉพาะลูกบาศก์กลางฉาก กด **X → Delete** เก็บกล้องกับไฟไว้ กด **Ctrl+Shift+S** เพื่อบันทึกโปรเจกต์

![ติดตั้ง Add-on ใน Blender ครั้งแรก](docs/images/addons.png)

### 8. นำเข้าตัวละคร

ชี้เมาส์ในหน้าต่าง 3D → กด **N** → แท็บ **SKI** ด้านขวา → **Import Skin Manifest (.json)** เลือก `.manifest.json` จากขั้น 6 แล้วกดปุ่มนำเข้าสีน้ำเงิน

![นำเข้าตัวละคร](docs/images/import.png)

### 9. ตรวจสีและชิ้นส่วน

กด **Z → Material Preview** เพื่อดูสี ตัวอย่าง Sable Ward นี้นำเข้าได้ 4 ชิ้น ถ้าจะเปลี่ยนชุด ให้ทำขั้น 3–6 และ 8 ซ้ำ

![ตรวจสีและชิ้นส่วน](docs/images/blender.png)

<a id="thumbnail"></a>

## ทำภาพปก 16:9 ใบแรก

### จัดมุมกล้อง

1. เปิด **Output Properties → Format** ตั้ง **1920 × 1080** ที่ **100%** ถ้าลองเรนเดอร์ดูก่อน ใช้ **50%** ได้
2. ในหน้าต่าง 3D เลือกลำตัว → **View → Frame Selected** กดล้อเมาส์ค้างแล้วลากเพื่อหมุนมุมมอง หมุนล้อเพื่อซูม กด **Shift + ลากล้อเมาส์** เพื่อเลื่อนภาพ จัดหน้าและไหล่ไว้ฝั่งหนึ่ง เผื่อที่อีกฝั่งไว้ใส่ชื่อคลิป
3. เลือก **View → Align View → Align Active Camera to View** หรือ **Ctrl+Alt+Numpad 0** ภาพจริงจะอยู่ในกรอบกล้อง ถ้าจะขยับเพิ่ม เปิด **N → View → View Lock → Camera to View** จัดมุมเสร็จแล้วปิดล็อก
4. ถ้าอยากเปลี่ยนท่า ให้เซฟสำเนาก่อน เลือกโครงกระดูกของชิ้นนั้นในรายการวัตถุขวาบน → **Pose Mode** → เลือกกระดูก → กด **R** เพื่อหมุน หรือ **Alt+R** เพื่อล้างการหมุน กลับ **Object Mode** ถ้าชุดแยกจากตัว กดย้อนกลับแล้วใช้ท่าเดิมทำภาพแรก

### จัดไฟ เรนเดอร์ และเซฟรูป

1. กด **Z → Rendered** เพื่อดูแสงจริงในฉาก เพราะ **Material Preview** อาจใช้แสงสตูดิโอที่หายไปตอนเรนเดอร์
2. เลือก **Light** ในรายการวัตถุขวาบน → **Light Data Properties → Area** ลองเริ่มที่ **500 W** ขนาด **3 m** กด **G** ย้ายไฟมาเยื้องด้านหน้า สูงกว่าใบหน้าเล็กน้อย กด **R** หันไฟเข้าหาตัวละคร ปรับกำลังไฟจนเห็นรายละเอียดใบหน้า
3. ถ้าจะตัดตัวละครไปวางบนฉากอื่น เปิด **Render Properties → Film → Transparent** ถ้าอยากได้พื้นสีเรียบ ปิดตัวเลือกนี้แล้วเลือกสีที่ **World Properties → Surface → Color**
4. ปรับกลับเป็น **100%** กด **F12** รอภาพเสร็จ ในหน้าผลลัพธ์กด **Image → Save As** เลือก **PNG** และ **RGBA** เพื่อเก็บความโปร่งใส แล้วกด **Save As Image** กลับหน้าหลักกด **Ctrl+S** เก็บไฟล์โปรเจกต์ `.blend` ไว้แก้ต่อ
5. เปิดโปรแกรมแต่งภาพ สร้างงาน 16:9 วาง PNG แล้วใส่ฉากหลังไว้ชั้นล่าง พิมพ์ชื่อคลิปสั้น ๆ ตรงพื้นที่ว่าง ย่อดูขนาดจอมือถือว่าเห็นหน้าและอ่านชื่อออก แล้วส่งออกปกเป็น JPG หรือ PNG

[คู่มือควบคุมกล้อง Blender](https://docs.blender.org/manual/en/4.5/editors/3dview/navigate/camera_view.html)

<a id="help"></a>

## แก้ปัญหา

- **ไม่เจอแท็บ SKI** → ชี้เมาส์ในหน้าต่าง 3D กด **N** แล้วตรวจ Add-on ทั้งสองตัวตามขั้น 7
- **โมเดลหรือพื้นผิวหาย** → ส่งออกใหม่โดยติ๊ก PNG และ JSON เลือกไฟล์ที่ลงท้ายด้วย `.manifest.json` และเก็บไฟล์ที่ส่งออกไว้ด้วยกันทั้งโฟลเดอร์
- **ภาพมืดหรือไม่เจอตัวละคร** → กด **Numpad 0** ดูกรอบกล้อง แล้วตรวจไฟในโหมด **Rendered**
- **เว็บไม่เปิด** → เปิด [SKI บนเครื่องนี้](http://127.0.0.1:5678/) ขณะโปรแกรมทำงาน
- **ไม่พบตัวละคร** → เปิด **ตั้งค่า** ตรวจโฟลเดอร์ Paks, ไฟล์ `.usmap` และคีย์ AES ของคุณ แล้วกด **บันทึกและโหลดใหม่**
- **สีเพี้ยน** → อัปเดตแอปและ Add-on คู่กัน ส่งออกลงโฟลเดอร์ใหม่ แล้วตรวจคำเตือนใต้ Manifest

[ประวัติรุ่น วิธีบิลด์ และข้อจำกัด](README.md#reference) · [สัญญาอนุญาต MIT](LICENSE)
