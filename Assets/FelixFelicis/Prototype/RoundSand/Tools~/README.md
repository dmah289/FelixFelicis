# Đo RoundSand — kịch bản đo cho agent

Code: `Assets/FelixFelicis/Prototype/RoundSand/`. Thư mục `Tools~` Unity không import, không vào build.

Mỗi lời developer chê hành vi cát ứng với một số ở đây. Chỉnh hằng hay config của `RoundSand`, `SandBoard` thì chạy lại
cùng các lệnh này để số so được với vòng trước. Số không thay chơi thử: cảm giác do developer quyết.

## Trước khi chạy

| # | Việc | Thiếu thì |
|---|---|---|
| 1 | Editor mở dự án, scene `Assets/Scenes/RoundSand.unity` đang mở và đã lưu | probe không thấy `SandBoard`, hoặc Editor đứng ở hộp thoại lưu |
| 2 | `pile.sh`, `sweep.sh`, `board.sh`, `trace.sh`, `cost.sh`, `draw.sh`: đang Play, hoặc chạy qua `playrun.sh --cmd` (tự vào, tự thoát). `tune.sh`: không Play (tự lo) | `NOT IN PLAY: nothing touched` |
| 3 | Chạy từ gốc dự án, Git Bash | đường dẫn file ra sai |

Kết quả và ảnh ghi vào `Logs/RoundSandProbe/` (git bỏ qua); đổi bằng biến `OUT`.

## Lệnh

```bash
D="Assets/FelixFelicis/Prototype/RoundSand/Tools~"
R="Assets/Horcrux/Editor/Probe/Tools~/playrun.sh"
bash "$R" --cmd bash "$D/sweep.sh" s1 "-|-"   # chưa Play thì đặt playrun --cmd trước bất kỳ lệnh nào dưới đây, trừ tune.sh
bash "$D/board.sh"                      # cả ván: mọi khối vỡ, mở cổng, đếm hạt theo màu
bash "$D/pile.sh" check "-" "0:1,0:2,0:6,600:0,600:3,600:4,600:7,600:8" "70,110,180,300,599,670,710,780,1000,1500" 9999
bash "$D/sweep.sh" s1 "-|settings.friction=0.3|settings.friction=0.35"   # nhiều biến thể trong một lượt Play: khe, phễu, đụn
bash "$D/tune.sh" t1 "-" "Iterations=4" "WakeLayers=6,settings.friction=0.3"   # mỗi biến thể một lần recompile
```

**Sửa code mà hành vi phải giữ nguyên** (tối ưu, dọn code) thì so từng bit, không so các số ở trên:

```bash
bash "$R" --cmd bash "$D/trace.sh" before           # trước khi sửa
bash "$R" --cmd bash "$D/trace.sh" after before     # sau khi sửa: phải in "SAME as before"
bash "$R" --cmd bash "$D/draw.sh"                   # sửa SandBoard.LateUpdate hay phần vẽ: mọi dòng phải WRONG=0
bash "$R" --cmd bash "$D/cost.sh"                   # phần sweep.sh không đo: vẽ, GC, bước vỡ khối, bước mở cổng, bộ nhớ
```

`trace.sh` chạy sáu kịch bản, mỗi bước ghi hash của mọi hạt theo đúng thứ tự; `DIFFERS` in bước lệch đầu tiên.
`draw.sh` so thứ đang nằm ở bộ vẽ với cát hiện tại trong khung hình thật: rơi, ngủ, đổi độ tối, dời bàn, pause, mở cổng, chơi lại;
`uploads` lúc `asleep` chỉ 0–1 vì cát đứng yên không gửi lại lên GPU. Phần đo dùng `CostMeter` của Horcrux (`docs/Editor/Probe.md`).

Tham số từng lệnh ở đầu file `.sh`. `pile.sh` còn ghi ảnh lưới `W_<tên>.png`: mỗi hàng một biến thể, mỗi cột một mốc.
Hằng trong `RoundSand.cs` cần recompile nên đi qua `tune.sh`; field của `SandBoard` (`settings.*`) đổi ngay trong Play
qua tham số `variants` của `pile.sh`, `sweep.sh`.

**Dò nhiều giá trị của một hằng hay một nhánh logic** thì tạm đưa nó thành field của `RoundSandSettings`, compile một lần rồi
`sweep.sh` mọi giá trị trong cùng một lượt Play. Chốt xong thì dựng lại từ bản git với giá trị đã chọn, không gỡ tay từng
field tạm; rồi chạy lại `sweep.sh` và `board.sh` trên bản cuối.

## Đọc kết quả

| Số | Nghĩa | Lời chê nó canh |
|---|---|---|
| `squash p50/p95` | hạt lún vào hạt gần nhất, theo tổng hai bán kính; 0 là vừa chạm | đụn "nở ra", đàn hồi, như có lực đẩy |
| `slope mean/p90/max`, `over35` | độ dốc mặt đụn giữa các cột rộng bốn hạt; phần trăm đoạn dốc hơn 35° | đụn dốc như cát ướt; hoặc bẹt, trơn như nước |
| `awake`, `fastest` | số hạt chưa ngủ, tốc độ hạt nhanh nhất | lắng lâu, cuộn thành dòng |
| `lowAwake` | hạt chưa ngủ ở nửa dưới bàn, đọc ngay sau khi một khối vỡ | bấm khối làm đụn dưới dập dềnh |
| `high`, `held`, `asleepHigh` | hạt còn nằm giữa các khối: tổng, còn trong khối chưa vỡ, đã ngủ | hạt kẹt ở góc, ở khe |
| `box … wide`, `tall`, `slope mean/max` | đụn trong một ô (tham số `box`), cột rộng hai hạt; `sweep.sh`, `tune.sh` đo ô khe giữa ba khối sau khi vỡ khối 7, dòng `notch` | cát trong khe dựng thành cột dốc thay vì lún phẳng |
| `left low/mid/top` | cát trong ô chia ba lớp bằng nhau theo độ cao ở mốc đầu (tô đỏ, xanh lá, xanh dương trên ảnh); phần trăm mỗi lớp còn lại. Đúng là `low` về 0 trước, `top` cuối | hạt trên đỉnh trượt vòng xuống trước hạt ở đáy |
| `box … asleep` | hạt ngủ trong ô khi cát còn đang chảy; phải gần 0 | cụm hạt treo lơ lửng sau khi cát dưới chảy đi |
| `flow middle/sides`, `stuck` | tốc độ thật (theo quãng đường đi, đơn vị mỗi giây) của nửa giữa và hai phần tư ngoài mỗi hàng hạt trong ô, tính từ mốc trước; phần trăm bước gần như đứng yên. Dòng `funnel` của `sweep.sh` là lúc mở phễu dưới đụn đủ mười khối: `middle` phải lớn hơn `sides` | cát ở giữa đụn nặng nề, chậm hơn hai sườn |
| `funnel … tall` | cao của cát trong ô phễu; phải giảm đều. Tăng lên là giữa đụn bị hai bên đẩy trồi thành bướu | như trên |
| `ms=… [sort find solve move]` | chi phí trung bình một bước từ mốc trước tới mốc này, tách theo chặng | chi phí lúc rơi, lúc lắng |
| `ms mean/p95` | chi phí một bước trên cả kịch bản | so biến thể |
| `fall / pile / drain` (`board.sh`) | chi phí một bước mean/p95/max lúc rơi, lúc dồn đụn, lúc chảy qua phễu | chi phí theo pha |
| `drained`, `onBoard` | giây tới khi phễu hết cát; hạt còn lại trên bàn | hạt đọng trên đáy phễu |
| `reported+onBoard=A of B`, từng `colour` | hạt đã báo qua `SandSpout.SandLeft` cộng hạt còn trên bàn so với tổng | đếm màu thiếu: `A` khác `B` hay một màu khác `expected` là hỏng |

Mốc của kịch bản đụn mặc định: bước 70–599 là ba khối đầu, 670–1500 là năm khối đổ thêm lên đúng đụn đó.

## Bẫy

- **Số `ms` dao động theo máy và theo Editor có focus không**: cùng code, hai lượt chênh tới 1,5 lần. So chi phí bằng hai
  lượt chạy liền nhau; số đếm (`squash`, `slope`, `awake`, hạt theo màu) thì lặp lại được.
- **Biến thể đầu tiên sau khi vào Play có `ms` cao giả** vì Burst khởi động (đã đo: 3,52 rồi 0,46 ms với cùng cấu hình).
  Đưa bản gốc hai lần ở đầu danh sách (`"-|-|…"`), bỏ `ms` của lần đầu.
- **Biến thể thắng ở chi phí có thể làm hỏng phép đếm**: `sweep.sh`, `tune.sh` không đếm hạt theo màu, và không có ca vỡ cả bàn cùng lúc (đã gặp: đụn 3–5 khối đẹp, 10 khối đổ một lúc thì lún và mãi không ngủ, lộ ở số `pile` của `board.sh`). Trước khi chọn một biến thể,
  chạy `board.sh` với nó.
- **`trace.sh` phải là lệnh đầu tiên của lượt Play**: tắt mở cổng làm đổi thứ tự tường, lượt sau ra hash khác dù code y nguyên.
- **Gọi hàng nghìn bước trong một khung hình làm `ms` tăng giả** (đã đo: 1 nghìn hạt từ 1,8 lên 4–18 ms) vì mỗi `Job.Run()`
  đắt dần tới hết khung. `trace.sh` nhường khung sau mỗi hai bước; `sweep.sh`, `board.sh` thì không, nên chi phí tuyệt đối
  lấy từ `trace.sh`.
- **Probe gọi `SandBoard.Step`, `ReportDrainedSand`, `LateUpdate` và đọc `RoundSand.SleepSteps`, các marker `RoundSand.*` bằng tên**: đổi tên các member đó
  thì sửa probe cùng lần.
