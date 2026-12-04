# Inspector

[← RiseOn.Transitions](../README.md)

Mọi drawer là của Odin, áp cho mọi field `Transition` và `TransitionUnboundTarget<T>`, ở
MonoBehaviour, ScriptableObject hay lồng trong class khác.

Một field `Transition` hiện thành một mục gập mở được như mục của trang settings RiseOn (khung bo
góc, thanh tiêu đề, của Utils). Thanh gồm tên field, thanh preview trải trên cột giá trị (chỉ hiện
khi có target đã có object), rồi nút +. Dưới đó là các target, mỗi target
một dòng, các node của nó (property, nhánh) nằm ngay dưới dòng đó. Các ô chọn (target, property, đổi kiểu, khối,
preset) là cửa sổ tìm kiếm của Utils dạng drop-down: gắn dưới nút, gõ để tìm, mục không dùng
được thì mờ kèm lý do. Bấm lại đúng nút đã mở cửa sổ thì chỉ đóng nó, không thêm gì. Alt+click
một foldout bất kỳ thì mở hay gập cả nhánh bên dưới.

## List

List dùng SectionRows của Utils. Alt+click mở/gập cả cây con, kể cả section chưa khởi
tạo drawer. Kéo tay nắm để đổi thứ tự; chuột phải tay nắm có menu Odin và Undo.

## Target

- **Thêm bằng nút +**: mở drop-down chọn target. Tầng đầu là các
  GameObject cùng scene với field (hay cùng prefab, khi field nằm trong prefab); bấm một
  GameObject thì trượt vào các kiểu nó làm target được: chính nó, mỗi component một thư mục,
  trong đó là kiểu của component, lớp cha có khai property ghi được hay đi tiếp được, interface
  có property ghi được hay đi tiếp được. Mỗi thư mục mang icon của GameObject hay component của nó. Gõ tìm thì ra thẳng kiểu kèm
  đường dẫn, như `Counter › CanvasGroup`. GameObject trùng tên có đường dẫn cha; đoạn
  trùng tên giữa các sibling thêm chỉ số sibling, dùng chung trong nhãn, tìm kiếm và tooltip. Dòng Null đầu danh sách thêm một target None, để chọn
  object sau; đóng cửa sổ (bấm ra ngoài, Esc) thì không thêm gì. Dòng None trong list là ô
  reference của Odin, bấm vào để chọn lại. Nút + của target thêm node cũng vậy.
- **Thêm bằng kéo thả**: thả object vào list thì mở ngay danh sách kiểu của nó tại chỗ thả.
  Thả nhiều object cùng lúc thì mỗi object một thư mục, mỗi lần chọn thêm một target.
- **Một dòng** mỗi target, chia cột như mọi field: mũi tên gập mở và ô tên ở cột nhãn, ô
  object ở cột giá trị; cả hai có vạch override prefab như field thường. Ô tên để trống thì
  target mang tên object, hiện mờ làm gợi ý; chỉ gõ khi muốn đặt tên vai, ví dụ Background,
  Body trong preset.
- **Kiểu `T` cố định** từ lúc thêm. Ô object nhận `T` hay lớp kế thừa `T`, kể cả object
  khác cùng kiểu; ô để trống vẫn là trạng thái hợp lệ (vai chờ object, như từ preset).
- **Đổi kiểu**: chuột phải dòng target (vùng mũi tên gập mở):
  - *Change Type* chọn kiểu mới từ object đang giữ hoặc từ component khác cùng GameObject, rồi
    làm lại target từ đầu với kiểu đó: không giữ tên gọi, không giữ property.
  - *Replace Type* đổi sang một kiểu khác của GameObject mà vẫn giữ nguyên tên gọi và mọi property
    (modifier). Chỉ chọn được kiểu mà mọi property vẫn chạy: có member cùng tên,
    cùng kiểu giá trị, và modifier dùng được cho kiểu đó; kiểu khác hiện mờ kèm các member sẽ mất.
    Modifier khai `in T` nhận được kiểu con của `T`, nhưng member/đường đi vẫn phải
    phân giải đúng và có cùng kiểu giá trị. Khi đủ các điều kiện đó, có thể sang kiểu con
    để thêm property chỉ nó có (target `Graphic` trên một Image thì sang `Image`).

  *Replace Type* chung của Utils, vốn chép field theo đường dẫn, bị ẩn ở target (`[HideReplaceType]`
  trên `ITransitionTarget`); node cũng ẩn mục này qua `ITransitionNode<T>` để không bỏ qua
  việc gỡ đóng góp khi thay node.

Undo/Redo, sửa Inspector và thay node được đối chiếu ở lần Apply tiếp của root; phần
không được chạm trở về rest. Không Apply thì giữ đóng góp; Link quản lý vòng đời.

## Target không object

Field `TransitionUnboundTarget<T>` hiện thành một khung như `Transition`. Dòng đầu gồm tên
field, ô object để preview, thanh preview, rồi nút + thêm node. Ô object nhận `T` hay thứ giữ
`T` (GameObject, component có component `T` bên cạnh) và ghi tên theo `T`, như ô object của
target. Ô này không được lưu vào asset: nó là trạng thái của Inspector, nhớ theo object đang
xem và đường dẫn field cho tới khi đóng editor, qua cả lần biên dịch lại. Chưa có object thì
không có thanh preview.

Chuột phải dòng đầu có *Save as Preset* (lưu thành `TransitionTargetPreset`) và *Apply Preset*
(áp preset target có `T` là `T` của field hay lớp cha của nó).

## Node

Nút + cuối dòng target (hay dòng nhánh, dòng đầu của target không object) mở cửa sổ chọn node:
một danh sách theo tên member, như gợi ý khi gõ code, cả hai loại node nằm chung, kèm kiểu giá trị.

- **Property**: các property public có get, set public của `T`. Property của `Object` và
  `Component` (`name`, `hideFlags`, `tag`) không có, vì không chuyển cảnh nào ghi chúng. Property
  đã có vẫn thêm được: mọi node trên cùng member cùng tham gia mix, không có cảnh báo trùng.
- **Nhánh**, dòng có mũi tên: các property public có get của `T` trả về object (không tính chuỗi,
  mảng, delegate). Chọn một thì cửa sổ sang bước tiếp, tiêu đề là đường đi tới đó
  (`IUIElement.RectTF`): dòng đầu *Branch Here* thêm nhánh dừng ở đó, các dòng sau đi tiếp
  một tầng nữa. Gõ tìm được ở mọi bước.

Tên hiểu như trong C#: `T` có hai interface cha cùng khai báo `Value` thì có hai dòng `IA.Value`
và `IB.Value`, tiêu đề node cũng ghi vậy.

Dòng nhánh mang tiêu đề là đường đi (`RectTF.parent`), kiểu `U` mờ ở cuối dòng, rồi nút +
thêm node trên object nhánh tới. Đường đi hỏng (đổi tên, xóa member, đổi kiểu) thì tiêu đề đỏ
kèm lỗi bên dưới, như property.

## Property

Member chọn lúc thêm và là tiêu đề của property, kèm kiểu giá trị ở cuối dòng; không có ô
để đổi member, vì member khác thường khác kiểu: muốn đổi thì xóa rồi thêm lại. Tiêu đề đỏ,
kèm lỗi bên dưới, khi `T` không còn member đó (đổi tên hay xóa) hay khi member đổi kiểu.
Lúc chạy, property đó log lỗi một lần rồi giữ rest.
Tên member và tên kiểu chia ngân sách chiều rộng, giữ chỗ foldout/nút; phần bị cắt
hiện dấu … và tooltip đầy đủ.

Mỗi member có một rest chung, đặt qua `TransitionRest.Set`. Lần Apply tiếp gỡ đóng góp
không được chạm trong phạm vi root; Apply từng object của unbound target giữ phần ở
object khác. Node hỏng giữ rest và báo lỗi một lần.

Modifier trực tiếp có giá trị đầu ẩn, Range và Ease. Tại `t = 1` luôn gỡ đóng góp.
`EndsAtRest` hiện cảnh báo dưới ease nếu curve không kết thúc ở 1; runtime báo một lần
và giữ identity cho cấu hình hỏng;
drawer EaseExt vẫn giữ nguyên.

Mỗi ô modifier và source là ô `[SerializeReference]` của Odin như mọi field, nhưng chỉ ghi tên
ngắn của khối (`Multiplication`, `Tween`…) theo `[TypeRegistryItem]`: kiểu target và kiểu giá
trị không lặp lại vì ô đã định sẵn, kiểu đầy đủ nằm trong tooltip. Bấm ô mở bộ chọn khối, tiêu
đề là tên field (From, Modifier…); các ô con của khối gập dưới nó.

Khối, source hay modifier, chỉ có một field Unity vẽ trên một dòng (số, chuỗi, vector, màu,
curve, object…; `Constant` chẳng hạn) gọn thành một dòng: cột giá trị chia đôi, nửa trái là ô
khối như mọi ô khối, nửa phải là field đó. Ease để *Custom Animation Curve* cũng chia đôi y như
vậy, ô ease bên trái, curve bên phải. Hai nửa vẽ theo khung tính sẵn nên thẳng hàng từ dòng này
sang dòng khác, cách nhau đủ chỗ cho vạch override prefab. Ô enum trong các dòng này (ease chẳng
hạn) mở cửa sổ tìm kiếm drop-down như mọi ô chọn khác, mở ra cuộn tới giá trị đang chọn; enum
`[Flags]` thì mỗi lần chọn bật tắt một cờ, có dấu tích, cửa sổ vẫn mở để chọn tiếp.

Ô chọn modifier và source tự đóng generic theo kiểu của ô: ô `ITransitionModifier<RectTransform, Vector2>`
hiện sẵn `Addition`, `Blend`… cho đúng `<RectTransform, Vector2>`, và `Constant` dù
`Constant` khai `object` (qua variance). Khối thiếu operation cho kiểu giá trị, hay khối
trục với kiểu không có trục, hiện xám kèm lý do. Đổi kiểu một khối mà giữ dữ liệu: chuột
phải, *Replace Type* (Utils).

## Preview

Thanh trượt trên dòng đầu của khung (của `Transition` hay của target không object, trên object
preview) chỉ chạy khi đang giữ chuột:

1. Nhấn: đọc giá trị của mọi member sẽ bị ghi, kể cả member trên object các nhánh tới.
2. Kéo: áp `t` theo vị trí chuột, 0 ở mép trái. Slot đã có giữ nguyên rest;
   chỉ slot được preview tạo mới lấy giá trị đọc lúc nhấn (hoặc lúc chạm lần đầu với đích mới)
   làm rest. Các giá trị đã đọc được lưu riêng để khôi phục khi thả.
3. Thả: đặt lại giá trị member đã đọc, rồi khôi phục rest và các đóng góp trước Begin
   trên slot bị preview tác động. Đóng góp của root đã Release hoặc hủy Link trong preview
   không được khôi phục; member nhận mix còn lại quanh rest. Chỉ xóa row/slot do preview tạo; state của mixer đã có
   và không bị tác động được giữ nguyên, cả trong edit mode lẫn play mode.

Bị ngắt giữa chừng (biên dịch lại, đổi play mode, thanh trượt mất chuột) cũng đặt lại như khi
thả. Đóng Inspector, đổi selection hay dispose cây/drawer Odin cũng kết thúc preview. Lưu bất kỳ thứ gì (scene, prefab trong Prefab Mode kể cả auto save, asset) cũng kết thúc
preview trước khi ghi, nên file không bao giờ chứa giá trị preview. Đặt lại từng member riêng
rẽ: một member lỗi (setter ném exception) thì log lỗi, các member khác vẫn về đúng. Mỗi lúc
chỉ một preview chạy. Không ghi Undo, không đánh dấu thay đổi, không lưu `t`.

## Link

Link là dòng đầu bên trong khung Transition và target không object, có tooltip về vòng
đời giữ đóng góp; field không tự điền và không có hộp thông tin. Khi ít nhất một giá trị
đang chọn có Link trống và serialization root là MonoBehaviour, nút biểu tượng Link hiện
ngay cuối dòng. Bấm nút điền component chứa transition cho từng giá trị đủ điều kiện,
giữ nguyên Link đã có, ghi Undo một lần cho cả lượt bấm và đánh dấu dirty các component
được sửa. Ô nút luôn được chừa, kể cả khi nút ẩn, nên field giữ nguyên chiều rộng và
khoảng cách dòng. Link trống giữ đóng góp đến khi root được Apply tại 1 hoặc GC thu nó.

`Link(token)`, `Link(MonoBehaviour)` và `Link(GameObject)` bằng code ưu tiên hơn field;
không có overload Component. Khi hết vòng đời, chỉ đóng góp của root đó được gỡ. Xem
[Link runtime](../Runtime/README.md#link).

## Preset

Hai mục *Save as Preset*, *Apply Preset* nằm trong menu chuột phải của Odin: chuột phải dòng
đầu của khung (preset cả chuyển cảnh) hay dòng một target (preset target):

| Preset | Lưu từ | Áp vào | Áp thì |
|---|---|---|---|
| `TransitionPreset` | Cả field `Transition` | Field `Transition` | Mọi target bị thay bằng các vai của preset (tên gọi, `T`, property, ô object trống); kéo object vào từng vai |
| `TransitionTargetPreset` | Một target, hay một target không object | Target, target không object, có `T` là `T` của preset hay lớp kế thừa nó | Node bị thay; object và tên gọi giữ lại |

*Save as Preset* hỏi chỗ lưu asset; object không được lưu vào preset. *Apply Preset* mở cửa
sổ liệt kê mọi preset hợp trong project và trong các package, trống khi chưa có.
Danh sách đường dẫn lấy qua cache AssetFindUtils của Utils, làm mới khi project thay đổi. Áp ghi Undo.


### Preset có sẵn

15 preset trong `Presets/` dùng định dạng 0.3, đã được nạp và kiểm tra.

| Preset | Loại | Làm gì |
|---|---|---|
| Fade | Target `CanvasGroup` | `alpha` từ 0 lên giá trị lúc nghỉ, OutQuad |
| Graphic Fade | Target `Graphic` | Trục `a` của `color` từ 0 lên, OutQuad; cho Image, Text không có CanvasGroup |
| Pop | Target `Transform` | `localScale` từ 0 bật lên, OutBack |
| Zoom In | Target `Transform` | `localScale` từ 0.8 lên, OutCubic |
| Slide In From Left, Right, Top, Bottom | Target `RectTransform` | `anchoredPosition` trượt vào từ ngoài cha, OutCubic |
| Rise In | Target `RectTransform` | `anchoredPosition` trồi lên từ dưới ngoài cha, vượt quá chút rồi về, OutBack |
| Drop In | Target `RectTransform` | `anchoredPosition` rơi xuống từ trên ngoài cha, nảy khi chạm chỗ, OutBounce |
| Popup | Chuyển cảnh | Vai Backdrop (Fade) và Content (Pop) |
| Popup Rise | Chuyển cảnh | Vai Backdrop (Fade) và Content (Rise In) |
| Popup Drop | Chuyển cảnh | Vai Backdrop (Fade) và Content (Drop In) |
| Page | Chuyển cảnh | Vai Content (Slide In From Right) |
| Toast | Chuyển cảnh | Vai Body Group (Fade) và Body (Slide In From Top) |

Preset của package cài từ registry là chỉ đọc; áp preset chỉ sao chép nội dung của nó.

## link.xml khi build

Mỗi lần build, pack sinh một link.xml (`Library/RiseOn.Transitions/link.xml`) cho trình
cắt code, gồm:

- Mọi member mà property dựng trong Inspector ghi, và mọi member trên đường đi của nhánh, đọc từ mọi scene, prefab và asset
  dạng text trong project, kể cả cái không có trong build. Preset bỏ qua.
  Asset thuộc phạm vi không đọc được làm build thất bại với đường dẫn và lý do; đường dẫn
  Assets/... và Packages/... được đọc trực tiếp qua File.ReadAllText của Unity.
- `System.Type.GetType`: engine gọi hàm này từ native để nạp kiểu generic lưu bằng
  `[SerializeReference]`, và IL2CPP ở mức High cắt nó đi, làm game văng khi nạp. Đây là lỗi
  của Unity đã báo; dòng này không làm build to thêm đáng kể.

Kiểu được phân giải trong Editor, bao phủ mọi kiểu mà dữ liệu transition có thể đặt tên vì Unity cũng phân giải chúng ở đó để nạp dữ liệu.

Asset phải lưu dạng text (*Asset Serialization: Force Text*, mặc định).