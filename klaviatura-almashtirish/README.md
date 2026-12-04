# Klaviatura tugmalarini almashtirish (Windows)

Bu dastur kompyuteringizdagi istalgan tugmani boshqa tugmaga aylantiradi
(masalan, **Caps Lock → Ctrl**, **A ↔ B**, Windows tugmasini o'chirib qo'yish va hokazo).
Barcha o'zgarishlarni bitta tugma bilan **asl holatiga qaytarish** mumkin.

- Windows 10 va Windows 11 da ishlaydi (Windows 7/8 da ham), hech narsa o'rnatish shart emas.
- Fon rejimida ishlab turmaydi: o'zgarish Windows'ning o'ziga yoziladi, shuning uchun
  barcha dasturlarda, o'yinlarda va hatto parol kiritish oynasida ham ishlaydi.
- Kompyuterdagi barcha foydalanuvchilar va unga ulangan barcha klaviaturalar uchun amal qiladi.

## Yuklab olish

`dist` papkasidagi fayllar:

| Fayl | Nima uchun |
|---|---|
| `dist/KlaviaturaAlmashtirish.exe` | Dasturning o'zi |
| `dist/Asl-holatga-qaytarish.reg` | Favqulodda holat uchun: dasturisiz ham hammasini asl holatga qaytaradi |
| `dist/Ins-PrintScreen.reg` | Tayyor sozlama: **Ins** tugmasi **Print Screen** bo'lib ishlaydi (dasturisiz) |

> **Windows ogohlantirsa:** dastur raqamli imzoga ega bo'lmagani uchun
> "Windows protected your PC" oynasi chiqishi mumkin. **More info (Подробнее)** →
> **Run anyway (Выполнить в любом случае)** ni bosing.
> Dastur administrator huquqini so'raydi: **Ha (Yes)** ni bosing.

## Qanday ishlatiladi

Dastur bitta oynadan iborat: ekranda to'liq klaviatura (F-tugmalar, strelkalar, raqamlar bloki
va ovoz/media tugmalari) ko'rinib turadi.

1. `KlaviaturaAlmashtirish.exe` ni ishga tushiring.
2. **1-qadam:** **siz bosadigan** tugmani tanlang (klaviaturangizda bor tugma). Ekrandagi tugmani
   **sichqoncha bilan bosing** yoki shu tugmani **klaviaturaning o'zida bosing**: bosilgan tugma
   ekranda ham bosiladi va ko'k rangda tanlanadi.
3. **2-qadam:** u bosilganda **qaysi tugma ishlashini** tanlang. Bu tugma klaviaturangizda bo'lmasa
   ham bo'ladi: ekranda sichqoncha bilan bosing.

   Masalan, klaviaturada Print Screen yo'q bo'lsa: 1-qadamda **Ins** ni, 2-qadamda **PrtSc** ni
   tanlang. Shunda Ins bosilganda ekran rasmi olinadi.
   - Tugmani butunlay o'chirish uchun **«Tugmani o'chirib qo'yish»** ni bosing.
   - Ikki tugmaning o'rnini almashtirish uchun avval **«O'zaro almashtirish (A ↔ B)»** ni belgilang.
   - Fikringizdan qaytsangiz: **«Tanlovni bekor qilish»**.
4. Almashtirilgan tugmalar ekranda rangli bo'ladi va pastida yangi vazifasi yoziladi
   (masalan, `Caps Lock → Ctrl`). O'chirilganlari qizil. Saqlanmagan o'zgarishda to'q sariq nuqta bor.
   Pastdagi ro'yxatda hammasi to'liq nomi bilan ko'rinadi.
5. Yuqoridagi **«Saqlash»** ni bosing.
6. **Kompyuterni qayta ishga tushiring:** **Пуск → Выключение → Перезагрузка (Restart)**.
   Saqlagandan keyin dastur buni o'zi taklif qiladi.
   O'zgarishlar faqat shundan keyin kuchga kiradi.

> **Muhim (ayniqsa Windows 10/11):** «Завершение работы» (Shut down) qilib, keyin qayta yoqish
> **yetmaydi**. Windows'ning «tez ishga tushirish» rejimi klaviatura sozlamasini qayta o'qimaydi.
> Albatta **«Перезагрузка» (Restart)** ni tanlang.
>
> Saqlangan o'zgarishlar hali kuchga kirmagan bo'lsa, dastur oynasining tepasida sariq ogohlantirish
> va **«Hozir qayta ishga tushirish»** tugmasi turadi. Sariq yozuv yo'qolsa, almashtirishlar ishlayapti.

Tugma ustida sichqonchani ushlab tursangiz, uning to'liq nomi va hozirgi vazifasi chiqadi.

## Orqaga qaytarish

- **Bitta tugmani qaytarish:** tugmani tanlang → **«Asl holiga qaytarish»** (yoki o'sha tugmaning
  o'zini yana bir marta bosing) → **«Saqlash»** → qayta ishga tushiring.
- **Hammasini qaytarish:** **«Asl holatga qaytarish»** → **Ha (Yes)** → qayta ishga tushiring.
  Klaviatura zavod holatiga qaytadi.
- **Saqlanmagan o'zgarishlarni bekor qilish:** **«O'zgarishlarni bekor qilish»**.
- **Profillar:** **«Faylga saqlash»** joriy ro'yxatni `.reg` faylga yozadi, **«Fayldan ochish»**
  uni qayta yuklaydi. Shu tariqa bir nechta sozlamani saqlab, istalgan vaqtda almashtirib turasiz.
- **Dastur ochilmasa yoki klaviatura bilan muammo bo'lsa:** `Asl-holatga-qaytarish.reg`
  faylini ikki marta bosing → **Ha (Yes)** → kompyuterni qayta ishga tushiring.

## Bilish kerak bo'lgan cheklovlar

- Dastur oynasi faol turganda klaviatura faqat shu oynaga ishlaydi: bosilgan tugmalar
  (Win, Alt+Tab ham) boshqa dasturlarga bormaydi. Boshqa oynani sichqoncha bilan bossangiz,
  klaviatura darhol odatdagidek ishlaydi. Dasturni **Alt+F4** bilan ham yopish mumkin.
- **Fn** tugmasini almashtirib bo'lmaydi: u klaviaturaning o'zida ishlaydi, Windows uni ko'rmaydi.
- **Pause/Break** tugmasini ham almashtirib bo'lmaydi (ekranda kulrang).
- Tugma nomlari ingliz (QWERTY) joylashuvi bo'yicha yozilgan. Masalan, ruscha klaviaturadagi
  «Ф» tugmasi ekranda «A» joyida turadi.
- Almashtirishlar kuchga kirgandan keyin almashtirilgan tugmani klaviaturada bossangiz, ekranda
  uning *yangi* vazifasi yonadi (masalan, Caps Lock → Ctrl bo'lsa, Ctrl yonadi). Bunday tugmani
  ekranda sichqoncha bilan tanlang.

## Texnik ma'lumot

Dastur Windows'ning standart `Scancode Map` sozlamasini yozadi:
`HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Keyboard Layout`.
«Asl holatga qaytarish» shu qiymatni o'chiradi, boshqa hech narsaga tegmaydi.

Manba kodi `src/` papkasida (C#, .NET Framework 4.8; ekrandagi klaviatura `src/KeyboardView.cs` va `src/KeyboardLayout.cs` da). O'zingiz yig'moqchi bo'lsangiz:

```bash
dotnet build -c Release
```
