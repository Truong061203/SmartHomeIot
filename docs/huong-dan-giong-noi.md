# Giọng nói offline trên Windows

## Cài đặt

1. Tải [Zipformer-vi int8 2025-04-20](https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-zipformer-vi-int8-2025-04-20.tar.bz2). Giải nén và đặt ba file ONNX cùng tokens.txt ngay trong `app/models/zipformer-vi-2025/`. Không cần bpe.model hay test_wavs. App kiểm tra SHA256 của bốn file trước khi nạp. Model nằm ngoài Git.
2. Từ thư mục app chạy `dotnet build SmartHome.sln -c Release` và `dotnet test SmartHome.sln -c Release --no-build`. Giữ nguyên thư mục runtimes khi sao chép bản build.
3. Nếu bổ sung model sau khi đã build, chép vào thư mục tương ứng trong models cạnh SmartHome.exe hoặc build lại.

## Hoạt động

Whisper đã được gỡ (17/12), Zipformer là bộ nhận dạng duy nhất. Máy Windows x64 dùng Sherpa-ONNX 2.0.4, CPU 2 luồng, greedy_search. App nạp model ở nền, lọc tiếng đệm “ừ”, “ờ” và ký tự rác. Khi model thiếu hoặc nạp lỗi, màn Giọng nói báo lỗi và không có đường lùi. Hủy hoặc không nghe rõ không kích hoạt nhận dạng lại.

SmartHome.csproj dùng PackageDownload chỉ lấy binding .NET và sherpa-onnx-c-api.dll. Không sao chép onnxruntime.dll 1.28.2 của Sherpa lên bản 1.32.0 mà khuôn mặt sử dụng. Khi nâng gói, kiểm tra lại hai thứ tự nạp, khởi động đồng thời, kết quả embedding và bản publish x64.

Khi khởi động, service nạp model ở nền (`LamNongAsync`) để câu đầu không phải chờ.

Bấm mic hoặc Space để nói, bấm lại để gửi ngay. Bộ lọc RMS ước lượng tiếng nền trước khi nói. Ngưỡng bắt đầu là 1,8 lần mức nền (tối thiểu 0,005) trong 100 ms liên tục. Ngưỡng duy trì là 1,35 lần mức nền (tối thiểu 0,005). Tự dừng sau 800 ms yên lặng hoặc khi đủ 8 giây. Giữ 200 ms hai đầu và đệm câu ngắn đã có tiếng lên tối thiểu 1,2 giây. Tiếng nền lớn vẫn có thể kích hoạt, cần thử với micro thực.

## Kiểm tra trên máy demo

- Chờ log “Nạp Zipformer-vi int8 2025”, mở camera rồi thử “bật quạt”, “tắt quạt phòng ngủ”, “bật đèn của phòng khách”, “tắt đèn phòng khách một chút”, “bật đèn phòng khách và quạt”, “tắt đèn phòng ngủ và hành lang”.
- Thử “đừng bật quạt”, “bật đèn”, “bật đèn phòng khách và máy lạnh”, “bật đèn rồi tắt quạt”, “mở cửa”. Các câu này không được gửi lệnh. Với “Bật điện” hoặc “Tôi muốn bật điện”, app hỏi lại tên phòng. “Bật điện phòng khách”, “bật đèn ngủ” và “bật quạt lên” được hỗ trợ.
- Thử im lặng 8 giây, dừng bằng tay sát lúc tự dừng và rời trang khi đang ghi. Kiểm tra không phát sinh lệnh trùng. Thử hỏi “nhiệt độ bao nhiêu” và “có gas không”.
- Đo khi nói liên tục và sau khi nghỉ 60 giây. Ghi riêng thời gian thu âm, nhận dạng Zipformer và chờ ESP32 xác nhận. Màn hình báo “Đã bật/Đã tắt, ESP32 đã xác nhận” khi nhận đúng topic state; “Đã gửi lệnh” chỉ xác nhận gửi MQTT (chế độ mock khi ESP32 offline). Để kiểm tra ESP32 thật, dùng CheDoMock=false.

Xem [ghi chú thử nghiệm Whisper trước khi chuyển sang Zipformer](archive/giong-noi-whisper-2026-12-16.md) để đối chiếu lịch sử.

## Phản hồi Hoài My offline

Ứng dụng dùng 79 đoạn WAV PCM 16 bit, mono 24 kHz trong `Resources/Audio/HoaiMy`. Build và publish chép các tệp này cạnh ứng dụng. Nguồn giọng [Hoài My trên SpeakScribe](https://speakscribe.me/voices/vietnamese/vi-vn-hoaimyneural) dùng mã `vi-VN-HoaiMyNeural`. Chỉ các câu cố định và số đọc được tổng hợp trực tuyến trong lúc chuẩn bị tài nguyên. Khi chạy, ứng dụng đọc WAV bằng NAudio. Không cần Python, dịch vụ TTS hay khóa API.

- Bỏ chọn **Đọc phản hồi · Hoài My** để dừng phát và tắt đọc đến khi rời trang. Khi đang đọc, nút mic và phím Space không bắt đầu bản ghi mới. Rời trang sẽ hủy phát.
- `CauDoc.cs` chọn tên tệp theo kết quả điều khiển hoặc cảm biến. Các câu gửi MQTT nói “đã gửi lệnh”. Với nhóm thiết bị, tên cụ thể nằm trên giao diện. Kết quả ESP32 xác nhận hay quá 3 giây chưa xác nhận chỉ hiện bằng chữ, loa vẫn đọc “đã gửi lệnh”.
- Nhiệt độ và độ ẩm được làm tròn đến số nguyên gần nhất khi đọc, giao diện giữ một chữ số thập phân. Khí ga đọc trạng thái, giá trị số hiển thị trên màn hình. Nếu ESP32 offline, loa thông báo đây là số đo gần nhất.
- `LoaService.cs` ghép dữ liệu PCM rồi phát trong một phiên WaveOutEvent. Thiếu WAV, sai định dạng hoặc không mở được loa thì ghi cảnh báo và giữ phản hồi chữ. Không gửi lại lệnh.
- Chạy `dotnet test SmartHome.sln -c Release --filter FullyQualifiedName~LoaTests` từ app để kiểm tra tài nguyên và cách chọn câu. Khi thử trên giao diện, kiểm tra thêm phím Space trong lúc phát, bỏ chọn giữa câu và chuyển trang.
