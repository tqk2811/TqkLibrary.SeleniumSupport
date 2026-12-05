# Backlog

### [Vừa] `TabSwitch.Dispose` đóng tab hiện tại thay vì tab nó mở

- Vấn đề: `Dispose` chạy `window.close()` trên tab ĐANG được chọn, không kiểm có phải `NewWindowHandle` không. Code bên trong `using` lỡ chuyển sang tab khác thì tab đó bị đóng nhầm; biến `current` đọc xong không dùng. Nếu `SwitchTo().Window(OldWindowHandle)` ném (tab cũ đã đóng) thì exception thoát ra từ `Dispose`.
- Vị trí: `TqkLibrary.SeleniumSupport/TabSwitch.cs:92-110`.
- Vì sao nên làm: chuyển về `NewWindowHandle` rồi mới close, và nuốt `NoSuchWindowException` khi quay về tab cũ.
- Ngày ghi: 2026-11-30.

### [Thấp] `Delay` đồng bộ chặn thread bằng sync-over-async, `Random` dùng chung không an toàn luồng

- Vấn đề: `Delay(int)` gọi `DelayAsync(...).GetAwaiter().GetResult()`; `rd` là `static Random` dùng chung cho mọi profile chạy song song (Random không thread-safe, có thể trả về 0 mãi).
- Vị trí: `TqkLibrary.SeleniumSupport/BaseChromeProfile.cs:322-352`.
- Vì sao nên làm: dùng `Thread.Sleep`/`WaitHandle` cho bản đồng bộ, và khoá hoặc dùng `Random` riêng mỗi thread.
- Ngày ghi: 2026-11-30.

### [Thấp] `GetFreePort` có đua TOCTOU và vòng lặp không giới hạn

- Vấn đề: chọn port ngẫu nhiên rồi chỉ kiểm danh sách listener; port có thể bị chiếm ngay sau khi trả về. Mỗi lần lặp gọi lại `GetActiveTcpListeners()`; seed `DateTime.Now.Millisecond` dễ trùng giữa các lần gọi gần nhau.
- Vị trí: `TqkLibrary.SeleniumSupport/BaseChromeProfile.cs:435-452`.
- Vì sao nên làm: bind `TcpListener(IPAddress.Loopback, 0)` để OS cấp port.
- Ngày ghi: 2026-11-30.

### [Thấp] `ChromeDriverUpdater` chưa chặt chẽ

- Vấn đề: `Directory.GetDirectories(folderLocation, ...)` ném `DirectoryNotFoundException` nếu thư mục chưa tồn tại (chưa tạo trước); `ReadAsStringAsync()` không nhận `cancellationToken`; `GetChromeVersionString` trên Linux/macOS `WaitForExit()` không timeout.
- Vị trí: `TqkLibrary.SeleniumSupport/Helper/ChromeDriverUpdater.cs:51`, `:222`, `:263`, `:146-147`.
- Vì sao nên làm: lần chạy đầu trên máy mới lỗi ngay; huỷ không có tác dụng ở bước đọc JSON.
- Ngày ghi: 2026-11-30.

### [Thấp] `DefaultChromeOptions` tắt mặc định các cơ chế bảo mật

- Vấn đề: tuỳ chọn mặc định bật `--disable-web-security`, `--ignore-certificate-errors`, `--allow-running-insecure-content`, `--no-sandbox`; profile dùng tài khoản thật thì mọi lỗi chứng chỉ/MITM bị bỏ qua âm thầm.
- Vị trí: `TqkLibrary.SeleniumSupport/BaseChromeProfile.cs:116-138`.
- Vì sao nên làm: tách thành tuỳ chọn opt-in hoặc ghi cảnh báo rõ trong tài liệu.
- Ngày ghi: 2026-11-30.

### [Thấp] Chưa có project test

- Vấn đề: chỉ có `TqkLibrary.SeleniumSupport.Demo`; phần thuần C# như chọn URL driver trong `ChromeDriverUpdater` (lọc theo version/platform), các `WaitHelper` builder chưa có unit test.
- Vị trí: `TqkLibrary.SeleniumSupport/Helper/ChromeDriverUpdater.cs:216-252`, `TqkLibrary.SeleniumSupport/Helper/WaitHeplers/`.
- Vì sao nên làm: chặn hồi quy khi Google đổi định dạng JSON hoặc khi sửa logic chờ.
- Ngày ghi: 2026-11-30.
