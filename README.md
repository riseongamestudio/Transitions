# RiseOn.Transitions

Chuyển cảnh dựng trong Inspector (hoặc bằng code), chạy theo một bộ đếm `t` từ 0 (ẩn)
tới 1 (hiện). Các hiệu ứng tương đối trộn cùng lúc quanh một giá trị nghỉ cho mỗi member;
cùng tập đóng góp hiện tại luôn ra cùng một hình. Mỗi đồng hồ chạy tới, lui hay quay đầu
giữa chừng đều đúng. Pack không tự chạy theo
thời gian; ai giữ bộ đếm thì người đó gọi `Apply(t)`.

Package `com.riseon.transitions`, namespace `RiseOn.Transitions`.

## Mục lục

- [Yêu cầu](#yêu-cầu)
- [Cài đặt](#cài-đặt)
- [Tổng quan](#tổng-quan)
- [Hướng dẫn nhanh](#hướng-dẫn-nhanh)
- [Thành phần](#thành-phần)
- [Mở rộng](#mở-rộng)
- [Lịch sử thay đổi](#lịch-sử-thay-đổi)
- [Giấy phép](#giấy-phép)

## Yêu cầu

| Phụ thuộc | Cách có | Dùng cho |
|---|---|---|
| Unity 6000.3 | | Bản đang dùng để phát triển |
| [Odin Inspector](https://odininspector.com) | Cài tay từ Asset Store | Toàn bộ Inspector của pack |
| [`com.riseon.serializables`](https://github.com/riseongamestudio/Serializables#readme) 2.0.1 | Tự cài theo `package.json` | `ListSerRef`, `SerObject` |
| [`com.riseon.utils`](https://github.com/riseongamestudio/Utils/tree/main/Core#readme) 4.0.0 | Tự cài theo `package.json` | `AllowGenerics`: ô chọn modifier và source tự đóng generic theo kiểu của ô; `DirectionExt` cho hướng của `Offset`; `RectFieldUtils` cho các dòng chia đôi |
| [`com.riseon.utils.litmotion`](https://github.com/riseongamestudio/Utils/tree/main/LitMotion#readme) 2.0.0 | Tự cài theo `package.json` | `EaseExt` cho modifier, `Tween`, `Retiming` |
| [`com.annulusgames.lit-motion`](https://github.com/annulusgames/LitMotion) 2.0.2 | Tự cài theo `package.json`, từ OpenUPM | Các hàm ease |
| [`com.cysharp.unitask`](https://github.com/Cysharp/UniTask) 2.5.11 | Tự cài theo `package.json`, từ OpenUPM | Vòng dọn giá trị nghỉ của object đã hủy |
| `com.unity.ugui` 2.0.0 | Tự cài theo `package.json` | Preset Graphic Fade dùng `UnityEngine.UI.Graphic` |

"Tự cài" là Package Manager tự lấy theo version từ Unity Registry và các registry khai
trong manifest, cả khi cài pack bằng git URL. Odin không có trên UPM nên phải cài vào
project trước. Thiếu Odin thì project báo một lỗi từ `RiseOn.Transitions.Requirements`.
Bộ sinh code của pack chạy trên Roslyn 4.3, bản Unity trên mang theo.

## Cài đặt

**Registry RiseOn** (khuyên dùng): thêm registry RiseOn với scope `com.riseon`, và
registry OpenUPM với scope `com.annulusgames` và `com.cysharp` vào
`Packages/manifest.json`, rồi thêm package:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.annulusgames", "com.cysharp"]
    }
  ],
  "dependencies": {
    "com.riseon.transitions": "1.0.0"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: phụ thuộc vẫn lấy theo version từ registry, nên manifest cần OpenUPM như ví
dụ trên; `com.riseon.utils`, `com.riseon.serializables` và `com.riseon.utils.litmotion`
lấy từ registry RiseOn, hoặc cài bằng git URL trước theo thứ tự này. Rồi
*Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Transitions.git
```

**Thư mục local**: `"com.riseon.transitions": "file:D:/path/to/Transitions"`.

## Tổng quan

Một chuyển cảnh là các tầng lồng nhau, cộng các khối tính giá trị:

| Tầng | Kiểu | Giữ |
|---|---|---|
| Chuyển cảnh | `Transition` | Danh sách target |
| Target | `TransitionTarget<T>` | Một object kiểu `T` (hay kế thừa `T`), tên gọi, danh sách node |
| Target không object | `TransitionUnboundTarget<T>` | Danh sách node, áp lên object truyền vào lúc gọi `Apply(object, t)` |
| Node: property | `TransitionProperty<T, V>` | Một property public của `T`, một modifier đóng góp vào mix |
| Node: nhánh | `TransitionBranch<T, U>` | Đường đi qua các property public của `T` tới một object kiểu `U`, danh sách node của `U` |
| Modifier | `ITransitionModifier<T, V>` | Trả `TransitionVelocity` tại `t`: cộng, nhân, pha trộn, xoay, chọn trục |
| Source | `ITransitionSource<T, V>` | `TryEvaluate(t, target, out value)` cung cấp toán hạng; trả `false` khi cấu hình lỗi để modifier đóng góp identity |

Lúc chạy, mỗi property gửi velocity của modifier cho mixer. Mỗi member có đúng một giá
trị nghỉ `x0`, lấy trước lần dùng đầu tiên hoặc đặt bằng `TransitionRest.Set`. Mixer tính
lại từ rest mỗi khi một đóng góp đổi; nhiều node, nhiều chuyển cảnh cùng member đều hợp
lệ. Giá trị ở đầu ẩn, range và ease nằm trên modifier; tại `t >= 1`, modifier đóng góp identity.
Ease không kết thúc ở 1 làm modifier bị bỏ qua và đóng góp identity ở mọi t cho tới khi sửa ease.

Modifier và source cần cộng, nhân hay nội suy giá trị `V` thì lấy phép đó qua
[operation](Runtime/Operations/README.md): pack có sẵn cho số, vector, màu, rect,
quaternion; kiểu khác thì cài thêm một lớp, bộ sinh code tự đăng ký. Mix dùng `IAffine<V>`
(tối đa bốn kênh) hoặc `IRotation<V>`; source vẫn dùng các phép cộng, nhân, nội suy cũ.

### Giá trị lúc nghỉ

Muốn đổi lâu dài một member đã được chuyển cảnh chạm tới, dùng:

```csharp
TransitionRest.Set(group, g => g.alpha, .8f);
TransitionRest.TryGet(group, g => g.alpha, out var rest);
```

`Set` ghi mix với rest mới ngay, kể cả khi không có đóng góp. Ghi thẳng vào member sẽ bị
ghi đè ở lần ghi tiếp của mix và báo một lần cho mỗi slot.

### Trộn cùng lúc

```text
value = Exp(sum_i Log(g_i)) applied to x0
```

Affine từng kênh là `x -> alpha*x + beta`: cộng log của hệ số và phần dịch rồi Exp, lấy
tích dấu riêng cho phần rest; hệ số 0 được kẹp độ lớn tối thiểu 1e-6. Chỉ cộng thì cộng,
chỉ nhân thì nhân. Với `x0 = 0`, nhân 0.5 và cộng 100 cùng lúc cho khoảng **72.13**;
với `x0 = 10` cho **77.13**. Rotation cộng log trục nhân góc ngắn nhất rồi áp
`rest * rotation`. Xem [công thức từng kênh](Runtime/README.md#trộn-cùng-lúc).

### Link

Field Link của mỗi root là MonoBehaviour có vòng đời giữ đóng góp. Khi Link trống và
component chứa field là MonoBehaviour, nút biểu tượng Link nằm ngay cuối dòng để điền
component đó; field không tự điền và không có hộp thông tin. Chỗ nút luôn được chừa để
field giữ nguyên chiều rộng. Lần Apply đầu trong play mode đăng ký hủy. Hoặc gọi
`show.Link(this)`, `show.Link(gameObject)`, `show.Link(cancellationToken)`. Code ưu tiên
hơn field và thay đăng ký trước; khác field thì báo một lần. Link trống giữ đóng góp
đến khi root được Apply tại 1 hoặc GC thu nó. Xem [Link](Runtime/README.md#link).

## Hướng dẫn nhanh

**Trong Inspector**

1. Khai field:

   ```csharp
   using RiseOn.Transitions;

   [SerializeField] private Transition show = new();
   ```

2. Kéo object thả vào khung của field, hoặc bấm + rồi chọn GameObject, chọn kiểu sẽ làm
   target: chính nó, lớp cha, interface, hay một component của GameObject.
3. Bấm + cuối dòng target, chọn property, rồi chọn modifier. Ví dụ trượt từ dưới lên:
   `anchoredPosition` với `Addition`, From = `Offset` (Down), chỉnh Range và Ease.
4. Giữ và kéo thanh preview trên dòng đầu của khung để xem; thả ra thì mọi object về như
   cũ.

**Bằng code**

```csharp
var show = new Transition();
show.Add(group).Add(g => g.alpha, new MultiplicationModifier<CanvasGroup, float>(
    new ConstantSource<float>(0f)));
show.Link(this);
```

**Chạy**: mỗi lần bộ đếm đổi:

```csharp
show.Apply(t);   // t từ 0 (ẩn) tới 1 (hiện)
```

Lần đầu dùng một member, kể cả `Apply(1)`, giá trị đang có được đọc làm giá trị lúc
nghỉ, nên object phải đang ở trạng thái hiện xong lúc chuyển cảnh đầu tiên chạm vào
nó (vừa sinh từ prefab chẳng hạn).

**Áp lên object chỉ biết lúc chạy**: khai `TransitionUnboundTarget<T>`, `T` thường là
interface nêu những gì cần chạm tới, rồi gọi cho từng object:

```csharp
[SerializeField] private TransitionUnboundTarget<ICoverable> cover = new();

for (var i = 0; i < covered.Count; i++) cover.Apply(covered[i], t);
```

## Thành phần

| Thành phần | Việc | Chi tiết |
|---|---|---|
| Lớp nền | `Transition`, target, target không object, property, nhánh; giá trị lúc nghỉ; mở rộng; luật | [Runtime](Runtime/README.md) |
| Modifier | Các modifier có sẵn, viết modifier mới | [Runtime/Modifiers](Runtime/Modifiers/README.md) |
| Source | Các source có sẵn, viết source mới | [Runtime/Sources](Runtime/Sources/README.md) |
| Operation | Cộng, nhân, nội suy theo kiểu; cài cho kiểu mới; chọn bản khi trùng; luật analyzer | [Runtime/Operations](Runtime/Operations/README.md) |
| Giá trị | `ValueAxes` | [Runtime/Values](Runtime/Values/README.md) |
| Inspector | Kéo thả target, đổi kiểu, thêm property và nhánh, Link, preview, preset, link.xml khi build | [Editor](Editor/README.md) |
| Bộ sinh code | Mã nguồn, cách build lại DLL | [Generators~](Generators~/README.md) |

## Mở rộng

Modifier mới cài `ITransitionModifier<T, V>`, trả `TransitionVelocity` qua
`TransitionMix.Affine(alpha, beta)` hoặc `TransitionMix.Rotation(rotation)`. Tại `t >= 1`,
pack không gọi modifier và dùng identity. Kiểu giá trị mới cài `IAffine<V>` hoặc
`IRotation<V>`; thứ tự kênh affine phải khớp ValueAxes nếu có trục. Xem [Runtime](Runtime/README.md#mở-rộng).

## Lịch sử thay đổi

Xem [CHANGELOG.md](CHANGELOG.md).

## Giấy phép

MIT, xem [LICENSE.md](LICENSE.md).

Sau mỗi Apply, root gỡ đóng góp không được chạm trong đúng phạm vi lượt đó. Apply của
unbound target trên một object giữ nguyên đóng góp ở object khác. Không gọi Apply thì
không quét cấu hình; Link vẫn quản lý kết thúc vòng đời.
