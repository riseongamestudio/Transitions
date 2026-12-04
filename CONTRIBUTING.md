# Đóng góp

Đọc [quy định RiseOn tại revision đã khóa](https://github.com/riseongamestudio/upm/blob/9c0b5e62cb4327e96d84d67125078c153baf3dba/CONTRIBUTING.md) trước khi sửa hoặc phát hành package.

Code và comment dùng tiếng Anh Mỹ; tài liệu dùng tiếng Việt. File C# dùng UTF-8 BOM, CRLF và không có newline cuối file. Ghi thay đổi và hướng dẫn nâng cấp trong `[Unreleased]`.

## Kiểm tra

Chạy `python tools/riseon.py bootstrap`, cài requirements từ đường dẫn được trả về, rồi chạy `python tools/riseon.py check --worktree --all --network`. Launcher kiểm SHA-256 của tooling theo `riseon-tooling.json`; khi nâng tooling phải đổi đồng thời pin/digest và `uses`/`with.tooling-sha` của hai workflow Lint và Release.

Chạy EditMode tests với Unity 6000.3.19f1 trong project kiểm thử riêng có Odin Inspector hợp lệ và khai báo `com.riseon.transitions` trong `testables`. Kiểm tra compile Runtime, Editor và Tests sau mỗi thay đổi dependency.

## Phát hành

Workflow Release dùng `contents: write` và kế thừa secret `UPM_INDEX_TOKEN` để yêu cầu registry Index sau khi upload. Token cần quyền chạy workflow Index của `riseongamestudio/upm`. Tác vụ yêu cầu Index sẽ báo lỗi nếu token thiếu hoặc bị từ chối, dù upload đã thành công.

Ghi thay đổi trong `[Unreleased]`, không tự nâng version hay đóng CHANGELOG: `python tools/riseon.py release com.riseon.transitions <version>` nâng version, đóng mục CHANGELOG, cập nhật documentationUrl và tạo tag `v<version>`; chạy `--dry-run` trước, sau đó kiểm bằng `release-status`. Phá API thì nâng major. Người bảo trì chỉ phát hành khi được yêu cầu; không sửa tag hoặc asset đã phát hành.
