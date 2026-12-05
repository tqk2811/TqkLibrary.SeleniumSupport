# Backlog

### [Thấp] `Delay` đồng bộ chặn thread bằng sync-over-async

- Vấn đề: `Delay(int)` gọi `DelayAsync(...).GetAwaiter().GetResult()`. (Phần `Random` dùng chung đã khoá, 2026-12-06.)
- Vị trí: `TqkLibrary.SeleniumSupport/BaseChromeProfile.cs` (`Delay(int, CancellationToken)`).
- Vì sao nên làm: đổi sang `Thread.Sleep`/`WaitHandle` sẽ bỏ qua override `DelayAsync` của lớp con (hành vi công khai) nên cần user quyết.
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
