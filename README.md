# 🚚🍳 Rolling Kitchen

A single-player 2D cooking & management game where you run a food truck: cook orders, serve customers, and grow your business on the road.

> **Status:** In development (Prototyping)

## Proyek gabungan

Repo ini menggabungkan dua versi Rolling Kitchen dalam satu proyek Unity:

| Versi | Letak | Scene awal |
|---|---|---|
| Lokal (Maulana): Rumah, Pasar, Food Truck, Rekap | `Assets/Scenes`, `Assets/Scripts`, `Assets/Art` | `TitleScreen` |
| Kota (Parhan, dari Unity Version Control): Home, City, Inside-FoodTruck, Kitchen-POV | `Assets/Parhan/` | `MainMenu` |

- Buka dengan **Unity 6000.6.5f1**.
- Mainkan dari `Assets/Scenes/TitleScreen.unity`. Tombol **Versi Kota** di menu judul membuka menu utama versi Parhan.
- Script Parhan memakai namespace `RollingKitchenParhan` (aslinya `RollingKitchen`) supaya tidak bentrok dengan kelas versi lokal, misalnya `Market` dan `AudioManager`.
- Kedua versi masih punya sistem sendiri-sendiri (simpanan, uang, resep). Penyatuan sistem belum dilakukan.
- Active Input Handling diatur ke **Both**, karena versi kota memakai Input lama dan versi lokal memakai Input System.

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
