# Modifier

[← Lớp nền](../README.md)

Modifier trả thay đổi tương đối dưới dạng TransitionVelocity, không trả giá trị member
cuối cùng. Nhiều node trên một member cùng mix quanh rest chung.

## Chọn phép

| Muốn | Dựng |
|---|---|
| Trượt từ dưới lên | anchoredPosition: Addition ← Offset Down |
| Mờ từ 0 lên rest | alpha: Multiplication ← Constant 0 |
| Bật lên từ nhỏ | localScale: Multiplication ← Constant (0,0,0), ease OutBack |
| Trắng rồi về màu nghỉ | color: Blend, To trắng, Weight 1 |
| Xoay tương đối | localRotation: Rotation ← quaternion |
| Chỉ tác động y | anchoredPosition: Axis y ← Addition |

Addition, Multiplication và Blend cần IAffine; Rotation cần IRotation. Bounds có sáu
kênh nên không hỗ trợ affine. Bộ chọn làm xám khối thiếu operation cho kiểu giá trị.

Source đọc tại t gốc và target hiện tại; Range chỉ remap tiến độ cho Ease. Nội suy
tham số không kẹp nên ease có thể vượt quá. Axis dùng đồng hồ của modifier con.
Source có thể thay đổi theo t; source không cần tự kết thúc ở identity.

Tại t >= 1, pack vẫn giữ rest và đánh dấu node được chạm, nhưng không gọi modifier
(kể cả modifier con trong Axis), mà gửi identity vào mixer. Khi modifier được gọi,
ease sai đầu cuối, NaN hoặc vô cực được báo một lần; modifier bị bỏ qua và đóng góp
identity ở mọi t cho tới khi sửa ease. Inspector cũng cảnh báo cùng hành vi. Nguồn trả
false từ TryEvaluate cũng làm modifier đóng góp identity; node vẫn được đánh dấu chạm,
không dùng value trả kèm.

## Viết modifier mới

Cài ITransitionModifier, dùng Serializable và constructor không tham số cho Inspector.
Chọn T rộng nhất phù hợp; không đọc target thì dùng object hoặc generic.

Trả velocity qua TransitionMix.Affine(alpha, beta) hoặc TransitionMix.Rotation(rotation).
Gắn RequiresOperation để bộ chọn biết làm xám khối thiếu phép. Thiếu phép thì
TransitionMix báo một lần cho mỗi kiểu giá trị V và mỗi loại operation (affine hoặc rotation), rồi trả identity.

Giữ hàm thuần theo t và dữ liệu nguồn: không tích lũy theo frame, không đọc member đang
được mix. Pack bỏ qua kết quả tại t >= 1 và dùng identity để bảo đảm kết thúc đúng rest;
modifier không cần tự trả default tại đó. Xem [luật](../README.md#luật).
