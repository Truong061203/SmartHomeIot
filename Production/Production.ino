/*
  SMART HOME ESP32 - V2.5 ADMIN + BLYNK BAO_DONG - NO EMAIL
  Board: ESP32-WROOM-32U 38 chan

  Cap nhat V2.4:
  - Khong dung Email, chi canh bao ve Blynk App/Web.
  - Chi dung 1 Event Blynk: bao_dong. Khong gui thong bao khi mo cua.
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

#define BLYNK_TEMPLATE_ID   "TMPL6Z-Z1EwdM"
#define BLYNK_TEMPLATE_NAME "Smart Home ESP32"
#define BLYNK_AUTH_TOKEN    "s42tLhPq197BE5oMJY_wzvs-O5SKoqo5"

#include <WiFi.h>
#include <BlynkSimpleEsp32.h>
#include <Wire.h>
#include <LiquidCrystal_I2C.h>
#include <Keypad.h>
#include <ESP32Servo.h>
#include <Adafruit_Fingerprint.h>
#include <DHT.h>
#include <Preferences.h>

// ================= WIFI =================
// char ssid[] = "TP-LINK_B104";
// char pass[] = "87791822";

char ssid[] = "VFAST Mesh";
char pass[] = "vfast@8386#";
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


const bool RELAY_ACTIVE_LOW = true;

// ================= CAU HINH HE THONG =================
const String PIN_MAC_DINH = "123";
const String MASTER_PIN = "9999";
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
const unsigned long CHU_KY_GUI_BLYNK = 5000;

const unsigned long BO_QUA_NHAP_LUC_KHOI_DONG = 3000;
const unsigned long BO_QUA_GAS_LUC_KHOI_DONG = 30000;
const unsigned long CHONG_DOI_KEYPAD = 250;
const unsigned long CHONG_DOI_TOUCH = 300;

const int NGUONG_GAS_BAT_CANH_BAO = 1800;
const int NGUONG_GAS_TAT_CANH_BAO = 1500;
const int SO_LAN_DOC_GAS_CANH_BAO = 2;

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
bool touchPKCu = LOW;
bool touchPNCu = LOW;
bool pirCu = LOW;

// ================= TIMER =================
unsigned long thoiDiemKhoiDong = 0;
unsigned long lanDocCamBienCuoi = 0;
unsigned long lanCapNhatLCDCuoi = 0;
unsigned long lanGuiBlynkCuoi = 0;
unsigned long lanPhatHienPIRCuoi = 0;
unsigned long lanNhanKeyCuoi = 0;
unsigned long lanTouchPKCuoi = 0;
unsigned long lanTouchPNCuoi = 0;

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
void datRelayVeMucTat(int chan) {
  digitalWrite(chan, RELAY_ACTIVE_LOW ? HIGH : LOW);
}

void ghiRelay(int chan, bool bat) {
  if (RELAY_ACTIVE_LOW) digitalWrite(chan, bat ? LOW : HIGH);
  else digitalWrite(chan, bat ? HIGH : LOW);
}

// ================= BLYNK EVENT =================

void guiBaoDong(String noiDung) {
  if (!Blynk.connected()) {
    ghiLog("BLYNK", "Chua ket noi, khong gui duoc bao_dong: " + noiDung);
    return;
  }
  Blynk.logEvent("bao_dong", noiDung);
  ghiLog("BLYNK", "Event bao_dong: " + noiDung);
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
  ghiLog("BO_NHO", "PIN mo cua da nap: " + matKhauMoCua);
}

void luuPINMoCua(String pinMoi) {
  matKhauMoCua = pinMoi;
  boNho.putString("pin_user", matKhauMoCua);
  ghiLog("BO_NHO", "Da luu PIN moi");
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
  lcdCua.setCursor(0, 2); lcdCua.print("PIN=MK mo cua");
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
  lcdCua.setCursor(0, 0); lcdCua.print("DOI PIN:NHAP MOI");
  lcdCua.setCursor(0, 1); lcdCua.print("PIN:             ");
  lcdCua.setCursor(4, 1);
  inSaoMatKhau(adminNhap);
  lcdCua.setCursor(13, 1);
  lcdCua.print("#OK");
  lcdCua.setCursor(0, 2); lcdCua.print("Toi thieu 3 so");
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
void moCua(String lyDo) {
  dangKhoaTam = false;
  soLanSai = 0;
  maDangNhap = "";

  thongBaoLCD("CUA:MO THANHCONG", "DONG SAU 5 GIAY", lyDo);
  ghiLog("CUA", "Mo cua - " + lyDo);

  servoCua.write(GOC_MO_CUA);
  cuaDangMo = true;
  thoiDiemMoCua = millis();
  bipNgan(1, 120);

  if (Blynk.connected()) {
    Blynk.virtualWrite(V8, 1);
  }
}

void dongCuaTheoTimer() {
  if (!cuaDangMo) return;
  if (millis() - thoiDiemMoCua < THOI_GIAN_MO_CUA) return;

  servoCua.write(GOC_DONG_CUA);
  cuaDangMo = false;
  ghiLog("CUA", "Tu dong dong cua");

  if (Blynk.connected()) Blynk.virtualWrite(V8, 0);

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

    if (Blynk.connected()) {
      guiBaoDong("Canh bao dot nhap: Sai PIN/Van tay qua 3 lan");
    }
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
    if (WiFi.status() == WL_CONNECTED) Blynk.run();
    delay(30);
  }
  return false;
}

bool choNhaTayRa(unsigned long timeoutMs) {
  thongBaoLCD("VAN TAY", "Hay nha tay ra", "Cho tiep tuc...");
  unsigned long batDau = millis();
  while (millis() - batDau < timeoutMs) {
    if (camBienVanTay.getImage() == FINGERPRINT_NOFINGER) return true;
    if (WiFi.status() == WL_CONNECTED) Blynk.run();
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
    if (adminNhap == MASTER_PIN) {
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
  else if (key == '3') {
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
    if (adminNhap.length() < 3) {
      thongBaoLCD("PIN QUA NGAN", "Toi thieu 3 so");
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
      luuPINMoCua(pinMoiTam);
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
  if (millis() - thoiDiemKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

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
  if (millis() - thoiDiemKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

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

  if (Blynk.connected()) Blynk.virtualWrite(V7, quatHut);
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
          ghiLog("GAS", "AN TOAN -> CANH BAO");
          datQuatHut(true, false);
          if (Blynk.connected()) {
            guiBaoDong("Canh bao khi gas vuot nguong");
          }
        }
      } else {
        soLanGasVuotNguong = 0;
        datQuatHut(quatAppMuonBat, false);
      }
      break;

    case GAS_CANH_BAO:
      datQuatHut(true, false);
      if (giaTriGas <= NGUONG_GAS_TAT_CANH_BAO) {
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
  if (Blynk.connected()) Blynk.virtualWrite(V4, denPhongKhach);
}

void datDenHanhLang(bool bat) {
  if (denHanhLang == bat) return;
  denHanhLang = bat;
  ghiRelay(RELAY_HL, denHanhLang);
  ghiLog("DEN", denHanhLang ? "Den hanh lang BAT" : "Den hanh lang TAT");
  if (Blynk.connected()) Blynk.virtualWrite(V5, denHanhLang);
}

void datDenPhongNgu(bool bat) {
  if (denPhongNgu == bat) return;
  denPhongNgu = bat;
  ghiRelay(RELAY_PN, denPhongNgu);
  ghiLog("DEN", denPhongNgu ? "Den phong ngu BAT" : "Den phong ngu TAT");
  if (Blynk.connected()) Blynk.virtualWrite(V6, denPhongNgu);
}

void xuLyNutChamDen() {
  if (millis() - thoiDiemKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

  bool touchPK = digitalRead(TOUCH_PK);
  bool touchPN = digitalRead(TOUCH_PN);

  if (touchPK == HIGH && touchPKCu == LOW) {
    if (millis() - lanTouchPKCuoi >= CHONG_DOI_TOUCH) {
      lanTouchPKCuoi = millis();
      datDenPhongKhach(!denPhongKhach);
    }
  }

  if (touchPN == HIGH && touchPNCu == LOW) {
    if (millis() - lanTouchPNCuoi >= CHONG_DOI_TOUCH) {
      lanTouchPNCuoi = millis();
      datDenPhongNgu(!denPhongNgu);
    }
  }

  touchPKCu = touchPK;
  touchPNCu = touchPN;
}

void xuLyPIRHanhLang() {
  if (millis() - thoiDiemKhoiDong < BO_QUA_NHAP_LUC_KHOI_DONG) return;

  bool pir = digitalRead(PIR_PIN);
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

// ================= BLYNK =================
BLYNK_WRITE(V0) {
  if (param.asInt() == 1 && !dangKhoaTam) {
    moCua("Mo tu Blynk");
    Blynk.virtualWrite(V0, 0);
  }
}

BLYNK_WRITE(V4) {
  datDenPhongKhach(param.asInt());
}

BLYNK_WRITE(V5) {
  denHanhLangTuPIR = false;
  datDenHanhLang(param.asInt());
}

BLYNK_WRITE(V6) {
  datDenPhongNgu(param.asInt());
}

BLYNK_WRITE(V7) {
  bool giaTri = param.asInt();
  if (trangThaiGas == GAS_CANH_BAO || trangThaiGas == GAS_THONG_GIO) {
    quatAppMuonBat = giaTri;
    Blynk.virtualWrite(V7, 1);
    ghiLog("BLYNK", "Luu lenh quat, uu tien gas dang bat");
  } else {
    datQuatHut(giaTri, true);
  }
}

void dongBoBlynkDinhKy() {
  if (!Blynk.connected()) return;
  if (millis() - lanGuiBlynkCuoi < CHU_KY_GUI_BLYNK) return;
  lanGuiBlynkCuoi = millis();

  Blynk.virtualWrite(V1, nhietDo);
  Blynk.virtualWrite(V2, doAm);
  Blynk.virtualWrite(V3, giaTriGas);
  ghiLog("BLYNK", "Gui cam bien V1,V2,V3 len Dashboard");
}

void dongBoTrangThaiBanDauLenBlynk() {
  if (!Blynk.connected()) return;

  Blynk.virtualWrite(V4, denPhongKhach);
  Blynk.virtualWrite(V5, denHanhLang);
  Blynk.virtualWrite(V6, denPhongNgu);
  Blynk.virtualWrite(V7, quatHut);
  Blynk.virtualWrite(V8, cuaDangMo ? 1 : 0);
  ghiLog("BLYNK", "Dong bo trang thai ban dau");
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

void khoiTaoWiFiBlynk() {
  WiFi.mode(WIFI_STA);
  WiFi.disconnect(true);
  delay(200);

  ghiLog("WIFI", "Ket noi SSID: " + String(ssid));
  hienThiKetNoi("WIFI:DANG NOI", String(ssid).substring(0, 16));
  WiFi.begin(ssid, pass);

  unsigned long batDau = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - batDau < 12000) {
    delay(300);
    Serial.print(".");
  }
  Serial.println();

  if (WiFi.status() == WL_CONNECTED) {
    String ip = WiFi.localIP().toString();
    ghiLog("WIFI", "Da ket noi IP: " + ip);
    hienThiKetNoi("WIFI:OK", ip);
    Blynk.config(BLYNK_AUTH_TOKEN);
    hienThiKetNoi("BLYNK:DANG NOI", "Cho cloud...");
    if (Blynk.connect(5000)) {
      ghiLog("BLYNK", "Da ket noi");
      hienThiKetNoi("BLYNK:OK", "Da dong bo app");
      dongBoTrangThaiBanDauLenBlynk();
    } else {
      ghiLog("BLYNK", "Chua ket noi, chay offline");
      hienThiKetNoi("BLYNK:LOI", "Chay offline");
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
  Serial.println("=== SMART HOME V2.5 ADMIN + BLYNK BAO_DONG ===");

  khoiTaoBoNhoPIN();
  khoiTaoChanIO();
  khoiTaoLCD();
  dht.begin();
  khoiTaoServo();
  khoiTaoVanTay();
  khoiTaoWiFiBlynk();

  bipNgan(1, 100);
  delay(500);

  lcdMoiTruong.clear();
  hienThiManHinhCho();
}

void loop() {
  if (WiFi.status() == WL_CONNECTED) Blynk.run();

  xuLyKhoaTam();
  xuLyKeypad();
  xuLyVanTay();
  dongCuaTheoTimer();

  xuLyMoiTruong();
  capNhatLCDMoiTruong();

  xuLyNutChamDen();
  xuLyPIRHanhLang();

  dongBoBlynkDinhKy();
  capNhatCoiBaoDong();
}
