# Lớp nền và luật khi mở rộng

[← RiseOn.Transitions](../README.md)

## Dùng và mở rộng

Field giữ một chuyển cảnh: `[SerializeField] Transition`. Chuyển cảnh không cần
`[SerializeReference]` ở chỗ dùng; bên trong nó tự giữ target, property và khối bằng
`[SerializeReference]`.

`T` của modifier và source là thứ khối **đọc** từ target, khai rộng nhất có thể:
`OffsetSource` đọc `Component`, nên cắm được vào target `RectTransform` hay `Image`;
khối không đọc gì khai `object`. Nhờ `in T`, khối khai `T` rộng vào được ô có `T` hẹp.

Target có object (`Transition.Add`, `TransitionTarget<T>`) chỉ giữ `UnityEngine.Object`,
kể cả khi `T` là interface. Truyền lớp C# thường sẽ báo lỗi một lần; dùng
`TransitionUnboundTarget<T>` rồi truyền object vào `Apply`.

Các lời gọi trên luồng chính vào Apply của root (kể cả từng object và preview), Release
và `TransitionRest.Set` chạy tuần tự. Lời gọi tái nhập từ setter, source hoặc callback
hủy đồng bộ được xếp hàng theo thứ tự đến, chạy sau khi lời gọi ngoài cùng kết thúc;
hủy token giữa Apply vì vậy gỡ cả các đóng góp được gửi ở phần còn lại của lượt đó.
Apply không tái nhập vẫn không cấp phát sau khi làm nóng, kể cả sau khi lỗi cấu hình đã được báo.
Exception của lời gọi ngoài cùng được truyền nguyên vẹn sau khi hàng đợi chạy hết.
Exception của lời gọi tái nhập đã xếp hàng được ghi bằng Debug.LogException rồi hàng đợi chạy tiếp,
vì bên gọi tái nhập đã nhận quyền điều khiển trở lại.

## Giá trị lúc nghỉ

Mỗi cặp (object, member) có đúng một giá trị lúc nghỉ `x0`, dùng chung cho mọi node của
mọi chuyển cảnh. Giá trị này được đọc trước lần dùng đầu tiên, trừ khi đã đặt trước bằng
`TransitionRest.Set`.

```csharp
TransitionRest.Set(group, g => g.alpha, .8f);
if (TransitionRest.TryGet(group, g => g.alpha, out var rest)) { /* Use rest. */ }
```

`Set` cập nhật rest và ghi lại mix ngay; không có đóng góp thì member bằng đúng giá trị
vừa đặt. Muốn thay đổi lâu dài member đã được chuyển cảnh chạm tới thì dùng `Set`. Ghi
thẳng bị ghi đè ở lần ghi tiếp của mix, kèm báo lỗi một lần cho mỗi slot.

Pack giữ các giá trị này trong một kho nội bộ, nhóm theo object. Mỗi frame, một vòng
UniTask trên luồng chính kiểm một object theo lượt và bỏ object đã bị hủy. Object không
phải Unity object (lớp C# thường) được kho giữ bằng tham chiếu yếu, nên kho không làm nó sống
lâu hơn: GC thu nó rồi thì giá trị của nó bị bỏ. Đọc, ghi member của object như vậy đi qua
delegate nhận object ở mỗi lần gọi, không cấp phát.

Mỗi giá trị đi theo đúng member được ghi. `new Value` ở lớp con và `Value` ở lớp cha là hai
member, nên có hai giá trị; property của interface và lớp cài nó là một member.

Tên member được hiểu như trong C#, từ bên ngoài kiểu khai báo của target. Member public bất kỳ
(field, property, method, event, nested type; static hoặc instance) ở lớp con hay interface con
che member cùng tên ở kiểu cha; member không public không che. Nếu member nhìn thấy không phải
property instance dùng được thì tên trần không phân giải được. Override vẫn dùng chung member. Target kiểu lớp con thì `Value`
là `new Value`, muốn `Value` của lớp cha thì để target kiểu lớp cha, hoặc ép kiểu trong code:
`x => ((A)x).Value`. Interface kế thừa hai interface cùng có `Value` thì tên trần không chỉ tới
cái nào, phải chọn rõ: Inspector có hai dòng `IA.Value` và `IB.Value`, code ép kiểu `x => ((IA)x).Value`.

Mixer reset state tại `SubsystemRegistration`, kể cả khi tắt domain reload. `BeforeSceneLoad`
chỉ khởi động vòng quét, giữ rest và đóng góp được tạo sau reset.

Object phải đang ở trạng thái hiện xong lúc chuyển cảnh đầu tiên chạm vào nó, hoặc rest
đã được đặt trước bằng `TransitionRest.Set`.

## Trộn cùng lúc

Mỗi hiệu ứng là thay đổi tương đối `g_i`, identity tại `t = 1`. Các đóng góp hiện tại
được cộng trong không gian log rồi áp lên cùng rest:

```text
value = Exp(sum_i Log(g_i)) applied to x0
```

Với mỗi kênh affine `x -> alpha*x + beta`, lấy dấu riêng và kẹp `a = |alpha| >= 1e-6`:

```text
r = ln(a)
s = |r| < 1e-6 ? beta : beta * (r / (a - 1))
R = sum(r), S = sum(s), sign = product(sign(alpha))
A = exp(R)
B = |R| < 1e-6 ? S * (1 + R/2) : S * ((A - 1) / R)
delta = (sign * A - 1) * x0 + B
value = Offset(rest, channel, delta)
```

Chỉ cộng thì là tổng, chỉ nhân thì là tích. Cả nhân và cộng thì là kết quả đối xứng khi
áp cùng lúc (giới hạn Lie–Trotter): `x0 = 0`, nhân 0.5 và cộng 100 cho khoảng **72.13**;
`x0 = 10` cho khoảng **77.13**. Hệ số âm chỉ đảo phần rest, không đảo phần cộng. Đây là quy ước của pack: dùng
`beta*r/(|alpha|-1)` cho phần cộng, tái tạo đúng một ánh xạ affine riêng lẻ. Hệ số 0
được xấp xỉ bằng 1e-6 trước log. Một affine `(0, 5)` cho gần 5; hai hiệu ứng riêng nhân
0 và cộng 5 cho khoảng 0.36192 khi rest là 10, theo cùng công thức.

Kênh `IAffine.Read`, delta của `IAffine.Offset`, velocity và phép tính mix dùng `double`.
Offset số nguyên cộng delta đã làm tròn tới số chẵn gần nhất vào rest nguyên gốc rồi
kẹp miền kiểu; rest long ngoài ±2^53 vẫn giữ chính xác khi cộng delta nhỏ. Hệ số, nguồn
và delta lớn vẫn chịu giới hạn của double; xem [Operation](Operations/README.md).

Rotation dùng log trục nhân góc ngắn nhất (radian), cộng log rồi Exp, ghi `rest * rotation`.
Mỗi node giữ một đóng góp trên mỗi member. Đổi đóng góp thì kết quả tính lại từ rest;
khoảng cách frame và lịch sử đồng hồ không tham gia.

## Link

`Transition` và `TransitionUnboundTarget<T>` có field **Link** là MonoBehaviour. Inspector
có nút biểu tượng Link ngay cuối dòng khi field trống và serialization root là MonoBehaviour,
để điền component chứa field; không tự điền và không có hộp thông tin. Ô nút luôn được
chừa để field giữ nguyên chiều rộng. Field được đăng ký ở lần Apply đầu trong play mode.
Component bị hủy thì gỡ đóng góp của root đó, các root khác vẫn giữ nguyên.

```csharp
show.Link(this);                 // MonoBehaviour
show.Link(gameObject);           // GameObject, via UniTask
show.Link(cancellationToken);    // CancellationToken
```

Link bằng code thay đăng ký trước và ưu tiên hơn field; khác field thì báo một lần. Không
có overload Component. Link trống giữ đóng góp đến khi root được Apply tại 1 hoặc GC thu
root; đóng góp giữ root yếu và vòng quét gỡ chúng sau khi root được thu. Sau mỗi Apply, generation mark-and-sweep gỡ phần của root không được chạm trong lượt
đó: xóa node/target, đổi reference và Undo/Inspector edits đều được đối chiếu.
Unbound Apply(target,t) chỉ quét phạm vi object target, gồm đích các nhánh của nó.
Node ở rest vẫn được đánh dấu chạm; không Apply thì không quét cấu hình.
Preview chỉ quét slot mà nó đã áp. Hai root dùng chung node vẫn giữ hai đóng góp riêng.
Token đã hủy chặn mọi Apply của root cho đến khi Link mới hợp lệ thay thế; Link token đã
hủy cũng vậy. Callback hủy từ luồng khác ghi nhận ngay, còn gỡ mix chờ vòng quét trên
luồng chính; callback đang ở luồng chính gỡ ngay.

## Mở rộng

- **Nguồn giá trị mới** (đo một thứ riêng của game): cài `ITransitionSource<T, V>` với
  `bool TryEvaluate(float t, T target, out V value)`. Trả false khi không tạo được giá trị;
  modifier đóng góp identity, node vẫn được chạm. V là invariant. Cắm
  được ngay vào mọi modifier có sẵn. Xem [Source](Sources/README.md#viết-source-mới).
- **Phép biến đổi mới**: cài `ITransitionModifier<T, V>`, trả `TransitionVelocity` qua
  `TransitionMix`. Xem [Modifier](Modifiers/README.md#viết-modifier-mới).
- **Kiểu giá trị mới cho mix**: cài `IAffine<V>` (tối đa bốn kênh) hoặc `IRotation<V>`;
  source vẫn dùng operation cộng, nhân, nội suy. Xem
  [Operation](Operations/README.md).
- **Trục cho struct khác**: `ValueAxes.Register`, xem [Giá trị](Values/README.md#trục-giá-trị).

Mọi khối cần `[Serializable]` trên từng lớp cụ thể, constructor không tham số, và nên có
`[TypeRegistryItem("Tên", "Nhóm")]` cho ô chọn.

## Luật

Những điều không suy ra được từ việc đọc từng file.

### Khối phải là hàm thuần

Modifier và source: cùng đối số phải ra cùng kết quả, không ghi gì, không giữ trạng thái
giữa các lần gọi, không đọc giá trị đang có của property (đó là thứ lần trước vừa ghi).
Modifier trả thay đổi tương đối, không nhận rest. Vi phạm thì tua ngược và quay đầu giữa
chừng sẽ sai.

### Tại `t` >= 1, pack dùng identity

`TransitionProperty.Apply` vẫn giữ rest và đánh dấu node được chạm, nhưng không gọi
modifier mà gửi identity vào mixer, kể cả với modifier tự viết hoặc Axis. Khi modifier
được gọi, ease không kết thúc ở 1 được báo một lần; modifier bị bỏ qua và đóng góp
identity ở mọi t cho tới khi sửa ease.

### Nhiều node trên một member là hợp lệ

Mọi node cùng tham gia mix, dù ở root khác nhau. Member khác nhưng phụ thuộc nhau
(`anchoredPosition` và `localPosition`) vẫn có setter tác động lẫn nhau; chọn một member
để biểu diễn cùng một đại lượng.

### Member tìm theo `T`, không theo kiểu thật của object

Danh sách member, lúc chạy, và link.xml khi build đều tìm trên `T`. Member chỉ có ở lớp
kế thừa thì không dùng được; muốn dùng thì đổi `T` của target. Đường đi của nhánh cũng vậy:
mỗi bước tìm trên kiểu khai báo của bước trước.

### Target không object chỉ nhận object kiểu tham chiếu

Struct cài interface `T` bị box khi truyền vào hoặc được nhánh trả về, ghi lên bản box thì mất. `Apply` log lỗi
một lần rồi bỏ qua.

### Thiếu cấu hình thì báo một lần rồi bỏ qua

Target trống, member không tồn tại hay khác kiểu, đường đi của nhánh hỏng hay không tới
object nào, trục không có:
log lỗi **một lần** cho mỗi chỗ hỏng rồi bỏ phần đó, phần còn lại vẫn chạy. Cam kết này
chỉ áp dụng cho lỗi cấu hình mà pack kiểm tra. Riêng `TransitionMix` thiếu operation thì báo
một lần cho mỗi kiểu giá trị `V` và mỗi loại operation (affine hoặc rotation), không theo node.
Exception từ accessor hoặc source do người
dùng viết vẫn truyền ra ở lời gọi Apply ngoài cùng sau khi chạy hết hàng đợi; lỗi từ
lời gọi tái nhập đã xếp hàng được ghi bằng Debug.LogException và hàng đợi tiếp tục. Riêng dọn dẹp (Release, sweep, khôi phục preview) bắt
exception theo từng slot/member, báo một lần mỗi slot và tiếp tục những slot còn lại.

### Luật chung của `[SerializeReference]`

Theo đủ các luật ở
[SerRef](https://github.com/riseongamestudio/Serializables/blob/v1.0.0/Runtime/SerRef/README.md#luật-của-serializereference):
đổi tên lớp, namespace hay assembly là mất dữ liệu đã lưu, trừ khi gắn `[MovedFrom]`;
nhân bản một phần tử tạo hai ô chung một instance.

### Code stripping

Property và đường đi của nhánh dựng trong Inspector được gọi bằng tên, nên build có cắt code sẽ cắt mất chúng;
pack tự sinh link.xml giữ lại khi build, xem [Editor](../Editor/README.md#linkxml-khi-build).
Property thêm bằng code dùng biểu thức (`g => g.alpha`) chỉ tham chiếu getter; ở mức cắt
managed code Medium/High, setter có thể bị cắt. Game phải tự giữ property, ví dụ gắn
`[UnityEngine.Scripting.Preserve]` lên property hoặc khai báo trong link.xml.
Asset tạo sau khi build (tải về lúc chạy) nằm ngoài tầm của link.xml do pack sinh: tự giữ
member nó dùng.
