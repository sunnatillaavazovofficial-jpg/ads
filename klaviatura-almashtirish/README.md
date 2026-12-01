# Klaviatura tugmalarini almashtirish (Windows)

Bu dastur kompyuteringizdagi istalgan tugmani boshqa tugmaga aylantiradi
(masalan, **Caps Lock → Ctrl**, **A ↔ B**, Windows tugmasini o'chirib qo'yish va hokazo).
Barcha o'zgarishlarni bitta tugma bilan **asl holatiga qaytarish** mumkin.

- Windows 10 va Windows 11 da ishlaydi (Windows 7/8 da ham), hech narsa o'rnatish shart emas.
- Fon rejimida ishlab turmaydi: o'zgarish Windows'ning o'ziga yoziladi, shuning uchun
  barcha dasturlarda, o'yinlarda va hatto parol kiritish oynasida ham ishlaydi.
- Kompyuterdagi barcha foydalanuvchilar va unga ulangan barcha klaviaturalar uchun amal qiladi.

## Yuklab olish

`dist` papkasidagi ikkita fayl kerak:

| Fayl | Nima uchun |
|---|---|
| `dist/KlaviaturaAlmashtirish.exe` | Dasturning o'zi |
| `dist/Asl-holatga-qaytarish.reg` | Favqulodda holat uchun: dasturisiz ham hammasini asl holatga qaytaradi |

> **Windows ogohlantirsa:** dastur raqamli imzoga ega bo'lmagani uchun
> "Windows protected your PC" oynasi chiqishi mumkin. **More info (Подробнее)** →
> **Run anyway (Выполнить в любом случае)** ni bosing.
> Dastur administrator huquqini so'raydi: **Ha (Yes)** ni bosing.

## Qanday ishlatiladi

Dastur qorong'i, zamonaviy ko'rinishda. Chap tomondagi dumaloq tugmalar bo'limlarni ochadi:

| Belgi | Bo'lim |
|---|---|
| Uy | **Almashtirishlar**: har bir almashtirish alohida karta, o'ngda ularning soni va holati |
| + | **Yangi almashtirish** |
| Papka | **Profillar**: sozlamani faylga saqlash va fayldan ochish |
| Aylana strelka | **Orqaga qaytarish** |
| i | **Yordam** |

1. `KlaviaturaAlmashtirish.exe` ni ishga tushiring.
2. Chapdagi **+** tugmasini bosing (yoki bosh sahifadagi «Yangi almashtirish» kartasini).
3. **1-qadam, «Men bosadigan tugma»**: **«Tugmani bosib aniqlash»** ni bosib klaviaturada
   o'sha tugmani bosing yoki **«Ro'yxatdan tanlash»** orqali nomini yozib qidiring.
4. **2-qadam, «U nima bo'lib ishlasin»**: endi u qaysi tugma vazifasini bajarishini tanlang.
   Tugmani butunlay o'chirib qo'yish uchun ro'yxatdan **«[O'chirilgan]»** ni tanlang.
5. Ikki tugmaning o'rnini almashtirmoqchi bo'lsangiz, **«Ikkala tugmani o'zaro almashtirish»**
   ni yoqing.
6. **«Ro'yxatga qo'shish»** ni bosing. Yangi karta «Yangi» belgisi bilan paydo bo'ladi.
7. Bosh sahifada **«Saqlash va qo'llash»** ni bosing.
8. **Kompyuterni qayta ishga tushiring.** O'zgarishlar faqat qayta ishga tushirilgandan keyin
   kuchga kiradi (dastur buni o'zi taklif qiladi).

## Orqaga qaytarish

- **Hammasini qaytarish:** **Orqaga qaytarish** bo'limi → **«Asl holatga qaytarish»** →
  kompyuterni qayta ishga tushiring. Klaviatura zavod holatiga qaytadi.
- **Saqlanmagan o'zgarishlarni bekor qilish:** **Orqaga qaytarish** → **«O'zgarishlarni bekor qilish»**.
- **Bitta almashtirishni olib tashlash:** bosh sahifada kartadagi savat belgisini bosing
  (yoki kartani tanlab **Delete** ni bosing) → **«Saqlash va qo'llash»** → qayta ishga tushiring.
- **Profillar:** **«Faylga saqlash»** joriy ro'yxatni `.reg` faylga yozadi, **«Fayldan ochish»**
  uni qayta yuklaydi. Shu tariqa bir nechta sozlamani saqlab, istalgan vaqtda almashtirib turasiz.
- **Dastur ochilmasa yoki klaviatura bilan muammo bo'lsa:** `Asl-holatga-qaytarish.reg`
  faylini ikki marta bosing → **Ha (Yes)** → kompyuterni qayta ishga tushiring.

## Bilish kerak bo'lgan cheklovlar

- **Fn** tugmasini almashtirib bo'lmaydi: u klaviaturaning o'zida ishlaydi, Windows uni ko'rmaydi.
- **Pause/Break** tugmasini ham almashtirib bo'lmaydi.
- Tugma nomlari ingliz (QWERTY) joylashuvi bo'yicha yozilgan. Masalan, ruscha klaviaturadagi
  «Ф» tugmasi ro'yxatda «A» deb ko'rinadi, chunki u o'sha joyda turadi.
- Tugma allaqachon almashtirilgan bo'lsa, **«Tugmani bosib aniqlash»** uning *yangi*
  vazifasini ko'rsatadi. Bunday holda tugmani ro'yxatdan tanlang.
- **«Tugmani bosib aniqlash»** oynasi ochiq turganda bosilgan tugma boshqa dasturlarga
  yetib bormaydi. Oyna yopilishi bilan bu kuzatuv to'xtaydi.

## Texnik ma'lumot

Dastur Windows'ning standart `Scancode Map` sozlamasini yozadi:
`HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Keyboard Layout`.
«Asl holatga qaytarish» shu qiymatni o'chiradi, boshqa hech narsaga tegmaydi.

Manba kodi `src/` papkasida (C#, .NET Framework 4.8; interfeys `src/Ui/` da). O'zingiz yig'moqchi bo'lsangiz:

```bash
dotnet build -c Release
```
