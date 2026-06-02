# SmartHome ESP32

Sketch chinh de phat trien: `SmartHome_Production/SmartHome_Production.ino`.

## Cau hinh secret

1. Copy `SmartHome_Production/secrets.example.h` thanh `SmartHome_Production/secrets.h`.
2. Dien Blynk token va WiFi that vao `secrets.h`.
3. `secrets.h` da nam trong `.gitignore`, khong commit len Git.

## Huong don don dep file

- Giu `SmartHome_Production/SmartHome_Production.ino` lam ban chinh.
- Cac ban cu da gom vao `Legacy/` de doi chieu khi can.
- Khong commit `Legacy/` neu chua xoa secret cu trong cac file do.
