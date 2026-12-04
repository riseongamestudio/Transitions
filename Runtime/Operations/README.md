# Operation

[← Lớp nền](../README.md)

Operation tách phép toán trên kiểu giá trị khỏi modifier/source. Lấy phép đang dùng qua
`Operation<Contract>.Instance`; kết quả là `null` khi không có bản cài.

## Độ chính xác và đơn vị kênh

`IAffine.Read`, delta của `IAffine.Offset` và các kênh velocity dùng **double**.
Mix đọc `x0 = Read(rest, c)`, tính trực tiếp `delta = (sign * A - 1) * x0 + B`, rồi
gọi `Offset(value, c, delta)` trên bản sao rest đang ghi từng kênh. Không tính giá trị
tuyệt đối qua double rồi trừ rest vì có thể mất phần cộng nhỏ.

`Offset` của float/double cộng delta vào kênh gốc. Với int, long, Vector2Int,
Vector3Int và RectInt, nó cộng **delta đã làm tròn tới số chẵn gần nhất** vào số nguyên
gốc, rồi kẹp miền kiểu trước khi ép kiểu. Rest long ngoài **±2^53** vẫn giữ chính xác
khi cộng delta nhỏ, kể cả nhiều root cộng dồn. Phần tính hệ số, nguồn và delta vẫn dùng
double, nên các giá trị lớn đọc qua `Read` hoặc delta lớn vẫn chịu giới hạn của double.

`Color` và `Color32` dùng cùng đơn vị chuẩn hóa **0..1**: byte 255 tương ứng 1, trắng
là identity của phép nhân. Offset Color32 tính `byte + delta * 255` trong đơn vị byte,
làm tròn tới số chẵn gần nhất rồi kẹp 0..255. Color HDR có thể nằm ngoài khoảng chuẩn hóa.

Nội suy int, long, Vector2Int, Vector3Int và RectInt trả đúng giá trị gốc khi hai đầu
bằng nhau hoặc tại `t = 0/1`. Phần giữa tính bằng decimal:
`(decimal)from + ((decimal)to - (decimal)from) * (decimal)(double)t`, làm tròn tới số
chẵn gần nhất và kẹp miền kiểu trước khi ép kiểu. Decimal giữ đủ mọi hiệu giữa hai long,
kể cả ngoài ±2^53; ngoại suy kẹp thay vì tràn vòng. Phép cộng/nhân số nguyên riêng lẻ
vẫn theo quy tắc số học C# của kiểu lưu trữ.

Thứ tự kênh affine khớp ValueAxes: x/y/z/w, r/g/b/a, hoặc x/y/width/height.
Bounds có sáu kênh nên không hỗ trợ affine tối đa bốn kênh. Quaternion dùng log góc
ngắn nhất theo radian và phép áp `value * rotation`; không có phép cộng quaternion.

## Mở rộng và cắt code

Viết lớp cài contract và constructor không tham số. Bộ sinh code chạy trên assembly
tham chiếu pack, tạo registry khởi tạo trực tiếp các operation. `IOperation` có
`RequireImplementors` để giữ bản cài khi cắt code; không cần đăng ký thủ công.

DLL biên dịch ngoài Unity không qua bộ sinh code: pack quét reflection riêng DLL đó;
DLL phải tự giữ lớp cài khỏi trình cắt code.

Nếu hai assembly cùng cài một contract, assembly tham chiếu mọi bên còn lại thắng.
Muốn thay phép của pack thì cài phép trong assembly của game. Nếu không bên nào thắng,
chọn theo tên assembly rồi tên lớp và cảnh báo trong Editor. Để chọn rõ ràng, viết lớp
chuyển tiếp ở assembly tham chiếu mọi bên.

## Analyzer

| Mã | Mức | Khi |
|---|---|---|
| RTR001 | Error | Hai lớp trong cùng assembly cài một contract |
| RTR002 | Error | Không thể tạo bản cài: generic mở, constructor không phù hợp hoặc kiểu không truy cập được |
| RTR003 | Warning | Bản cài không public; assembly khác chỉ chuyển tiếp được qua reflection |
| RTR004 | Warning | Nhiều assembly không tham chiếu nhau cùng cài một contract |

RTR004 chỉ thấy lớp public của assembly khác, trỏ tới registry được sinh để Unity
hiện cảnh báo có vị trí. Xung đột với lớp không public được cảnh báo lúc chạy.