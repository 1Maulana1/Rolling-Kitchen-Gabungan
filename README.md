# 🚚🍳 Rolling Kitchen

A single-player 2D cooking & management game where you run a food truck: cook orders, serve customers, and grow your business on the road.

> **Status:** In development (Prototyping)

## Proyek gabungan

Repo ini menggabungkan dua versi Rolling Kitchen dalam satu proyek Unity:

| Versi | Letak | Scene awal |
|---|---|---|
| Lokal (Maulana): Rumah, Pasar, Food Truck, Rekap | `Assets/Scenes`, `Assets/Scripts`, `Assets/Art` | `TitleScreen` |
| Kota (Parhan, dari Unity Version Control): Home, City | `Assets/Parhan/` | (dari Rumah) |

- Buka dengan **Unity 6000.6.5f1**. Mainkan dari `Assets/Scenes/TitleScreen.unity`.
- Script Parhan memakai namespace `RollingKitchenParhan` (aslinya `RollingKitchen`) supaya tidak bentrok dengan kelas versi lokal, misalnya `Market` dan `AudioManager`.
- Semua script membaca keyboard dan mouse lewat Input System. Script versi kota memakai `ParhanInput` (nama fungsinya sama dengan Input lama). Semua EventSystem memakai `InputSystemUIInputModule`. Active Input Handling masih **Both**; bisa diganti ke Input System saja (perlu restart Editor).
- Volume Musik dan Efek di Options lokal juga mengatur suara versi kota (`GameAudioSettings` membaca `GameSettings`). Popup kota tanpa klip sendiri memakai suara menu lokal.

### Sistem yang sudah disatukan

Inti permainan memakai versi lokal: `GameManager` (uang, hari, fase, target, simpanan), cerita, upgrade, dan memasak QTE huruf. Kota versi Parhan menjadi dunia untuk berjalan:

```
TitleScreen → Rumah
Rumah  ─pintu kiri/kanan→ Home (halaman) ─food truck→ City (kota)
City   ─lapak pasar (pagi saja)→ Pasar ─Selesai Belanja→ City
City   ─food truck: Mulai Bekerja (siang/malam)→ FoodTruck
FoodTruck ─selesai servis siang→ City (malam, di samping food truck)
FoodTruck ─selesai servis malam→ Rekap → Rumah (hari berikutnya)
City   ─food truck: Pulang→ Home ─pintu rumah→ Rumah
```

- `GameEconomy` (Parhan) meneruskan uang, hari, fase, dan simpanan ke `GameManager` bila ada, jadi HUD kota sama dengan HUD lokal. Bila scene Parhan diuji langsung tanpa `GameManager`, ia memakai datanya sendiri.
- Menu jeda, panduan, dan musik versi lokal juga aktif di Home dan City. Menu jeda Parhan di kedua scene itu dimatikan.
- Scene Parhan yang tidak dipakai di alur utama (MainMenu, Inside-Home, Inside-FoodTruck, Kitchen-POV) tetap ada, tapi dimatikan di Build Settings.
- Stok bahan dan buku resep: hanya versi lokal yang dipakai. Bar stok, bar poin harian, dan petunjuk kontrol versi lokal tampil juga di Home dan City, dan tombol **B** (atau Tab) membuka buku resep lokal di Rumah, Pasar, Home, dan City (isinya sama dengan buku di ruang tamu Rumah).
- Stok bahan versi Parhan (`PantryInventory`, id seperti `BEEF`, `RICE`), tokonya, dan buku resepnya hanya dipakai dapur versi Parhan (Inside-FoodTruck, Kitchen-POV), yang tidak ada di alur utama.
- Panel versi lokal (buku resep, dialog, menu jeda) ikut menghentikan pemain versi kota lewat `GameplayInputLock`.
- Home dan City diberi lapisan warna per fase (`TintFase`): pagi bening, siang-sore jingga tipis, malam gelap kebiruan.
- Pemain lokal (Rumah, Pasar) memakai suara langkah kaki yang sama dengan pemain kota.
- Petunjuk kota saat siang mengingatkan bahwa eksperimen resep ada di dapur Rumah (Pulang dari food truck).
- Build Windows sudah diuji: berhasil tanpa error.
- Rekap harian menampilkan target hari yang baru ditutup (sebelumnya target hari berikutnya).
- Papan "PASAR"/"TRUK" di Rumah masih gambar lama.

## About

Rolling Kitchen is a team project built as a 2D cooking and management game. The player runs a food truck, prepares dishes from incoming orders, serves customers, and manages the business as it grows.

## Features

- Cook and assemble dishes from customer orders
- Serve customers and manage their satisfaction
- Run and grow your food truck business
- 2D visuals, single-player

> Final feature list is defined in the Game Design Document and may change during development.

## Tech Stack

- **Engine:** Unity
- **Language:** C#
- **Platform:** PC

| Name | Role |
|------|------|
| Maulana | Game Design Document & Manager |
| _Teammate 2_ | _Role_ |
| _Teammate 3_ | _Role_ |
| _Teammate 4_ | _Role_ |

## License

_TBD_
