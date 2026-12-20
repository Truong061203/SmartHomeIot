/*
  SMART HOME ESP32 - V3.0-S6c MQTT (den + quat + cua)
  Board: ESP32-WROOM-32U 38 chan

  S6b: bo Blynk SDK, dieu khien den/quat qua MQTT (Mosquitto tren laptop).
  - Subscribe home/den/{phongkhach,phongngu,hanhlang}/set va home/quat/set (ON/OFF).
  - Publish .../state (retained) moi khi den/quat doi, home/moitruong moi 5 s.
  - Last Will home/esp32/status = offline; ket noi xong publish online (retained).
  - Cua, gas, van tay, PIN van chay tai cho khi mat Wi-Fi/broker.
  - S6c: cua qua MQTT (home/cua/set, kiem tra NTP + han 10 s + khoa tam), doi PIN qua home/cua/pin/set.
  - Canh bao gas, dot nhap gui JSON qua home/canhbao (QoS 0, mat mang luc do thi mat tin; gui lai de S6d).

  Cap nhat V2.4 (giu lai):
  - LCD 20x4 hien thi tieng Viet khong dau.
  - Nhap PIN tren LCD hien thi dang ***.
  - LCD moi truong hien thi Nhiet do, Do am, Khi gas, Trang thai.
  - Khoi dong tat tat ca Relay/Den/Quat.
  - V9/V10 da bo de tiet kiem message, canh bao dung Event bao_dong.
  - Admin Menu:
      A -> nhap Master PIN
      1 -> them van tay
      2 -> xoa van tay theo ID
      3 -> doi PIN mo cua
      4 -> xem so luong van tay
      D -> thoat Admin
  - PIN mo cua luu trong Preferences, rut dien khong mat.
*/

#if __has_include("secrets.h")
#include "secrets.h"
#else
#include "secrets.example.h"
#endif

// Dia chi broker Mosquitto (IP laptop trong cung Wi-Fi). Khai bao trong secrets.h:
//   #define MQTT_BROKER_IP "192.168.x.x"
// De trong thi tat MQTT, ESP32 chay offline.
#ifndef MQTT_BROKER_IP
#define MQTT_BROKER_IP ""
#endif
#ifndef MQTT_PORT
#define MQTT_PORT 1883
#endif

#include <WiFi.h>
#include <PubSubClient.h>
#include <Wire.h>
#include <LiquidCrystal_I2C.h>
#include <Keypad.h>
#include <ESP32Servo.h>
#include <Adafruit_Fingerprint.h>
#include <DHT.h>
#include <Preferences.h>

// ================= PINOUT ESP32 38 CHAN =================
#define DHT_PIN       4
#define DHT_TYPE      DHT11
#define MQ2_PIN       35
#define PIR_PIN       34
#define TOUCH_PK      36
#define TOUCH_PN      39

#define RELAY_FAN     5
#define RELAY_PK      18
#define RELAY_HL      19
#define RELAY_PN      23

#define SERVO_PIN     2
#define BUZZER_PIN    15

#define I2C_SDA       21
#define I2C_SCL       22

#define RXD2          16
#define TXD2          17


// Cuc kich cua tung module relay
// true  = kich muc LOW (LOW la BAT)
// false = kich muc HIGH (HIGH la BAT)
const bool RELAY_FAN_ACTIVE_LOW = false;  // quat hut: module kich HIGH
const bool RELAY_PK_ACTIVE_LOW  = false;  // den phong khach: module kich HIGH
const bool RELAY_HL_ACTIVE_LOW  = false;  // den hanh lang: module kich HIGH
const bool RELAY_PN_ACTIVE_LOW  = false;  // den phong ngu: module kich HIGH

// ================= CAU HINH HE THONG =================
const String PIN_MAC_DINH = "123";
const String PIN_ADMIN_MAC_DINH = "9999";
String matKhauAdmin = PIN_ADMIN_MAC_DINH;   // Master PIN, luu trong Preferences, doi qua keypad/MQTT
String matKhauMoCua = PIN_MAC_DINH;

const int SO_LAN_SAI_TOI_DA = 3;
const int GOC_DONG_CUA = 0;
const int GOC_MO_CUA  = 90;

const unsigned long THOI_GIAN_MO_CUA = 5000;
const unsigned long THOI_GIAN_KHOA_TAM = 10000;
const unsigned long THOI_GIAN_GIU_DEN_HL = 10000;
const unsigned long THOI_GIAN_QUAT_HUT_THEM = 30000;

const unsigned long CHU_KY_DOC_CAM_BIEN = 2000;
const unsigned long CHU_KY_CAP_NHAT_LCD = 1500;
const unsigned long CHU_KY_GUI_MOI_TRUONG = 1000;
const unsigned long CHU_KY_THU_LAI_MQTT = 10000;
const unsigned long CHU_KY_THU_LAI_WIFI = 30000;

// Cac moc bo qua tinh tu luc setup() XONG (thoiDiemXongKhoiDong), rieng gas tinh tu dau setup().
const unsigned long BO_QUA_NHAP_LUC_KHOI_DONG = 3000;
const unsigned long BO_QUA_PIR_LUC_KHOI_DONG = 30000;   // PIR can 30-60 s de on dinh
const unsigned long BO_QUA_GAS_LUC_KHOI_DONG = 30000;
const unsigned long CHONG_DOI_KEYPAD = 250;
const unsigned long CHONG_DOI_TOUCH = 400;    // moi nut khoa rieng 0,4 s sau moi lan cham
const unsigned long CHONG_NHIEU_RELAY = 300;  // bo qua ca 2 nut 0,3 s sau khi relay doi (cat vong lap nhieu relay)
const unsigned long CHU_KY_DOC_VAN_TAY = 200;  // hoi AS608 moi 0,2 s de loop chay nhanh, nut cham nhay
// Module cam ung tren mach ra LOW khi cham, HIGH khi khong cham (do 12/12/2026).
const bool TOUCH_ACTIVE_LOW = true;
#define DANG_CHAM(chan) (digitalRead(chan) == (TOUCH_ACTIVE_LOW ? LOW : HIGH))

const int NGUONG_GAS_BAT_CANH_BAO = 1800;
const int NGUONG_GAS_TAT_CANH_BAO = 1500;
const int SO_LAN_DOC_GAS_CANH_BAO = 2;
// Coi gas keu toi thieu 10 s moi lan canh bao, ke ca khi gas tut nhanh.
// Gas con cao lau hon thi coi keu tiep den khi gas <= NGUONG_GAS_TAT_CANH_BAO.
const unsigned long THOI_GIAN_COI_GAS_TOI_THIEU = 10000;
unsigned long thoiDiemBatCanhBaoGas = 0;

// ================= LCD =================
LiquidCrystal_I2C lcdMoiTruong(0x26, 20, 4);
LiquidCrystal_I2C lcdCua(0x27, 20, 4);

// ================= DOI TUONG MODULE =================
DHT dht(DHT_PIN, DHT_TYPE);
Servo servoCua;
Preferences boNho;

HardwareSerial serialVanTay(2);
Adafruit_Fingerprint camBienVanTay = Adafruit_Fingerprint(&serialVanTay);
bool coCamBienVanTay = false;

// ================= KEYPAD =================
const byte SO_HANG = 4;
const byte SO_COT = 4;

char phim[SO_HANG][SO_COT] = {
  {'1','2','3','A'},
  {'4','5','6','B'},
  {'7','8','9','C'},
  {'*','0','#','D'}
};

byte chanHang[SO_HANG] = {13, 12, 14, 27};
byte chanCot[SO_COT]   = {26, 25, 33, 32};

Keypad banPhim = Keypad(makeKeymap(phim), chanHang, chanCot, SO_HANG, SO_COT);

// ================= TRANG THAI CUA =================
String maDangNhap = "";
int soLanSai = 0;
bool dangKhoaTam = false;
unsigned long thoiDiemKhoaTam = 0;
bool cuaDangMo = false;
unsigned long thoiDiemMoCua = 0;

// ================= ADMIN MENU =================
enum CheDoCua {
  CHE_DO_NGUOI_DUNG,
  CHE_DO_NHAP_MASTER,
  CHE_DO_ADMIN_MENU,
  CHE_DO_ADMIN_THEM_VAN_TAY,
  CHE_DO_ADMIN_XOA_VAN_TAY,
  CHE_DO_ADMIN_DOI_PIN_MOI,
  CHE_DO_ADMIN_XAC_NHAN_PIN
};

CheDoCua cheDoCua = CHE_DO_NGUOI_DUNG;
String adminNhap = "";
String pinMoiTam = "";
bool dangDoiPINAdmin = false;   // true: menu 5 (doi PIN admin), false: menu 3 (doi PIN cua)
int idVanTayDangXuLy = 0;

// ================= BIEN MOI TRUONG =================
float nhietDo = 0;
float doAm = 0;
int giaTriGas = 0;

enum TrangThaiGas {
  GAS_AN_TOAN,
  GAS_CANH_BAO,
  GAS_THONG_GIO
};

TrangThaiGas trangThaiGas = GAS_AN_TOAN;
unsigned long thoiDiemGasAnToan = 0;
int soLanGasVuotNguong = 0;

// ================= BIEN THIET BI =================
bool quatHut = false;
bool quatAppMuonBat = false;
bool denPhongKhach = false;
bool denHanhLang = false;
bool denHanhLangTuPIR = false;
bool denPhongNgu = false;
bool boQuaChamPK = false;  // true: lan cham hien tai da xu ly hoac khong hop le, cho nha tay
bool boQuaChamPN = false;
bool pirCu = LOW;

// ================= TIMER =================
unsigned long thoiDiemKhoiDong = 0;
unsigned long thoiDiemXongKhoiDong = 0;  // gan o cuoi setup()
unsigned long lanDocCamBienCuoi = 0;
unsigned long lanCapNhatLCDCuoi = 0;
unsigned long lanGuiMoiTruongCuoi = 0;
unsigned long lanThuMQTTCuoi = 0;
unsigned long lanThuWiFiCuoi = 0;
// Cau hinh mang luc chay: lay tu Preferences (cai qua USB), khong co thi dung secrets.h
String wifiSsid, wifiPass, brokerIp;
bool ntpDaKhoiTao = false;
unsigned long lanPhatHienPIRCuoi = 0;
unsigned long lanNhanKeyCuoi = 0;
unsigned long lanTouchPKCuoi = 0;
unsigned long lanTouchPNCuoi = 0;
unsigned long lanRelayDoiCuoi = 0;    // lan cuoi relay doi muc, de bo qua nhieu len nut cham

// ================= LOG =================
void ghiLog(String module, String noiDung) {
  Serial.print("[");
  Serial.print(millis());
  Serial.print("][");
  Serial.print(module);
  Serial.print("] ");
  Serial.println(noiDung);
}

// ================= RELAY =================
bool relayActiveLow(int chan) {
  if (chan == RELAY_FAN) return RELAY_FAN_ACTIVE_LOW;
  if (chan == RELAY_PK)  return RELAY_PK_ACTIVE_LOW;
  if (chan == RELAY_HL)  return RELAY_HL_ACTIVE_LOW;
  if (chan == RELAY_PN)  return RELAY_PN_ACTIVE_LOW;
  return true;
}

void datRelayVeMucTat(int chan) {
  digitalWrite(chan, relayActiveLow(chan) ? HIGH : LOW);
}

// ---- DEBUG IO (tam thoi, de do cuc relay va PIR). Dat false de tat log. ----
const bool DEBUG_IO = true;
const unsigned long CHU_KY_IN_IO = 5000;
unsigned long lanInIOCuoi = 0;

const char* tenRelay(int chan) {
  if (chan == RELAY_FAN) return "QUAT";
  if (chan == RELAY_PK)  return "DEN_PK";
  if (chan == RELAY_HL)  return "DEN_HL";
  if (chan == RELAY_PN)  return "DEN_PN";
  return "?";
}

void ghiRelay(int chan, bool bat) {
  lanRelayDoiCuoi = millis();
  if (relayActiveLow(chan)) digitalWrite(chan, bat ? LOW : HIGH);
  else digitalWrite(chan, bat ? HIGH : LOW);

  if (DEBUG_IO) {
    // Doc lai muc thuc te tren chan sau khi ghi
    ghiLog("RELAY", String(tenRelay(chan)) + " GPIO" + String(chan) +
                    " lenh=" + (bat ? "BAT" : "TAT") +
                    " muc=" + (digitalRead(chan) ? "HIGH" : "LOW") +
                    " (module kich " + (relayActiveLow(chan) ? "LOW" : "HIGH") + ")");
  }
}

// In mot dong tong hop: trang thai code nghi + muc chan thuc te, moi 5 s.
// Doi chieu voi relay/den/quat ngoai doi de biet module nao bi nguoc cuc.
void inTrangThaiIO() {
  if (!DEBUG_IO) return;
  if (millis() - lanInIOCuoi < CHU_KY_IN_IO) return;
  lanInIOCuoi = millis();

  String s = "";
  s += "QUAT="   + String(quatHut       ? "BAT" : "TAT") + "(" + (digitalRead(RELAY_FAN) ? "H" : "L") + ") ";
  s += "DEN_PK=" + String(denPhongKhach ? "BAT" : "TAT") + "(" + (digitalRead(RELAY_PK)  ? "H" : "L") + ") ";
  s += "DEN_HL=" + String(denHanhLang   ? "BAT" : "TAT") + "(" + (digitalRead(RELAY_HL)  ? "H" : "L") + ") ";
  s += "DEN_PN=" + String(denPhongNgu   ? "BAT" : "TAT") + "(" + (digitalRead(RELAY_PN)  ? "H" : "L") + ") ";
  s += "PIR="    + String(digitalRead(PIR_PIN)  ? "H" : "L") + " ";
  s += "TOUCH_PK=" + String(digitalRead(TOUCH_PK) ? "H" : "L") + " ";
  s += "TOUCH_PN=" + String(digitalRead(TOUCH_PN) ? "H" : "L");
  ghiLog("IO", s);
}

// Log khi chan vao doi muc va giu muc moi >= 50 ms (loc nhieu 50 Hz cho gon log).
struct TheoDoiChan {
  int chan;
  const char* ten;
  int mucOnDinh;      // -1: chua doc
  int mucUngVien;
  unsigned long tuLuc;
};
const unsigned long THOI_GIAN_ON_DINH_LOG = 50;
TheoDoiChan theoDoiVao[] = {
  {PIR_PIN,  "PIR_RAW",      -1, -1, 0},
  {TOUCH_PK, "TOUCH_PK_RAW", -1, -1, 0},
  {TOUCH_PN, "TOUCH_PN_RAW", -1, -1, 0},
};

void theoDoiPIRDebug() {
  if (!DEBUG_IO) return;
  unsigned long bayGio = millis();
  for (auto &t : theoDoiVao) {
    int muc = digitalRead(t.chan);
    if (t.mucOnDinh == -1) {
      t.mucOnDinh = muc;
      t.mucUngVien = muc;
      continue;
    }
    if (muc != t.mucUngVien) {
      t.mucUngVien = muc;
      t.tuLuc = bayGio;
    } else if (muc != t.mucOnDinh && bayGio - t.tuLuc >= THOI_GIAN_ON_DINH_LOG) {
      t.mucOnDinh = muc;
      ghiLog(t.ten, String("muc=") + (muc ? "HIGH" : "LOW"));
    }
  }
}

// ---- TU KIEM TRA RELAY luc khoi dong (tam thoi) ----
// Lan luot dat tung relay o muc LOW roi HIGH, moi muc 3 s, in log.
// Nhin thiet bi that: muc nao lam thiet bi BAT thi module kich muc do.
// Ghi lai ket qua, sua cac hang RELAY_*_ACTIVE_LOW, roi dat false de tat.
const bool TU_KIEM_TRA_RELAY = false;  // da do xong cuc relay 12/12

void tuKiemTraRelay() {
  if (!TU_KIEM_TRA_RELAY) return;
  const int cacRelay[] = {RELAY_FAN, RELAY_PK, RELAY_HL, RELAY_PN};
  ghiLog("TEST", "=== Tu kiem tra relay: nhin tung thiet bi ===");
  for (int chan : cacRelay) {
    digitalWrite(chan, LOW);
    ghiLog("TEST", String(tenRelay(chan)) + " GPIO" + String(chan) + " = LOW  -> thiet bi BAT hay TAT?");
    delay(3000);
    digitalWrite(chan, HIGH);
    ghiLog("TEST", String(tenRelay(chan)) + " GPIO" + String(chan) + " = HIGH -> thiet bi BAT hay TAT?");
    delay(3000);
    datRelayVeMucTat(chan);
  }
  ghiLog("TEST", "=== Xong tu kiem tra, tat ca ve TAT theo cau hinh ===");
}

// ================= MQTT =================
const char* TOPIC_STATUS        = "home/esp32/status";
const char* TOPIC_DEN_PK_SET    = "home/den/phongkhach/set";
const char* TOPIC_DEN_PK_STATE  = "home/den/phongkhach/state";
const char* TOPIC_DEN_PN_SET    = "home/den/phongngu/set";
const char* TOPIC_DEN_PN_STATE  = "home/den/phongngu/state";
const char* TOPIC_DEN_HL_SET    = "home/den/hanhlang/set";
const char* TOPIC_DEN_HL_STATE  = "home/den/hanhlang/state";
const char* TOPIC_QUAT_SET      = "home/quat/set";
const char* TOPIC_QUAT_STATE    = "home/quat/state";
const char* TOPIC_MOI_TRUONG    = "home/moitruong";
const char* TOPIC_CUA_SET       = "home/cua/set";
const char* TOPIC_CUA_STATE     = "home/cua/state";
const char* TOPIC_CUA_KETQUA    = "home/cua/ketqua";
const char* TOPIC_PIN_SET       = "home/cua/pin/set";
const char* TOPIC_PIN_KETQUA    = "home/cua/pin/ketqua";
const char* TOPIC_PIN_SUKIEN    = "home/cua/pin/sukien";
const char* TOPIC_CANH_BAO      = "home/canhbao";
const long  HAN_LENH_TU_XA      = 10;          // giay: lech qua thi bo lenh
const long  MUI_GIO_GIAY        = 7 * 3600;    // UTC+7
const char* MQTT_CLIENT_ID      = "smarthome-esp32";

WiFiClient wifiClient;
PubSubClient mqtt(wifiClient);
#include <atomic>
// Only the worker may touch mqtt/wifiClient until loop consumes its result.
enum PhaNoi { RANH, DANG_NOI, NOI_XONG, NOI_LOI };
std::atomic<int> phaNoi{RANH};

bool mqttSanSang() {
  return phaNoi.load() == RANH && mqtt.connected();
}

void noiBrokerNen(void*) {
  bool ok = mqtt.connect(MQTT_CLIENT_ID, TOPIC_STATUS, 0, true, "offline");
  phaNoi.store(ok ? NOI_XONG : NOI_LOI);
  vTaskDelete(nullptr);
}

// Dang trang thai len topic .../state (retained). Bo qua neu chua noi broker.
void publishTrangThai(const char* topic, bool bat) {
  if (!mqttSanSang()) return;
  mqtt.publish(topic, bat ? "ON" : "OFF", true);
}

// loai: GAS / DOT_NHAP. Khong retained de app mo lai khong bao canh bao cu. ts=0 khi chua co gio NTP.
void guiBaoDong(const char* loai, const String& noiDung) {
  ghiLog("CANH_BAO", noiDung);
  if (!mqttSanSang()) return;
  time_t bayGio = time(nullptr);
  long ts = bayGio > 1700000000 ? (long)bayGio : 0;
  String s = String("{\"type\":\"") + loai + "\",\"ts\":" + String(ts) + "}";
  if (!mqtt.publish(TOPIC_CANH_BAO, s.c_str(), false)) ghiLog("CANH_BAO", "Gui MQTT that bai");
}

// ================= BUZZER =================
bool coBaoDongGas() {
  return trangThaiGas == GAS_CANH_BAO;
}

bool coBaoDongAnNinh() {
  return dangKhoaTam;
}

void capNhatCoiBaoDong() {
  if (coBaoDongGas() || coBaoDongAnNinh()) digitalWrite(BUZZER_PIN, HIGH);
  else digitalWrite(BUZZER_PIN, LOW);
}

void bipNgan(int soLan, int thoiGianMs) {
  // Bip ngan de xac nhan phim. Neu dang bao dong thi khong bip chen.
  if (coBaoDongGas() || coBaoDongAnNinh()) return;

  for (int i = 0; i < soLan; i++) {
    digitalWrite(BUZZER_PIN, HIGH);
    delay(thoiGianMs);
    digitalWrite(BUZZER_PIN, LOW);
    delay(60);
  }
}

// ================= BO NHO =================
void khoiTaoBoNhoPIN() {
  boNho.begin("smart_home", false);
  matKhauMoCua = boNho.getString("pin_user", PIN_MAC_DINH);
  matKhauAdmin = boNho.getString("pin_admin", PIN_ADMIN_MAC_DINH);
  ghiLog("BO_NHO", "Da nap PIN mo cua va PIN admin");
}

void luuPINMoCua(String pinMoi) {
  matKhauMoCua = pinMoi;
  boNho.putString("pin_user", matKhauMoCua);
  ghiLog("BO_NHO", "Da luu PIN cua moi");
}

void luuPINAdmin(String pinMoi) {
  matKhauAdmin = pinMoi;
  boNho.putString("pin_admin", matKhauAdmin);
  ghiLog("BO_NHO", "Da luu PIN admin moi");
}

// Kiem tra PIN moi. Tra "" neu hop le, nguoc lai ma loi.
// PIN cua 3-8 so, PIN admin 4-8 so, 2 PIN khong duoc trung nhau.
String kiemTraPINMoi(bool laAdmin, const String& pin) {
  unsigned int toiThieu = laAdmin ? 4 : 3;
  if (pin.length() < toiThieu || pin.length() > 8) return "PIN_MOI_KHONG_HOP_LE";
  for (unsigned int i = 0; i < pin.length(); i++) {
    if (!isDigit(pin[i])) return "PIN_MOI_KHONG_HOP_LE";
  }
  if (laAdmin && pin == matKhauMoCua) return "TRUNG_PIN_KHAC";
  if (!laAdmin && pin == matKhauAdmin) return "TRUNG_PIN_KHAC";
  return "";
}

// Bao app biet PIN vua doi (KHONG kem PIN). loai: CUA/ADMIN, nguon: KEYPAD/MQTT
void guiSuKienDoiPIN(const char* loai, const char* nguon) {
  if (!mqttSanSang()) return;
  String s = String("{\"loai\":\"") + loai + "\",\"nguon\":\"" + nguon + "\"}";
  mqtt.publish(TOPIC_PIN_SUKIEN, s.c_str(), false);
}

// ================= LCD CUA =================
void inSaoMatKhau(String chuoi) {
  for (int i = 0; i < chuoi.length(); i++) lcdCua.print("*");
}

void hienThiManHinhCho() {
  cheDoCua = CHE_DO_NGUOI_DUNG;
  maDangNhap = "";
  adminNhap = "";

  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("CUA:KHOA PIN/VT");
  lcdCua.setCursor(0, 1); lcdCua.print("PIN:     A:ADMIN");
  lcdCua.setCursor(0, 2); lcdCua.print("#:OK  *:XOA");
  lcdCua.setCursor(0, 3); lcdCua.print("A:Quan tri");
}

void capNhatDongPINNguoiDung() {
  lcdCua.setCursor(0, 1);
  lcdCua.print("PIN:             ");
  lcdCua.setCursor(4, 1);
  inSaoMatKhau(maDangNhap);
  lcdCua.setCursor(13, 1);
  lcdCua.print("#OK");
}

void hienThiKhoaTam() {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("CANHBAO:SAI 3LAN");
  lcdCua.setCursor(0, 1); lcdCua.print("KHOA TAM 10 GIAY");
  lcdCua.setCursor(0, 2); lcdCua.print("Cho he thong mo");
  lcdCua.setCursor(0, 3); lcdCua.print("lai tu dong");
}

void hienThiNhapMaster() {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("ADMIN:MASTER PIN");
  lcdCua.setCursor(0, 1); lcdCua.print("PIN:             ");
  lcdCua.setCursor(4, 1);
  inSaoMatKhau(adminNhap);
  lcdCua.setCursor(13, 1);
  lcdCua.print("#OK");
  lcdCua.setCursor(0, 2); lcdCua.print("#:OK  *:HUY");
  lcdCua.setCursor(0, 3); lcdCua.print("D:Thoat admin");
}

void hienThiAdminMenu() {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("1 THEM VT 2 XOA");
  lcdCua.setCursor(0, 1); lcdCua.print("3 DOI PIN 4 DEM");
  lcdCua.setCursor(0, 2); lcdCua.print("5 DOI PIN ADMIN");
  lcdCua.setCursor(0, 3); lcdCua.print("D:<- THOAT");
}

void hienThiNhapID(String tieuDe) {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print(tieuDe.substring(0, 16));
  lcdCua.setCursor(0, 1); lcdCua.print("ID:");
  lcdCua.print(adminNhap);
  lcdCua.print(" #OK DOUT");
  lcdCua.setCursor(0, 2); lcdCua.print("Nhap ID 1-127");
  lcdCua.setCursor(0, 3); lcdCua.print("*:Huy thao tac");
}

void hienThiNhapPINMoi() {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print(dangDoiPINAdmin ? "DOI PIN ADMIN:MOI" : "DOI PIN:NHAP MOI");
  lcdCua.setCursor(0, 1); lcdCua.print("PIN:             ");
  lcdCua.setCursor(4, 1);
  inSaoMatKhau(adminNhap);
  lcdCua.setCursor(13, 1);
  lcdCua.print("#OK");
  lcdCua.setCursor(0, 2); lcdCua.print(dangDoiPINAdmin ? "Toi thieu 4 so" : "Toi thieu 3 so");
  lcdCua.setCursor(0, 3); lcdCua.print("*:Huy D:Thoat");
}

void hienThiXacNhanPIN() {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("XAC NHAN PIN MOI");
  lcdCua.setCursor(0, 1); lcdCua.print("PIN:             ");
  lcdCua.setCursor(4, 1);
  inSaoMatKhau(adminNhap);
  lcdCua.setCursor(13, 1);
  lcdCua.print("#OK");
  lcdCua.setCursor(0, 2); lcdCua.print("Nhap lai PIN moi");
  lcdCua.setCursor(0, 3); lcdCua.print("*:Huy D:Thoat");
}

void thongBaoLCD(String dong1, String dong2, String dong3 = "", String dong4 = "") {
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print(dong1.substring(0, 20));
  lcdCua.setCursor(0, 1); lcdCua.print(dong2.substring(0, 20));
  lcdCua.setCursor(0, 2); lcdCua.print(dong3.substring(0, 20));
  lcdCua.setCursor(0, 3); lcdCua.print(dong4.substring(0, 20));
}

void hienThiKetNoi(String dong1, String dong2 = "", String dong3 = "", String dong4 = "") {
  thongBaoLCD(dong1, dong2, dong3, dong4);
  delay(700);
}

// ================= CUA =================
// Story 1: da co gio NTP hop le chua (sau nam 2023)
bool daCoGioNTP() {
  return time(nullptr) > 1700000000;
}

void guiTrangThaiCua() {
  if (!mqttSanSang()) return;
  mqtt.publish(TOPIC_CUA_STATE, cuaDangMo ? "MO" : "DONG", true);
}

// tuXa = true: lenh MQTT, khong xoa dem sai / khoa tam (sua C3)
void moCua(String lyDo, bool tuXa = false) {
  if (!tuXa) {
    dangKhoaTam = false;
    soLanSai = 0;
  }
  maDangNhap = "";

  thongBaoLCD("CUA:MO THANHCONG", "DONG SAU 5 GIAY", lyDo);
  ghiLog("CUA", "Mo cua - " + lyDo);

  servoCua.write(GOC_MO_CUA);
  cuaDangMo = true;
  thoiDiemMoCua = millis();
  guiTrangThaiCua();
  bipNgan(1, 120);

}

void dongCuaTheoTimer() {
  if (!cuaDangMo) return;
  if (millis() - thoiDiemMoCua < THOI_GIAN_MO_CUA) return;

  servoCua.write(GOC_DONG_CUA);
  cuaDangMo = false;
  guiTrangThaiCua();
  ghiLog("CUA", "Tu dong dong cua");

  thongBaoLCD("CUA:DONG ANTOAN", "PIN/VT DE MO CUA");
  delay(300);
  hienThiManHinhCho();
}

void xuLySaiXacThuc(String nguonSai) {
  maDangNhap = "";
  soLanSai++;

  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("SAI XAC THUC");
  lcdCua.setCursor(0, 1); lcdCua.print("LAN:");
  lcdCua.print(soLanSai);
  lcdCua.print("/");
  lcdCua.print(SO_LAN_SAI_TOI_DA);
  lcdCua.print(" ");
  lcdCua.print(nguonSai.substring(0, 8));
  lcdCua.setCursor(0, 2); lcdCua.print("Nguon:");
  lcdCua.print(nguonSai.substring(0, 13));

  ghiLog("CUA", "Sai xac thuc - " + nguonSai + " lan=" + String(soLanSai));
  bipNgan(2, 100);

  if (soLanSai >= SO_LAN_SAI_TOI_DA) {
    dangKhoaTam = true;
    thoiDiemKhoaTam = millis();
    hienThiKhoaTam();
    capNhatCoiBaoDong();

    guiBaoDong("DOT_NHAP", "Canh bao dot nhap: Sai PIN/Van tay qua 3 lan");
  } else {
    delay(500);
    hienThiManHinhCho();
  }
}

void xuLyKhoaTam() {
  if (!dangKhoaTam) return;
  if (millis() - thoiDiemKhoaTam < THOI_GIAN_KHOA_TAM) return;

  dangKhoaTam = false;
  soLanSai = 0;
  capNhatCoiBaoDong();

  thongBaoLCD("HET KHOA TAM", "MOI NHAP LAI");
  delay(300);
  hienThiManHinhCho();
  ghiLog("AN_NINH", "Het khoa tam");
}

// ================= VAN TAY ADMIN =================
int docIDTuChuoi(String chuoi) {
  int id = chuoi.toInt();
  if (id < 1 || id > 127) return -1;
  return id;
}

bool choLayAnhVanTay(String dongHuongDan, unsigned long timeoutMs) {
  thongBaoLCD("VAN TAY", dongHuongDan, "Dat ngon tay...", "Cho xu ly");
  unsigned long batDau = millis();
  while (millis() - batDau < timeoutMs) {
    if (camBienVanTay.getImage() == FINGERPRINT_OK) return true;
    if (mqttSanSang()) mqtt.loop();
    delay(30);
  }
  return false;
}

bool choNhaTayRa(unsigned long timeoutMs) {
  thongBaoLCD("VAN TAY", "Hay nha tay ra", "Cho tiep tuc...");
  unsigned long batDau = millis();
  while (millis() - batDau < timeoutMs) {
    if (camBienVanTay.getImage() == FINGERPRINT_NOFINGER) return true;
    if (mqttSanSang()) mqtt.loop();
    delay(30);
  }
  return false;
}

bool themVanTayTheoID(int id) {
  if (!coCamBienVanTay) {
    thongBaoLCD("LOI VAN TAY", "Chua ket noi AS608");
    delay(1200);
    return false;
  }

  ghiLog("ADMIN", "Them van tay ID " + String(id));

  if (!choLayAnhVanTay("Lan 1", 15000)) {
    thongBaoLCD("THEM THAT BAI", "Khong thay van tay");
    delay(1200);
    return false;
  }

  if (camBienVanTay.image2Tz(1) != FINGERPRINT_OK) {
    thongBaoLCD("THEM THAT BAI", "Anh lan 1 loi");
    delay(1200);
    return false;
  }

  if (!choNhaTayRa(8000)) {
    thongBaoLCD("THEM THAT BAI", "Chua nha tay ra");
    delay(1200);
    return false;
  }

  if (!choLayAnhVanTay("Lan 2", 15000)) {
    thongBaoLCD("THEM THAT BAI", "Khong thay lan 2");
    delay(1200);
    return false;
  }

  if (camBienVanTay.image2Tz(2) != FINGERPRINT_OK) {
    thongBaoLCD("THEM THAT BAI", "Anh lan 2 loi");
    delay(1200);
    return false;
  }

  if (camBienVanTay.createModel() != FINGERPRINT_OK) {
    thongBaoLCD("THEM THAT BAI", "Hai lan khong khop");
    delay(1200);
    return false;
  }

  if (camBienVanTay.storeModel(id) == FINGERPRINT_OK) {
    thongBaoLCD("THEM THANH CONG", "Da luu ID: " + String(id));
    ghiLog("ADMIN", "Them van tay thanh cong ID " + String(id));
    delay(1500);
    return true;
  }

  thongBaoLCD("THEM THAT BAI", "Loi luu vao AS608");
  delay(1200);
  return false;
}

bool xoaVanTayTheoID(int id) {
  if (!coCamBienVanTay) {
    thongBaoLCD("LOI VAN TAY", "Chua ket noi AS608");
    delay(1200);
    return false;
  }

  ghiLog("ADMIN", "Xoa van tay ID " + String(id));
  if (camBienVanTay.deleteModel(id) == FINGERPRINT_OK) {
    thongBaoLCD("XOA THANH CONG", "Da xoa ID: " + String(id));
    delay(1200);
    return true;
  }

  thongBaoLCD("XOA THAT BAI", "Kiem tra lai ID");
  delay(1200);
  return false;
}

void xemSoLuongVanTay() {
  if (!coCamBienVanTay) {
    thongBaoLCD("LOI VAN TAY", "Chua ket noi AS608");
    delay(1200);
    return;
  }

  if (camBienVanTay.getTemplateCount() == FINGERPRINT_OK) {
    thongBaoLCD("BO NHO VAN TAY", "So luong: " + String(camBienVanTay.templateCount), "Nhan D de thoat");
    ghiLog("ADMIN", "So van tay: " + String(camBienVanTay.templateCount));
  } else {
    thongBaoLCD("LOI DOC BO NHO", "Thu lai sau");
  }
  delay(1500);
}

// ================= KEYPAD USER + ADMIN =================
void vaoCheDoNhapMaster() {
  cheDoCua = CHE_DO_NHAP_MASTER;
  adminNhap = "";
  hienThiNhapMaster();
  ghiLog("ADMIN", "Vao man hinh nhap Master PIN");
}

void thoatAdmin() {
  cheDoCua = CHE_DO_NGUOI_DUNG;
  adminNhap = "";
  pinMoiTam = "";
  hienThiManHinhCho();
  ghiLog("ADMIN", "Thoat admin");
}

void xuLyPhimNguoiDung(char key) {
  if (key == 'A') {
    vaoCheDoNhapMaster();
    return;
  }

  if (key >= '0' && key <= '9') {
    if (maDangNhap.length() < 8) {
      maDangNhap += key;
      capNhatDongPINNguoiDung();
    }
  }
  else if (key == '*') {
    maDangNhap = "";
    hienThiManHinhCho();
  }
  else if (key == '#') {
    if (maDangNhap.length() == 0) {
      ghiLog("KEYPAD", "Bo qua phim # rong");
      hienThiManHinhCho();
      return;
    }

    if (maDangNhap == matKhauMoCua) moCua("Mo bang ma PIN");
    else xuLySaiXacThuc("Sai ma PIN");
  }
}

void xuLyPhimNhapMaster(char key) {
  if (key == 'D' || key == '*') {
    thoatAdmin();
    return;
  }

  if (key >= '0' && key <= '9') {
    if (adminNhap.length() < 8) adminNhap += key;
    hienThiNhapMaster();
  }
  else if (key == '#') {
    if (adminNhap == matKhauAdmin) {
      cheDoCua = CHE_DO_ADMIN_MENU;
      adminNhap = "";
      hienThiAdminMenu();
      ghiLog("ADMIN", "Master PIN dung");
    } else {
      adminNhap = "";
      thongBaoLCD("MASTER PIN SAI", "Thu lai hoac D thoat");
      ghiLog("ADMIN", "Master PIN sai");
      delay(800);
      hienThiNhapMaster();
    }
  }
}

void xuLyPhimAdminMenu(char key) {
  if (key == 'D') {
    thoatAdmin();
    return;
  }

  if (key == '1') {
    cheDoCua = CHE_DO_ADMIN_THEM_VAN_TAY;
    adminNhap = "";
    hienThiNhapID("THEM VAN TAY");
  }
  else if (key == '2') {
    cheDoCua = CHE_DO_ADMIN_XOA_VAN_TAY;
    adminNhap = "";
    hienThiNhapID("XOA VAN TAY");
  }
  else if (key == '3' || key == '5') {
    dangDoiPINAdmin = (key == '5');
    cheDoCua = CHE_DO_ADMIN_DOI_PIN_MOI;
    adminNhap = "";
    pinMoiTam = "";
    hienThiNhapPINMoi();
  }
  else if (key == '4') {
    xemSoLuongVanTay();
    hienThiAdminMenu();
  }
}

void xuLyPhimNhapID(char key, bool laThemVanTay) {
  if (key == 'D' || key == '*') {
    cheDoCua = CHE_DO_ADMIN_MENU;
    adminNhap = "";
    hienThiAdminMenu();
    return;
  }

  if (key >= '0' && key <= '9') {
    if (adminNhap.length() < 3) adminNhap += key;
    hienThiNhapID(laThemVanTay ? "THEM VAN TAY" : "XOA VAN TAY");
  }
  else if (key == '#') {
    int id = docIDTuChuoi(adminNhap);
    if (id < 0) {
      thongBaoLCD("ID KHONG HOP LE", "Nhap tu 1 den 127");
      delay(1000);
    } else {
      if (laThemVanTay) themVanTayTheoID(id);
      else xoaVanTayTheoID(id);
    }
    cheDoCua = CHE_DO_ADMIN_MENU;
    adminNhap = "";
    hienThiAdminMenu();
  }
}

void xuLyPhimDoiPINMoi(char key) {
  if (key == 'D' || key == '*') {
    cheDoCua = CHE_DO_ADMIN_MENU;
    adminNhap = "";
    pinMoiTam = "";
    hienThiAdminMenu();
    return;
  }

  if (key >= '0' && key <= '9') {
    if (adminNhap.length() < 8) adminNhap += key;
    hienThiNhapPINMoi();
  }
  else if (key == '#') {
    String loi = kiemTraPINMoi(dangDoiPINAdmin, adminNhap);
    if (loi.length() > 0) {
      if (loi == "TRUNG_PIN_KHAC") thongBaoLCD("PIN BI TRUNG", "PIN cua != PIN admin");
      else thongBaoLCD("PIN KHONG HOP LE", dangDoiPINAdmin ? "4-8 chu so" : "3-8 chu so");
      delay(900);
      adminNhap = "";
      hienThiNhapPINMoi();
    } else {
      pinMoiTam = adminNhap;
      adminNhap = "";
      cheDoCua = CHE_DO_ADMIN_XAC_NHAN_PIN;
      hienThiXacNhanPIN();
    }
  }
}

void xuLyPhimXacNhanPIN(char key) {
  if (key == 'D' || key == '*') {
    cheDoCua = CHE_DO_ADMIN_MENU;
    adminNhap = "";
    pinMoiTam = "";
    hienThiAdminMenu();
    return;
  }

  if (key >= '0' && key <= '9') {
    if (adminNhap.length() < 8) adminNhap += key;
    hienThiXacNhanPIN();
  }
  else if (key == '#') {
    if (adminNhap == pinMoiTam) {
      if (dangDoiPINAdmin) {
        luuPINAdmin(pinMoiTam);
        guiSuKienDoiPIN("ADMIN", "KEYPAD");
      } else {
        luuPINMoCua(pinMoiTam);
        guiSuKienDoiPIN("CUA", "KEYPAD");
      }
      thongBaoLCD("DOI PIN THANH CONG", "PIN moi da luu");
      delay(1200);
      cheDoCua = CHE_DO_ADMIN_MENU;
      adminNhap = "";
      pinMoiTam = "";
      hienThiAdminMenu();
    } else {
      thongBaoLCD("PIN KHONG KHOP", "Vui long nhap lai");
      delay(1000);
      cheDoCua = CHE_DO_ADMIN_DOI_PIN_MOI;
      adminNhap = "";
      pinMoiTam = "";
      hienThiNhapPINMoi();
    }
  }
}

void xuLyKeypad() {
  if (dangKhoaTam) return;
  if (millis() - thoiDiemXongKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

  char key = banPhim.getKey();
  if (!key) return;

  if (millis() - lanNhanKeyCuoi < CHONG_DOI_KEYPAD) return;
  lanNhanKeyCuoi = millis();

  ghiLog("KEYPAD", String("Nhan phim: ") + key);
  bipNgan(1, 25);

  switch (cheDoCua) {
    case CHE_DO_NGUOI_DUNG:
      xuLyPhimNguoiDung(key);
      break;
    case CHE_DO_NHAP_MASTER:
      xuLyPhimNhapMaster(key);
      break;
    case CHE_DO_ADMIN_MENU:
      xuLyPhimAdminMenu(key);
      break;
    case CHE_DO_ADMIN_THEM_VAN_TAY:
      xuLyPhimNhapID(key, true);
      break;
    case CHE_DO_ADMIN_XOA_VAN_TAY:
      xuLyPhimNhapID(key, false);
      break;
    case CHE_DO_ADMIN_DOI_PIN_MOI:
      xuLyPhimDoiPINMoi(key);
      break;
    case CHE_DO_ADMIN_XAC_NHAN_PIN:
      xuLyPhimXacNhanPIN(key);
      break;
  }
}

// ================= VAN TAY USER =================
void xuLyVanTay() {
  if (!coCamBienVanTay || dangKhoaTam || cuaDangMo) return;
  if (cheDoCua != CHE_DO_NGUOI_DUNG) return;
  if (millis() - thoiDiemXongKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

  // getImage() qua UART mat vai chuc ms; hoi moi vong lam loop cham, nut cham kem nhay
  static unsigned long lanDocVanTayCuoi = 0;
  if (millis() - lanDocVanTayCuoi < CHU_KY_DOC_VAN_TAY) return;
  lanDocVanTayCuoi = millis();

  uint8_t p = camBienVanTay.getImage();
  if (p != FINGERPRINT_OK) return;

  ghiLog("AS608", "Phat hien ngon tay");

  p = camBienVanTay.image2Tz();
  if (p != FINGERPRINT_OK) {
    ghiLog("AS608", "Loi anh van tay");
    return;
  }

  p = camBienVanTay.fingerFastSearch();

  if (p == FINGERPRINT_OK) {
    ghiLog("AS608", "Dung ID: " + String(camBienVanTay.fingerID));
    moCua("Van tay ID " + String(camBienVanTay.fingerID));
  } else {
    xuLySaiXacThuc("Van tay khong dung");
  }
}

// ================= QUAT =================
void datQuatHut(bool bat, bool lenhTuApp = false) {
  if (lenhTuApp) quatAppMuonBat = bat;

  if (quatHut == bat) return;
  quatHut = bat;
  ghiRelay(RELAY_FAN, quatHut);
  ghiLog("QUAT", quatHut ? "Bat quat hut" : "Tat quat hut");

  publishTrangThai(TOPIC_QUAT_STATE, quatHut);
}

// ================= GAS =================
String chuTrangThaiGas() {
  if (trangThaiGas == GAS_CANH_BAO) return "CANH BAO";
  if (trangThaiGas == GAS_THONG_GIO) return "THONG GIO";
  return "AN TOAN";
}

void xuLyTrangThaiGas() {
  if (millis() - thoiDiemKhoiDong < BO_QUA_GAS_LUC_KHOI_DONG) {
    trangThaiGas = GAS_AN_TOAN;
    soLanGasVuotNguong = 0;
    datQuatHut(false, false);
    return;
  }

  switch (trangThaiGas) {
    case GAS_AN_TOAN:
      if (giaTriGas >= NGUONG_GAS_BAT_CANH_BAO) {
        soLanGasVuotNguong++;
        if (soLanGasVuotNguong >= SO_LAN_DOC_GAS_CANH_BAO) {
          trangThaiGas = GAS_CANH_BAO;
          thoiDiemBatCanhBaoGas = millis();
          ghiLog("GAS", "AN TOAN -> CANH BAO");
          datQuatHut(true, false);
          guiBaoDong("GAS", "Canh bao khi gas vuot nguong");
        }
      } else {
        soLanGasVuotNguong = 0;
        datQuatHut(quatAppMuonBat, false);
      }
      break;

    case GAS_CANH_BAO:
      datQuatHut(true, false);
      if (giaTriGas <= NGUONG_GAS_TAT_CANH_BAO &&
          millis() - thoiDiemBatCanhBaoGas >= THOI_GIAN_COI_GAS_TOI_THIEU) {
        soLanGasVuotNguong = 0;
        trangThaiGas = GAS_THONG_GIO;
        thoiDiemGasAnToan = millis();
        ghiLog("GAS", "CANH BAO -> THONG GIO");
      }
      break;

    case GAS_THONG_GIO:
      datQuatHut(true, false);
      if (giaTriGas >= NGUONG_GAS_BAT_CANH_BAO) {
        soLanGasVuotNguong = SO_LAN_DOC_GAS_CANH_BAO;
        trangThaiGas = GAS_CANH_BAO;
        thoiDiemBatCanhBaoGas = millis();
        ghiLog("GAS", "THONG GIO -> CANH BAO");
      }
      else if (millis() - thoiDiemGasAnToan >= THOI_GIAN_QUAT_HUT_THEM) {
        soLanGasVuotNguong = 0;
        trangThaiGas = GAS_AN_TOAN;
        ghiLog("GAS", "THONG GIO -> AN TOAN");
        datQuatHut(quatAppMuonBat, false);
      }
      break;
  }

  capNhatCoiBaoDong();
}

// ================= MOI TRUONG =================
void xuLyMoiTruong() {
  if (millis() - lanDocCamBienCuoi < CHU_KY_DOC_CAM_BIEN) return;
  lanDocCamBienCuoi = millis();

  float t = dht.readTemperature();
  float h = dht.readHumidity();

  if (!isnan(t)) nhietDo = t;
  if (!isnan(h)) doAm = h;

  giaTriGas = analogRead(MQ2_PIN);
  xuLyTrangThaiGas();

  ghiLog("MOI_TRUONG", "T=" + String(nhietDo, 1) +
                       " H=" + String(doAm, 0) +
                       " Gas=" + String(giaTriGas) +
                       " TT=" + chuTrangThaiGas());
}

void capNhatLCDMoiTruong() {
  if (millis() - lanCapNhatLCDCuoi < CHU_KY_CAP_NHAT_LCD) return;
  lanCapNhatLCDCuoi = millis();

  String trangThaiNgan = chuTrangThaiGas();
  trangThaiNgan.replace(" ", "");

  lcdMoiTruong.clear();
  lcdMoiTruong.setCursor(0, 0);
  lcdMoiTruong.print("T:");
  lcdMoiTruong.print(nhietDo, 1);
  lcdMoiTruong.print("C DA:");
  lcdMoiTruong.print(doAm, 0);
  lcdMoiTruong.print("%");

  lcdMoiTruong.setCursor(0, 1);
  lcdMoiTruong.print("G:");
  lcdMoiTruong.print(giaTriGas);
  lcdMoiTruong.print(" ");
  lcdMoiTruong.print(trangThaiNgan.substring(0, 8));

  lcdMoiTruong.setCursor(0, 2);
  lcdMoiTruong.print("KHI GAS:");
  lcdMoiTruong.print(giaTriGas);

  lcdMoiTruong.setCursor(0, 3);
  lcdMoiTruong.print("TT:");
  lcdMoiTruong.print(chuTrangThaiGas().substring(0, 16));
}

// ================= DEN =================
void datDenPhongKhach(bool bat) {
  if (denPhongKhach == bat) return;
  denPhongKhach = bat;
  ghiRelay(RELAY_PK, denPhongKhach);
  ghiLog("DEN", denPhongKhach ? "Den phong khach BAT" : "Den phong khach TAT");
  publishTrangThai(TOPIC_DEN_PK_STATE, denPhongKhach);
}

void datDenHanhLang(bool bat) {
  if (denHanhLang == bat) return;
  denHanhLang = bat;
  ghiRelay(RELAY_HL, denHanhLang);
  ghiLog("DEN", denHanhLang ? "Den hanh lang BAT" : "Den hanh lang TAT");
  publishTrangThai(TOPIC_DEN_HL_STATE, denHanhLang);
}

void datDenPhongNgu(bool bat) {
  if (denPhongNgu == bat) return;
  denPhongNgu = bat;
  ghiRelay(RELAY_PN, denPhongNgu);
  ghiLog("DEN", denPhongNgu ? "Den phong ngu BAT" : "Den phong ngu TAT");
  publishTrangThai(TOPIC_DEN_PN_STATE, denPhongNgu);
}

// Nhan lan cham ngay o lan doc dau tien thay tay, khong doi giu hay nha tay. Nhu vay:
// - moi lan cham chi tinh 1 lan, phai nha tay moi tinh lan sau (boQua);
// - module ket o trang thai cham chi doi den toi da 1 lan;
// - lan cham danh dau boQua luc khoi dong khong duoc tinh;
// - trong CHONG_NHIEU_RELAY sau khi relay doi, tin hieu cham bi coi la nhieu.
bool docNutChamOnDinh(int chan, bool &boQua, unsigned long &lanCuoi) {
  unsigned long bayGio = millis();
  if (!DANG_CHAM(chan)) {
    boQua = false;
    return false;
  }
  if (boQua) return false;
  if (bayGio - lanRelayDoiCuoi < CHONG_NHIEU_RELAY) return false;

  boQua = true;  // da tinh lan cham nay, cho nha tay
  if (bayGio - lanCuoi < CHONG_DOI_TOUCH) return false;
  lanCuoi = bayGio;
  return true;
}

void xuLyNutChamDen() {
  // Trong thoi gian bo qua: lan cham nao xuat hien cung danh dau khong tinh.
  if (millis() - thoiDiemXongKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) {
    if (DANG_CHAM(TOUCH_PK)) boQuaChamPK = true;
    if (DANG_CHAM(TOUCH_PN)) boQuaChamPN = true;
  }

  if (docNutChamOnDinh(TOUCH_PK, boQuaChamPK, lanTouchPKCuoi)) {
    ghiLog("TOUCH", "Cham phong khach");
    datDenPhongKhach(!denPhongKhach);
  }
  if (docNutChamOnDinh(TOUCH_PN, boQuaChamPN, lanTouchPNCuoi)) {
    ghiLog("TOUCH", "Cham phong ngu");
    datDenPhongNgu(!denPhongNgu);
  }
}

void xuLyPIRHanhLang() {
  bool pir = digitalRead(PIR_PIN);
  // PIR on dinh sau 30-60 s: trong luc nay chi cap nhat pirCu, khong bat den.
  // Nho vay muc HIGH con giu khi het thoi gian bo qua khong bi tinh la "co nguoi moi".
  if (millis() - thoiDiemXongKhoiDong < BO_QUA_PIR_LUC_KHOI_DONG) {
    pirCu = pir;
    return;
  }

  if (pir == HIGH && pirCu == LOW) {
    lanPhatHienPIRCuoi = millis();
    denHanhLangTuPIR = true;
    if (!denHanhLang) {
      datDenHanhLang(true);
      ghiLog("PIR", "Co nguoi -> Bat den hanh lang");
    }
  }

  if (denHanhLangTuPIR && denHanhLang &&
      millis() - lanPhatHienPIRCuoi >= THOI_GIAN_GIU_DEN_HL) {
    denHanhLangTuPIR = false;
    datDenHanhLang(false);
    ghiLog("PIR", "Het thoi gian -> Tat den hanh lang");
  }

  pirCu = pir;
}

// ================= MQTT: LENH + DONG BO =================
// Payload hop le: "ON" / "OFF". Khac thi bo qua.
bool docLenhBatTat(const String& payload, bool& bat) {
  if (payload == "ON")  { bat = true;  return true; }
  if (payload == "OFF") { bat = false; return true; }
  return false;
}

// Lay gia tri "key" trong JSON phang don gian, vd {"by":"Truong","ts":123}. Khong co tra "".
String layGiaTriJSON(const String& json, const char* key) {
  String tim = String("\"") + key + "\"";
  int i = json.indexOf(tim);
  if (i < 0) return "";
  i = json.indexOf(':', i + tim.length());
  if (i < 0) return "";
  i++;
  while (i < (int)json.length() && json[i] == ' ') i++;
  if (i >= (int)json.length()) return "";
  if (json[i] == '"') {
    int j = json.indexOf('"', i + 1);
    return j < 0 ? "" : json.substring(i + 1, j);
  }
  int j = i;
  while (j < (int)json.length() && json[j] != ',' && json[j] != '}' && json[j] != ' ') j++;
  return json.substring(i, j);
}

// Kiem tra ts: tra "" neu hop le, nguoc lai ma loi
String kiemTraThoiDiemLenh(const String& tsChuoi) {
  if (!daCoGioNTP()) return "CHUA_CO_GIO";
  if (tsChuoi.length() == 0) return "THIEU_TS";
  long long ts = atoll(tsChuoi.c_str());
  long long lech = (long long)time(nullptr) - ts;
  if (lech < 0) lech = -lech;
  if (lech > HAN_LENH_TU_XA) return "TRE";
  return "";
}

void guiKetQua(const char* topic, const String& by, const String& kq) {
  if (!mqttSanSang()) return;
  String s = "{\"by\":\"" + by.substring(0, 24) + "\",\"kq\":\"" + kq + "\"}";
  mqtt.publish(topic, s.c_str(), false);
}

// Story 2 + 3: lenh mo cua tu xa
void xuLyLenhCuaTuXa(const String& json) {
  String by = layGiaTriJSON(json, "by");
  if (by.length() == 0) by = "?";
  String cmd = layGiaTriJSON(json, "cmd");
  String kq;

  if (cmd != "OPEN") kq = "LENH_SAI";
  else {
    kq = kiemTraThoiDiemLenh(layGiaTriJSON(json, "ts"));
    if (kq.length() == 0 && dangKhoaTam) kq = "KHOA_TAM";
    if (kq.length() == 0 && cuaDangMo) kq = "DANG_MO";
  }

  if (kq.length() == 0) {
    kq = "OK";
    moCua("Tu xa: " + by, true);
  }
  ghiLog("CUA", "Lenh tu xa by=" + by + " kq=" + kq);
  guiKetQua(TOPIC_CUA_KETQUA, by, kq);
}

// Story 4: doi PIN cua hoac PIN admin qua MQTT.
// {"loai":"CUA"|"ADMIN","old":"...","new":"...","by":"...","ts":...}
// PIN cua: old = PIN cua cu hoac PIN admin. PIN admin: old = chi PIN admin cu.
// Sai old tinh vao so lan sai (3 lan -> khoa tam). KHONG in/gui lai PIN.
void xuLyDoiPINTuXa(const String& json) {
  String by = layGiaTriJSON(json, "by");
  if (by.length() == 0) by = "?";
  String loai = layGiaTriJSON(json, "loai");
  loai.toUpperCase();
  if (loai.length() == 0) loai = "CUA";
  bool laAdmin = (loai == "ADMIN");
  String pinCu = layGiaTriJSON(json, "old");
  String pinMoi = layGiaTriJSON(json, "new");
  bool saiPINCu = false;

  String kq;
  if (loai != "CUA" && !laAdmin) kq = "LOAI_SAI";
  if (kq.length() == 0) kq = kiemTraThoiDiemLenh(layGiaTriJSON(json, "ts"));
  if (kq.length() == 0 && dangKhoaTam) kq = "KHOA_TAM";
  if (kq.length() == 0) {
    bool dungPINCu = laAdmin ? (pinCu == matKhauAdmin)
                             : (pinCu == matKhauMoCua || pinCu == matKhauAdmin);
    if (!dungPINCu) { kq = "SAI_PIN_CU"; saiPINCu = true; }
  }
  if (kq.length() == 0) kq = kiemTraPINMoi(laAdmin, pinMoi);

  if (kq.length() == 0) {
    if (laAdmin) luuPINAdmin(pinMoi);
    else luuPINMoCua(pinMoi);
    kq = "OK";
  }
  ghiLog("CUA", "Doi PIN " + loai + " tu xa by=" + by + " kq=" + kq);
  if (mqttSanSang()) {
    String s = "{\"by\":\"" + by.substring(0, 24) + "\",\"loai\":\"" + loai + "\",\"kq\":\"" + kq + "\"}";
    mqtt.publish(TOPIC_PIN_KETQUA, s.c_str(), false);
  }
  if (saiPINCu) xuLySaiXacThuc("Sai PIN tu xa");
}

void mqttCallback(char* topic, byte* payload, unsigned int length) {
  String t = String(topic);

  if (t == TOPIC_CUA_SET || t == TOPIC_PIN_SET) {
    String json;
    for (unsigned int i = 0; i < length && i < 200; i++) json += (char)payload[i];
    if (t == TOPIC_CUA_SET) xuLyLenhCuaTuXa(json);
    else xuLyDoiPINTuXa(json);   // khong log payload vi co PIN
    return;
  }

  String p;
  for (unsigned int i = 0; i < length && i < 16; i++) p += (char)payload[i];
  p.trim();
  p.toUpperCase();

  bool bat;
  if (!docLenhBatTat(p, bat)) {
    ghiLog("MQTT", "Payload khong hop le tren " + t);
    return;
  }
  ghiLog("MQTT", "Lenh " + t + " = " + p);

  if (t == TOPIC_DEN_PK_SET) {
    datDenPhongKhach(bat);
  } else if (t == TOPIC_DEN_PN_SET) {
    datDenPhongNgu(bat);
  } else if (t == TOPIC_DEN_HL_SET) {
    denHanhLangTuPIR = false;
    datDenHanhLang(bat);
  } else if (t == TOPIC_QUAT_SET) {
    if (trangThaiGas == GAS_CANH_BAO || trangThaiGas == GAS_THONG_GIO) {
      quatAppMuonBat = bat;
      publishTrangThai(TOPIC_QUAT_STATE, quatHut);
      ghiLog("MQTT", "Luu lenh quat, uu tien gas dang bat");
    } else {
      datQuatHut(bat, true);
    }
  }
}

void dongBoTrangThaiBanDau() {
  publishTrangThai(TOPIC_DEN_PK_STATE, denPhongKhach);
  publishTrangThai(TOPIC_DEN_PN_STATE, denPhongNgu);
  publishTrangThai(TOPIC_DEN_HL_STATE, denHanhLang);
  publishTrangThai(TOPIC_QUAT_STATE, quatHut);
}

// Thu noi broker mot lan (chan toi da ~2 s). Tra ve true neu da noi.
bool ketNoiMQTT() {
  if (brokerIp.length() == 0) return false;
  if (WiFi.status() != WL_CONNECTED) return false;
  if (mqttSanSang()) return true;

  ghiLog("MQTT", "Noi broker " + brokerIp);
  // Last Will: broker tu dat offline neu ESP32 mat ket noi dot ngot
  if (!mqtt.connect(MQTT_CLIENT_ID, TOPIC_STATUS, 0, true, "offline")) {
    ghiLog("MQTT", "Chua noi duoc, rc=" + String(mqtt.state()));
    return false;
  }
  return dangKySauKetNoi();
}

bool dangKySauKetNoi() {
  mqtt.publish(TOPIC_STATUS, "online", true);
  mqtt.subscribe(TOPIC_DEN_PK_SET);
  mqtt.subscribe(TOPIC_DEN_PN_SET);
  mqtt.subscribe(TOPIC_DEN_HL_SET);
  mqtt.subscribe(TOPIC_QUAT_SET);
  mqtt.subscribe(TOPIC_CUA_SET);
  mqtt.subscribe(TOPIC_PIN_SET);
  dongBoTrangThaiBanDau();
  guiTrangThaiCua();
  ghiLog("MQTT", "Da ket noi, da subscribe 6 topic set");
  if (daCoGioNTP()) {
    time_t now = time(nullptr);
    struct tm tg;
    localtime_r(&now, &tg);
    char buf[24];
    strftime(buf, sizeof(buf), "%d/%m/%Y %H:%M:%S", &tg);
    ghiLog("NTP", String("Gio hien tai ") + buf);
  } else {
    ghiLog("NTP", "Chua co gio, lenh cua tu xa se bi tu choi");
  }
  return true;
}

void khoiTaoNTPKhiDaNoiWiFi() {
  configTime(MUI_GIO_GIAY, 0, "pool.ntp.org", "time.google.com");
  ntpDaKhoiTao = true;
}

// Goi trong loop(): giu ket noi va tu noi lai, khong chan cua/gas lau.
void duyTriMang() {
  int pha = phaNoi.load();
  if (pha == DANG_NOI) return;
  if (pha != RANH) {
    phaNoi.store(RANH);
    if (pha == NOI_XONG && WiFi.status() == WL_CONNECTED && mqtt.connected())
      dangKySauKetNoi();
    else {
      wifiClient.stop();
      ghiLog("MQTT", "Ket noi nen that bai");
    }
  }
  if (WiFi.status() != WL_CONNECTED) {
    if (wifiSsid.length() > 0 && millis() - lanThuWiFiCuoi >= CHU_KY_THU_LAI_WIFI) {
      lanThuWiFiCuoi = millis();
      ghiLog("WIFI", "Mat Wi-Fi, thu noi lai");
      WiFi.reconnect();
    }
    return;
  }
  if (!ntpDaKhoiTao) khoiTaoNTPKhiDaNoiWiFi();
  if (brokerIp.length() == 0) return;
  if (mqttSanSang()) {
    mqtt.loop();
    return;
  }
  if (!cuaDangMo && millis() - lanThuMQTTCuoi >= CHU_KY_THU_LAI_MQTT) {
    lanThuMQTTCuoi = millis();
    phaNoi.store(DANG_NOI);
    if (xTaskCreate(noiBrokerNen, "mqtt-retry", 6144, nullptr, 1, nullptr) != pdPASS)
      phaNoi.store(RANH);
  }
}

const char* tenTrangThaiGas() {
  if (trangThaiGas == GAS_CANH_BAO) return "CANH_BAO";
  if (trangThaiGas == GAS_THONG_GIO) return "THONG_GIO";
  return "AN_TOAN";
}

void dongBoMoiTruongMQTT() {
  if (!mqttSanSang()) return;
  if (millis() - lanGuiMoiTruongCuoi < CHU_KY_GUI_MOI_TRUONG) return;
  lanGuiMoiTruongCuoi = millis();

  char buf[128];
  snprintf(buf, sizeof(buf),
           "{\"t\":%.1f,\"h\":%.1f,\"gas\":%d,\"gas_state\":\"%s\"}",
           isnan(nhietDo) ? 0.0f : (float)nhietDo,
           isnan(doAm) ? 0.0f : (float)doAm,
           (int)giaTriGas, tenTrangThaiGas());
  mqtt.publish(TOPIC_MOI_TRUONG, buf, true);
}

// ================= KHOI TAO =================
void khoiTaoChanIO() {
  pinMode(BUZZER_PIN, OUTPUT);
  digitalWrite(BUZZER_PIN, LOW);

  // Dat san muc OFF truoc khi doi sang OUTPUT de han che relay bat nhay luc boot.
  datRelayVeMucTat(RELAY_FAN);
  datRelayVeMucTat(RELAY_PK);
  datRelayVeMucTat(RELAY_HL);
  datRelayVeMucTat(RELAY_PN);

  pinMode(RELAY_FAN, OUTPUT);
  pinMode(RELAY_PK, OUTPUT);
  pinMode(RELAY_HL, OUTPUT);
  pinMode(RELAY_PN, OUTPUT);

  // Bat buoc tat tat ca thiet bi khi khoi dong.
  ghiRelay(RELAY_FAN, false);
  ghiRelay(RELAY_PK, false);
  ghiRelay(RELAY_HL, false);
  ghiRelay(RELAY_PN, false);

  quatHut = false;
  quatAppMuonBat = false;
  denPhongKhach = false;
  denHanhLang = false;
  denHanhLangTuPIR = false;
  denPhongNgu = false;
  pirCu = LOW;

  pinMode(PIR_PIN, INPUT);
  pinMode(TOUCH_PK, INPUT);
  pinMode(TOUCH_PN, INPUT);

  ghiLog("KHOI_TAO", "Tat tat ca relay/den/quat");
}

void khoiTaoLCD() {
  Wire.begin(I2C_SDA, I2C_SCL);

  lcdMoiTruong.init();
  lcdMoiTruong.backlight();
  lcdMoiTruong.clear();
  lcdMoiTruong.setCursor(0, 0); lcdMoiTruong.print("LCD MOI TRUONG OK");
  lcdMoiTruong.setCursor(0, 1); lcdMoiTruong.print("Dang khoi dong...");

  lcdCua.init();
  lcdCua.backlight();
  lcdCua.clear();
  lcdCua.setCursor(0, 0); lcdCua.print("CUA:KHOI DONG");
  lcdCua.setCursor(0, 1); lcdCua.print("CHO HE THONG...");
}

void khoiTaoServo() {
  ESP32PWM::allocateTimer(0);
  servoCua.setPeriodHertz(50);
  servoCua.attach(SERVO_PIN, 500, 2400);
  servoCua.write(GOC_DONG_CUA);
}

void khoiTaoVanTay() {
  serialVanTay.begin(57600, SERIAL_8N1, RXD2, TXD2);
  camBienVanTay.begin(57600);

  if (camBienVanTay.verifyPassword()) {
    coCamBienVanTay = true;
    ghiLog("AS608", "Ket noi thanh cong");
    lcdCua.setCursor(0, 2); lcdCua.print("Van tay: OK");
  } else {
    coCamBienVanTay = false;
    ghiLog("AS608", "Khong tim thay");
    lcdCua.setCursor(0, 2); lcdCua.print("Van tay: LOI");
  }
}

void khoiTaoWiFiMQTT() {
  // Mang thu chi nam trong RAM, chi Preferences luu bo cau hinh da xac nhan.
  WiFi.persistent(false);
  mqtt.setServer(brokerIp.c_str(), MQTT_PORT);
  mqtt.setCallback(mqttCallback);
  mqtt.setBufferSize(256);
  mqtt.setSocketTimeout(2);
  wifiClient.setConnectionTimeout(1500);

  if (wifiSsid.length() == 0) return;

  WiFi.mode(WIFI_STA);
  WiFi.disconnect(true);
  delay(200);

  ghiLog("WIFI", "Ket noi SSID: " + wifiSsid);
  hienThiKetNoi("WIFI:DANG NOI", wifiSsid.substring(0, 16));
  WiFi.begin(wifiSsid.c_str(), wifiPass.c_str());

  unsigned long batDau = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - batDau < 12000) {
    delay(300);
    Serial.print(".");
  }
  Serial.println();

  if (WiFi.status() == WL_CONNECTED) {
    khoiTaoNTPKhiDaNoiWiFi();
    String ip = WiFi.localIP().toString();
    ghiLog("WIFI", "Da ket noi IP: " + ip);
    hienThiKetNoi("WIFI:OK", ip);
    WiFi.setSleep(false);
    if (brokerIp.length() == 0) {
      ghiLog("MQTT", "Chua cau hinh MQTT_BROKER_IP, bo qua");
    } else {
      hienThiKetNoi("MQTT:DANG NOI", brokerIp);
      if (ketNoiMQTT()) {
        hienThiKetNoi("MQTT:OK", "Da noi broker");
      } else {
        hienThiKetNoi("MQTT:LOI", "Se thu lai sau");
      }
    }
  } else {
    ghiLog("WIFI", "Khong ket noi, status=" + String(WiFi.status()) + ", chay offline");
    hienThiKetNoi("WIFI:LOI", "Chay offline", "Kiem tra 2.4GHz");
  }
}

void setup() {
  Serial.begin(115200);
  delay(500);
  thoiDiemKhoiDong = millis();

  Serial.println();
  Serial.println("=== SMART HOME V3.0-S6c MQTT ===");

  khoiTaoBoNhoPIN();
  napCauHinhMang();
  khoiTaoChanIO();
  tuKiemTraRelay();
  khoiTaoLCD();
  dht.begin();
  khoiTaoServo();
  khoiTaoVanTay();
  khoiTaoWiFiMQTT();

  bipNgan(1, 100);
  delay(500);

  lcdMoiTruong.clear();
  hienThiManHinhCho();

  // Moc bo qua dau vao tinh tu day (setup mat ~5 s, rieng AS608 ~3 s).
  thoiDiemXongKhoiDong = millis();
  // Nut cham dang HIGH luc khoi dong: phai nha ra roi cham lai moi tinh.
  boQuaChamPK = DANG_CHAM(TOUCH_PK);
  boQuaChamPN = DANG_CHAM(TOUCH_PN);
  pirCu = digitalRead(PIR_PIN);
  ghiLog("KHOI_TAO", "Xong setup, bat dau bo qua nhap 3 s, PIR 30 s");
}

void loop() {
  dongCuaTheoTimer();
  xuLyKhoaTam();
  xuLyKeypad();
  xuLyVanTay();

  xuLyMoiTruong();
  capNhatLCDMoiTruong();

  xuLyNutChamDen();
  xuLyPIRHanhLang();

  dongBoMoiTruongMQTT();
  theoDoiPIRDebug();
  inTrangThaiIO();
  capNhatCoiBaoDong();

  xuLyUsb();
  if (!usbDangCauHinhMang()) duyTriMang();
  tuTatKhiMatKenh();
}
