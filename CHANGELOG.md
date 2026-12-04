# Lịch sử thay đổi

Mọi thay đổi đáng kể của `com.riseon.transitions` được ghi ở đây. Định dạng theo
[Keep a Changelog](https://keepachangelog.com/vi/1.1.0/), đánh số theo
[Semantic Versioning](https://semver.org/lang/vi/).

## [Unreleased]

## [1.0.0] - 2026-12-04

### Thêm

- Trộn mọi hiệu ứng cùng lúc trong không gian log quanh một rest cho mỗi member:
  `Exp(sum Log(g_i))` áp lên rest; chỉ cộng là tổng, chỉ nhân là tích, cộng với nhân là
  kết quả đối xứng. Mỗi node có đồng hồ riêng; khoảng cách frame không ảnh hưởng kết quả.
- `TransitionVelocity`, `TransitionMix`, operation `IAffine<V>` (tối đa bốn kênh) và
  `IRotation<V>`; modifier Rotation trộn log quaternion theo góc ngắn nhất.
- `TransitionRest.Set` đổi rest chung và ghi mix ngay; `TryGet` đọc rest đã giữ.
- Link trên hai loại root: field MonoBehaviour (ô trống có nút gán component đang chứa
  transition), hoặc API nhận CancellationToken, MonoBehaviour, GameObject. Code ưu tiên hơn
  field; hủy vòng đời gỡ đóng góp của root. Root không Link được giữ bằng tham chiếu yếu.
- Báo một lần cho mỗi slot khi member bị ghi ngoài Transitions; lần ghi tiếp của mix
  ghi đè thay đổi đó, hướng dẫn dùng TransitionRest.Set.
- Bộ test EditMode cho mix, rest, vòng đời, đổi đích, cảnh báo và khóa identity.

### Đổi

- Source dùng `bool TryEvaluate(float t, T target, out V value)`; custom source thay `Evaluate` bằng TryEvaluate, gán value và trả true khi thành công, báo một lần rồi trả false khi cấu hình lỗi; V là invariant, nguồn ghép truyền false, modifier đóng góp identity và node vẫn được chạm.

- Addition, Multiplication, Blend, Rotation chứa giá trị đầu ẩn, range và ease; source
  vẫn được đọc tại t và target hiện tại. Tham số nội suy tới identity bằng LerpUnclamped.
  Tại t >= 1 luôn đóng góp identity. Axis ánh xạ velocity sang kênh, dùng thời gian của modifier con.
- Nhiều node trên một member là hợp lệ, kể cả thuộc các root khác nhau; ô chọn không
  chặn member đã có và không còn cảnh báo trùng.
- ITransitionNode và ITransitionTarget nhận TransitionContext mang root sở hữu đóng góp.
- Nâng dependency lên `com.riseon.utils` 4.0.0, `com.riseon.serializables` 2.0.1 và `com.riseon.utils.litmotion` 2.0.0; giữ LitMotion 2.0.2, UniTask 2.5.11 và UGUI 2.0.0.

### Sửa

- Tại t >= 1, `TransitionProperty.Apply` bỏ qua mọi modifier và dùng identity, nhưng vẫn capture rest. Các modifier built-in, kể cả Axis, cũng trả identity khi gọi trực tiếp `Evaluate` tại t >= 1; Axis không gọi modifier con. Kiểm tra ease tại t = 1 (kể cả NaN/vô cực) chỉ diễn ra khi gọi trực tiếp `Evaluate` trên Addition, Multiplication, Blend hoặc Rotation, không qua `Apply`.
- Kết thúc preview chỉ xóa slot được tạo trong lần Apply của preview; slot do runtime tạo giữa các mẫu vẫn giữ rest, đóng góp và chỉ mục owner/scope khi preview chạm tới.
- Kiểm tra ghi ngoài mixer chọn và cache phép so sánh một lần cho mỗi kiểu: IEquatable trước, rồi kênh IAffine, Log của IRotation, cuối cùng equality mặc định; phát hiện thay đổi bit thấp của long vượt 2^53 và tránh boxing cho struct affine/rotation tùy chỉnh không cài IEquatable.
- Replace Type hiển thị member/path chưa chọn là None trong danh sách mất/bỏ và vô hiệu hóa lựa chọn tương ứng, thay vì ném lỗi khi dựng cửa sổ.

- Kết thúc preview xóa phiên và hủy đăng ký sự kiện trước khi khôi phục, để setter gọi kết thúc lần nữa vẫn trả đúng giá trị ban đầu.
- Đóng góp giữ node bằng tham chiếu yếu; node trỏ ngược về root không còn giữ sống root chưa Link. Node đã được thu gom vẫn giữ đóng góp qua sweep và khôi phục preview cho tới lần Apply kế tiếp của root trong đúng phạm vi, Release hoặc hủy Link; sweep gỡ đóng góp khi root đã được thu gom.
- Link đã bị hủy trước lần Apply đầu được xem là vòng đời đã hủy, gỡ đóng góp và chặn Apply cho tới khi Link hợp lệ được thay thế.
- Kiểm tra thay đổi ngoài mixer qua từng kênh IAffine, tránh boxing khi Apply lặp lại với struct tùy chỉnh không cài IEquatable.

- Nội suy builtin giữ chính xác giá trị đầu tại t = 0 và cuối tại t = 1, không kẹp t ngoại suy; Tween giữ đúng To sau Range khi ease kết thúc ở 1.
- Log quaternion thống nhất dấu tại góc 180° theo thành phần trục khác zero đầu tiên, để q và -q cho cùng kết quả trộn.
- Tài liệu Tween nói rõ giá trị giữ ngoài Range là kết quả nội suy tại hai đầu ease, chỉ là From/To khi ease có hai đầu 0/1.
- Bộ chọn target thêm namespace hoặc kiểu bao ngoài cho các tên kiểu trùng trong cùng danh sách; nhãn, tìm kiếm và tooltip dùng chung cho Change Type và Replace Type.

- Kết thúc preview bỏ qua target Unity đã bị hủy trước khi khôi phục đóng góp và chỉ mục mixer.
- Apply có scope chỉ duyệt slot thuộc scope đó, gồm đích nhánh cũ cần dọn; chỉ mục dùng bảng băm và không giữ sống scope.
- Bộ chọn target phân biệt component cùng kiểu trên một GameObject bằng hậu tố (2), (3), dùng chung cho Change Type, Replace Type, tìm kiếm và tooltip; component đầu giữ tên gốc.

- Qualifier của member lồng trong kiểu generic giữ đúng tham số từng cấp; record identity được giữ để tái sử dụng nhưng không còn là đóng góp đang áp, nên Release và sweep không ghi lại member khi chỉ dọn record này.

- Mixer reset tại SubsystemRegistration; khởi động sweep ở BeforeSceneLoad giữ state được tạo sau reset.
- Tra tên trần chỉ xét khai báo public ở lớp/interface con để che tên kiểu cha, gồm mọi loại member static hoặc instance; giữ xử lý override.
- Offset Color32 cộng delta trong đơn vị byte trước khi làm tròn half-to-even và kẹp 0..255.
- Bộ chọn target phân biệt sibling trùng tên bằng chỉ số trong đường dẫn, nhãn tìm kiếm và tooltip.

- Ease không kết thúc ở 1 làm modifier bị bỏ qua và đóng góp identity ở mọi t cho tới khi sửa ease; EndsAtRest và runtime log mô tả đúng hành vi này.

- Build thất bại với BuildFailedException nêu đường dẫn asset và lý do khi không đọc được scene/prefab/asset để sinh link.xml; giữ File.ReadAllText(asset).
- Kết thúc preview không khôi phục đóng góp của root đã Release hoặc hủy Link trong preview; member nhận mix còn lại quanh rest.
- Apply sau lần báo lỗi cấu hình không dựng lại chuỗi log và không cấp phát sau khi làm nóng.
- Bộ chọn thêm ô trống khi chọn None; hủy bộ chọn không thêm gì.
- Tìm preset qua cache AssetFindUtils của Utils, làm mới theo projectChanged.
- Mixer truyền nguyên exception của lời gọi ngoài cùng sau khi chạy hết hàng đợi; lỗi từ lời gọi tái nhập được ghi bằng Debug.LogException và hàng đợi tiếp tục.

- Apply, Release và đổi rest tái nhập chạy tuần tự theo hàng đợi, giữ kết quả lượt sau
  và gỡ đầy đủ đóng góp khi token bị hủy giữa Apply.
- Preview giữ tập slot đã áp trong cả phiên; đổi đích nhánh trả đích cũ về rest.
- Offset dùng rest của rotation, scale và sizeDelta đang có đóng góp để đo bounds con.
- Log/Exp affine chia trước khi nhân để tránh tràn trung gian với giá trị double lớn.
- Reference bắt buộc bị thiếu báo một lần theo node/modifier và đóng góp identity.
- Đổi kiểu target giữ custom node còn tương thích qua variance; node không tương thích
  được liệt kê theo tên kiểu, ô null được giữ nguyên.
- Nhãn member trùng giữ qualifier phân biệt; tooltip và tìm kiếm mang tên đầy đủ.
- Hướng dẫn preview phân biệt rest đã có với giá trị member được lưu để khôi phục.

- Nhận diện đóng góp theo (root, node); quét generation sau Apply đúng phạm vi object,
  giữ đóng góp identity, đối chiếu xóa/thay reference/Undo mà không ảnh hưởng root khác.
- Nội suy số nguyên tính bằng decimal, giữ chính xác hai đầu bằng nhau, các số kề nhau
  ngoài ±2^53 và gần biên long; làm tròn tới số chẵn gần nhất, kẹp ngoại suy trước ép kiểu.
- Mix tính delta trực tiếp từ rest và ghi qua `IAffine.Offset` thay cho `Write`. Kênh nguyên
  cộng delta đã làm tròn vào rest nguyên gốc rồi kẹp miền kiểu, giữ phần cộng nhỏ cả khi
  rest long ngoài ±2^53; trắng Color32 vẫn là identity.
- Offset OutOfParent đo bounds con ở rest trong không gian cha, gồm scale và rotation;
  Retiming dùng MinValue của Odin.
- Foldout hỗ trợ Alt+click; tiêu đề chia chiều rộng, dấu … và tooltip; thu hẹp API Editor,
  dùng nameof cho Link, static local function và build lại generator bằng Roslyn Unity.
- README chỉ mô tả trạng thái hiện tại; manifest giữ 0.2.1 để script phát hành đặt version.

- Hủy token trên luồng nền được dọn trên luồng chính; root đã hủy không nhận đóng góp
  mới cho đến Link hợp lệ. Release và sweep cô lập lỗi setter theo từng slot.
- Preview giữ và khôi phục rest cùng đóng góp của root chưa Release, chỉ xóa slot tự tạo; đóng Inspector,
  đổi selection hoặc dispose cây Odin cũng kết thúc preview.
- Kênh affine và mix dùng double để giữ độ chính xác số nguyên; nội suy long không
  tràn phép trừ, giữ đúng hai đầu mút. Offset chéo giữ góc trên rect không vuông.
- Nhánh không dựng generic khi đọc, bỏ qua đích struct bị box; ID interface phân biệt
  namespace. Bound target báo rõ khi nhận object C# thường. Curve null báo một lần, trả false
  để modifier đóng góp identity.
- Sửa nội dung báo ghi ngoài mixer, tiêu đề picker và tài liệu preset/Undo.
- Ẩn Replace Type chung trên node để việc thay node không bỏ qua gỡ đóng góp.

- Đổi object target hoặc đích nhánh, xóa node, thay preset: đóng góp cũ được quét sau
  Apply của root; không Apply thì không quét.
- Giữ nhận diện member theo setter: property của interface dùng chung mix với lớp cài;
  property `new` vẫn riêng. Object C# thường vẫn được giữ yếu và dùng delegate mở.

### Bỏ

- Modifier Override và Chain; dùng nhiều node tham gia mix.
- Custom Rest, IRestHolder và nút Capture; rest chung thay qua TransitionRest.Set.
- TransitionRestHub được thay bằng TransitionMixer.

### Nâng cấp từ 0.2.x

Dữ liệu scene/prefab/asset cần sửa trong **project sử dụng package**. Đổi đúng các khóa
YAML theo kiểu chứa chúng và cả giá trị `propertyPath` của prefab override (kể cả đường
dẫn lồng nhau); không thay mọi khóa `source` một cách toàn cục. Package không dùng
`FormerlySerializedAs` và không tự chuyển dữ liệu hay khôi phục managed reference của
kiểu đã bỏ. Cập nhật cả preset do project tự lưu trước khi dùng lại.

- `AdditionModifier<T, V>` và `MultiplicationModifier<T, V>`: khóa `source` → `from`.
  Thêm `range` (Vector2, mặc định 0..1) và `ease` (EaseExt, mặc định OutCubic).
  `from` là offset/hệ số đầu ẩn: Addition đưa về 0, Multiplication đưa về 1 theo
  range/ease; source vẫn đọc tại t gốc. Chỉ đổi khóa một source đang tự tween sẽ làm
  nó bị giảm thêm lần nữa, nên phải chuyển cả cấu hình thời gian.
  Với source cũ `Tween(from = A, to = 0)` của Addition hoặc `Tween(from = A, to = 1)`
  của Multiplication, dùng source `A` làm modifier.`from`, đưa `Tween.range` và
  `Tween.ease` sang modifier.`range/ease`; bỏ lớp Tween đó khi đầu cuối là identity
  cố định. Ví dụ Addition Tween từ 100 về 0 trên 0.2..0.8, Linear thành `from = 100`,
  `range = (0.2, 0.8)`, `ease = Linear`.
  Nếu `Retiming.source` bọc Tween toàn khoảng, Linear, từ hằng A tới identity, và
  Retiming chỉ chạy một lượt (`repeat = 1`, `mirror = false`, `reverse = false`),
  đưa A sang `from`, `Retiming.range/ease` sang modifier rồi bỏ cả hai lớp bọc.
  Retiming có lặp/đảo/gương, nhiều ease/range lồng nhau hoặc source phụ thuộc t đã
  retime không ánh xạ đầy đủ vào một range/ease: dựng lại hiệu ứng hoặc viết modifier
  tùy chỉnh; không chỉ kéo source con ra. Bản thân khóa của Tween/Retiming vẫn giữ nguyên.
- `BlendModifier<T, V>`: khóa `source` → `to`; `weight` là **float** đầu ẩn, không
  còn `ITransitionSource<T, float>`. Thêm `range/ease` như trên để weight giảm về 0.
  Weight source cũ không thể giữ nguyên như một scalar: dựng lại hiệu ứng với weight,
  range/ease mới hoặc modifier tùy chỉnh; xóa managed reference weight cũ khỏi dữ liệu.
- `ChainModifier.modifiers` và `OverrideModifier.source` cùng hai kiểu modifier này
  đã bỏ. Dựng lại bằng nhiều node cùng member tham gia mixing; Chain tuần tự không
  tương đương mix đồng thời nên phải kiểm tra lại kết quả. Nếu cần kéo về một giá trị,
  dùng Blend với `to` và weight phù hợp; nếu cần đổi trạng thái nghỉ, dùng
  `TransitionRest.Set` thay vì Override.
- `TransitionProperty<T, V>.customRest` và `rest` đã bỏ cùng API `CustomRest/Rest`,
  `IRestHolder` và nút Capture. Chuyển giá trị rest chủ ý sang lời gọi
  `TransitionRest.Set(target, x => x.Member, value)` lúc khởi tạo; xóa hai khóa cũ và
  override tương ứng. Các node cùng member dùng một rest chung. `TransitionRestHub`
  được thay bằng mixer; không giữ rest riêng cho từng node.
- `Transition` và `TransitionUnboundTarget<T>` có khóa `link` mới, là MonoBehaviour
  quản lý vòng đời. Gán field Link hoặc gọi `Link(token/component/gameObject)` để gỡ
  đóng góp khi chủ bị hủy; API Link ưu tiên hơn field. Field trống giữ đóng góp tới
  khi Apply(1) gỡ chúng hoặc root được thu gom; Link quản lý vòng đời, không đặt rest.
- Modifier tự viết đổi `V Apply(V input, float t, T target)` thành
  `TransitionVelocity Evaluate(float t, T target)`: chỉ tính thay đổi tương đối qua
  `TransitionMix.Affine/Rotation`, không ghi target; tại t >= 1, pack không gọi modifier
  mà dùng identity.
  Node tự viết nhận `Apply(T target, float t, TransitionContext context)`, target tự
  viết nhận `Apply(float t, TransitionContext context)`. Truyền nguyên context của root
  cho node con; không tạo context mặc định hay root mới vì nó nhận diện chủ đóng góp
  và phạm vi lượt Apply. Hai root công khai vẫn dùng Apply như trước.
- Operation affine tự viết dùng `V Offset(V value, int channel, double delta)` thay
  `Write`: cộng delta vào đúng kênh, giữ các kênh khác; kênh nguyên làm tròn delta tới
  số chẵn gần nhất rồi cộng có kẹp miền kiểu, tránh đổi rest long sang double.

## [0.2.1] - 2026-11-20

### Đổi

- Cần Unity 6000.3, bản đang dùng để phát triển: `package.json` ghi `unity`, nên Package
  Manager không cài pack vào project Unity cũ hơn.
- Phụ thuộc RiseOn lên bản phát hành cùng đợt: `com.riseon.serializables` 1.0.5,
  `com.riseon.utils` 1.0.18, `com.riseon.utils.litmotion` 1.0.1.

## [0.2.0] - 2026-11-20

### Đổi

- Inspector theo chuẩn giao diện chung của các pack RiseOn (Utils 1.0.15). Khung `Transition` và
  target không object là một mục bo góc gập mở được như trang settings: tên field trên thanh, thanh
  preview ở cột giá trị, nút + cuối thanh. Dòng target và node nằm sát viền, sọc xen kẽ; dòng trong
  cùng dưới chuột sáng lên. Tay nắm, nút + và nút X vẽ icon của Utils, đúng tâm ở mọi tỉ lệ màn
  hình; tay nắm và X là hai ô vuông đối xứng ở hai đầu dòng. Hộp báo lỗi vẽ bằng `HelpBoxUtils`.
- Cần `com.riseon.utils` 1.0.15.

### Sửa

- Hai transition ghi hai member cùng tên trên một object không còn dùng chung giá trị lúc
  nghỉ và đường ghi: `A.Value` và `new Value` của lớp con `B` giờ ghi đúng member của mình.
  Override và property của interface vẫn tính là một member với thứ nó trỏ tới.
- Tên member được hiểu như trong C#: `Value` trên kiểu có hai interface cha cùng khai báo là lỗi,
  phải chọn rõ. **Add Property** liệt kê đủ cả hai là `IA.Value` và `IB.Value`, cả ở từng bước của nhánh;
  code ép kiểu `x => ((IA)x).Value`, kể cả với property bị `new` che.
- **Add Property**: một danh sách theo tên, không chia thư mục theo kiểu khai báo. Dòng nhánh có
  mũi tên như thư mục, phân biệt với dòng property cùng tên.
- Ghi property trên lớp C# thường không còn cấp phát: dùng delegate nhận object ở mỗi lần gọi
  thay cho reflection, vẫn giữ object bằng tham chiếu yếu.

## [0.1.0] - 2026-11-03

### Thêm

- `Transition` → `TransitionTarget<T>` → `ITransitionNode<T>`: chuyển cảnh là danh sách
  target, mỗi target một object kiểu `T` và các node: `TransitionProperty<T, V>` ghi một
  property public của `T` với một giá trị lúc nghỉ và một modifier; `TransitionBranch<T, U>`
  đi theo một hay nhiều property của `T` tới object kiểu `U` rồi chạy node của nó.
  `Apply(t)` là hàm thuần của `t`. Dựng bằng code qua `Add(object)`,
  `Add(x => x.member, modifier)` và `Branch(x => x.a.b)`.
- `TransitionUnboundTarget<T>`: node của một target không giữ object, áp lên object truyền
  vào `Apply(object, t)`, như mọi element bị một page che. Struct bị box thì log rồi bỏ qua.
- Giá trị lúc nghỉ theo object: giá trị member có trước lần ghi đầu tiên của bất kỳ chuyển
  cảnh nào, một giá trị cho mỗi cặp (object, member), giữ tới khi object bị hủy; một vòng
  UniTask trên luồng chính dọn object đã hủy, mỗi frame một object; lớp C# thường được giữ bằng
  tham chiếu yếu, bỏ khi GC thu nó. Hoặc nhập tay (*Custom Rest*).
- `ITransitionModifier<in T, V>` và các modifier `Override`, `Addition`,
  `Multiplication`, `Blend`, `Chain`, `Axis`.
- `ITransitionSource<in T, out V>` và các source `Constant`, `Tween`, `Curve`, `Offset`,
  `Parent Size`, `Self Size`, `Sum`, `Product`, `Retiming`, `Axis`, `Vector`.
- Operation `IAddition<V>`, `IMultiplication<V>`, `IInterpolation<V>`, lấy qua
  `Operation<T>.Instance`, có sẵn cho số, vector, màu, rect, bounds, quaternion. Assembly
  tham chiếu assembly khác thì bản của nó thắng.
- Bộ sinh code đăng ký mọi lớp cài operation của từng assembly, và analyzer RTR001–RTR004.
  Mã nguồn ở `Generators~`.
- `RequiresOperationAttribute`: khối khai operation nó cần, ô chọn làm xám khi thiếu.
- `ValueAxes`: trục của `Vector2/3/4`, `Vector2Int/3Int`, `Color`, `Rect`, đăng ký thêm
  cho struct khác.
- Inspector: chuyển cảnh là một khung mang tên field, các target và property là list riêng của
  pack (kéo đổi thứ tự, xóa, không thanh tiêu đề thừa); thêm target bằng thả object hay nút +
  rồi chọn GameObject và kiểu; dòng target có ô tên, ô object và nút + thêm property theo member
  của `T`; ô modifier, source là một dòng mang tên ngắn của khối; *Change Type*, cảnh báo member
  thiếu hay trùng, preview giữ chuột (thả ra hay bị ngắt giữa chừng thì mọi member đặt lại đúng giá trị cũ),
  preset `TransitionPreset` và `TransitionTargetPreset` trong menu chuột phải của Odin; khối một
  field và ease tùy chỉnh gọn thành một dòng chia đôi; *Replace Type* của target chỉ cho chọn
  kiểu mà mọi node vẫn chạy, giữ nguyên chúng, thay cho *Replace Type* chung. Cửa sổ chọn node
  thêm property hay nhánh nhiều tầng; nút *Capture* điền giá trị lúc nghỉ từ object; field target
  không object có ô object preview nhớ theo phiên editor; lưu file thì preview kết thúc trước.
  Target, property None là ô reference của Odin; list lồng trong target hẹp lề, nút xóa thẳng cột
  nút xóa của target; cửa sổ chọn GameObject hiện icon của GameObject và component.
- Preset có sẵn trong `Presets/`: Fade, Graphic Fade, Pop, Zoom In, Slide In từ bốn hướng, Rise In,
  Drop In, và chuyển cảnh Popup, Popup Rise, Popup Drop, Page, Toast.
- link.xml sinh khi build cho member và đường đi của nhánh dựng trong Inspector, và cho `System.Type.GetType`
  mà IL2CPP High cắt mất làm hỏng `[SerializeReference]` generic.
- Ease dùng `EaseExt` của `com.riseon.utils.litmotion`, hướng dùng `DirectionExt` của `com.riseon.utils`.
- Cấu hình hỏng (target trống, member thiếu, operation thiếu…) log lỗi một lần rồi bỏ
  phần đó, không ném exception.
