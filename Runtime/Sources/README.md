# Source

[← Lớp nền](../README.md)

Source cung cấp toán hạng cho modifier hoặc source khác. Không đọc member đang được
mix vì giá trị đó chứa đóng góp của frame trước.

## Chọn và ghép nguồn

Ngoài Range, Tween giữ kết quả nội suy tại ease(0) ở đầu và ease(1) ở cuối;
chỉ giữ đúng From và To khi ease(0) = 0 và ease(1) = 1.
Retiming đổi đồng hồ theo thứ tự: lấy đoạn, lặp,
đi-về, ease rồi đảo chiều. Ghép Retiming bên ngoài khi cần đổi đồng hồ của cả cây;
Range của modifier chỉ đổi đồng hồ Ease, không đổi t truyền vào source.

Offset dùng cho anchoredPosition. Self/Parent giữ hướng tùy chỉnh trên rect không
vuông. OutOfParent chiếu bốn góc con vào không gian cha, gồm localScale/localRotation,
và đo từ anchoredPosition lúc nghỉ đến khi bounds con tách khỏi rect cha theo hướng
chọn. Rest lấy từ mixer khi có, nếu chưa có dùng vị trí hiện tại. Bounds chiếu có thể
cho quãng bảo thủ với rect xoay. Không có RectTransform cha thì OutOfParent trả zero hợp lệ.
Offset và Self Size cần target trên RectTransform; Parent Size cần RectTransform cha.
Thiếu điều kiện đo thì báo một lần và trả false, không tạo toán hạng zero.

Nguồn đo đọc layout mỗi lần TryEvaluate; layout thay đổi có thể làm quãng dời thay đổi.
Self Size/Parent Size phù hợp khi chỉ cần kích thước rect, không cần khoảng thoát.

Sum/Product cần operation của kiểu giá trị. Axis/Vector cần trục đăng ký trong
[ValueAxes](../Values/README.md); Axis lấy một trục, Vector cần đúng một nguồn cho mỗi trục.
Sum/Product cần ít nhất một nguồn. Nguồn con null, thiếu operation, thiếu trục hoặc curve
đều báo một lần và trả false; nguồn ghép truyền false lên trên, không dùng kết quả từng phần.

## Viết source mới

Cài `ITransitionSource<in T, V>` với `bool TryEvaluate(float t, T target, out V value)`,
dùng Serializable và constructor không tham số cho Inspector. T là contravariant;
V là invariant vì được truyền qua tham số out của phương thức.
Khai T rộng nhất phù hợp; toán trên V lấy qua Operation. Thành công gán value rồi trả true.
Thiếu cấu hình thì báo một lần, gán value = default rồi trả false; value không được sử dụng
khi trả false. Nguồn ghép truyền false từ nguồn con lên trên. Modifier đọc nguồn thất bại
trả identity và node vẫn được đánh dấu chạm. Giữ hàm thuần theo t và dữ liệu đo, không ghi target.
Kiểm tra cờ báo lỗi trước khi dựng chuỗi để các lần gọi sau không cấp phát.
