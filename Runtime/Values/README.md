# Trục giá trị

[← RiseOn.Transitions](../../README.md)

ValueAxes là lớp đọc/ghi trục **float** cho Axis và Vector, khác kênh **double** của
IAffine. Không dùng ValueAxes khi cần giữ chính xác số nguyên lớn: đọc qua float có thể
mất chính xác từ 2^24. Mix affine ghi offset lên rest nguyên gốc nên giữ được phần cộng
nhỏ cả với long ngoài ±2^53; hệ số và delta vẫn có độ chính xác của double.

Struct mới cần đăng ký tên trục và delegate đọc/ghi có kiểu. Đăng ký cả khi khởi động
runtime và trong Editor để cùng dùng được ở bộ chọn. Ô chọn làm xám kiểu chưa đăng ký.
Delegate ghi trả bản sao đã đổi một trục; không sửa những trục còn lại.

Ease dùng EaseExt của com.riseon.utils.litmotion; hướng dùng DirectionExt của
com.riseon.utils. Chọn custom angle của DirectionExt khi hướng không trùng trục.