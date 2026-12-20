/*
  Cau hinh Wi-Fi va dia chi broker qua cap USB (A4-05).
  App gui moi lenh mot dong JSON qua Serial 115200, ESP32 tra mot dong JSON co cung "id".
  Dong log thuong bat dau bang '[', dong tra loi bat dau bang '{' nen app tach duoc.

  Lenh:  handshake | status | scan | connect (ssid, pass, broker)
  Loi connect: WRONG_PASS, NO_AP, NO_BROKER, TIMEOUT. Loi chung: BAD_CMD, BAD_ARG.
  Chi luu vao Preferences sau khi broker chap nhan MQTT CONNECT; that bai thi quay lai mang cu.
  Mat khau khong duoc in ra Serial va khong vao log.
*/

#include <atomic>

const char* USB_FW = "3.0-S6c";
const unsigned long USB_CHO_KET_NOI = 15000;

String usbDong;
bool usbDongQuaDai = false;
bool usbDangQuet = false;
long usbIdQuet = 0;
bool usbDangThuMang = false;
bool usbDangThuBroker = false;
long usbIdKetNoi = 0;
unsigned long usbBatDauThuMang = 0;
String usbSsidMoi, usbPassMoi, usbBrokerMoi;
// Chi task MQTT ghi ket qua. Loop giu nguyen cau hinh thu den khi task hoan tat.
std::atomic<int> usbKetQuaBroker{0};

// Lay gia tri chuoi cua "khoa" trong dong JSON phang. Xu ly \" va \\.
String usbLayChuoi(const String& json, const char* khoa) {
  String mau = String("\"") + khoa + "\":\"";
  int i = json.indexOf(mau);
  if (i < 0) return "";
  i += mau.length();
  String kq;
  for (; i < (int)json.length(); i++) {
    char c = json[i];
    if (c == '\\' && i + 1 < (int)json.length()) { kq += json[++i]; continue; }
    if (c == '"') break;
    kq += c;
  }
  return kq;
}

// Lay gia tri so, -1 neu khong co.
long usbLaySo(const String& json, const char* khoa) {
  String mau = String("\"") + khoa + "\":";
  int i = json.indexOf(mau);
  if (i < 0) return -1;
  return json.substring(i + mau.length()).toInt();
}

String usbThoat(const String& s) {
  String kq;
  for (size_t i = 0; i < s.length(); i++) {
    if (s[i] == '"' || s[i] == '\\') kq += '\\';
    kq += s[i];
  }
  return kq;
}

void usbTraLoi(long id, bool ok, const String& them = "") {
  String line = String("{\"id\":") + id + (ok ? ",\"ok\":true" : ",\"ok\":false");
  if (them.length()) line += "," + them;
  line += "}\n";
  Serial.write((const uint8_t*)line.c_str(), line.length());
}

void usbTraLoi(long id, const char* maLoi) {
  usbTraLoi(id, false, String("\"err\":\"") + maLoi + "\"");
}

// Luu ca bo trong mot key de lan ghi loi khong de lai cau hinh tron cu va moi.
struct CauHinhMangUsb {
  char ssid[33];
  char pass[64];
  char broker[254];
};

void napCauHinhMang() {
  CauHinhMangUsb mang{};
  if (boNho.getBytesLength("mang_usb") == sizeof(mang) &&
      boNho.getBytes("mang_usb", &mang, sizeof(mang)) == sizeof(mang) &&
      mang.ssid[32] == '\0' && mang.pass[63] == '\0' && mang.broker[253] == '\0') {
    wifiSsid = mang.ssid;
    wifiPass = mang.pass;
    brokerIp = mang.broker;
    return;
  }
  wifiSsid = boNho.getString("wifi_ssid", ssid);
  wifiPass = boNho.getString("wifi_pass", pass);
  brokerIp = boNho.getString("broker_ip", MQTT_BROKER_IP);
}

bool daLuuCauHinhMang() {
  return boNho.isKey("mang_usb") || boNho.isKey("wifi_ssid");
}

void usbTrangThai(long id) {
  bool wifiOk = WiFi.status() == WL_CONNECTED;
  String them = String("\"wifi\":") + (wifiOk ? "true" : "false") +
                ",\"broker\":" + (mqttSanSang() ? "true" : "false") +
                ",\"ssid\":\"" + usbThoat(wifiSsid) + "\"" +
                ",\"brokerIp\":\"" + usbThoat(brokerIp) + "\"" +
                ",\"ip\":\"" + (wifiOk ? WiFi.localIP().toString() : String("")) + "\"";
  usbTraLoi(id, true, them);
}

void usbTraKetQuaQuet(long id, int n) {
  String ds = "\"list\":[";
  int dem = 0;
  for (int i = 0; i < n && dem < 15; i++) {
    String ten = WiFi.SSID(i);
    if (ten.length() == 0) continue;
    if (dem++ > 0) ds += ",";
    ds += String("{\"ssid\":\"") + usbThoat(ten) + "\",\"rssi\":" + WiFi.RSSI(i) +
          ",\"locked\":" + (WiFi.encryptionType(i) != WIFI_AUTH_OPEN ? "true" : "false") + "}";
  }
  WiFi.scanDelete();
  usbTraLoi(id, true, ds + "]");
}

void usbQuet(long id) {
  if (usbDangThuMang || usbDangQuet) {
    usbTraLoi(id, "BUSY");
    return;
  }
  usbIdQuet = id;
  int n = WiFi.scanNetworks(true);
  if (n == WIFI_SCAN_RUNNING) usbDangQuet = true;
  else usbTraKetQuaQuet(id, n);
}

void usbThuBroker(void*) {
  bool ok;
  {
    WiFiClient socket;
    socket.setConnectionTimeout(2000);
    PubSubClient thu(socket);
    thu.setServer(usbBrokerMoi.c_str(), MQTT_PORT);
    thu.setSocketTimeout(2);
    // ID rieng de lan thu khong day client dang chay khoi broker.
    String idThu = "usb-" + WiFi.macAddress();
    idThu.replace(":", "");
    ok = thu.connect(idThu.c_str());
    if (ok) thu.disconnect();
  }
  usbKetQuaBroker.store(ok ? 1 : -1);
  vTaskDelete(nullptr);
}

void usbBatDauWiFi(const String& ten, const String& matKhau) {
  WiFi.disconnect(false);
  if (ten.length() > 0) WiFi.begin(ten.c_str(), matKhau.c_str());
}

void usbKetThucThuMang(const char* loi) {
  usbDangThuMang = false;
  usbDangThuBroker = false;
  usbPassMoi = "";
  if (loi != nullptr) {
    ghiLog("USB", String("That bai: ") + loi + ", giu cau hinh cu");
    usbBatDauWiFi(wifiSsid, wifiPass);
    usbTraLoi(usbIdKetNoi, loi);
    return;
  }
  String ip = WiFi.localIP().toString();
  ghiLog("USB", "Da luu mang moi, IP " + ip);
  hienThiKetNoi("WIFI:OK", ip);
  usbTraLoi(usbIdKetNoi, true, String("\"ip\":\"") + ip + "\"");
}

void usbTiepTucThuMang() {
  wl_status_t st = WiFi.status();
  if (usbDangThuBroker) {
    int kq = usbKetQuaBroker.load();
    if (kq == 0) return;
    if (kq < 0 || st != WL_CONNECTED || WiFi.SSID() != usbSsidMoi) {
      usbKetThucThuMang("NO_BROKER");
      return;
    }
    CauHinhMangUsb mang{};
    usbSsidMoi.toCharArray(mang.ssid, sizeof(mang.ssid));
    usbPassMoi.toCharArray(mang.pass, sizeof(mang.pass));
    usbBrokerMoi.toCharArray(mang.broker, sizeof(mang.broker));
    if (boNho.putBytes("mang_usb", &mang, sizeof(mang)) != sizeof(mang)) {
      usbKetThucThuMang("SAVE_FAILED");
      return;
    }
    wifiSsid = usbSsidMoi;
    wifiPass = usbPassMoi;
    brokerIp = usbBrokerMoi;
    mqtt.setServer(brokerIp.c_str(), MQTT_PORT);
    lanThuMQTTCuoi = millis() - CHU_KY_THU_LAI_MQTT;
    usbKetThucThuMang(nullptr);
    return;
  }
  if (st == WL_CONNECTED && WiFi.SSID() == usbSsidMoi) {
    khoiTaoNTPKhiDaNoiWiFi();
    usbKetQuaBroker.store(0);
    usbDangThuBroker = true;
    if (xTaskCreate(usbThuBroker, "usb-mqtt", 6144, nullptr, 1, nullptr) != pdPASS)
      usbKetThucThuMang("NO_BROKER");
    return;
  }
  if (st == WL_NO_SSID_AVAIL) usbKetThucThuMang("NO_AP");
  else if (st == WL_CONNECT_FAILED) usbKetThucThuMang("WRONG_PASS");
  else if (millis() - usbBatDauThuMang >= USB_CHO_KET_NOI) usbKetThucThuMang("TIMEOUT");
}

bool usbDangCauHinhMang() {
  return usbDangThuMang || usbDangQuet;
}

void usbKetNoi(long id, const String& ssidMoi, const String& passMoi, const String& brokerMoi) {
  if (phaNoi.load() != RANH || usbDangCauHinhMang()) {
    usbTraLoi(id, "BUSY");
    return;
  }
  if (ssidMoi.length() == 0 || ssidMoi.length() > 32 || passMoi.length() > 63 ||
      brokerMoi.length() == 0 || brokerMoi.length() > 253) {
    usbTraLoi(id, "BAD_ARG");
    return;
  }
  ghiLog("USB", "Thu mang moi: " + ssidMoi);
  hienThiKetNoi("WIFI:THU MANG MOI", ssidMoi.substring(0, 16));
  usbIdKetNoi = id;
  usbSsidMoi = ssidMoi;
  usbPassMoi = passMoi;
  usbBrokerMoi = brokerMoi;
  usbDangThuMang = true;
  wifiClient.stop(); // Broker cu phat Last Will khi mat ket noi.
  usbBatDauWiFi(usbSsidMoi, usbPassMoi);
  usbBatDauThuMang = millis();
}

// A live exchange returns a fresh challenge. Only a reply to a recent
// challenge proves a two-way link. A cable or a serial monitor is not enough.
long usbMa = 0;
uint32_t usbLucCapMa = 0;
uint32_t lucConKenh = 0;
bool daTatKhiMatKenh = false;

void usbThietBi(long id, const String& dong, bool dat) {
  uint32_t now = millis();
  bool hopLe = usbMa > 0 && usbLaySo(dong, "ack") == usbMa && now - usbLucCapMa < 10000;
  if (dat && !hopLe) {
    usbTraLoi(id, "NO_SESSION");
    return;
  }
  if (hopLe) {
    lucConKenh = now;
    daTatKhiMatKenh = false;
  }
  if (dat) {
    String tt = usbLayChuoi(dong, "value");
    String tb = usbLayChuoi(dong, "device");
    bool bat = tt == "ON";
    if (!bat && tt != "OFF") { usbTraLoi(id, "BAD_CMD"); return; }
    if (tb == "pk") datDenPhongKhach(bat);
    else if (tb == "pn") datDenPhongNgu(bat);
    else if (tb == "hl") {
      denHanhLangTuPIR = false;
      datDenHanhLang(bat);
    } else if (tb == "fan") {
      if (trangThaiGas == GAS_AN_TOAN) datQuatHut(bat, true);
      else datQuatHut(true, false);
    } else { usbTraLoi(id, "BAD_CMD"); return; }
  }
  usbMa = 1 + (esp_random() % 2000000000UL);
  usbLucCapMa = now;
  char buf[288];
  snprintf(buf, sizeof(buf),
    "\"name\":\"SmartHome\",\"next\":%ld,\"pk\":%d,\"pn\":%d,\"hl\":%d,\"fan\":%d,"
    "\"t\":%.1f,\"h\":%.1f,\"gas\":%d,\"gas_state\":\"%s\"",
    usbMa, denPhongKhach, denPhongNgu, denHanhLang, quatHut,
    nhietDo, doAm, (int)giaTriGas, tenTrangThaiGas());
  usbTraLoi(id, true, String(buf));
}

void tuTatKhiMatKenh() {
  const uint32_t han = 5UL * 60 * 1000;
  uint32_t now = millis();
  if (WiFi.status() == WL_CONNECTED && mqttSanSang()) {
    lucConKenh = now;
    daTatKhiMatKenh = false;
    return;
  }
  if (daTatKhiMatKenh || now - lucConKenh < han) return;
  daTatKhiMatKenh = true;
  datDenPhongKhach(false);
  datDenPhongNgu(false);
  if (!denHanhLangTuPIR) datDenHanhLang(false);
  quatAppMuonBat = false;
  if (trangThaiGas == GAS_AN_TOAN && soLanGasVuotNguong == 0) datQuatHut(false, false);
  ghiLog("OFFLINE", "Mat MQTT va USB 5 phut, tat tai thu cong, giu PIR va uu tien gas");
}

void usbXuLyDong(const String& dong) {
  if (dong.length() == 0 || dong[0] != '{') return;
  long id = usbLaySo(dong, "id");
  String lenh = usbLayChuoi(dong, "cmd");
  if ((lenh == "live" || lenh == "set") && id > 0 && usbLaySo(dong, "v") == 1) {
    usbThietBi(id, dong, lenh == "set");
  } else if (lenh == "handshake") {
    usbTraLoi(id, true, String("\"name\":\"SmartHome\",\"fw\":\"") + USB_FW +
                        "\",\"configured\":" + (daLuuCauHinhMang() ? "true" : "false"));
  } else if (lenh == "status") {
    usbTrangThai(id);
  } else if (lenh == "scan") {
    usbQuet(id);
  } else if (lenh == "connect") {
    usbKetNoi(id, usbLayChuoi(dong, "ssid"), usbLayChuoi(dong, "pass"), usbLayChuoi(dong, "broker"));
  } else {
    usbTraLoi(id, "BAD_CMD");
  }
}

// Goi trong loop(): gom tung ky tu den khi gap '\n', khong chan.
void xuLyUsb() {
  if (usbDangQuet) {
    int n = WiFi.scanComplete();
    if (n != WIFI_SCAN_RUNNING) {
      usbDangQuet = false;
      usbTraKetQuaQuet(usbIdQuet, n);
    }
  }
  if (usbDangThuMang) usbTiepTucThuMang();
  for (int i = 0; i < 128 && Serial.available(); i++) {
    char c = Serial.read();
    if (c == '\r') continue;
    if (c == '\n') {
      if (!usbDongQuaDai) usbXuLyDong(usbDong);
      usbDong = "";
      usbDongQuaDai = false;
    } else if (usbDong.length() < 400) {
      usbDong += c;
    } else {
      usbDongQuaDai = true;
    }
  }
}
