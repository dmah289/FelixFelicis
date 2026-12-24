# RoundSand — tự xây lại trong 12 chặng

Bản đích: `Assets/FelixFelicis/Prototype/RoundSand/`. Bản gõ lại: `Assets/FelixFelicis/Prototype/RoundSandStudy/`, namespace `FelixFelicis.Prototype.RoundSandStudy`, scene `Assets/Scenes/RoundSandStudy.unity`. Phần vẽ `ParticleRendering/` dùng lại nguyên, không gõ.
Khái niệm có hình động: [RoundSand.html](RoundSand.html). Kiểm biên dịch sau mỗi tiểu bước: Console của Unity không có dòng đỏ.

## Cách đi

Mỗi chặng thêm **một** ý vào bản đang chạy được, rồi dừng lại xem cát. Chặng sau sinh ra từ thứ còn sai ở chặng trước.

```
CHẠY ĐƯỢC          1 Hạt rơi ─► 2 Tường ─► 3 Hạt chạm hạt ─► 4 Ma sát
ĐỦ NHANH ĐỂ CHƠI   5 Lưới ô ─► 6 Burst
ĐÚNG KHI NHIỀU     7 Đụn sâu ─► 8 Ngủ, đánh thức
THÀNH GAME         9 Khối vỡ ─► 10 Phễu, đếm màu            ◄── đủ hành vi của bản đích
NHANH NHƯ BẢN ĐÍCH 11 Nhiều nhân ─► 12 Bỏ việc thừa         ◄── đủ tốc độ của bản đích
```

| Chặng | Dòng gõ | Chặng | Dòng gõ | Chặng | Dòng gõ |
|---|---|---|---|---|---|
| 1 | 176 | 5 | 115 | 9 | 299 |
| 2 | 146 | 6 | 313 | 10 | 129 |
| 3 | 109 | 7 | 28 | 11 | 216 |
| 4 | 32 | 8 | 181 | 12 | 615 |

Chặng 3, 6 và 12 dài: mỗi tiểu bước `N.m` tự nó biên dịch và chạy được, dừng ở đó rồi hôm sau làm tiếp. Xong chặng 10 là có một hệ dùng được; 11 và 12 chỉ làm khi cần tốc độ.

**Dòng lệnh trong tài liệu:** **Tạo** file mới · **Thêm** vào sau hoặc trước một hàm, struct có tên · **Viết lại** nguyên một hàm, struct · **Xoá** · **Sửa** theo khối `diff`: dòng `-` bỏ đi, dòng `+` gõ vào, dòng còn lại để tìm đúng chỗ, `@@` là nhảy xuống đoạn sau trong cùng file. File nằm trong thư mục `RoundSandStudy/`.

**Số đo trong tài liệu** lấy trong Editor (Code Optimization: Debug) trên một máy tính bàn; máy khác ra số khác, tỉ lệ giữa hai chặng mới đáng tin. Thời gian là của **một bước mô phỏng**; `SandTimes` cộng cả khung hình, nên khi máy không kịp và mỗi khung chạy 2 bước thì nó hiện gấp đôi. `lún` là phần hai hạt chồng lên nhau chia cho tổng hai bán kính: 0 là vừa chạm, 1 là trùng tâm; "giữa 0,1 · xấu nhất 0,7" là một nửa số hạt lún dưới 0,1 và 95% dưới 0,7.

## Kịch bản

| Tình huống | Hệ làm gì | Thấy gì | Chặng |
|---|---|---|---|
| Chạm một khối | khối phồng 0,1 giây, vỡ từ mũi dưới lên, mỗi khối 1.013 hạt | khối tan thành cát, hạt văng ra hai bên | 9 |
| Khối bên dưới vỡ, khối trên còn nguyên | khối trên đứng yên | khối không rơi theo | 9 |
| Cát rơi vào phễu đang đóng | hạt va nhau, có ma sát, dồn thành đụn | đụn có sườn dốc, không bẹp dù đổ hết mười khối | 3, 4, 7 |
| Cát nằm yên | sau 20 bước đứng yên thì ngủ, cả bước tính được bỏ qua | cát đứng im, `SandTimes` về 0 | 8 |
| Mở cổ phễu | hạt tựa vào cổng thức dậy, kéo cả đống theo | cát chảy ra đều, ở giữa ra trước, không hạt nào treo lại | 7, 8 |
| Khối vỡ trên đống cát đang ngủ | chỉ các lớp quanh chỗ đang chạy thức dậy | đống bên dưới không dập dềnh | 8 |
| Hạt xuống dưới phễu | xoá hạt, báo màu và số hạt mỗi khung | số đếm từng màu tăng, tổng đúng bằng số hạt đã vỡ | 10 |
| Bàn đầy (`Max Grains`) | hạt thừa bị bỏ, `LogError` một dòng | Console báo số hạt bị bỏ | 9 |
| Bấm Chơi lại | xoá cát, khối nguyên lại, số ngẫu nhiên đặt lại từ đầu | đống cát rơi lại như lần trước; trùng từng hạt khi vỡ ở cùng bước và thứ tự tường chưa đổi (tắt rồi bật `Gate` lần đầu đưa nó xuống cuối danh sách tường, hạt lệch đi chút) | 3, 9 |
| Máy chậm dưới 30 khung mỗi giây | mỗi khung tính tối đa 2 bước, phần dư bỏ | cát chậm lại, game không đứng | 1 |

## Flow — bản cuối

```
RoundSandDemo.PopAt ─► SandBlock.Pop                                               Demo/RoundSandDemo.cs, SandBlock.cs
SandBoard.Update  (bước cố định 1/60 s, tối đa 2 bước mỗi khung)                    SandBoard.cs
 └─ Step
     ├─ SandBlock.AdvancePop ─ xong ─► Crumble ─ SandRelease ─► RoundSand.Spawn     SandRelease.cs
     ├─ RebuildSolids: SandWall.AppendSegments + khối nguyên ─► WallSegment[]       SandWall.cs, WallSegment.cs
     │    └─ đoạn vừa mất ─► RoundSand.WakeAt
     ├─ RoundSand.Step ── cát ngủ hết thì thoát ngay                                RoundSand.cs
     │    ├─ SortWallsJob                     tường theo ô lớn
     │    ├─ 3 bước con ┌ SortJob             trọng lực, xếp hạt theo ô, cắt 8 dải
     │    │             ├ FindContactsJob     chỗ chạm của từng dải
     │    │             ├ SolveJob × 8        sửa vận tốc     (dải chẵn, rồi dải lẻ)
     │    │             ├ MoveJob             đánh thức lớp quanh, dời hạt
     │    │             └ SeparateJob × 5     tách chồng lấn  (dải chẵn, rồi dải lẻ)
     │    └─ SleepJob                         hạt đứng yên 20 bước thì ngủ
     └─ RoundSand.RemoveBelow(độ cao SandSpout) ─► drainedColors
 └─ ReportDrainedSand ─► SandSpout.SandLeft(màu, số hạt) ─► gameplay                SandSpout.cs
SandBoard.LateUpdate ── cát không đổi thì thôi ─► WriteRenderData ─► ParticleProvider.Writer ─► GPU
```

## Chặng 1 — Hạt rơi

**Xong chặng này:** bấm nút là một khối hình thoi gồm vài trăm hạt hiện ra và rơi. Đọc trước: [HTML mục 2, 3](RoundSand.html#s2).

| Vấn đề | Ý tưởng |
|---|---|
| Vài nghìn hạt mà mỗi hạt một `GameObject` + `Rigidbody2D` thì Unity không kham nổi | Hạt chỉ là một `struct` trong mảng. Một class thuần `RoundSand` lo tính toán, một `MonoBehaviour` `SandBoard` lo nhịp và vẽ |
| `Update` chạy lúc 60, lúc 30 lần mỗi giây. Cát phải rơi như nhau ở cả hai | **Bước cố định:** gom thời gian lại, đủ 1/60 giây thì tính một bước |
| Hạt nhỏ, bước dài thì mỗi bước nhảy qua cả hạt bên cạnh | **Bước con:** mỗi bước chia làm 3 |

```
RoundSandDemo.OnGUI ──Pour──► SandBoard ──Spawn──► RoundSand.grains[]
                              Update      ──Step──► ApplyGravity → Move   (3 lần mỗi bước)
                              LateUpdate  ──WriteRenderData──► ParticleProvider.Writer ──► GPU
```

### 1.1 Mô phỏng

**Tạo** `RoundSand.cs`

```csharp
using System;
using FelixFelicis.Prototype.ParticleRendering;
using Unity.Collections;
using Unity.Mathematics;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    public struct RoundGrain
    {
        public float2 position;
        public float2 velocity;
        public float radius;
        public uint color;
    }

    [Serializable]
    public struct RoundSandSettings
    {
        public float gravity;
    }

    /// <summary>Sand as round grains. Knows nothing about Unity objects: the board feeds it and draws it.</summary>
    public sealed class RoundSand
    {
        private const int Substeps = 3;

        private RoundGrain[] grains;

        public int Count { get; private set; }
        public int Capacity => grains.Length;

        public RoundSand(int capacity)
        {
            grains = new RoundGrain[capacity];
        }

        public void Spawn(float2 position, float radius, uint color)
        {
            grains[Count++] = new RoundGrain { position = position, radius = radius, color = color };
        }

        public void Clear()
        {
            Count = 0;
        }

        public void WriteRenderData(NativeArray<ParticleRenderData> target, float2 paneOffset)
        {
            for (int i = 0; i < Count; i++)
            {
                RoundGrain grain = grains[i];
                target[i] = new ParticleRenderData
                    { center = grain.position + paneOffset, radius = grain.radius, packedColor = grain.color };
            }
        }

        public void Step(float deltaTime, in RoundSandSettings settings)
        {
            float h = deltaTime / Substeps;
            for (int s = 0; s < Substeps; s++)
            {
                ApplyGravity(settings.gravity * h);
                Move(h);
            }
        }

        private void ApplyGravity(float fallSpeed)
        {
            for (int i = 0; i < Count; i++)
            {
                RoundGrain grain = grains[i];
                grain.velocity.y -= fallSpeed;
                grains[i] = grain;
            }
        }

        private void Move(float h)
        {
            for (int i = 0; i < Count; i++)
            {
                RoundGrain grain = grains[i];
                grain.position += grain.velocity * h;
                grains[i] = grain;
            }
        }
    }
}
```

Hai điều cần để ý:

- **Vận tốc đổi trước, vị trí đổi sau** (dùng vận tốc vừa đổi). Từ chặng 2, phần xử lý va chạm sẽ chen vào giữa hai việc này: sửa vận tốc xong mới cho hạt đi, nên hạt không bao giờ đi vào tường rồi mới bị kéo ra.
- **Chép ra – sửa – ghi lại** (`RoundGrain grain = grains[i]; … grains[i] = grain;`). Với mảng C# viết `grains[i].position += …` cũng được, nhưng chặng 6 đổi sang `NativeArray`, ở đó cách viết tắt này không biên dịch. Viết theo cách này từ đầu thì chặng 6 không phải sửa.

### 1.2 Bàn cát: nhịp và vẽ

**Tạo** `SandBoard.cs`

```csharp
using FelixFelicis.Prototype.ParticleRendering;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>
    /// One board of round-grain sand: steps the simulation and draws the grains.
    /// Keep the board unrotated and unscaled: the simulation runs in its local space.
    /// </summary>
    public sealed class SandBoard : MonoBehaviour
    {
        [SerializeField] private Color[] colors;

        [Header("Sand")]
        [Tooltip("Distance between grains inside a block. Halving it makes four times as many grains.")]
        [SerializeField] private float grainSpacing = 0.045f;
        [SerializeField] private int maxGrains = 12000;

        [Header("Simulation")]
        [SerializeField] private float stepsPerSecond = 60f;
        [Tooltip("Slow frames drop simulated time instead of piling up more steps.")]
        [SerializeField] private int maxStepsPerFrame = 2;
        [SerializeField] private RoundSandSettings settings = new()
        {
            gravity = 16f
        };

        private RoundSand sand;
        private uint[] packedColors;
        private float pendingTime;

        public int GrainCount => sand.Count;
        public int ColorCount => colors.Length;

        /// <summary>Fills a square standing on its corner with grains.</summary>
        public void Pour(float2 center, float halfDiagonal, int colorIndex)
        {
            int reach = Mathf.CeilToInt(halfDiagonal / grainSpacing);
            for (int y = -reach; y <= reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                float2 offset = new float2(x, y) * grainSpacing;
                if (math.csum(math.abs(offset)) > halfDiagonal || sand.Count >= sand.Capacity) continue;
                sand.Spawn(center + offset, grainSpacing * 0.5f, packedColors[colorIndex]);
            }
        }

        public void Restart()
        {
            sand.Clear();
        }

        private void Awake()
        {
            sand = new RoundSand(maxGrains);
            packedColors = new uint[colors.Length];
            for (int i = 0; i < colors.Length; i++) packedColors[i] = ParticleRenderData.PackColor(colors[i].linear);
        }

        private void Update()
        {
            float stepTime = 1f / stepsPerSecond;
            pendingTime = Mathf.Min(pendingTime + Time.deltaTime, stepTime * maxStepsPerFrame);
            while (pendingTime >= stepTime)
            {
                pendingTime -= stepTime;
                Step(stepTime);
            }
        }

        private void LateUpdate()
        {
            IInstanceWriter<ParticleRenderData> writer = ParticleProvider.Writer;
            if (writer == null) return;
            NativeArray<ParticleRenderData> target = writer.BeginFrame(sand.Count);
            if (!target.IsCreated) return;

            sand.WriteRenderData(target, ((float3)transform.position).xy);
            writer.EndFrame(sand.Count);
        }

        private void Step(float stepTime)
        {
            sand.Step(stepTime, settings);
        }
    }
}
```

`math.csum(math.abs(offset)) > halfDiagonal` là điều kiện nằm ngoài hình thoi: |x| + |y| > nửa đường chéo. Chặng 9 dùng lại đúng vòng lặp này để biến khối thành cát.

**Tạo** `Demo/RoundSandDemo.cs`

```csharp
using Unity.Mathematics;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy.Demo
{
    /// <summary>Buttons to try the sand with. Grows with every stage.</summary>
    public sealed class RoundSandDemo : MonoBehaviour
    {
        [SerializeField] private SandBoard board;

        private int pourCount;

        // Phones run at 30 unless asked for more, which would hide the sand's real cost.
        private void Awake() => Application.targetFrameRate = 60;

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(8f, 8f, 150f, 420f));
            if (GUILayout.Button("Chơi lại", GUILayout.Height(34f))) board.Restart();
            if (GUILayout.Button("Đổ cát", GUILayout.Height(34f)))
                board.Pour(new float2(0.3f, 2.5f), 0.5f, pourCount++ % board.ColorCount);
            GUILayout.Label($"Trên bàn: {board.GrainCount} hạt");
            GUILayout.EndArea();
        }
    }
}
```

### Editor setup

1. Chọn `Assets/Scenes/RoundSand.unity`, `Ctrl+D`, đổi tên bản sao thành `RoundSandStudy.unity`, mở nó. Xoá `SandBoard` và `Demo`, chỉ giữ `Main Camera` (camera này đã trỏ renderer URP có `ParticleRendererFeature`, thứ vẽ hạt).
2. Tạo GameObject rỗng `SandBoard` ở (0, 0, 0), gắn `SandBoard`. `Colors`: thêm 5 màu — đỏ `F5433F`, vàng `FFD500`, xanh dương `1F5BFF`, xanh lá `35C81E`, nâu `8A4030`. **Alpha phải là 255**, ô màu mới thêm mặc định alpha 0.
3. Tạo GameObject rỗng `Demo`, gắn `RoundSandDemo`, kéo `SandBoard` vào ô `Board`.

### Chạy thử

| Làm | Phải thấy |
|---|---|
| Play, bấm **Đổ cát** | hình thoi đỏ 265 hạt hiện ra, rơi nhanh dần, ra khỏi màn hình sau khoảng một giây |
| Bấm nhiều lần | mỗi lần một màu; số hạt tăng mãi vì chưa có gì xoá hạt |
| Đặt `Max Steps Per Frame` = 1, `Application.targetFrameRate` = 30 rồi đổ | cát rơi chậm bằng nửa: mỗi khung chỉ được tính một bước. Trả lại 2 và 60 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Số hạt tăng mà màn hình trống | alpha của màu bằng 0; hoặc camera dùng renderer không có `ParticleRendererFeature` |
| Hạt hiện mà đứng yên | `Pending Time` không đủ một bước: xem lại `Mathf.Min(…, stepTime * maxStepsPerFrame)` |
| Hạt to nhỏ, lệch chỗ | `SandBoard` bị xoay hay co giãn |

## Chặng 2 — Tường

**Xong chặng này:** cát rơi xuống phễu, trượt theo thành và dừng ở đáy. Đọc trước: [HTML mục 4](RoundSand.html#s4).

| Vấn đề ở chặng 1 | Ý tưởng |
|---|---|
| Hạt rơi mãi | Tường là một **đoạn thẳng có bề dày** (`wallRadius`). Hạt chạm tường khi khoảng cách tới điểm gần nhất trên đoạn nhỏ hơn `radius + wallRadius` |
| Đợi hạt lún vào tường rồi mới đẩy ra thì hạt nhanh đã xuyên qua | **Nhìn trước:** ghi cả tường *sắp* chạm, và cho hạt lại gần với tốc độ tối đa vừa đủ để cuối bước chạm đúng mặt tường |
| Hạt ở góc chạm hai tường: sửa vận tốc theo tường này thì lại đâm vào tường kia | **Quét lại** danh sách chạm vài lần |

```
                                                 +────────── chặng 2 ──────────+
SandBoard.Step ──► RoundSand.Step: ApplyGravity → + FindContacts → + Solve × 8 → Move
      ▲
+ RebuildSolids ◄── + SandWall (LineRenderer) tự đăng ký khi bật, tự rút khi tắt
```

### 2.1 Công thức

```
        hạt ●─────────► n (chỉ từ hạt vào tường)
            │← distance →▓ tường
            │← touching →│          touching = radius + wallRadius

khe hở   gap = distance − touching            (còn đi được bấy nhiêu)
tốc độ được phép tiến   closingSpeed = max(gap, 0) / h
tốc độ dư   approach = −v·n + closingSpeed    (âm: đang tiến quá nhanh)
approach < 0  →  v += n · approach            (bớt đúng phần dư, theo hướng n)
```

| Thử tay với h = 1/180, n = (0, −1) (tường ở dưới) | closingSpeed | approach | v sau |
|---|---|---|---|
| hở 0,01, rơi 5 | 1,8 | −5 + 1,8 = −3,2 | rơi 1,8 → cuối bước con đi 1,8/180 = 0,01, vừa chạm ✓ |
| hở 0,05, rơi 5 | 9 | 4 (dương) | giữ 5, tường còn xa ✓ |
| đang chạm, rơi 5 | 0 | −5 | 0 ✓ |
| đang chạm, bay lên 2 | 0 | 2 | giữ 2: tường không hút hạt lại ✓ |

### 2.2 Tường trong scene

**Tạo** `WallSegment.cs`

```csharp
using Unity.Mathematics;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>Straight wall piece in the local space of the board.</summary>
    public struct WallSegment
    {
        public float2 start;
        public float2 end;

        public float2 ClosestPoint(float2 point)
        {
            float2 edge = end - start;
            float along = math.saturate(math.dot(point - start, edge) / math.max(math.lengthsq(edge), 1e-8f));
            return start + edge * along;
        }
    }
}
```

`along` là vị trí hình chiếu của hạt trên đoạn, 0 ở `start`, 1 ở `end`; `saturate` kẹp nó lại nên hạt nằm ngoài hai đầu thì điểm gần nhất là chính đầu mút.

**Tạo** `SandWall.cs`

```csharp
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>
    /// A wall sand cannot pass, shaped by the points of a line. Deactivate the GameObject to open it.
    /// Walls do not move: sand only notices a wall when it appears or disappears.
    /// </summary>
    public sealed class SandWall : MonoBehaviour
    {
        [SerializeField] private SandBoard board;
        [Tooltip("Its points are the wall. Its width comes from the board's wall radius, so a width set here is overwritten.")]
        [SerializeField] private LineRenderer line;

        private void OnEnable()
        {
            MatchBoardWidth();
            board.Register(this);
        }

        private void OnDisable() => board.Unregister(this);

        private void OnValidate()
        {
            if (board != null && line != null) MatchBoardWidth();
        }

        private void MatchBoardWidth() => line.widthMultiplier = board.WallRadius * 2f;

        /// <summary>Adds one segment per pair of neighbouring points, in the board's local space.</summary>
        public void AppendSegments(List<WallSegment> target, Transform boardTransform)
        {
            int count = line.positionCount;
            for (int i = 1; i < count; i++)
                target.Add(new WallSegment { start = PointOf(i - 1, boardTransform), end = PointOf(i, boardTransform) });
            if (line.loop && count > 2)
                target.Add(new WallSegment { start = PointOf(count - 1, boardTransform), end = PointOf(0, boardTransform) });
        }

        private float2 PointOf(int index, Transform boardTransform)
        {
            Vector3 point = line.GetPosition(index);
            if (!line.useWorldSpace) point = line.transform.TransformPoint(point);
            return ((float3)boardTransform.InverseTransformPoint(point)).xy;
        }
    }
}
```

Tường vẽ bằng `LineRenderer` và va chạm cũng đọc từ chính `LineRenderer` đó, nên thứ nhìn thấy luôn là thứ cát đụng vào.

**Sửa** `SandBoard.cs` — bàn giữ danh sách tường, chỉ dựng lại đoạn thẳng khi có tường bật hay tắt

```diff
+using System.Collections.Generic;
 using FelixFelicis.Prototype.ParticleRendering;
@@
     public sealed class SandBoard : MonoBehaviour
     {
+        [Header("Board (local space)")]
+        [Tooltip("Half the thickness of every wall. Wall lines are drawn at this width, so what you see is what sand hits.")]
+        [SerializeField] private float wallRadius = 0.06f;
         [SerializeField] private Color[] colors;
@@
+        private readonly List<SandWall> walls = new();
         private RoundSand sand;
+        private readonly List<WallSegment> solids = new();
         private uint[] packedColors;
         private float pendingTime;
+        private bool areSolidsStale = true;

+        public float WallRadius => wallRadius;
         public int GrainCount => sand.Count;
         public int ColorCount => colors.Length;
+
+        // Walls announce themselves, so a level can hold any number without a list to keep in sync.
+        public void Register(SandWall wall)
+        {
+            walls.Add(wall);
+            areSolidsStale = true;
+        }
+
+        public void Unregister(SandWall wall)
+        {
+            walls.Remove(wall);
+            areSolidsStale = true;
+        }
@@
+            if (areSolidsStale) RebuildSolids();
             sand.Step(stepTime, settings);
         }
+
+        private void RebuildSolids()
+        {
+            solids.Clear();
+            foreach (SandWall wall in walls) wall.AppendSegments(solids, transform);
+            areSolidsStale = false;
+        }
```

### 2.3 Tìm chỗ chạm, sửa vận tốc

**Sửa** `RoundSand.cs`

```diff
 using System;
+using System.Collections.Generic;
 using FelixFelicis.Prototype.ParticleRendering;
@@
         private const int Substeps = 3;
+        private const int Iterations = 8;
+        private const int ContactsPerGrain = 12;

         private RoundGrain[] grains;
+        private readonly Contact[] contacts;
+        private int contactCount;
@@
             grains = new RoundGrain[capacity];
+            contacts = new Contact[capacity * ContactsPerGrain];
```

**Viết lại** `RoundSand.cs` › `hàm Step`

```csharp
public void Step(float deltaTime, List<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
{
    float h = deltaTime / Substeps;
    for (int s = 0; s < Substeps; s++)
    {
        ApplyGravity(settings.gravity * h);
        FindContacts(walls, wallRadius, h);
        for (int k = 0; k < Iterations; k++) Solve();
        Move(h);
    }
}
```

**Thêm** `RoundSand.cs` › sau `hàm ApplyGravity`

```csharp
private void FindContacts(List<WallSegment> walls, float wallRadius, float h)
{
    contactCount = 0;
    for (int i = 0; i < Count; i++) AddWallContacts(i, walls, wallRadius, h);
}

private void AddWallContacts(int a, List<WallSegment> walls, float wallRadius, float h)
{
    RoundGrain grain = grains[a];
    float touching = grain.radius + wallRadius;
    float reach = touching + math.length(grain.velocity) * h + grain.radius;
    for (int i = 0; i < walls.Count && contactCount < contacts.Length; i++)
    {
        float2 offset = walls[i].ClosestPoint(grain.position) - grain.position;
        float distance = math.length(offset);
        if (distance >= reach) continue;
        contacts[contactCount++] = new Contact
        {
            a = a,
            normal = distance > 1e-6f ? offset / distance : new float2(0f, -1f),
            closingSpeed = math.max(distance - touching, 0f) / h
        };
    }
}

private void Solve()
{
    for (int c = 0; c < contactCount; c++)
    {
        Contact contact = contacts[c];
        RoundGrain grain = grains[contact.a];
        float approach = math.dot(-grain.velocity, contact.normal) + contact.closingSpeed;
        if (approach >= 0f) continue;
        grain.velocity += contact.normal * approach;
        grains[contact.a] = grain;
    }
}
```

**Thêm** `RoundSand.cs` › sau `hàm Move`

```csharp
private struct Contact
{
    public int a;
    public float2 normal; // a → wall
    public float closingSpeed; // speed at which the gap closes within this substep, 0 when touching
}
```

**Sửa** `SandBoard.cs` — đưa tường cho mô phỏng

```diff
-            sand.Step(stepTime, settings);
+            sand.Step(stepTime, solids, wallRadius, settings);
```

`reach` cộng thêm quãng hạt đi được trong bước con (`|v|·h`), nên hạt nhanh tới đâu cũng thấy tường trước khi tới.

### Editor setup

1. Dưới `SandBoard` tạo GameObject rỗng `Walls`, dưới nó tạo `Wall 0`: gắn `Line Renderer` và `SandWall`; kéo `SandBoard` vào `Board`, kéo chính `Wall 0` vào `Line`.
2. `Line Renderer`: bỏ tick **Use World Space** · `End Cap Vertices` 6 (hai đầu tròn, đúng hình cát chạm) · `Order in Layer` 2 · `Material` = `Sprites-Default` · `Positions` theo bảng.
3. Nhân đôi thành `Wall 1`, đổi dấu x của mọi điểm. **Kéo lại ô `Line`** của bản sao.
4. Nhân đôi lần nữa, đặt tên `Gate`, để trực tiếp dưới `SandBoard`, hai điểm.

| Tường | Các điểm (z = 0) |
|---|---|
| `Wall 0` | (3, 4) · (3, −1.3) · (2.6, −1.87) · (0.385, −2.4) · (0.385, −2.75) |
| `Wall 1` | như trên, x âm |
| `Gate` | (−0.385, −2.6) · (0.385, −2.6) |

### Chạy thử

| Làm | Phải thấy |
|---|---|
| Đổ cát | hạt rơi xuống phễu, trượt xuống cổng và nằm trên `Gate`. **Các hạt chồng hẳn lên nhau** thành một vệt mỏng: chưa ai bảo hạt không được đi qua hạt |
| Tắt `Gate` trong Hierarchy khi đang Play | cát rơi qua cổ phễu |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Hạt nẩy ngược lên khi gần tường | dấu của `normal`: phải chỉ từ hạt **vào** tường |
| Hạt dừng lơ lửng cách tường một khe | thiếu `closingSpeed`, tường chưa chạm đã bị coi là chạm |
| Hạt rơi xuyên tường | `reach` thiếu phần `|v|·h`; hoặc `SandWall` chưa đăng ký vì ô `Board` trống |
| `NullReferenceException` ở `OnEnable` của tường | ô `Board` hay `Line` chưa kéo |

## Chặng 3 — Hạt chạm hạt

**Xong chặng này:** cát chất thành đống thay vì chồng lên nhau. Đây là lõi của cả hệ, nên đi ba bước, bước nào cũng chạy được. Đọc trước: [HTML mục 5, 6, 7](RoundSand.html#s5).

| Vấn đề ở chặng 2 | Ý tưởng |
|---|---|
| Hạt đi xuyên hạt | Cặp hạt cũng là một chỗ chạm, chỉ khác tường ở chỗ **cả hai bên cùng nhận lực**, ngược chiều nhau |
| Đống cao: đẩy cặp dưới xong, cặp trên lại ép nó xuống | Quét nhiều lần, và mỗi chỗ chạm **nhớ tổng lực đã đẩy**; lần quét sau được rút bớt phần đẩy quá tay |
| Quét 8 lần vẫn còn sai số nhỏ, hạt lún dần vào nhau | **Tách chồng lấn** bằng cách dời vị trí, không đụng tới vận tốc |

```
Step: ApplyGravity → FindContacts ─┬─ AddWallContacts
         + chặn MaxSpeed           └─ + AddGrainContacts (mọi cặp a < b)
      → Solve × 8 ── + Impulse: đẩy cả hai hạt, nhớ contact.push
      → Move → + Separate × 5
```

### 3.1 Đẩy hai hạt

Vận tốc tương đối `relative = v_b − v_a`. `relative · n` âm nghĩa là hai hạt đang tiến lại gần. Đổi vận tốc a một lượng `−push·n`, b một lượng `+push·n` thì vận tốc tương đối đổi `2·push`, nên muốn khử `approach` phải đẩy `−approach / 2`; với tường chỉ một bên đổi nên chia 1. Số chia đó là tham số `weights`.

**Vì sao phải nhớ tổng.** Mỗi lần quét được phép giảm lực đã đẩy, miễn **tổng** không âm (hạt chỉ đẩy nhau, không hút):

| Lần quét | cần thêm | chặn từng lần ≥ 0 (sai) | chặn tổng ≥ 0 (đúng) |
|---|---|---|---|
| 1 | +1 | tổng 1 | tổng 1 |
| 2 — hạt trên đã bị đẩy đi, lực 1 là thừa | −0,4 | bỏ qua, tổng vẫn 1 → hạt nẩy | tổng 0,6 |

**Sửa** `RoundSand.cs`

```diff
         private const int ContactsPerGrain = 12;
+        // Faster grains would pass through each other between two steps.
+        private const float MaxSpeed = 7f;
@@
                 grain.velocity.y -= fallSpeed;
+                float speed = math.length(grain.velocity);
+                if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
@@
             for (int i = 0; i < Count; i++) AddWallContacts(i, walls, wallRadius, h);
+            for (int i = 0; i < Count; i++) AddGrainContacts(i, h);
@@
                     a = a,
+                    b = Contact.Wall,
@@
         private struct Contact
         {
+            public const int Wall = -1;
+
             public int a;
-            public float2 normal; // a → wall
+            public int b;
+            public float2 normal; // a → b
             public float closingSpeed; // speed at which the gap closes within this substep, 0 when touching
+            public float push;
         }
```

Tường được liệt kê trước mọi cặp hạt: mỗi lần quét bắt đầu từ chỗ tựa rồi truyền lực đỡ lên trên.

**Thêm** `RoundSand.cs` › sau `hàm AddWallContacts`

```csharp
private void AddGrainContacts(int a, float h)
{
    RoundGrain grain = grains[a];
    for (int b = a + 1; b < Count && contactCount < contacts.Length; b++)
    {
        RoundGrain other = grains[b];
        float2 offset = other.position - grain.position;
        float touching = grain.radius + other.radius;
        float reach = touching + math.min(grain.radius, other.radius) * 0.5f;
        float distanceSq = math.lengthsq(offset);
        if (distanceSq >= reach * reach) continue;
        float distance = math.sqrt(distanceSq);
        contacts[contactCount++] = new Contact
        {
            a = a,
            b = b,
            normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f),
            closingSpeed = math.max(distance - touching, 0f) / h
        };
    }
}
```

**Viết lại** `RoundSand.cs` › `hàm Solve`

```csharp
private void Solve()
{
    for (int c = 0; c < contactCount; c++)
    {
        Contact contact = contacts[c];
        RoundGrain a = grains[contact.a];
        if (contact.b == Contact.Wall)
        {
            a.velocity -= Impulse(ref contact, 0f - a.velocity, 1f);
        }
        else
        {
            RoundGrain b = grains[contact.b];
            float2 impulse = Impulse(ref contact, b.velocity - a.velocity, 2f);
            a.velocity -= impulse;
            b.velocity += impulse;
            grains[contact.b] = b;
        }

        grains[contact.a] = a;
        contacts[c] = contact;
    }
}
```

**Thêm** `RoundSand.cs` › sau `hàm Solve`

```csharp
/// <summary>Updates the push of a contact and returns what it changed by.</summary>
private static float2 Impulse(ref Contact contact, float2 relative, float weights)
{
    float approach = math.dot(relative, contact.normal) + contact.closingSpeed;
    // The total push never pulls, but one sweep may take back what an earlier one pushed too much.
    float push = math.max(contact.push - approach / weights, 0f);
    float2 impulse = contact.normal * (push - contact.push);
    contact.push = push;
    return impulse;
}
```

**Chạy thử 3.1:** đổ **một** lần, đợi 3 giây. Cát thành đống nhưng còn bẹp: lún giữa 0,68 · xấu nhất 0,90. Lực đẩy chỉ chặn hạt tiến thêm, không đẩy ra phần đã lún.

### 3.2 Tách chồng lấn

Đẩy hạt ra bằng **vị trí**, không bằng vận tốc: đẩy bằng vận tốc thì phần lún biến thành tốc độ và đống cát nẩy lên như lò xo.

**Sửa** `RoundSand.cs`

```diff
         private const int Iterations = 8;
+        // Fewer and grains at the bottom of a deep pile rest pressed into each other.
+        private const int SeparatePasses = 5;
@@
                 Move(h);
+                for (int k = 0; k < SeparatePasses; k++) Separate(wallRadius);
@@
-            float2 offset = walls[i].ClosestPoint(grain.position) - grain.position;
+            float2 point = walls[i].ClosestPoint(grain.position);
+            float2 offset = point - grain.position;
@@
                 closingSpeed = math.max(distance - touching, 0f) / h
             };
         }
     }

     private void AddGrainContacts(int a, float h)
@@
             public float push;
+            public float2 wallPoint;
```

**Sửa** `RoundSand.cs` — tường nhớ lại điểm chạm để bước tách dùng

```diff
                     b = Contact.Wall,
+                    wallPoint = point,
```

**Thêm** `RoundSand.cs` › sau `hàm Move`

```csharp
private void Separate(float wallRadius)
{
    for (int c = 0; c < contactCount; c++)
    {
        Contact contact = contacts[c];
        if (contact.b == Contact.Wall) PushOffWall(contact, wallRadius);
        else PushApart(contact);
    }
}

private void PushOffWall(in Contact contact, float wallRadius)
{
    RoundGrain grain = grains[contact.a];
    float2 offset = contact.wallPoint - grain.position;
    float depth = grain.radius + wallRadius - math.dot(offset, contact.normal);
    // Leaving the end of a wall also shortens the projection; only true overlap counts.
    if (depth <= 0f || math.length(offset) >= grain.radius + wallRadius) return;
    grain.position -= contact.normal * depth;
    grains[contact.a] = grain;
}

private void PushApart(in Contact contact)
{
    RoundGrain a = grains[contact.a];
    RoundGrain b = grains[contact.b];
    float slop = a.radius * 0.02f;
    float2 between = b.position - a.position;
    float distance = math.length(between);
    float overlap = a.radius + b.radius - slop - distance;
    if (overlap <= 0f || distance < 1e-6f) return;

    float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f) * 0.5f;
    a.position -= correction;
    b.position += correction;
    grains[contact.a] = a;
    grains[contact.b] = b;
}
```

| Số trong `PushApart` | Vai trò (cả ba chọn bằng mắt) |
|---|---|
| `slop` 2% bán kính | chừa một chút chồng lấn cho phép; tách sát 0 thì hai hạt lúc chạm lúc không, đống cát run |
| `0.8` | mỗi lần sửa 80% phần lún, vì các cặp khác cũng đang sửa cùng hạt này |
| `0.4 × bán kính` | trần mỗi lần dời; hạt lún sâu được đẩy ra dần, không văng |

**Chạy thử 3.2:** đổ một lần như trước. Đống phồng lên hẳn: lún giữa 0,09. Nhìn gần thấy hạt xếp thành hàng lối như tổ ong.

### 3.3 Hạt to nhỏ khác nhau

Hạt cùng cỡ xếp khít thành hàng lối như khay bi, và sườn đống dựng theo hàng lối đó.

**Sửa** `SandBoard.cs`

```diff
 using Unity.Mathematics;
 using UnityEngine;
+using Random = Unity.Mathematics.Random;
@@
         private uint[] packedColors;
+        private Random random = new(7);
@@
-                sand.Spawn(center + offset, grainSpacing * 0.5f, packedColors[colorIndex]);
+                sand.Spawn(center + offset, grainSpacing * random.NextFloat(0.32f, 0.5f), packedColors[colorIndex]);
@@
             sand.Clear();
+            random = new Random(7);
```

`Random(7)` có hạt giống cố định và đặt lại ở `Restart`: đổ lại thì hạt có đúng những cỡ cũ, dễ dò lỗi.

### Chạy thử

![Đống cát sau từng tiểu bước của chặng 3](images/rebuild-3.png)

| Làm | Phải thấy |
|---|---|
| Đổ một lần, đợi 3 giây | lún giữa 0,13 · xấu nhất 0,71; mất hàng lối. Cát vẫn loang ra hai bên phễu và chưa đứng yên hẳn |
| `Iterations` = 1 | đống bẹp dí (lún giữa 0,76): một lần quét không kịp truyền lực đỡ từ sàn lên trên. Trả lại 8 |
| `SeparatePasses` = 0 | bẹp như 3.1 (lún giữa 0,72). Trả lại 5 |
| Đổ thêm vài lần | khựng rõ từ lần thứ ba: thời gian tăng theo bình phương số hạt, 10 lần đổ là 10 triệu cặp mỗi bước. Chặng 5 xử lý; tới đó chỉ đổ 1–2 lần |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Hai hạt hút dính nhau rồi bay lên | sai dấu ở một bên: a **trừ** `impulse`, b **cộng** |
| Đống cát nẩy tưng không dừng | `push` không được ghi lại vào `contacts[c]` (sửa trên bản sao của struct) |
| Hạt nổ tung khi vừa đổ | `closingSpeed` âm: thiếu `math.max(…, 0f)` |
| Cát lọt xuống dưới `Gate` | quên `PushOffWall`, hoặc tường nằm sau hạt trong danh sách |

## Chặng 4 — Ma sát

**Xong chặng này:** cát đứng thành đụn có sườn dốc. Đọc trước: [HTML mục 8](RoundSand.html#s8).

| Vấn đề ở chặng 3 | Ý tưởng |
|---|---|
| Đống cát loang phẳng như nước: hai hạt chạm nhau trượt qua nhau tự do | Thêm lực **dọc theo mặt chạm** (`drag`), chống lại sự trượt |
| Lực đó mạnh tới đâu? | Không quá `friction × push`: ép càng mạnh, bám càng chặt. Hai hạt không ép nhau thì không bám |

```
            n ▲ push          tangent = (−n.y, n.x), vuông góc với n
              │
   ───────────●──────► drag   giới hạn: |drag| ≤ friction · push
```

Tỉ số này cho luôn **góc nghỉ**: hạt trên dốc nghiêng θ trượt xuống khi tan θ > friction. friction 0,25 ↔ 14°. Con số 0,25 chọn bằng mắt cho cát trông tơi.

### 4.1 Thêm lực kéo ngang

**Sửa** `RoundSand.cs`

```diff
         public float gravity;
+        [UnityEngine.Tooltip("Grain against grain. Lower gives flatter piles that run further; higher gives steeper ones.")]
+        public float friction;
+        [UnityEngine.Tooltip("Kept below the grain friction so a pile slides off a shallow floor instead of sticking to it.")]
+        public float wallFriction;
@@
-                FindContacts(walls, wallRadius, h);
+                FindContacts(walls, wallRadius, settings, h);
@@
-        private void FindContacts(List<WallSegment> walls, float wallRadius, float h)
+        private void FindContacts(List<WallSegment> walls, float wallRadius, in RoundSandSettings settings, float h)
         {
             contactCount = 0;
-            for (int i = 0; i < Count; i++) AddWallContacts(i, walls, wallRadius, h);
-            for (int i = 0; i < Count; i++) AddGrainContacts(i, h);
+            for (int i = 0; i < Count; i++) AddWallContacts(i, walls, wallRadius, settings.wallFriction, h);
+            for (int i = 0; i < Count; i++) AddGrainContacts(i, settings.friction, h);
         }

-        private void AddWallContacts(int a, List<WallSegment> walls, float wallRadius, float h)
+        private void AddWallContacts(int a, List<WallSegment> walls, float wallRadius, float friction, float h)
@@
                 if (distance >= reach) continue;
+                // Friction alone would hold a grain balanced on the tip of a wall, so a tip has none.
+                bool isTip = math.distancesq(point, walls[i].start) < 1e-10f || math.distancesq(point, walls[i].end) < 1e-10f;
@@
                     wallPoint = point,
+                    friction = isTip ? 0f : friction,
@@
-        private void AddGrainContacts(int a, float h)
+        private void AddGrainContacts(int a, float friction, float h)
@@
                     b = b,
+                    friction = friction,
@@
             public float push;
+            public float drag;
+            public float friction;
```

**Viết lại** `RoundSand.cs` › `hàm Impulse`

```csharp
/// <summary>Updates the push and drag of a contact and returns what they changed by.</summary>
private static float2 Impulse(ref Contact contact, float2 relative, float weights)
{
    float approach = math.dot(relative, contact.normal) + contact.closingSpeed;
    // The total push never pulls, but one sweep may take back what an earlier one pushed too much.
    float push = math.max(contact.push - approach / weights, 0f);
    float2 impulse = contact.normal * (push - contact.push);
    contact.push = push;

    float2 tangent = new float2(-contact.normal.y, contact.normal.x);
    float limit = contact.friction * push;
    float drag = math.clamp(contact.drag - math.dot(relative, tangent) / weights, -limit, limit);
    impulse += tangent * (drag - contact.drag);
    contact.drag = drag;
    return impulse;
}
```

`drag` cũng tích luỹ rồi mới kẹp, đúng như `push`; chỉ khác là nó được phép âm vì hạt có thể trượt về cả hai phía.

**Sửa** `SandBoard.cs`

```diff
-            gravity = 16f
+            gravity = 16f, friction = 0.25f, wallFriction = 0.1f
```

### Editor setup

`SandBoard` đã có trong scene nên giá trị mặc định mới **không** tự vào: mở Inspector, `Settings` › `Friction` 0.25, `Wall Friction` 0.1.

### Chạy thử

![Đống cát với ba mức ma sát](images/rebuild-4.png)

| Làm | Phải thấy |
|---|---|
| Đổ một lần, đợi 3 giây | đống gọn lại: rộng 1,08 đơn vị, chặng 3 là 1,47 |
| `Friction` = 0 | rộng 1,44, loang như chặng 3 |
| `Friction` = 0.8 | rộng 0,95, sườn dốc hơn. Trả lại 0.25 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Đống cát y như chặng 3 | chưa điền hai số ma sát trong Inspector |
| Cát tự trôi ngang trên đáy phẳng | dấu của `drag`: phải là `contact.drag − relative·tangent / weights` |
| Một hạt đứng cân bằng trên đầu cọc | thiếu `isTip` |

## Chặng 5 — Lưới ô

**Xong chặng này:** đống cát như chặng 4, nhưng thời gian tìm bạn chạm không còn tăng theo bình phương số hạt. Đọc trước: [HTML mục 13](RoundSand.html#s13).

| Vấn đề ở chặng 4 | Ý tưởng |
|---|---|
| n hạt có n(n−1)/2 cặp: 1.000 hạt là nửa triệu cặp mỗi bước con, gần hết là hai hạt ở xa nhau | Chia bàn thành ô vuông; mỗi hạt chỉ xét hạt ở 3 × 3 ô quanh nó |
| Mỗi ô một `List` thì hàng chục nghìn list, sinh rác | **Counting sort:** xếp lại cả mảng hạt theo ô. Hạt cùng ô nằm liền nhau, mỗi ô chỉ cần nhớ chỗ bắt đầu |

```
Step: ApplyGravity → + SortByCell → FindContacts (3 cột × 3 ô) → Solve → Move → Separate
                      grains ⇄ spareGrains       └── cellStarts[ô] .. cellStarts[ô + 1]
```

### 5.1 Đo trước

Tối ưu khi chưa có số thì không biết đã nhanh hơn chưa. Các mốc `ProfilerMarker` chia bước tính thành từng phần (`Sort` còn 0 tới khi có 5.2); `SandTimes` hiện chúng lên màn hình (chúng cũng hiện trong cửa sổ Profiler).

**Sửa** `RoundSand.cs`

```diff
 using Unity.Mathematics;
+using Unity.Profiling;
@@
         private const float MaxSpeed = 7f;
+
+        private static readonly ProfilerMarker SortMarker = new("RoundSand.Sort");
+        private static readonly ProfilerMarker FindMarker = new("RoundSand.GrainContacts");
+        private static readonly ProfilerMarker SolveMarker = new("RoundSand.Solve");
+        private static readonly ProfilerMarker MoveMarker = new("RoundSand.Move");
@@
-                FindContacts(walls, wallRadius, settings, h);
-                for (int k = 0; k < Iterations; k++) Solve();
-                Move(h);
-                for (int k = 0; k < SeparatePasses; k++) Separate(wallRadius);
+
+                FindMarker.Begin();
+                FindContacts(walls, wallRadius, settings, h);
+                FindMarker.End();
+
+                SolveMarker.Begin();
+                for (int k = 0; k < Iterations; k++) Solve();
+                SolveMarker.End();
+
+                MoveMarker.Begin();
+                Move(h);
+                for (int k = 0; k < SeparatePasses; k++) Separate(wallRadius);
+                MoveMarker.End();
```

**Tạo** `Demo/SandTimes.cs`

```csharp
using Unity.Profiling;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy.Demo
{
    /// <summary>Shows how long each part of the simulation takes per frame, smoothed over about a second.</summary>
    public sealed class SandTimes : MonoBehaviour
    {
        private static readonly string[] Parts = { "Sort", "GrainContacts", "Solve", "Move" };

        private readonly ProfilerRecorder[] recorders = new ProfilerRecorder[Parts.Length];
        private readonly float[] milliseconds = new float[Parts.Length];

        // Start, not OnEnable: a marker can only be found by name once the board has made its sand.
        private void Start()
        {
            for (int i = 0; i < Parts.Length; i++)
                recorders[i] = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "RoundSand." + Parts[i]);
        }

        private void OnDestroy()
        {
            foreach (ProfilerRecorder recorder in recorders) recorder.Dispose();
        }

        private void Update()
        {
            for (int i = 0; i < Parts.Length; i++)
                milliseconds[i] = Mathf.Lerp(milliseconds[i], recorders[i].LastValue / 1e6f, 0.05f);
        }

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 600f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float total = 0f;
            string text = "";
            for (int i = 0; i < Parts.Length; i++)
            {
                total += milliseconds[i];
                text += $"{Parts[i]}: {milliseconds[i]:0.00}\n";
            }

            GUI.Label(new Rect(Screen.width / scale - 150f, 8f, 150f, 120f), $"{text}Tổng: {total:0.00} ms");
        }
    }
}
```

Gắn `SandTimes` lên GameObject `Demo`. Đổ 4 lần (1.060 hạt), đợi cát lắng (nửa phút, hình giật từng khung), **chép lại số**. Máy đo thử của tài liệu này: một bước 185 ms, riêng `GrainContacts` 130 ms. Đó là chỗ phải sửa trước.

### 5.2 Xếp hạt theo ô

Cạnh ô = 2,5 × bán kính lớn nhất. Hai hạt chỉ thành chỗ chạm khi cách nhau dưới `2r + 0.5r = 2.5r` (biến `reach` ở chặng 3), nên bạn chạm luôn nằm trong 3 × 3 ô quanh hạt.

**Counting sort, làm tay** — 6 hạt nằm ở các ô `[2, 0, 2, 3, 0, 1]`:

```
chỉ số cellStarts           0  1  2  3  4  5
① đếm vào ô + 2             0  0  2  1  2  1     ô 0 có 2 hạt, ô 1 có 1, ô 2 có 2, ô 3 có 1
② cộng dồn                  0  0  2  3  5  6     cellStarts[ô + 1] = chỗ bắt đầu của ô
③ đặt hạt vào cellStarts[ô + 1]++
   xong                     0  2  3  5  6  6     cellStarts[ô] = bắt đầu, cellStarts[ô + 1] = kết thúc
```

Đếm lệch 2 ô (không phải 1) để bước ③ vừa đặt hạt vừa dịch con trỏ, và khi đặt xong thì mảng tự thành bảng bắt đầu–kết thúc, khỏi cần mảng thứ hai.

**Sửa** `RoundSand.cs`

```diff
         private RoundGrain[] grains;
+        private RoundGrain[] spareGrains;
+        private readonly float2 origin;
+        private readonly float cellSize;
+        private readonly int2 size;
+        private readonly int[] cells;
+        private readonly int[] cellStarts;
@@
-        public RoundSand(int capacity)
+        public RoundSand(float2 min, float2 max, float maxRadius, int capacity)
         {
+            origin = min;
+            cellSize = maxRadius * 2.5f;
+            size = (int2)math.ceil((max - min) / cellSize);
+            cells = new int[capacity];
+            cellStarts = new int[size.x * size.y + 2];
             grains = new RoundGrain[capacity];
+            spareGrains = new RoundGrain[capacity];
@@
                 ApplyGravity(settings.gravity * h);
+
+                SortMarker.Begin();
+                SortByCell();
+                SortMarker.End();
@@
-            for (int i = 0; i < Count; i++) AddGrainContacts(i, settings.friction, h);
+            for (int i = 0; i < Count; i++)
+            {
+                int2 cell = CellAt(grains[i].position);
+                int firstRow = math.max(cell.y - 1, 0);
+                int lastRow = math.min(cell.y + 1, size.y - 1);
+                for (int x = math.max(cell.x - 1, 0); x <= math.min(cell.x + 1, size.x - 1); x++)
+                    AddGrainContacts(i, cellStarts[x * size.y + firstRow], cellStarts[x * size.y + lastRow + 1], settings.friction, h);
+            }
@@
-        private void AddGrainContacts(int a, float friction, float h)
+        private void AddGrainContacts(int a, int first, int end, float friction, float h)
         {
             RoundGrain grain = grains[a];
-            for (int b = a + 1; b < Count && contactCount < contacts.Length; b++)
+            for (int b = first; b < end && contactCount < contacts.Length; b++)
             {
+                // Two grains meet twice in the scan; the pair belongs to the lower index.
+                if (b <= a) continue;
```

**Thêm** `RoundSand.cs` › sau `hàm ApplyGravity`

```csharp
/// <summary>Puts grains of the same cell next to each other, column after column.</summary>
private void SortByCell()
{
    Array.Clear(cellStarts, 0, cellStarts.Length);
    for (int i = 0; i < Count; i++)
    {
        int2 cell = CellAt(grains[i].position);
        cells[i] = cell.x * size.y + cell.y;
        cellStarts[cells[i] + 2]++;
    }

    for (int i = 2; i < cellStarts.Length; i++) cellStarts[i] += cellStarts[i - 1];
    for (int i = 0; i < Count; i++) spareGrains[cellStarts[cells[i] + 1]++] = grains[i];
    (grains, spareGrains) = (spareGrains, grains);
}

private int2 CellAt(float2 position) =>
    math.clamp((int2)math.floor((position - origin) / cellSize), 0, size - 1);
```

Ô đánh số **theo cột**: ô trên và ô dưới có số liền nhau, nên ba ô của một cột là một dải hạt liền mạch. Vì thế `FindContacts` chỉ có ba lần gọi, mỗi cột một lần, thay vì chín.

**Sửa** `SandBoard.cs`

```diff
         [Header("Board (local space)")]
+        [Tooltip("Sand is only simulated inside this box. Shown as a yellow frame when the board is selected.")]
+        [SerializeField] private float2 boundsMin = new(-3.2f, -4.2f);
+        [SerializeField] private float2 boundsMax = new(3.2f, 4.2f);
@@
-            sand = new RoundSand(maxGrains);
+            sand = new RoundSand(boundsMin, boundsMax, grainSpacing * 0.5f, maxGrains);
```

**Thêm** `SandBoard.cs` › sau `hàm RebuildSolids`

```csharp
private void OnDrawGizmosSelected()
{
    Gizmos.matrix = transform.localToWorldMatrix;
    Gizmos.color = Color.yellow;
    float2 middle = (boundsMin + boundsMax) * 0.5f, size = boundsMax - boundsMin;
    Gizmos.DrawWireCube(new Vector3(middle.x, middle.y, 0f), new Vector3(size.x, size.y, 0f));
}
```

### Chạy thử

| Làm | Phải thấy |
|---|---|
| Đổ 4 lần, so với số đã chép | `GrainContacts` 130 → 17 ms, cả bước 185 → 75 ms; dáng đống cát như chặng 4 |
| Đọc từng dòng của `SandTimes` | `Solve` 40 ms thành phần nặng nhất: chặng 6 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Hạt xuyên nhau từng mảng | đọc `cellStarts[ô + 1]` trước khi đặt xong hạt; hoặc nhân nhầm `size.x` thay vì `size.y` |
| `IndexOutOfRangeException` ở `cellStarts` | thiếu `math.clamp` trong `CellAt`: hạt ngoài khung vàng |
| Hạt ngoài khung vàng dồn cục, càng chạy càng chậm | mọi hạt ra ngoài bị kẹp vào ô mép. Chặng 10 xoá chúng; tạm thời đừng mở `Gate` |

## Chặng 6 — Burst

**Xong chặng này:** đống cát như cũ, nhanh hơn gần 20 lần. Đọc trước: [HTML mục 14](RoundSand.html#s14).

| Vấn đề ở chặng 5 | Ý tưởng |
|---|---|
| 1.060 hạt vẫn tốn 75 ms mỗi bước, mà một khung hình chỉ có 16,7 ms | Burst biên dịch C# thành mã máy tối ưu cho CPU, nhưng chỉ nhận `struct` job và bộ nhớ native (không class, không `List`, không mảng C#) |

```
mảng C#, List          ──6.1──►  NativeArray, NativeList   (+ Dispose)
hàm Solve(), Move(), … ──6.2, 6.3──►  [BurstCompile] struct SolveJob : IJob { dữ liệu vào; Execute() }
Step: ApplyGravity, SortByCell, FindContacts, Solve, Move, Separate
   →  + SortJob.Run() → FindContactsJob.Run() → SolveJob.Run() → MoveJob.Run() → SeparateJob.Run()
```

Đổi theo hai nhịp để mỗi lần chỉ có một thứ có thể sai: đổi chỗ chứa trước, đổi chỗ chạy sau.

### 6.1 Đổi chỗ chứa

**Sửa** `RoundSand.cs`

```diff
 using System;
-using System.Collections.Generic;
 using FelixFelicis.Prototype.ParticleRendering;
@@
-    public sealed class RoundSand
+    public sealed class RoundSand : IDisposable
@@
-        private RoundGrain[] grains;
-        private RoundGrain[] spareGrains;
+        private NativeArray<RoundGrain> grains;
+        private NativeArray<RoundGrain> spareGrains;
@@
-        private readonly int[] cells;
-        private readonly int[] cellStarts;
-        private readonly Contact[] contacts;
+        private NativeArray<int> cells;
+        private NativeArray<int> cellStarts;
+        private NativeArray<Contact> contacts;
@@
-            cells = new int[capacity];
-            cellStarts = new int[size.x * size.y + 2];
-            grains = new RoundGrain[capacity];
-            spareGrains = new RoundGrain[capacity];
-            contacts = new Contact[capacity * ContactsPerGrain];
+            cells = new NativeArray<int>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            cellStarts = new NativeArray<int>(size.x * size.y + 2, Allocator.Persistent);
+            grains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent);
+            spareGrains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            // Left unwritten, the pages no contact ever reaches cost no memory.
+            contacts = new NativeArray<Contact>(capacity * ContactsPerGrain, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
@@
-        public void Step(float deltaTime, List<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
+        public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
@@
-            Array.Clear(cellStarts, 0, cellStarts.Length);
+            for (int i = 0; i < cellStarts.Length; i++) cellStarts[i] = 0;
@@
-        private void FindContacts(List<WallSegment> walls, float wallRadius, in RoundSandSettings settings, float h)
+        private void FindContacts(NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings, float h)
@@
-        private void AddWallContacts(int a, List<WallSegment> walls, float wallRadius, float friction, float h)
+        private void AddWallContacts(int a, NativeArray<WallSegment> walls, float wallRadius, float friction, float h)
@@
-            for (int i = 0; i < walls.Count && contactCount < contacts.Length; i++)
+            for (int i = 0; i < walls.Length && contactCount < contacts.Length; i++)
```

**Thêm** `RoundSand.cs` › sau `hàm Step`

```csharp
public void Dispose()
{
    grains.Dispose();
    spareGrains.Dispose();
    cells.Dispose();
    cellStarts.Dispose();
    contacts.Dispose();
}
```

Bộ nhớ native không có bộ dọn rác lo. Ai tạo người đó trả: `RoundSand` tạo nên `RoundSand` có `Dispose`, `SandBoard` tạo `RoundSand` nên gọi `Dispose` trong `OnDestroy`.

**Sửa** `SandWall.cs`

```diff
-using System.Collections.Generic;
+using Unity.Collections;
@@
-        public void AppendSegments(List<WallSegment> target, Transform boardTransform)
+        public void AppendSegments(NativeList<WallSegment> target, Transform boardTransform)
```

**Sửa** `SandBoard.cs`

```diff
-        private readonly List<WallSegment> solids = new();
+        private NativeList<WallSegment> solids;
@@
+            solids = new NativeList<WallSegment>(Allocator.Persistent);
             packedColors = new uint[colors.Length];
             for (int i = 0; i < colors.Length; i++) packedColors[i] = ParticleRenderData.PackColor(colors[i].linear);
         }
+
+        private void OnDestroy()
+        {
+            sand.Dispose();
+            solids.Dispose();
+        }
@@
-            sand.Step(stepTime, solids, wallRadius, settings);
+            sand.Step(stepTime, solids.AsArray(), wallRadius, settings);
```

**Chạy thử 6.1:** chạy được, và **chậm hơn** chặng 5 (75 → 117 ms). Đúng như dự kiến: trong Editor, mỗi lần đọc `NativeArray` từ C# thường đều bị kiểm tra an toàn. Phần được lợi ở bước sau.

### 6.2 Job đầu tiên: Solve

Chọn phần nặng nhất làm trước. Công thức chuyển một hàm thành job luôn là:

1. Mọi biến ngoài mà hàm đọc trở thành **field** của struct.
2. Thân hàm vào `Execute()`; hàm phụ đi theo.
3. Chỗ gọi: điền field rồi `.Run()` — chạy ngay, xong mới đi tiếp, vẫn trên luồng chính.

**Sửa** `RoundSand.cs`

```diff
 using FelixFelicis.Prototype.ParticleRendering;
+using Unity.Burst;
 using Unity.Collections;
+using Unity.Jobs;
 using Unity.Mathematics;
@@
-                for (int k = 0; k < Iterations; k++) Solve();
+                new SolveJob { contactCount = contactCount, grains = grains, contacts = contacts }.Run();
```

**Xoá** `RoundSand.cs` › `hàm Impulse`

**Viết lại** `RoundSand.cs` › `hàm Solve`

```csharp
[BurstCompile]
private struct SolveJob : IJob
{
    public int contactCount;
    public NativeArray<RoundGrain> grains;
    public NativeArray<Contact> contacts;

    public void Execute()
    {
        for (int k = 0; k < Iterations; k++)
            for (int c = 0; c < contactCount; c++) Solve(c);
    }

    private void Solve(int c)
    {
        Contact contact = contacts[c];
        RoundGrain a = grains[contact.a];
        if (contact.b == Contact.Wall)
        {
            a.velocity -= Impulse(ref contact, 0f - a.velocity, 1f);
        }
        else
        {
            RoundGrain b = grains[contact.b];
            float2 impulse = Impulse(ref contact, b.velocity - a.velocity, 2f);
            a.velocity -= impulse;
            b.velocity += impulse;
            grains[contact.b] = b;
        }

        grains[contact.a] = a;
        contacts[c] = contact;
    }

    /// <summary>Updates the push and drag of a contact and returns what they changed by.</summary>
    private static float2 Impulse(ref Contact contact, float2 relative, float weights)
    {
        float approach = math.dot(relative, contact.normal) + contact.closingSpeed;
        // The total push never pulls, but one sweep may take back what an earlier one pushed too much.
        float push = math.max(contact.push - approach / weights, 0f);
        float2 impulse = contact.normal * (push - contact.push);
        contact.push = push;

        float2 tangent = new float2(-contact.normal.y, contact.normal.x);
        float limit = contact.friction * push;
        float drag = math.clamp(contact.drag - math.dot(relative, tangent) / weights, -limit, limit);
        impulse += tangent * (drag - contact.drag);
        contact.drag = drag;
        return impulse;
    }
}
```

**Chạy thử 6.2:** nhìn riêng dòng `Solve` của `SandTimes`: 62 → 2 ms. Vài giây đầu còn chậm vì Editor đang biên dịch Burst ở nền; `Jobs › Burst › Enable Compilation` phải bật.

### 6.3 Các job còn lại

Cùng công thức. Hai điểm mới: hàm phụ dùng chung (`CellAt`) phải `static` và nhận đủ tham số; job muốn **trả về** một số thì ghi vào `NativeReference<int>`.

**Sửa** `RoundSand.cs`

```diff
         private NativeArray<Contact> contacts;
-        private int contactCount;
+        private NativeReference<int> contactCount;
@@
             contacts = new NativeArray<Contact>(capacity * ContactsPerGrain, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            contactCount = new NativeReference<int>(Allocator.Persistent);
@@
             contacts.Dispose();
+            contactCount.Dispose();
```

**Viết lại** `RoundSand.cs` › `hàm Step`

```csharp
public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
{
    float h = deltaTime / Substeps;
    for (int s = 0; s < Substeps; s++)
    {
        SortMarker.Begin();
        new SortJob
        {
            origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, spareGrains = spareGrains,
            cells = cells, cellStarts = cellStarts, fallSpeed = settings.gravity * h
        }.Run();
        (grains, spareGrains) = (spareGrains, grains);
        SortMarker.End();

        FindMarker.Begin();
        new FindContactsJob
        {
            origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, cellStarts = cellStarts,
            contacts = contacts, contactCount = contactCount, walls = walls, wallRadius = wallRadius, settings = settings, h = h
        }.Run();
        FindMarker.End();

        SolveMarker.Begin();
        new SolveJob { contactCount = contactCount.Value, grains = grains, contacts = contacts }.Run();
        SolveMarker.End();

        MoveMarker.Begin();
        new MoveJob { count = Count, grains = grains, h = h }.Run();
        new SeparateJob { contactCount = contactCount.Value, grains = grains, contacts = contacts, wallRadius = wallRadius }.Run();
        MoveMarker.End();
    }
}
```

`SortJob` gộp luôn trọng lực: cả hai đều đi qua mọi hạt, đi một lượt là đủ.

**Xoá** `RoundSand.cs` › `hàm ApplyGravity`

**Viết lại** `RoundSand.cs` › `hàm CellAt`

```csharp
private static int2 CellAt(float2 position, float2 origin, float cellSize, int2 size) =>
    math.clamp((int2)math.floor((position - origin) / cellSize), 0, size - 1);
```

**Viết lại** `RoundSand.cs` › `hàm SortByCell`

```csharp
/// <summary>Applies gravity and sorts grains by cell, column after column.</summary>
[BurstCompile]
private struct SortJob : IJob
{
    public float2 origin;
    public float cellSize;
    public int2 size;
    public int count;
    [ReadOnly] public NativeArray<RoundGrain> grains;
    [WriteOnly] public NativeArray<RoundGrain> spareGrains;
    public NativeArray<int> cells;
    public NativeArray<int> cellStarts;
    public float fallSpeed;

    public void Execute()
    {
        for (int i = 0; i < cellStarts.Length; i++) cellStarts[i] = 0;
        for (int i = 0; i < count; i++)
        {
            int2 cell = CellAt(grains[i].position, origin, cellSize, size);
            cells[i] = cell.x * size.y + cell.y;
            cellStarts[cells[i] + 2]++;
        }

        for (int i = 2; i < cellStarts.Length; i++) cellStarts[i] += cellStarts[i - 1];
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            grain.velocity.y -= fallSpeed;
            float speed = math.length(grain.velocity);
            if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
            spareGrains[cellStarts[cells[i] + 1]++] = grain;
        }
    }
}
```

**Xoá** `RoundSand.cs` › `hàm AddWallContacts`

**Xoá** `RoundSand.cs` › `hàm AddGrainContacts`

**Viết lại** `RoundSand.cs` › `hàm FindContacts`

```csharp
/// <summary>Lists the contacts: walls first, so each solver sweep carries the pile's weight upward from its supports.</summary>
[BurstCompile]
private struct FindContactsJob : IJob
{
    public float2 origin;
    public float cellSize;
    public int2 size;
    public int count;
    [ReadOnly] public NativeArray<RoundGrain> grains;
    [ReadOnly] public NativeArray<int> cellStarts;
    [WriteOnly] public NativeArray<Contact> contacts;
    [WriteOnly] public NativeReference<int> contactCount;
    [ReadOnly] public NativeArray<WallSegment> walls;
    public float wallRadius;
    public RoundSandSettings settings;
    public float h;

    public void Execute()
    {
        int write = 0;
        int limit = contacts.Length;
        for (int i = 0; i < count; i++) AddWallContacts(i, ref write, limit);
        for (int i = 0; i < count; i++)
        {
            int2 cell = CellAt(grains[i].position, origin, cellSize, size);
            int firstRow = math.max(cell.y - 1, 0);
            int lastRow = math.min(cell.y + 1, size.y - 1);
            for (int x = math.max(cell.x - 1, 0); x <= math.min(cell.x + 1, size.x - 1); x++)
                AddGrainContacts(i, cellStarts[x * size.y + firstRow], cellStarts[x * size.y + lastRow + 1], ref write, limit);
        }

        contactCount.Value = write;
    }

    private void AddWallContacts(int a, ref int write, int limit)
    {
        RoundGrain grain = grains[a];
        float touching = grain.radius + wallRadius;
        float reach = touching + math.length(grain.velocity) * h + grain.radius;
        for (int i = 0; i < walls.Length && write < limit; i++)
        {
            float2 point = walls[i].ClosestPoint(grain.position);
            float2 offset = point - grain.position;
            float distance = math.length(offset);
            if (distance >= reach) continue;
            // Friction alone would hold a grain balanced on the tip of a wall, so a tip has none.
            bool isTip = math.distancesq(point, walls[i].start) < 1e-10f || math.distancesq(point, walls[i].end) < 1e-10f;
            contacts[write++] = new Contact
            {
                a = a,
                b = Contact.Wall,
                normal = distance > 1e-6f ? offset / distance : new float2(0f, -1f),
                closingSpeed = math.max(distance - touching, 0f) / h,
                friction = isTip ? 0f : settings.wallFriction,
                wallPoint = point
            };
        }
    }

    private void AddGrainContacts(int a, int first, int end, ref int write, int limit)
    {
        RoundGrain grain = grains[a];
        for (int b = first; b < end && write < limit; b++)
        {
            // Two grains meet twice in the scan; the pair belongs to the lower index.
            if (b <= a) continue;

            RoundGrain other = grains[b];
            float2 offset = other.position - grain.position;
            float touching = grain.radius + other.radius;
            float reach = touching + math.min(grain.radius, other.radius) * 0.5f;
            float distanceSq = math.lengthsq(offset);
            if (distanceSq >= reach * reach) continue;

            float distance = math.sqrt(distanceSq);
            contacts[write++] = new Contact
            {
                a = a,
                b = b,
                normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f),
                closingSpeed = math.max(distance - touching, 0f) / h,
                friction = settings.friction
            };
        }
    }
}
```

**Viết lại** `RoundSand.cs` › `hàm Move`

```csharp
[BurstCompile]
private struct MoveJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    public float h;

    public void Execute()
    {
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            grain.position += grain.velocity * h;
            grains[i] = grain;
        }
    }
}
```

**Xoá** `RoundSand.cs` › `hàm PushOffWall`

**Xoá** `RoundSand.cs` › `hàm PushApart`

**Viết lại** `RoundSand.cs` › `hàm Separate`

```csharp
/// <summary>Pushes overlapping grains apart by moving positions only, so a compressed pile gains no speed.</summary>
[BurstCompile]
private struct SeparateJob : IJob
{
    public int contactCount;
    public NativeArray<RoundGrain> grains;
    [ReadOnly] public NativeArray<Contact> contacts;
    public float wallRadius;

    public void Execute()
    {
        for (int k = 0; k < SeparatePasses; k++)
            for (int c = 0; c < contactCount; c++)
            {
                Contact contact = contacts[c];
                if (contact.b == Contact.Wall) PushOffWall(contact);
                else PushApart(contact);
            }
    }

    private void PushOffWall(in Contact contact)
    {
        RoundGrain grain = grains[contact.a];
        float2 offset = contact.wallPoint - grain.position;
        float depth = grain.radius + wallRadius - math.dot(offset, contact.normal);
        // Leaving the end of a wall also shortens the projection; only true overlap counts.
        if (depth <= 0f || math.length(offset) >= grain.radius + wallRadius) return;
        grain.position -= contact.normal * depth;
        grains[contact.a] = grain;
    }

    private void PushApart(in Contact contact)
    {
        RoundGrain a = grains[contact.a];
        RoundGrain b = grains[contact.b];
        float slop = a.radius * 0.02f;
        float2 between = b.position - a.position;
        float distance = math.length(between);
        float overlap = a.radius + b.radius - slop - distance;
        if (overlap <= 0f || distance < 1e-6f) return;

        float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f) * 0.5f;
        a.position -= correction;
        b.position += correction;
        grains[contact.a] = a;
        grains[contact.b] = b;
    }
}
```

**Viết lại** `RoundSand.cs` › `hàm WriteRenderData`

```csharp
public void WriteRenderData(NativeArray<ParticleRenderData> target, float2 paneOffset)
{
    new WriteDotsJob { count = Count, grains = grains, target = target, paneOffset = paneOffset }.Run();
}
```

**Thêm** `RoundSand.cs` › trước `hàm CellAt`

```csharp
[BurstCompile]
private struct WriteDotsJob : IJob
{
    public int count;
    [ReadOnly] public NativeArray<RoundGrain> grains;
    [WriteOnly] public NativeArray<ParticleRenderData> target;
    public float2 paneOffset;

    public void Execute()
    {
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            target[i] = new ParticleRenderData
                { center = grain.position + paneOffset, radius = grain.radius, packedColor = grain.color };
        }
    }
}
```

### Chạy thử

| Làm | Phải thấy |
|---|---|
| Đổ 4 lần, so `SandTimes` với chặng 5 | cả bước 75 → 4 ms; dáng đống như cũ |
| Đổ 10 lần | chạy mượt; nhưng đống càng cao càng bẹp, các màu lẫn vào nhau: chặng 7 |
| Dừng Play | Console sạch, không có `A Native Collection has not been disposed` |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| `InvalidOperationException … deallocated` khi dừng Play | dùng `sand` sau `OnDestroy`, hoặc `Dispose` hai lần |
| Không nhanh hơn 6.1 | thiếu `[BurstCompile]`, hoặc Burst đang tắt trong menu `Jobs` |
| Cát rơi nhưng đứng im giữa chừng | quên đổi chỗ `grains` và `spareGrains` sau `SortJob` |
| `The … has been declared as [ReadOnly]` | gắn nhầm `[ReadOnly]` cho mảng job có ghi |

## Chặng 7 — Đụn sâu

**Xong chặng này:** đống cát cao bao nhiêu cũng không bẹp, mà vẫn chảy đều khi mở đáy. Đọc trước: [HTML mục 9](RoundSand.html#s9).

| Vấn đề ở chặng 6 | Ý tưởng |
|---|---|
| Đổ nhiều thì đáy đống bẹp dí: hạt dưới cùng gánh cả đống mà 8 lần quét không đủ để lực đỡ từ sàn truyền lên tới đỉnh | Trong một cặp chồng lên nhau, hạt **dưới** nhường ít hơn: nó coi như đang được đỡ sẵn |
| Mở đáy thì giữa đống đứng thành cột: hạt dưới đang rơi vẫn bị coi là có chỗ tựa | Hạt dưới **đang rơi** thì không có gì đỡ nó, cho nhường bình thường |
| Khối cát rơi trúng đống thì vùi thẳng vào trong: hạt dưới vừa bị đập nên cũng "đang rơi" | Trừ tốc độ **va đập** ra khỏi tốc độ rơi |

```
FindContactsJob.AddGrainContacts: + tính weights cho từng cặp
                                    hạt trên: 1 · hạt dưới: 0.3 … 1
SolveJob: a.velocity −= impulse · weights.x ,  b.velocity += impulse · weights.y ,  chia cho (x + y)
```

### 7.1 Hạt dưới nhường ít

**Sửa** `RoundSand.cs`

```diff
         private const int SeparatePasses = 5;
+        // Share of a downward push the lower grain of a stacked pair takes: higher and deep piles get crushed,
+        // lower and sand draining through a gap stands as a column.
+        private const float LowerGrainShare = 0.3f;
@@
                 float distance = math.sqrt(distanceSq);
+                float2 normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f);
+                // The pile beneath holds the lower grain in place, so it barely gives way to the grain resting on it.
+                float share = LowerGrainShare;
+                float lowerShare = math.lerp(1f, share, math.saturate(math.abs(normal.y) * 2f));
+
                 contacts[write++] = new Contact
                 {
                     a = a,
                     b = b,
-                    normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f),
+                    normal = normal,
                     closingSpeed = math.max(distance - touching, 0f) / h,
-                    friction = settings.friction
+                    friction = settings.friction,
+                    weights = normal.y > 0f ? new float2(lowerShare, 1f) : new float2(1f, lowerShare)
                 };
@@
-                    float2 impulse = Impulse(ref contact, b.velocity - a.velocity, 2f);
-                    a.velocity -= impulse;
-                    b.velocity += impulse;
+                    float2 weights = contact.weights;
+                    float2 impulse = Impulse(ref contact, b.velocity - a.velocity, weights.x + weights.y);
+                    a.velocity -= impulse * weights.x;
+                    b.velocity += impulse * weights.y;
@@
             public float2 wallPoint;
+            public float2 weights; // how easily a and b give way to a push
```

- `normal` chỉ từ a sang b, nên `normal.y > 0` nghĩa là a nằm **dưới**.
- `saturate(|normal.y| · 2)`: cặp nằm ngang nhau (`normal.y = 0`) nhường như nhau; nghiêng quá 30° là đủ mức "chồng lên nhau".
- Đẩy `impulse` làm vận tốc tương đối đổi `weights.x + weights.y`, nên `Impulse` chia cho tổng đó. Ở chặng 3 tổng này là 1 + 1 = 2.

Đây là chỗ hệ **cố ý lệch vật lý**: hai hạt nhận lực không bằng nhau. Đổi lại đống sâu đứng vững mà vẫn chỉ quét 8 lần.

`PushApart` giữ nguyên, hai hạt vẫn dời bằng nhau. Ghi lý do vào đó, kẻo sau này có người "sửa cho giống":

**Sửa** `RoundSand.cs`

```diff
+            // Both grains give way alike, unlike in the solver: favouring the upper one lifts it off the lower,
+            // so the core of a draining pile stays put and sand from the top slides past it and leaves first.
             float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f) * 0.5f;
```

**Chạy thử 7.1:** Đổ 10 lần: các lớp màu còn nguyên từng lớp, lún giữa 0,09 (chặng 6 là 0,75). Tắt `Gate`: cát hai bên chảy đi, giữa đống đứng lại thành cột rồi mới đổ.

### 7.2 Hạt đang rơi thì không có gì đỡ

**Sửa** `RoundSand.cs`

```diff
         private const float LowerGrainShare = 0.3f;
+        // A lower grain falling this fast rests on nothing, so it gives way fully: holding it back would pump the middle
+        // of a draining pile upward while the sides flow in under it.
+        private const float UnsupportedSpeed = 1f;
@@
                 float share = LowerGrainShare;
+                float fall = -(normal.y > 0f ? grain : other).velocity.y;
+                share = math.lerp(share, 1f, math.saturate(fall / UnsupportedSpeed));
```

**Chạy thử 7.2:** Tắt `Gate`: giữa đống ra trước, hết cột. Nhưng khi đổ thêm, mẻ sau vùi thành một túi giữa đống, lún xấu nhất lên 0,87.

### 7.3 Trừ va đập

**Sửa** `RoundSand.cs`

```diff
         private const float UnsupportedSpeed = 1f;
+        // How much a hit from above counts against that: lower and falling blocks bury themselves in the pile,
+        // higher and the middle bulges again.
+        private const float ImpactWeight = 15f;
@@
                 float fall = -(normal.y > 0f ? grain : other).velocity.y;
-                share = math.lerp(share, 1f, math.saturate(fall / UnsupportedSpeed));
+                float impact = math.abs(math.dot(grain.velocity - other.velocity, normal));
+                share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
```

| Tình huống | fall | impact | (fall − 15·impact) / 1 | hạt dưới nhường |
|---|---|---|---|---|
| đống nằm yên | 0 | 0 | 0 | 0,3 |
| cả cụm cùng rơi qua đáy vừa mở, tốc độ 2 | 2 | ≈ 0 | 2 → 1 | 1 (bình thường) |
| khối rơi tốc độ 5 đập vào mặt đống, hạt dưới bị đẩy xuống 0,5 | 0,5 | 4,5 | âm → 0 | 0,3 |

Cả ba hằng (0,3 · 1 · 15) dò bằng cách chạy thử nhiều giá trị rồi nhìn đống cát, không suy ra từ công thức.

### Chạy thử

![Đụn 2.650 hạt trước và sau khi mở cổng, qua từng tiểu bước](images/rebuild-7.png)

| Làm | Phải thấy |
|---|---|
| Đổ 10 lần, đợi lắng | đụn cao, các lớp màu nằm chồng theo thứ tự đổ, lún giữa 0,11 |
| Đang đầy thì tắt `Gate` | cát ở giữa ra trước, hai bên trượt theo, không còn cột |
| `LowerGrainShare` = 1 | bẹp y như chặng 6: hai hạt lại nhường bằng nhau. Trả lại 0.3 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Đống bẹp hơn cả chặng 6 | ngược hạt trên với hạt dưới: xem lại `normal.y > 0f` |
| Hạt trên nẩy liên tục | `Impulse` vẫn chia 2 thay vì `weights.x + weights.y` |

## Chặng 8 — Ngủ và đánh thức

**Xong chặng này:** cát nằm yên không tốn gì. Đọc trước: [HTML mục 10](RoundSand.html#s10).

| Vấn đề ở chặng 7 | Ý tưởng |
|---|---|
| Cát đã nằm yên vẫn được tính y như lúc rơi: 2.650 hạt tốn khoảng 5 ms mỗi bước, mãi mãi | Hạt chậm hơn `SleepSpeed` suốt `SleepSteps` bước thì **ngủ**: không trọng lực, không tìm bạn chạm, chỉ làm chỗ tựa cho hạt khác |
| Hạt ngủ không biết tường đỡ nó vừa mất | Tường mất thì đánh thức các hạt tựa vào nó |
| Đống ngủ là khối đá: cát bên cạnh chảy đi rồi nó vẫn đứng thành vách | Hạt đang chạy đánh thức vài lớp hạt quanh nó |

```
Step: if (isAllAsleep) return ──► không tính gì
      SortJob (bỏ trọng lực cho hạt ngủ) → FindContactsJob (chỉ hạt thức đi tìm)
      → SolveJob → + MoveJob: đánh thức lớp quanh → SeparateJob
      + SleepJob: đếm bước đứng yên, cho ngủ        (một lần mỗi bước, không phải mỗi bước con)
SandBoard.RebuildSolids ── + tường vừa mất ──► WakeAt
```

### 8.1 Ngủ

**Sửa** `RoundSand.cs`

```diff
         public float radius;
         public uint color;
+        public int stillSteps;
@@
         private const float MaxSpeed = 7f;
+        // Anything faster also wakes the sand around it: were waking harder than falling asleep, sand draining slowly
+        // would leave a sleeping clump hanging in the air.
+        private const float SleepSpeed = 0.1f;
+        private const int SleepSteps = 20;
@@
         private NativeReference<int> contactCount;
+        private NativeReference<int> awakeCount;
+        // Nothing moves and nothing can start to: the whole step is skipped until something disturbs the sand.
+        private bool isAllAsleep;
@@
             contactCount = new NativeReference<int>(Allocator.Persistent);
+            awakeCount = new NativeReference<int>(Allocator.Persistent);
@@
             contactCount.Dispose();
+            awakeCount.Dispose();
@@
         {
+            isAllAsleep = false;
             grains[Count++] = new RoundGrain { position = position, radius = radius, color = color };
@@
         {
+            if (Count == 0 || isAllAsleep) return;
             float h = deltaTime / Substeps;
@@
                 new SeparateJob { contactCount = contactCount.Value, grains = grains, contacts = contacts, wallRadius = wallRadius }.Run();
                 MoveMarker.End();
             }
+
+            new SleepJob { count = Count, grains = grains, awakeCount = awakeCount }.Run();
+            isAllAsleep = awakeCount.Value == 0;
         }
```

**Thêm** `RoundSand.cs` › trước `struct Contact`

```csharp
/// <summary>Sleeping grains carry load without moving.</summary>
private static bool IsFixed(in RoundGrain grain) => grain.stillSteps >= SleepSteps;
```

**Thêm** `RoundSand.cs` › sau `struct SeparateJob`

```csharp
/// <summary>Puts the grains that stay still to sleep.</summary>
[BurstCompile]
private struct SleepJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    [WriteOnly] public NativeReference<int> awakeCount;

    public void Execute()
    {
        int awake = 0;
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            bool isStill = math.lengthsq(grain.velocity) < SleepSpeed * SleepSpeed;
            grain.stillSteps = isStill ? math.min(grain.stillSteps + 1, SleepSteps) : 0;
            if (grain.stillSteps >= SleepSteps) grain.velocity = 0f;
            else awake++;
            grains[i] = grain;
        }

        awakeCount.Value = awake;
    }
}
```

Giờ các job phải đối xử với hạt ngủ như vật cố định.

**Sửa** `RoundSand.cs`

```diff
                 RoundGrain grain = grains[i];
-                grain.velocity.y -= fallSpeed;
-                float speed = math.length(grain.velocity);
-                if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
+                if (!IsFixed(grain))
+                {
+                    grain.velocity.y -= fallSpeed;
+                    float speed = math.length(grain.velocity);
+                    if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
+                }
+
                 spareGrains[cellStarts[cells[i] + 1]++] = grain;
@@
-            for (int i = 0; i < count; i++) AddWallContacts(i, ref write, limit);
-            for (int i = 0; i < count; i++)
-            {
+            for (int i = 0; i < count; i++)
+                if (!IsFixed(grains[i])) AddWallContacts(i, ref write, limit);
+
+            // Only moving grains look for neighbours, so a resting pile costs almost nothing however large it is.
+            for (int i = 0; i < count; i++)
+            {
+                if (IsFixed(grains[i])) continue;
                 int2 cell = CellAt(grains[i].position, origin, cellSize, size);
@@
-                // Two grains meet twice in the scan; the pair belongs to the lower index.
-                if (b <= a) continue;
-
-                RoundGrain other = grains[b];
+                if (b == a) continue;
+                RoundGrain other = grains[b];
+                bool otherFixed = IsFixed(other);
+                // Two moving grains meet twice in the scan; the pair belongs to the lower index.
+                if (!otherFixed && b < a) continue;
+
@@
                 float share = LowerGrainShare;
-                float fall = -(normal.y > 0f ? grain : other).velocity.y;
-                float impact = math.abs(math.dot(grain.velocity - other.velocity, normal));
-                share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
+                if (!otherFixed)
+                {
+                    float fall = -(normal.y > 0f ? grain : other).velocity.y;
+                    float impact = math.abs(math.dot(grain.velocity - other.velocity, normal));
+                    share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
+                }
+
                 float lowerShare = math.lerp(1f, share, math.saturate(math.abs(normal.y) * 2f));
+                float weightA = normal.y > 0f ? lowerShare : 1f;
+                float weightB = otherFixed ? 0f : normal.y > 0f ? 1f : lowerShare;
@@
-                    weights = normal.y > 0f ? new float2(lowerShare, 1f) : new float2(1f, lowerShare)
+                    weights = new float2(weightA, weightB)
@@
-            float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f) * 0.5f;
-            a.position -= correction;
-            b.position += correction;
-            grains[contact.a] = a;
-            grains[contact.b] = b;
+            float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f);
+            bool isOtherFixed = contact.weights.y == 0f;
+            if (!isOtherFixed)
+            {
+                correction *= 0.5f;
+                b.position += correction;
+                grains[contact.b] = b;
+            }
+
+            a.position -= correction;
+            grains[contact.a] = a;
```

- Hạt thức – hạt ngủ: chỉ hạt thức đi tìm, nên nó phải nhận cặp **dù chỉ số nào lớn hơn**. Vì vậy điều kiện `b < a` chỉ áp khi cả hai cùng thức.
- `weightB = 0`: hạt ngủ không nhận lực, giống hệt tường. `SolveJob` không phải sửa dòng nào.

**Chạy thử 8.1:** đổ 10 lần, đợi lắng, `SandTimes` về 0. Rồi tắt `Gate`: **không hạt nào rơi**, cát lơ lửng trên miệng phễu.

### 8.2 Tường mất thì đánh thức

**Thêm** `RoundSand.cs` › sau `hàm Clear`

```csharp
/// <summary>Wakes the resting grains that lean on a wall piece which is being taken away.</summary>
public void WakeAt(in WallSegment wall, float wallRadius)
{
    new WakeAtJob { count = Count, grains = grains, wall = wall, wallRadius = wallRadius, wokenCount = jobResult }.Run();
    if (jobResult.Value > 0) isAllAsleep = false;
}
```

**Thêm** `RoundSand.cs` › trước `struct WriteDotsJob`

```csharp
[BurstCompile]
private struct WakeAtJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    public WallSegment wall;
    public float wallRadius;
    public NativeReference<int> wokenCount;

    public void Execute()
    {
        int woken = 0;
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            if (grain.stillSteps == 0) continue; // already moving, so it carried nothing
            // A grain's width of slack: resting grains sit a little off the wall.
            float reach = wallRadius + grain.radius * 3f;
            if (math.distancesq(wall.ClosestPoint(grain.position), grain.position) > reach * reach) continue;
            grain.stillSteps = 0;
            grains[i] = grain;
            woken++;
        }

        wokenCount.Value = woken;
    }
}
```

**Sửa** `RoundSand.cs`

```diff
         private NativeReference<int> awakeCount;
+        private NativeReference<int> jobResult;
@@
             awakeCount = new NativeReference<int>(Allocator.Persistent);
+            jobResult = new NativeReference<int>(Allocator.Persistent);
@@
             awakeCount.Dispose();
+            jobResult.Dispose();
```

**Sửa** `SandBoard.cs` — nhớ danh sách cũ, đoạn nào không còn thì gọi `WakeAt`

```diff
         private NativeList<WallSegment> solids;
+        private NativeList<WallSegment> previousSolids;
@@
             solids = new NativeList<WallSegment>(Allocator.Persistent);
+            previousSolids = new NativeList<WallSegment>(Allocator.Persistent);
@@
             solids.Dispose();
+            previousSolids.Dispose();
@@
         {
+            previousSolids.Clear();
+            previousSolids.AddRange(solids.AsArray());
             solids.Clear();
             foreach (SandWall wall in walls) wall.AppendSegments(solids, transform);
             areSolidsStale = false;
+
+            // Only grains leaning on a piece that is now gone wake up: waking the whole board makes every pile heave.
+            foreach (WallSegment old in previousSolids)
+                if (!IsStillSolid(old)) sand.WakeAt(old, wallRadius);
         }
+
+        private bool IsStillSolid(in WallSegment piece)
+        {
+            foreach (WallSegment solid in solids)
+                if (math.all(solid.start == piece.start) && math.all(solid.end == piece.end)) return true;
+            return false;
+        }
```

**Chạy thử 8.2:** đổ 10 lần, đợi lắng, tắt `Gate`: chỉ vài chục hạt sát cổng rơi, phần còn lại treo thành vòm.

### 8.3 Đánh thức theo lớp

Hạt đang chạy đánh thức `WakeLayers` = 9 lớp hạt quanh nó: lớp 1 thức với tầm 9, nó đánh thức lớp 2 với tầm 8, … tới tầm 0 thì thôi. Hạt đứng yên mỗi bước mất một tầm, nên vùng thức tự co lại, không ai giữ ai thức mãi.

```
hạt chạy ●→  ○9 ○8 ○7 ○6 ○5 ○4 ○3 ○2 ○1 │ ngủ tiếp
```

Hạt vừa mất tường thì khác: cả đống trên nó đều mất chỗ tựa, nên cho tầm 255.

**Sửa** `RoundSand.cs`

```diff
         public int stillSteps;
+        public int wakeReach; // grain layers around this grain that it still wakes
@@
         private const int SleepSteps = 20;
+        // Grain layers woken around moving sand: fewer and slopes freeze steeper than loose sand lies.
+        private const int WakeLayers = 9;
@@
         private NativeReference<int> contactCount;
+        private NativeArray<byte> wakeFlags;
@@
             contactCount = new NativeReference<int>(Allocator.Persistent);
+            wakeFlags = new NativeArray<byte>(capacity, Allocator.Persistent);
@@
             contactCount.Dispose();
+            wakeFlags.Dispose();
@@
-                new MoveJob { count = Count, grains = grains, h = h }.Run();
+                new MoveJob
+                {
+                    count = Count, grains = grains, contacts = contacts, contactCount = contactCount.Value,
+                    wakeFlags = wakeFlags, h = h
+                }.Run();
@@
                 if (math.distancesq(wall.ClosestPoint(grain.position), grain.position) > reach * reach) continue;
                 grain.stillSteps = 0;
+                grain.wakeReach = byte.MaxValue;
@@
                 grain.stillSteps = isStill ? math.min(grain.stillSteps + 1, SleepSteps) : 0;
+                // A woken grain that stays put stops waking others, or two neighbours would keep each other awake.
+                if (isStill && grain.wakeReach > 0) grain.wakeReach--;
+                // The long reach of sand that lost its support must not travel with it into another pile.
+                if (!isStill) grain.wakeReach = math.min(grain.wakeReach, WakeLayers);
```

**Viết lại** `RoundSand.cs` › `struct MoveJob`

```csharp
[BurstCompile]
private struct MoveJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    [ReadOnly] public NativeArray<Contact> contacts;
    public int contactCount;
    public NativeArray<byte> wakeFlags;
    public float h;

    public void Execute()
    {
        // A resting grain acts as a fixed wall, so moving sand wakes the layers around it;
        // otherwise a pile stands as a cliff once the sand beside or below it has flowed away.
        for (int c = 0; c < contactCount; c++)
        {
            Contact contact = contacts[c];
            if (contact.b == Contact.Wall || !IsFixed(grains[contact.b])) continue;
            bool isMoving = math.lengthsq(grains[contact.a].velocity) > SleepSpeed * SleepSpeed;
            int reach = math.min(isMoving ? WakeLayers : grains[contact.a].wakeReach - 1, byte.MaxValue);
            if (reach > wakeFlags[contact.b]) wakeFlags[contact.b] = (byte)reach;
        }

        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            if (wakeFlags[i] != 0)
            {
                grain.stillSteps = 0;
                grain.wakeReach = wakeFlags[i];
                wakeFlags[i] = 0;
            }

            grain.position += grain.velocity * h;
            grains[i] = grain;
        }
    }
}
```

Cờ đánh thức ghi vào mảng `wakeFlags` rồi mới áp một lượt: áp ngay trong vòng đầu thì hạt vừa thức lại đánh thức tiếp hạt sau trong cùng bước con, tầm lan tuỳ thứ tự duyệt.

### Chạy thử

![Đống cát sau khi mở cổng ở 8.1, 8.2 và 8.3](images/rebuild-8.png)

| Làm | Phải thấy |
|---|---|
| Đổ 10 lần, đợi lắng | `SandTimes` về 0,00 ms: mọi hạt đã ngủ; sườn thoải hơn 8.1 vì hạt trượt xuống đánh thức cát quanh nó |
| Tắt `Gate` | cả đống chảy: sau 1 giây khoảng 600 hạt đã ra, sau 2,5 giây hơn 2.000 |
| `WakeLayers` = 0 | đụn nhọn, sườn dốc như ở 8.1. Trả lại 9 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Đống không bao giờ ngủ | thiếu dòng `wakeReach--`; hai hạt cạnh nhau đánh thức nhau mãi |
| Hạt thức chui vào đống ngủ | vẫn bỏ cặp `b < a` cả khi hạt kia ngủ |
| Cát treo lơ lửng khi mở cổng | `WakeAt` không được gọi: `previousSolids` chép **sau** khi `solids.Clear()` |

## Chặng 9 — Khối vỡ thành cát

**Xong chặng này:** chạm vào khối, khối phồng lên, vỡ từ dưới lên thành cát. Đọc trước: [HTML mục 11](RoundSand.html#s11), phần vẽ ở [mục 17](RoundSand.html#s17).

| Vấn đề ở chặng 8 | Ý tưởng |
|---|---|
| Cát sinh ra từ nút bấm; game cần khối đặt sẵn trong màn | `SandBlock` là vật cản khi còn nguyên (bốn đoạn tường), là chỗ sinh cát khi vỡ |
| Khối biến thành cát trong một bước, cả khối rơi như một cục | Mỗi hạt bị **giữ** một lúc: hạt ở mũi dưới thả trước, hạt trên thả sau; kèm một vận tốc ban đầu |
| Hạt vẽ rời rạc, hở nền giữa các hạt | Dưới mỗi hạt vẽ thêm một chấm to, sẫm hơn |

```
RoundSandDemo.PopAt ──► SandBlock.Pop
SandBoard.Step: SandBlock.AdvancePop (phồng 0,1 s) ── xong ──► + Crumble ──Spawn──► RoundSand
                RebuildSolids: tường + khối còn nguyên (AppendDiamond)
RoundSand:  + hold  > 0 : đứng yên như hạt ngủ     hold về 0 : velocity = launch
```

### 9.1 Khối

**Tạo** `SandBlock.cs`

```csharp
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>
    /// A solid block, square and standing on its corner, that swells for a moment and crumbles into sand when popped.
    /// Until then sand rests on it like on a wall. Blocks do not move.
    /// </summary>
    public sealed class SandBlock : MonoBehaviour
    {
        private const float NotPopped = -1f;
        // The block stops short of its cell, so neighbours read as separate pieces and sand runs between them.
        private const float CellFill = 0.94f;

        [SerializeField] private SandBoard board;
        [Tooltip("Index into the board's colours. The spout reports this block's sand under the same index.")]
        [SerializeField] private int colorIndex;
        [Tooltip("Distance from the centre to a tip.")]
        [SerializeField] private float halfDiagonal = 0.5f;
        [Tooltip("Square sprite turned 45 degrees. Colour and size come from the fields above, so edits on it are overwritten.")]
        [SerializeField] private SpriteRenderer sprite;

        private float popClock = NotPopped;

        public int ColorIndex => colorIndex;
        public float HalfDiagonal => halfDiagonal;
        /// <summary>Centre to tip of the part sand hits: the sprite, so sand passes wherever a gap shows.</summary>
        public float SolidHalfDiagonal => halfDiagonal * CellFill;
        public bool IsSolid { get; private set; } = true;

        /// <summary>Starts the pop; the sand appears when the swell ends. Popping twice does nothing.</summary>
        public void Pop()
        {
            if (popClock == NotPopped) popClock = 0f;
        }

        /// <summary>Called by the board once per simulation step.</summary>
        /// <returns>True on the one step where the block turns into sand.</returns>
        public bool AdvancePop(float stepTime, float popSeconds, float popScale)
        {
            if (popClock == NotPopped || !IsSolid) return false;
            popClock += stepTime;
            float progress = Mathf.Clamp01(popClock / popSeconds);
            Show(progress, popScale);
            if (progress < 1f) return false;
            IsSolid = false;
            return true;
        }

        /// <summary>Called by the board when it restarts.</summary>
        public void Restore()
        {
            popClock = NotPopped;
            IsSolid = true;
            Show(0f, 1f);
        }

        private void OnEnable()
        {
            Show(0f, 1f);
            board.Register(this);
        }

        private void OnDisable() => board.Unregister(this);

        private void OnValidate()
        {
            if (board != null && sprite != null) Show(0f, 1f);
        }

        private void Show(float popProgress, float popScale)
        {
            float side = SolidHalfDiagonal * Mathf.Sqrt(2f) * Mathf.Lerp(1f, popScale, popProgress);
            sprite.enabled = popProgress < 1f;
            sprite.color = Color.Lerp(board.ColorOf(colorIndex), Color.white, popProgress);
            sprite.size = new Vector2(side, side);
        }
    }
}
```

`AdvancePop` do bàn gọi theo **bước mô phỏng**, không theo `Update`: khối vỡ đúng một chỗ trong thứ tự của bước, và máy chậm thì cú phồng chậm theo cát.

**Sửa** `SandBoard.cs`

```diff
         [SerializeField] private float wallRadius = 0.06f;
+        [Tooltip("Blocks pick a colour by its index here, and the spout reports sand by the same index.")]
         [SerializeField] private Color[] colors;
@@
         [SerializeField] private int maxGrains = 12000;
+
+        [Header("Block pop")]
+        [SerializeField] private float popSeconds = 0.1f;
+        [SerializeField] private float popScale = 1.2f;
@@
         private readonly List<SandWall> walls = new();
+        private readonly List<SandBlock> blocks = new();
@@
         public int GrainCount => sand.Count;
-        public int ColorCount => colors.Length;
+
+        public Color ColorOf(int colorIndex) => colors[colorIndex];
@@
             walls.Remove(wall);
             areSolidsStale = true;
         }
+
+        public void Register(SandBlock block)
+        {
+            blocks.Add(block);
+            areSolidsStale = true;
+        }
+
+        public void Unregister(SandBlock block)
+        {
+            blocks.Remove(block);
+            areSolidsStale = true;
+        }
@@
             random = new Random(7);
+            foreach (SandBlock block in blocks) block.Restore();
+            areSolidsStale = true;
         }
@@
+            foreach (SandBlock block in blocks)
+                if (block.AdvancePop(stepTime, popSeconds, popScale)) Crumble(block);
+
             if (areSolidsStale) RebuildSolids();
@@
             foreach (SandWall wall in walls) wall.AppendSegments(solids, transform);
+            // Walls are wallRadius thick: the diamond is pulled in until its thick faces lie on the block's edges.
+            foreach (SandBlock block in blocks)
+                if (block.IsSolid)
+                    AppendDiamond(LocalPoint(block.transform.position), block.SolidHalfDiagonal - wallRadius * math.SQRT2);
             areSolidsStale = false;
```

**Xoá** `SandBoard.cs` › `hàm Pour`

**Thêm** `SandBoard.cs` › sau `hàm Step` — vòng lặp hình thoi của `Pour`, giờ tính theo khối

```csharp
private void Crumble(SandBlock block)
{
    float2 center = LocalPoint(block.transform.position);
    float halfDiagonal = block.HalfDiagonal;
    uint color = packedColors[block.ColorIndex];
    int reach = Mathf.CeilToInt(halfDiagonal / grainSpacing);
    int droppedCount = 0;
    for (int y = -reach; y <= reach; y++)
    for (int x = -reach; x <= reach; x++)
    {
        float2 offset = new float2(x, y) * grainSpacing;
        if (math.csum(math.abs(offset)) > halfDiagonal) continue;
        if (sand.Count >= sand.Capacity)
        {
            droppedCount++;
            continue;
        }

        sand.Spawn(center + offset, grainSpacing * random.NextFloat(0.32f, 0.5f), color);
    }

    areSolidsStale = true;
    if (droppedCount > 0)
        Debug.LogError($"{name}: {droppedCount} grains dropped, the board is full. Raise Max Grains.", this);
}
```

**Thêm** `SandBoard.cs` › sau `hàm IsStillSolid`

```csharp
private void AppendDiamond(float2 center, float reach)
{
    float2 top = center + new float2(0f, reach), bottom = center - new float2(0f, reach);
    float2 left = center - new float2(reach, 0f), right = center + new float2(reach, 0f);
    solids.Add(new WallSegment { start = top, end = right });
    solids.Add(new WallSegment { start = right, end = bottom });
    solids.Add(new WallSegment { start = bottom, end = left });
    solids.Add(new WallSegment { start = left, end = top });
}

private float2 LocalPoint(Vector3 worldPoint) => ((float3)transform.InverseTransformPoint(worldPoint)).xy;
```

Khối nguyên là bốn đoạn tường nên không cần code va chạm mới. Khối vỡ thì bốn đoạn đó biến mất khỏi danh sách, và cát đang nằm trên khối tự thức nhờ `WakeAt` ở chặng 8.

**Viết lại** `Demo/RoundSandDemo.cs` › `class RoundSandDemo`

```csharp
/// <summary>
/// Stand-in for gameplay on the sample scene: tap a block to pop it, open the gate, and watch the spout's counts.
/// </summary>
public sealed class RoundSandDemo : MonoBehaviour
{
    [SerializeField] private SandBoard board;
    [SerializeField] private SandBlock[] blocks;
    [Tooltip("The wall that closes the funnel's mouth.")]
    [SerializeField] private GameObject gate;
    [SerializeField] private Camera viewCamera;

    // Phones run at 30 unless asked for more, which would hide the sand's real cost.
    private void Awake() => Application.targetFrameRate = 60;

    private void Restart()
    {
        board.Restart();
        gate.SetActive(true);
    }

    /// <param name="screen">Pixels from the top left corner, as OnGUI counts them.</param>
    private void PopAt(Vector2 screen)
    {
        Vector2 point = viewCamera.ScreenToWorldPoint(new Vector3(screen.x, Screen.height - screen.y, 10f));
        foreach (SandBlock block in blocks)
        {
            Vector2 offset = point - (Vector2)block.transform.position;
            if (Mathf.Abs(offset.x) + Mathf.Abs(offset.y) <= block.HalfDiagonal) block.Pop();
        }
    }

    private void OnGUI()
    {
        float scale = Mathf.Min(Screen.width / 600f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUILayout.BeginArea(new Rect(8f, 8f, 150f, 420f));
        if (GUILayout.Button("Chơi lại", GUILayout.Height(34f))) Restart();
        if (GUILayout.Button(gate.activeSelf ? "Mở cổ phễu" : "Đóng cổ phễu", GUILayout.Height(34f)))
            gate.SetActive(!gate.activeSelf);
        if (GUILayout.Button("Vỡ hết", GUILayout.Height(28f)))
            foreach (SandBlock block in blocks) block.Pop();

        GUILayout.Label($"Trên bàn: {board.GrainCount} hạt");
        GUILayout.EndArea();
        if (Event.current.type == EventType.MouseDown) PopAt(Event.current.mousePosition * scale);
    }
}
```

**Sửa** `Demo/RoundSandDemo.cs` — không còn dùng

```diff
-using Unity.Mathematics;
 using UnityEngine;
```

### Editor setup

1. Dưới `SandBoard` tạo `Blocks`, dưới nó tạo `Block 0`: **Rotation Z = 45**, gắn `Sprite Renderer` và `SandBlock`.
2. `Sprite Renderer`: `Sprite` = `UISprite` (sprite dựng sẵn của Unity), `Draw Mode` = **Sliced**, `Order in Layer` 1. `Sliced` là bắt buộc: `sprite.size` không có tác dụng ở chế độ `Simple`.
3. `SandBlock`: kéo `SandBoard` vào `Board`, kéo chính `Block 0` vào `Sprite`, `Half Diagonal` 0.5.
4. Nhân đôi thành 10 khối, đặt vị trí và `Color Index` theo bảng. **Kéo lại ô `Sprite`** của từng bản sao.
5. `Demo`: kéo `SandBoard`, 10 khối, `Gate`, `Main Camera` vào ô.

| Khối | Vị trí (x, y) | Color Index | Khối | Vị trí (x, y) | Color Index |
|---|---|---|---|---|---|
| 0 | −1.53, 1.2 | 0 | 5 | 0, 1.71 | 0 |
| 1 | −0.51, 1.2 | 1 | 6 | 1.02, 1.71 | 1 |
| 2 | 0.51, 1.2 | 2 | 7 | −0.51, 2.22 | 2 |
| 3 | 1.53, 1.2 | 3 | 8 | 0.51, 2.22 | 3 |
| 4 | −1.02, 1.71 | 4 | 9 | 0, 2.73 | 4 |

**Chạy thử 9.1:** chạm một khối ở hàng dưới cùng: nó phồng rồi thành cát, nhưng cả hình thoi rơi nguyên một cục xuống phễu.

### 9.2 Vỡ từ dưới lên

**Tạo** `SandRelease.cs`

```csharp
using System;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>How a popped block turns into loose sand.</summary>
    [Serializable]
    public struct SandRelease
    {
        [UnityEngine.Tooltip("Speed at which the block crumbles from its bottom tip upward.")]
        public float riseSpeed;
        [UnityEngine.Tooltip("Sideways speed at the block's left and right tips: the block widens into a cloud as it falls.")]
        public float spreadSpeed;
        [UnityEngine.Tooltip("Random speed on top of the spread, which breaks up the block's neat rows.")]
        public float scatterSpeed;
        [UnityEngine.Tooltip("Share of grains thrown outward at the moment the block pops.")]
        public float burstShare;
        public float burstSpeed;

        public float HoldTime(float heightAboveTip, ref Random random) =>
            math.max(heightAboveTip / riseSpeed + random.NextFloat(-0.04f, 0.04f), 0f);

        /// <param name="side">Where the grain sits across the block, from -1 (left tip) to 1 (right tip).</param>
        public float2 LooseVelocity(float side, ref Random random) =>
            new(side * spreadSpeed + random.NextFloat(-1f, 1f) * scatterSpeed, -random.NextFloat() * scatterSpeed);

        public float2 BurstVelocity(ref Random random) =>
            math.normalize(new float2(random.NextFloat(-1f, 1f), random.NextFloat(0.3f, 1f))) *
            random.NextFloat(0.5f, 1f) * burstSpeed;
    }
}
```

`ref Random`: `Random` của `Unity.Mathematics` là `struct`; truyền không có `ref` thì hàm rút số từ bản sao, lần gọi sau ra lại đúng số cũ.

**Sửa** `SandBoard.cs`

```diff
         [SerializeField] private float popScale = 1.2f;
+        [SerializeField] private SandRelease release = new()
+            { riseSpeed = 2.2f, spreadSpeed = 1.4f, scatterSpeed = 0.5f, burstShare = 0.06f, burstSpeed = 3f };
@@
-                sand.Spawn(center + offset, grainSpacing * random.NextFloat(0.32f, 0.5f), color);
+                bool isBurst = random.NextFloat() < release.burstShare;
+                float2 launch = isBurst
+                    ? release.BurstVelocity(ref random)
+                    : release.LooseVelocity(offset.x / halfDiagonal, ref random);
+                float hold = isBurst ? 0f : release.HoldTime(offset.y + halfDiagonal, ref random);
+                sand.Spawn(center + offset, launch, Mathf.RoundToInt(hold * stepsPerSecond),
+                    grainSpacing * random.NextFloat(0.32f, 0.5f), color);
```

**Viết lại** `RoundSand.cs` › `hàm Spawn`

```csharp
public void Spawn(float2 position, float2 launch, int holdSteps, float radius, uint color)
{
    isAllAsleep = false;
    grains[Count++] = new RoundGrain
    {
        position = position, launch = launch, velocity = holdSteps > 0 ? 0f : launch, hold = holdSteps,
        radius = radius, color = color
    };
}
```

**Viết lại** `RoundSand.cs` › `hàm IsFixed`

```csharp
/// <summary>Sleeping grains and grains still held in a block carry load without moving.</summary>
private static bool IsFixed(in RoundGrain grain) => grain.hold > 0 || grain.stillSteps >= SleepSteps;
```

**Sửa** `RoundSand.cs`

```diff
         public int stillSteps;
+        public float2 launch; // velocity taken when the hold ends
+        public int hold; // steps left as part of a block that has not crumbled yet
         public int wakeReach; // grain layers around this grain that it still wakes
@@
                 if (contact.b == Contact.Wall || !IsFixed(grains[contact.b])) continue;
+                if (grains[contact.b].hold > 0)
+                {
+                    // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
+                    wakeFlags[contact.a] = (byte)math.max(wakeFlags[contact.a], 1);
+                    continue;
+                }
+
                 bool isMoving = math.lengthsq(grains[contact.a].velocity) > SleepSpeed * SleepSpeed;
@@
                 RoundGrain grain = grains[i];
+                if (grain.hold > 0)
+                {
+                    if (--grain.hold == 0) grain.velocity = grain.launch;
+                    grains[i] = grain;
+                    awake++;
+                    continue;
+                }
+
                 bool isStill = math.lengthsq(grain.velocity) < SleepSpeed * SleepSpeed;
```

Hạt bị giữ dùng lại nguyên luật của hạt ngủ (`IsFixed`): đứng yên, đỡ được hạt khác, không tốn việc tìm bạn. Nó vẫn đếm vào `awake` vì sắp chạy.

**Chạy thử 9.2:** mũi dưới của khối rời ra trước, phần trên theo sau, hạt toả sang hai bên.

### 9.3 Vẽ cho liền khối

Mỗi hạt hai chấm: chấm nền to (`1.5 × khoảng cách hạt / 2`), sẫm 80%, vẽ trước; hạt thật vẽ sau. Phải ghi **toàn bộ** chấm nền rồi mới tới hạt, vì chấm ghi sau đè lên chấm ghi trước.

**Viết lại** `RoundSand.cs` › `hàm WriteRenderData`

```csharp
/// <summary>
/// Writes every backing dot first, then every grain at its own size, into Count * DotsPerGrain entries.
/// </summary>
public void WriteRenderData(NativeSlice<ParticleRenderData> target, float2 paneOffset, float backingRadius,
    float backingShade, float grainScale)
{
    new WriteDotsJob
    {
        count = Count, grains = grains, target = target, paneOffset = paneOffset,
        backingRadius = backingRadius, backingShade = backingShade, grainScale = grainScale
    }.Run();
}
```

**Thêm** `RoundSand.cs` › trước `hàm WriteRenderData`

```csharp
/// <summary>Number of drawn dots per grain: a shaded backing dot and the grain itself.</summary>
public const int DotsPerGrain = 2;
```

**Viết lại** `RoundSand.cs` › `struct WriteDotsJob`

```csharp
[BurstCompile]
private struct WriteDotsJob : IJob
{
    public int count;
    [ReadOnly] public NativeArray<RoundGrain> grains;
    [WriteOnly] public NativeSlice<ParticleRenderData> target;
    public float2 paneOffset;
    public float backingRadius;
    public float backingShade;
    public float grainScale;

    public void Execute()
    {
        // Dots are painted in order, so a grain drawn larger than itself gets cut into slivers by its neighbours.
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            float2 center = grain.position + paneOffset;
            target[i] = new ParticleRenderData
                { center = center, radius = backingRadius, packedColor = Shade(grain.color, backingShade) };
            target[count + i] = new ParticleRenderData
                { center = center, radius = grain.radius * grainScale, packedColor = grain.color };
        }
    }

    private static uint Shade(uint packedColor, float shade)
    {
        uint red = (uint)((packedColor & 0xFF) * shade);
        uint green = (uint)(((packedColor >> 8) & 0xFF) * shade);
        uint blue = (uint)(((packedColor >> 16) & 0xFF) * shade);
        return red | (green << 8) | (blue << 16) | (packedColor & 0xFF000000);
    }
}
```

**Sửa** `SandBoard.cs`

```diff
+        [Tooltip("Memory is reserved for this many grains. Sand from a block popped beyond it is dropped, with an error.")]
         [SerializeField] private int maxGrains = 12000;
+        [Tooltip("Size of the dot behind each grain over the grain spacing: above 1 the pile reads as one solid mass.")]
+        [SerializeField] private float backingScale = 1.5f;
+        [Tooltip("Brightness of the dot behind each grain, which fills the gaps between grains: 1 hides the gaps.")]
+        [Range(0f, 1f)] [SerializeField] private float gapShade = 0.8f;
+        [Tooltip("Drawn size of a grain over its real size: above about 1.1 neighbours cover each other into slivers.")]
+        [SerializeField] private float grainScale = 1.05f;
```

**Viết lại** `SandBoard.cs` › `hàm LateUpdate`

```csharp
private void LateUpdate()
{
    IInstanceWriter<ParticleRenderData> writer = ParticleProvider.Writer;
    if (writer == null) return;
    int dotCount = sand.Count * RoundSand.DotsPerGrain;
    NativeArray<ParticleRenderData> target = writer.BeginFrame(dotCount);
    if (!target.IsCreated) return;

    sand.WriteRenderData(target, ((float3)transform.position).xy, grainSpacing * 0.5f * backingScale, gapShade, grainScale);
    writer.EndFrame(dotCount);
}
```

Trong Inspector đặt `Grain Spacing` = **0.0225**: hạt nhỏ bằng nửa, mỗi khối 1.013 hạt thay vì 265.

### Chạy thử

![Khối vỡ ở 9.1, 9.2 và bàn sau khi vỡ hết](images/rebuild-9.png)

| Làm | Phải thấy |
|---|---|
| Chạm khối dưới cùng | khối phồng, trắng dần, rồi vỡ từ mũi dưới lên trong khoảng nửa giây; hạt bay ra hai bên |
| Chạm khối dưới khi khối trên còn nguyên | khối trên đứng yên: khối không rơi |
| **Vỡ hết** | 10.130 hạt lấp lòng phễu thành đụn, liền khối, không hở nền; yên sau vài giây và `SandTimes` về 0. Lúc rơi một bước tốn 20 ms nên hình giật: chặng 11 |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Khối vẽ nhỏ xíu hoặc không đổi cỡ | `Draw Mode` chưa phải `Sliced` |
| Bản sao phồng nhưng khối gốc đổi màu | ô `Sprite` của bản sao còn trỏ khối gốc |
| Cát kẹt bên trong khối vừa vỡ | quên `areSolidsStale = true` cuối `Crumble` |
| Mọi khối vỡ y hệt nhau | truyền `Random` không có `ref` |

## Chặng 10 — Phễu và đếm màu

**Xong chặng này:** cát ra khỏi phễu thì biến mất và được đếm theo màu; đây là chỗ gameplay cắm vào. Đọc trước: [HTML mục 12](RoundSand.html#s12).

| Vấn đề ở chặng 9 | Ý tưởng |
|---|---|
| Cát rơi khỏi bàn rơi mãi, vẫn tốn tính toán | Hạt xuống dưới một độ cao thì xoá |
| Gameplay cần biết bao nhiêu hạt mỗi màu đã ra | Job xoá ghi lại màu; bàn gom theo màu rồi báo **một lần mỗi khung** qua sự kiện của `SandSpout` |

```
SandBoard.Step   ──► RoundSand.Step ──► + RemoveBelow(độ cao phễu) ──► drainedColors
SandBoard.Update ──► + ReportDrainedSand ──► SandSpout.Report ──► sự kiện SandLeft(màu, số hạt) ──► RoundSandDemo
```

### 10.1 Xoá và ghi màu

**Thêm** `RoundSand.cs` › sau `hàm Spawn`

```csharp
/// <summary>Removes the grains below a height and adds the colour of each one to the list.</summary>
public void RemoveBelow(float height, NativeList<uint> removedColors)
{
    // Resting sand crosses no line; the walk over every grain is most of a still board's cost.
    if (isAllAsleep) return;
    jobResult.Value = Count;
    new RemoveBelowJob { height = height, grains = grains, removedColors = removedColors, count = jobResult }.Run();
    Count = jobResult.Value;
}
```

**Thêm** `RoundSand.cs` › trước `struct WakeAtJob`

```csharp
[BurstCompile]
private struct RemoveBelowJob : IJob
{
    public float height;
    public NativeArray<RoundGrain> grains;
    public NativeList<uint> removedColors;
    public NativeReference<int> count;

    public void Execute()
    {
        int left = count.Value;
        for (int i = left - 1; i >= 0; i--)
        {
            if (grains[i].position.y >= height) continue;
            removedColors.Add(grains[i].color);
            grains[i] = grains[--left];
        }

        count.Value = left;
    }
}
```

Xoá bằng cách chép hạt cuối vào chỗ trống: không phải dồn cả mảng. Đi **từ cuối về đầu** nên hạt cuối được chép vào chắc chắn đã xét rồi. Thứ tự hạt xáo đi cũng không sao, bước con sau sắp xếp lại.

### 10.2 Phễu báo ra ngoài

**Tạo** `SandSpout.cs`

```csharp
using System;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandStudy
{
    /// <summary>
    /// The way out of the board: sand that falls below this object's height is removed and reported here.
    /// Place it a little under the funnel's mouth so the falling stream stays visible.
    /// </summary>
    public sealed class SandSpout : MonoBehaviour
    {
        [SerializeField] private SandBoard board;

        /// <summary>
        /// Sand left the board: the colour's index on the board, then the number of grains.
        /// Raised at most once per frame for each colour.
        /// </summary>
        public event Action<int, int> SandLeft;

        /// <summary>Called by the board only.</summary>
        public void Report(int colorIndex, int grainCount) => SandLeft?.Invoke(colorIndex, grainCount);

        private void OnEnable() => board.Register(this);

        private void OnDisable() => board.Unregister(this);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Vector3 reach = Vector3.right * 3f;
            Gizmos.DrawLine(transform.position - reach, transform.position + reach);
        }
    }
}
```

**Sửa** `SandBoard.cs`

```diff
     /// <summary>
-    /// One board of round-grain sand: steps the simulation and draws the grains.
+    /// One board of round-grain sand: steps the simulation, draws the grains and turns popped blocks into sand.
+    /// Walls, blocks and the spout are separate components that point at this board.
     /// Keep the board unrotated and unscaled: the simulation runs in its local space.
@@
         private NativeList<WallSegment> previousSolids;
+        private NativeList<uint> drainedColors;
         private uint[] packedColors;
+        private int[] drainedCounts;
+        private SandSpout spout;
@@
-        // Walls announce themselves, so a level can hold any number without a list to keep in sync.
+        // Walls, blocks and the spout announce themselves, so a level can hold any number without a list to keep in sync.
@@
             blocks.Remove(block);
             areSolidsStale = true;
         }
+
+        public void Register(SandSpout newSpout) => spout = newSpout;
+
+        public void Unregister(SandSpout oldSpout)
+        {
+            if (spout == oldSpout) spout = null;
+        }

+        /// <summary>Removes all sand and makes every block whole again.</summary>
         public void Restart()
         {
             sand.Clear();
+            drainedColors.Clear();
@@
             previousSolids = new NativeList<WallSegment>(Allocator.Persistent);
+            drainedColors = new NativeList<uint>(Allocator.Persistent);
             packedColors = new uint[colors.Length];
+            drainedCounts = new int[colors.Length];
@@
             previousSolids.Dispose();
+            drainedColors.Dispose();
@@
                 pendingTime -= stepTime;
                 Step(stepTime);
             }
+
+            ReportDrainedSand();
         }
@@
             sand.Step(stepTime, solids.AsArray(), wallRadius, settings);
+            float drainHeight = spout != null ? LocalPoint(spout.transform.position).y : boundsMin.y;
+            sand.RemoveBelow(drainHeight, drainedColors);
```

**Thêm** `SandBoard.cs` › sau `hàm AppendDiamond`

```csharp
private void ReportDrainedSand()
{
    if (drainedColors.Length == 0) return;
    foreach (uint color in drainedColors) drainedCounts[System.Array.IndexOf(packedColors, color)]++;
    drainedColors.Clear();
    for (int i = 0; i < drainedCounts.Length; i++)
    {
        if (drainedCounts[i] == 0) continue;
        if (spout != null) spout.Report(i, drainedCounts[i]);
        drainedCounts[i] = 0;
    }
}
```

**Sửa** `Demo/RoundSandDemo.cs`

```diff
         [SerializeField] private SandBoard board;
+        [SerializeField] private SandSpout spout;
         [SerializeField] private SandBlock[] blocks;
@@
         [SerializeField] private Camera viewCamera;
+        [Tooltip("One name per colour of the board, in the same order.")]
+        [SerializeField] private string[] colorNames;
+
+        private int[] sandLeftCounts;
+        private float smoothedFrameTime;
+        private string report;
+        private int reportedGrainCount;
+        private int reportedFrameRate;
@@
         private void Awake() => Application.targetFrameRate = 60;
+
+        private void OnEnable()
+        {
+            sandLeftCounts = new int[colorNames.Length];
+            spout.SandLeft += CountSand;
+        }
+
+        private void OnDisable() => spout.SandLeft -= CountSand;
+
+        private void CountSand(int colorIndex, int grainCount)
+        {
+            sandLeftCounts[colorIndex] += grainCount;
+            report = null;
+        }
+
+        private void Update() => smoothedFrameTime = Mathf.Lerp(smoothedFrameTime, Time.unscaledDeltaTime, 0.05f);
@@
             gate.SetActive(true);
+            System.Array.Clear(sandLeftCounts, 0, sandLeftCounts.Length);
+            report = null;
         }
@@
-            GUILayout.Label($"Trên bàn: {board.GrainCount} hạt");
+            GUILayout.Label(Report());
```

**Thêm** `Demo/RoundSandDemo.cs` › trước `hàm OnGUI`

```csharp
// OnGUI runs several times a frame, so the text is only built when something in it changes.
private string Report()
{
    int frameRate = Mathf.RoundToInt(1f / Mathf.Max(smoothedFrameTime, 1e-4f));
    if (report != null && reportedGrainCount == board.GrainCount && reportedFrameRate == frameRate) return report;
    reportedGrainCount = board.GrainCount;
    reportedFrameRate = frameRate;
    report = $"Trên bàn: {reportedGrainCount} hạt\nFPS: {frameRate}\nĐã ra khỏi phễu:";
    for (int i = 0; i < colorNames.Length; i++) report += $"\n  {colorNames[i]}: {sandLeftCounts[i]}";
    return report;
}
```

### Editor setup

1. Dưới `SandBoard` tạo `Spout` ở (0, −4.15, 0), gắn `SandSpout`, kéo `SandBoard` vào `Board`. Vạch đỏ trong Scene view là đường xoá cát, phải nằm **trên** đáy khung vàng (−4.2).
2. `Demo`: kéo `Spout`; `Color Names` thêm đúng 5 tên, cùng thứ tự với `Colors` của bàn.

### Chạy thử

![Bàn cát trước và sau khi mở cổ phễu](images/rebuild-10.png)

| Làm | Phải thấy |
|---|---|
| **Vỡ hết**, đợi, **Mở cổ phễu** | cát chảy hết sau khoảng 3 giây, `Trên bàn: 0`, mỗi màu đúng 2.026 hạt |
| Mở cổ phễu trước, rồi chạm từng khối | chỉ đúng màu của khối đó tăng, đủ 1.013 mỗi khối |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| `IndexOutOfRangeException` ở `CountSand` | `Color Names` ít hơn `Colors` |
| Số đếm thiếu vài hạt so với số hạt đã vỡ | còn hạt kẹt trên bàn (xem `Trên bàn`); nếu `Trên bàn: 0` mà vẫn thiếu thì vòng xoá đang đi từ đầu tới cuối |
| Hai màu đếm chung một ô | hai phần tử `Colors` trùng hệt nhau |

## Chặng 11 — Nhiều nhân

**Xong chặng này:** một khối cát lớn chia cho nhiều nhân cùng tính, kết quả không phụ thuộc máy có bao nhiêu nhân. Đọc trước: [HTML mục 15](RoundSand.html#s15).

| Vấn đề ở chặng 10 | Ý tưởng |
|---|---|
| Mười khối cùng rơi: một bước 18 ms, cát đang chảy qua phễu: 15 ms, tất cả trên một nhân | Cắt bàn thành 8 **dải dọc**, mỗi nhân giải một dải |
| Hai nhân cùng sửa một hạt nằm ở ranh giới thì kết quả tuỳ ai nhanh hơn | Dải i chỉ đụng tới hạt của dải i và i + 1. Chạy các dải **chẵn** cùng lúc, xong mới chạy các dải **lẻ** |
| Cát thường dồn về một phía | Cắt sao cho mỗi dải có số hạt **thức** bằng nhau, không phải bề rộng bằng nhau |

```
SortJob: + đếm hạt thức mỗi cột → + CutStrips → stripFirstGrain[0..8]
FindContactsJob  (mỗi dải ghi vào đoạn riêng của contacts)      ║ 0 1 2 3 4 5 6 7 cùng lúc
SolveJob × 8     lượt chẵn  ║ 0   2   4   6 ║  rồi lượt lẻ ║ 1   3   5   7 ║
SeparateJob × 5  như trên
```

Vì sao dải i không với tới dải i + 2: mỗi dải rộng ít nhất một cột ô, mà hạt chỉ chạm hạt ở cột liền kề. Vì sao không với sang trái: cặp hai hạt thức thuộc về hạt có chỉ số nhỏ hơn, tức hạt ở bên trái.

Số dải là hằng 8, không lấy theo số nhân của máy: số dải đổi thì thứ tự giải đổi, và máy 4 nhân ra đống cát khác máy 8 nhân.

### 11.1 Cắt dải, vẫn chạy một nhân

**Sửa** `RoundSand.cs`

```diff
+    /// <summary>
+    /// Sand as round grains with contact impulses. Velocity is stored explicitly and overlap is pushed apart
+    /// by moving positions only, so separating a compressed pile adds no speed.
+    /// The board is cut into vertical strips that are solved on separate cores.
+    /// </summary>
-    /// <summary>Sand as round grains. Knows nothing about Unity objects: the board feeds it and draws it.</summary>
     public sealed class RoundSand : IDisposable
     {
+        // Fixed, not taken from the device: the result must not depend on how many cores run it.
+        private const int StripCount = 8;
@@
         private NativeArray<int> cellStarts;
+        private NativeArray<int> columnAwake;
+        private NativeArray<int> stripFirstGrain;
@@
-        private NativeReference<int> contactCount;
+        private NativeArray<int> contactCounts;
@@
             cellStarts = new NativeArray<int>(size.x * size.y + 2, Allocator.Persistent);
+            columnAwake = new NativeArray<int>(size.x, Allocator.Persistent);
+            stripFirstGrain = new NativeArray<int>(StripCount + 1, Allocator.Persistent);
@@
-            contactCount = new NativeReference<int>(Allocator.Persistent);
+            contactCounts = new NativeArray<int>(StripCount, Allocator.Persistent);
@@
             cellStarts.Dispose();
+            columnAwake.Dispose();
+            stripFirstGrain.Dispose();
@@
-            contactCount.Dispose();
+            contactCounts.Dispose();
```

**Sửa** `RoundSand.cs` — `SortJob` đếm hạt thức rồi cắt dải

```diff
-        /// <summary>Applies gravity and sorts grains by cell, column after column.</summary>
+        /// <summary>
+        /// Applies gravity, sorts grains by cell, column after column, and cuts the board into strips.
+        /// </summary>
         [BurstCompile]
         private struct SortJob : IJob
@@
             public NativeArray<int> cellStarts;
+            public NativeArray<int> columnAwake;
+            public NativeArray<int> stripFirstGrain;
+            [WriteOnly] public NativeReference<int> awakeCount;
             public float fallSpeed;

             public void Execute()
             {
+                for (int x = 0; x < size.x; x++) columnAwake[x] = 0;
                 for (int i = 0; i < cellStarts.Length; i++) cellStarts[i] = 0;
+                int awake = 0;
@@
                     cellStarts[cells[i] + 2]++;
+                    if (IsFixed(grains[i])) continue;
+                    columnAwake[cell.x]++;
+                    awake++;
                 }
@@
                     spareGrains[cellStarts[cells[i] + 1]++] = grain;
                 }
+
+                CutStrips(awake);
+                awakeCount.Value = awake;
             }
+
+            // Strips hold equal numbers of moving grains, so each core gets the same share of work.
+            // Every strip but the trailing empty ones is at least one column wide.
+            private void CutStrips(int awake)
+            {
+                int strip = 1;
+                int passed = 0;
+                stripFirstGrain[0] = 0;
+                for (int x = 0; x < size.x && strip < StripCount && awake > 0; x++)
+                {
+                    passed += columnAwake[x];
+                    if (passed * StripCount >= strip * awake) stripFirstGrain[strip++] = cellStarts[(x + 1) * size.y];
+                }
+
+                while (strip <= StripCount) stripFirstGrain[strip++] = count;
+            }
```

| Thử tay `CutStrips` với 2 dải, hạt thức mỗi cột `[1, 5, 2, 0]`, tổng 8 | passed | passed · 2 ≥ 1 · 8? |
|---|---|---|
| cột 0 | 1 | không |
| cột 1 | 6 | có → dải 1 bắt đầu từ cột 2 |

Dải chỉ cắt giữa hai cột nên không chia đều tuyệt đối: ở đây là 6 và 2.

**Sửa** `RoundSand.cs` — `FindContactsJob` làm từng dải

```diff
-        /// <summary>Lists the contacts: walls first, so each solver sweep carries the pile's weight upward from its supports.</summary>
+        /// <summary>
+        /// Lists the contacts of the moving grains of one strip: walls first, so each solver sweep carries
+        /// the pile's weight upward from its supports.
+        /// </summary>
         [BurstCompile]
-        private struct FindContactsJob : IJob
+        private struct FindContactsJob : IJobParallelFor
@@
-            public int count;
             [ReadOnly] public NativeArray<RoundGrain> grains;
             [ReadOnly] public NativeArray<int> cellStarts;
-            [WriteOnly] public NativeArray<Contact> contacts;
-            [WriteOnly] public NativeReference<int> contactCount;
+            [ReadOnly] public NativeArray<int> stripFirstGrain;
+            [WriteOnly] [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
+            [WriteOnly] public NativeArray<int> contactCounts;
@@
-            public void Execute()
+            public void Execute(int strip)
             {
-                int write = 0;
-                int limit = contacts.Length;
-                for (int i = 0; i < count; i++)
+                int first = stripFirstGrain[strip];
+                int end = stripFirstGrain[strip + 1];
+                int write = first * ContactsPerGrain;
+                int limit = end * ContactsPerGrain;
+
+                for (int i = first; i < end; i++)
                     if (!IsFixed(grains[i])) AddWallContacts(i, ref write, limit);

                 // Only moving grains look for neighbours, so a resting pile costs almost nothing however large it is.
-                for (int i = 0; i < count; i++)
+                for (int i = first; i < end; i++)
@@
-                contactCount.Value = write;
+                contactCounts[strip] = write - first * ContactsPerGrain;
@@
-                    // Two moving grains meet twice in the scan; the pair belongs to the lower index.
+                    // Two moving grains meet twice in the scan; the pair belongs to the lower index,
+                    // which also keeps the other grain in this strip or the one to its right.
```

Dải bắt đầu ở hạt `first` ghi chỗ chạm từ ô `first × 12`: các dải ghi vào đoạn rời nhau, không cần khoá, không cần gộp. `[NativeDisableParallelForRestriction]` là lời cam kết đó với Unity; mặc định `IJobParallelFor` chỉ cho ghi đúng ô `index`.

**Sửa** `RoundSand.cs` — `SolveJob`, `SeparateJob` làm một dải cách một dải

```diff
+        /// <summary>One solver sweep over every second strip, starting at <see cref="firstStrip"/>.</summary>
         [BurstCompile]
-        private struct SolveJob : IJob
+        private struct SolveJob : IJobParallelFor
         {
-            public int contactCount;
-            public NativeArray<RoundGrain> grains;
-            public NativeArray<Contact> contacts;
+            public int firstStrip;
+            [NativeDisableParallelForRestriction] public NativeArray<RoundGrain> grains;
+            [ReadOnly] public NativeArray<int> stripFirstGrain;
+            [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
+            [ReadOnly] public NativeArray<int> contactCounts;

-            public void Execute()
+            public void Execute(int index)
             {
-                for (int k = 0; k < Iterations; k++)
-                    for (int c = 0; c < contactCount; c++) Solve(c);
+                int strip = firstStrip + index * 2;
+                int first = stripFirstGrain[strip] * ContactsPerGrain;
+                int end = first + contactCounts[strip];
+                for (int c = first; c < end; c++) Solve(c);
             }
@@
                     b.velocity += impulse * weights.y;
-                    grains[contact.b] = b;
+                    // A resting grain may touch two strips that run at the same time, so nobody writes it.
+                    if (weights.y > 0f) grains[contact.b] = b;
@@
-        /// <summary>Pushes overlapping grains apart by moving positions only, so a compressed pile gains no speed.</summary>
+        /// <summary>Pushes overlapping grains apart in every second strip, starting at <see cref="firstStrip"/>.</summary>
         [BurstCompile]
-        private struct SeparateJob : IJob
+        private struct SeparateJob : IJobParallelFor
         {
-            public int contactCount;
-            public NativeArray<RoundGrain> grains;
+            public int firstStrip;
+            [NativeDisableParallelForRestriction] public NativeArray<RoundGrain> grains;
+            [ReadOnly] public NativeArray<int> stripFirstGrain;
             [ReadOnly] public NativeArray<Contact> contacts;
+            [ReadOnly] public NativeArray<int> contactCounts;
             public float wallRadius;

-            public void Execute()
+            public void Execute(int index)
             {
-                for (int k = 0; k < SeparatePasses; k++)
-                    for (int c = 0; c < contactCount; c++)
-                    {
-                        Contact contact = contacts[c];
-                        if (contact.b == Contact.Wall) PushOffWall(contact);
-                        else PushApart(contact);
-                    }
+                int strip = firstStrip + index * 2;
+                int first = stripFirstGrain[strip] * ContactsPerGrain;
+                int end = first + contactCounts[strip];
+                for (int c = first; c < end; c++)
+                {
+                    Contact contact = contacts[c];
+                    if (contact.b == Contact.Wall) PushOffWall(contact);
+                    else PushApart(contact);
+                }
             }
```

**Thêm** `RoundSand.cs` › sau `struct SolveJob`

```csharp
/// <summary>Every sweep in one go: handing over few grains piecemeal costs more than solving them.</summary>
[BurstCompile]
private struct SolveAllJob : IJob
{
    public SolveJob solve;

    public void Execute()
    {
        for (int k = 0; k < Iterations; k++)
            for (solve.firstStrip = 0; solve.firstStrip < 2; solve.firstStrip++)
                for (int i = 0; i < StripCount / 2; i++) solve.Execute(i);
    }
}
```

**Thêm** `RoundSand.cs` › sau `struct SeparateJob`

```csharp
[BurstCompile]
private struct SeparateAllJob : IJob
{
    public SeparateJob separate;

    public void Execute()
    {
        for (int k = 0; k < SeparatePasses; k++)
            for (separate.firstStrip = 0; separate.firstStrip < 2; separate.firstStrip++)
                for (int i = 0; i < StripCount / 2; i++) separate.Execute(i);
    }
}
```

**Sửa** `RoundSand.cs` — `MoveJob` đi qua mọi dải

```diff
             [ReadOnly] public NativeArray<Contact> contacts;
-            public int contactCount;
+            [ReadOnly] public NativeArray<int> stripFirstGrain;
+            [ReadOnly] public NativeArray<int> contactCounts;
             public NativeArray<byte> wakeFlags;
@@
-                for (int c = 0; c < contactCount; c++)
+                for (int strip = 0; strip < StripCount; strip++)
+                {
+                    int first = stripFirstGrain[strip] * ContactsPerGrain;
+                    int end = first + contactCounts[strip];
+                    for (int c = first; c < end; c++) WakeNeighbour(contacts[c]);
+                }
-                {
-                    Contact contact = contacts[c];
-                    if (contact.b == Contact.Wall || !IsFixed(grains[contact.b])) continue;
-                    if (grains[contact.b].hold > 0)
-                    {
-                        // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
-                        wakeFlags[contact.a] = (byte)math.max(wakeFlags[contact.a], 1);
-                        continue;
-                    }
-
-                    bool isMoving = math.lengthsq(grains[contact.a].velocity) > SleepSpeed * SleepSpeed;
-                    int reach = math.min(isMoving ? WakeLayers : grains[contact.a].wakeReach - 1, byte.MaxValue);
-                    if (reach > wakeFlags[contact.b]) wakeFlags[contact.b] = (byte)reach;
-                }
@@
                     grain.position += grain.velocity * h;
                     grains[i] = grain;
                 }
             }
+
+            private void WakeNeighbour(in Contact contact)
+            {
+                if (contact.b == Contact.Wall || !IsFixed(grains[contact.b])) return;
+                if (grains[contact.b].hold > 0)
+                {
+                    // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
+                    wakeFlags[contact.a] = (byte)math.max(wakeFlags[contact.a], 1);
+                    return;
+                }
+
+                bool isMoving = math.lengthsq(grains[contact.a].velocity) > SleepSpeed * SleepSpeed;
+                int reach = math.min(isMoving ? WakeLayers : grains[contact.a].wakeReach - 1, byte.MaxValue);
+                if (reach > wakeFlags[contact.b]) wakeFlags[contact.b] = (byte)reach;
+            }
```

**Viết lại** `RoundSand.cs` › `hàm Step`

```csharp
public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
{
    if (Count == 0 || isAllAsleep) return;
    float h = deltaTime / Substeps;
    for (int s = 0; s < Substeps; s++)
    {
        SortMarker.Begin();
        new SortJob
        {
            origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, spareGrains = spareGrains,
            cells = cells, cellStarts = cellStarts, columnAwake = columnAwake, stripFirstGrain = stripFirstGrain,
            awakeCount = awakeCount, fallSpeed = settings.gravity * h
        }.Run();
        (grains, spareGrains) = (spareGrains, grains);
        SortMarker.End();
        if (awakeCount.Value == 0) continue;

        FindMarker.Begin();
        var find = new FindContactsJob
        {
            origin = origin, cellSize = cellSize, size = size, grains = grains, cellStarts = cellStarts,
            stripFirstGrain = stripFirstGrain, contacts = contacts, contactCounts = contactCounts,
            walls = walls, wallRadius = wallRadius, settings = settings, h = h
        };
        find.Run(StripCount);
        FindMarker.End();

        SolveMarker.Begin();
        var solve = new SolveJob
        {
            grains = grains, stripFirstGrain = stripFirstGrain, contacts = contacts, contactCounts = contactCounts
        };
        new SolveAllJob { solve = solve }.Run();
        SolveMarker.End();

        MoveMarker.Begin();
        new MoveJob
        {
            count = Count, grains = grains, contacts = contacts, stripFirstGrain = stripFirstGrain,
            contactCounts = contactCounts, wakeFlags = wakeFlags, h = h
        }.Run();
        var separate = new SeparateJob
        {
            grains = grains, stripFirstGrain = stripFirstGrain, contacts = contacts, contactCounts = contactCounts,
            wallRadius = wallRadius
        };
        new SeparateAllJob { separate = separate }.Run();
        MoveMarker.End();
    }

    new SleepJob { count = Count, grains = grains, awakeCount = awakeCount }.Run();
    isAllAsleep = awakeCount.Value == 0;
}
```

**Chạy thử 11.1:** hành vi và tốc độ như chặng 10. Chỗ này chỉ đổi **thứ tự** giải các chỗ chạm, nên từng hạt nằm lệch chút so với trước.

### 11.2 Giao cho nhiều nhân

**Sửa** `RoundSand.cs`

```diff
         private const int ContactsPerGrain = 12;
+        // Below this many moving grains, handing work to other cores costs more than it saves.
+        private const int ParallelGrainCount = 2000;
@@
                 if (awakeCount.Value == 0) continue;
+                bool isParallel = awakeCount.Value >= ParallelGrainCount;
@@
-                find.Run(StripCount);
+                if (isParallel) find.Schedule(StripCount, 1).Complete();
+                else find.Run(StripCount);
@@
-                new SolveAllJob { solve = solve }.Run();
+                if (isParallel) ScheduleSweeps(solve, Iterations).Complete();
+                else new SolveAllJob { solve = solve }.Run();
@@
-                new SeparateAllJob { separate = separate }.Run();
+                if (isParallel) ScheduleSweeps(separate, SeparatePasses).Complete();
+                else new SeparateAllJob { separate = separate }.Run();
```

**Thêm** `RoundSand.cs` › sau `hàm Step`

```csharp
// A strip also moves grains of the strip to its right, so neighbouring strips never run together.
private static JobHandle ScheduleSweeps(SolveJob job, int sweeps)
{
    JobHandle handle = default;
    for (int k = 0; k < sweeps; k++)
        for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
            handle = job.Schedule(StripCount / 2, 1, handle);
    return handle;
}

private static JobHandle ScheduleSweeps(SeparateJob job, int sweeps)
{
    JobHandle handle = default;
    for (int k = 0; k < sweeps; k++)
        for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
            handle = job.Schedule(StripCount / 2, 1, handle);
    return handle;
}
```

Mỗi lượt nhận `handle` của lượt trước làm điều kiện: lượt lẻ chỉ bắt đầu khi cả bốn dải chẵn đã xong. Cả chuỗi 16 lượt lên lịch một lần rồi mới `Complete()`.

### Chạy thử

| Làm | Phải thấy |
|---|---|
| **Vỡ hết**, đọc `SandTimes` lúc cát đang rơi | lúc rơi 18 → 8 ms mỗi bước, lúc chảy 15 → 8 ms (máy đo 16 luồng); cát yên vẫn về 0 |
| Đặt `ParallelGrainCount` = 1, rồi = 1000000, so hai lần chạy | cát nằm **giống hệt** nhau: chạy một nhân hay nhiều nhân cùng một thứ tự giải. Mỗi lần sửa code phải chơi nháp một lượt trước khi so: vài giây đầu Burst chưa biên dịch xong, job chạy mã C# thường và làm tròn số khác đi. So lúc cát đã yên, trước khi mở cổ phễu |
| Profiler › Timeline lúc cát rơi | `SolveJob`, `SeparateJob` rải trên các hàng `Worker` |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Mỗi lần chạy ra một kết quả khác | hai dải liền nhau chạy cùng lúc: `strip = firstStrip + index * 2` và chuỗi `handle` |
| Vệt dọc cát đứng yên hoặc rối ở ranh giới dải | `stripFirstGrain` lấy từ `cellStarts` **trước** khi đặt xong hạt |
| Chậm hơn một nhân | chạy song song cả khi ít hạt; hoặc `Jobs › Use Job Threads` đang tắt |

## Chặng 12 — Bỏ việc thừa

**Xong chặng này:** ngang bản hiện tại, cả tốc độ lẫn từng hạt. Đọc trước: [HTML mục 16](RoundSand.html#s16), [mục 17](RoundSand.html#s17).

Năm bước, mỗi bước **không đổi một hạt nào** và có số trước–sau. Ba bước đầu gõ ít, lợi rõ. Hai bước cuối trên máy đo lợi vài phần trăm, 12.5 lại dài nhất chặng: làm khi muốn ngang từng dòng với bản đích, chưa đo trên điện thoại. Dừng ở bước nào cũng được.

| Bước | Việc thừa | Bỏ bằng cách | Trước → sau |
|---|---|---|---|
| 12.1 | cát nằm yên vẫn ghi và gửi lại mọi chấm lên GPU | chỉ vẽ lại khi có gì đổi | vẽ một khung khi cát yên: 0,10 → 0,02 ms |
| 12.2 | xếp lại hạt vốn đã đúng thứ tự; cộng dồn cả những cột không có cát | kiểm tra rồi bỏ qua | `Sort` lúc cát lắng: 0,8 → 0,55 ms |
| 12.3 | hạt nào cũng hỏi mọi đoạn tường | chia tường theo ô lớn | `GrainContacts` khi còn 9 khối nguyên: 0,59 → 0,33 ms |
| 12.4 | tính lực cho cặp chưa chạm nhau | thoát sớm | `Solve` với một khối cát: 0,54 → 0,50 ms |
| 12.5 | mỗi lần giải kéo cả hạt 44 byte vào bộ nhớ đệm để dùng 8 byte vận tốc | tách dữ liệu nóng ra mảng riêng | cả bước lúc cát chảy: 7,8 → 7,6 ms |

### 12.1 Chỉ vẽ lại khi có gì đổi

**Sửa** `RoundSand.cs`

```diff
         public int Count { get; private set; }
+        /// <summary>Changes whenever a grain may have moved, appeared or gone.</summary>
+        public int Revision { get; private set; }
@@
             isAllAsleep = false;
+            Revision++;
             grains[Count++] = new RoundGrain
@@
             Count = jobResult.Value;
+            Revision++;
@@
             Count = 0;
+            Revision++;
@@
             if (Count == 0 || isAllAsleep) return;
+            Revision++;
```

**Sửa** `SandBoard.cs`

```diff
     public sealed class SandBoard : MonoBehaviour
     {
+        private const int NotDrawn = -1;
+
@@
         private bool areSolidsStale = true;
+        // What is on screen now: resting sand is not written and uploaded again.
+        private IInstanceWriter<ParticleRenderData> drawnWriter;
+        private float2 drawnOffset;
+        private int drawnRevision = NotDrawn;
```

**Viết lại** `SandBoard.cs` › `hàm LateUpdate`

```csharp
private void LateUpdate()
{
    IInstanceWriter<ParticleRenderData> writer = ParticleProvider.Writer;
    if (writer == null) return;
    float2 offset = ((float3)transform.position).xy;
    if (writer == drawnWriter && sand.Revision == drawnRevision && math.all(offset == drawnOffset)) return;

    int dotCount = sand.Count * RoundSand.DotsPerGrain;
    // Room for a full board from the start: growing would make new GPU buffers at every pop.
    NativeArray<ParticleRenderData> target = writer.BeginFrame(dotCount > 0 ? sand.Capacity * RoundSand.DotsPerGrain : 0);
    if (!target.IsCreated) return;

    sand.WriteRenderData(new NativeSlice<ParticleRenderData>(target, 0, dotCount), offset,
        grainSpacing * 0.5f * backingScale, gapShade, grainScale);
    writer.EndFrame(dotCount);
    drawnWriter = writer;
    drawnOffset = offset;
    drawnRevision = sand.Revision;
}
```

**Thêm** `SandBoard.cs` › trước `hàm OnDestroy`

```csharp
private void OnValidate() => drawnRevision = NotDrawn;

// The graphics device may come back from a pause without its buffers.
private void OnApplicationPause(bool isPaused) => drawnRevision = NotDrawn;
```

Bộ nhớ đệm nào cũng cần trả lời "khi nào cũ". Ở đây có bốn lý do: cát đổi (`Revision`), nơi vẽ đổi (`drawnWriter`), bàn dời chỗ (`drawnOffset`), chỉnh Inspector hay app vừa quay lại (`NotDrawn`).

**Chạy thử 12.1:** Profiler, cát nằm yên: `SandBoard.LateUpdate` gần 0. Kéo `Gap Shade` khi đang Play: màu nền giữa các hạt phải đổi theo ngay.

### 12.2 Xếp hạt: bỏ lượt đã đúng

Cát nằm yên hay trôi chậm thì đa số bước con không hạt nào đổi ô: thứ tự cũ vẫn đúng, khỏi chép 44 byte × mỗi hạt.

**Viết lại** `RoundSand.cs` › `struct SortJob`

```csharp
/// <summary>
/// Applies gravity, sorts grains by cell, column after column, and cuts the board into strips.
/// </summary>
[BurstCompile]
private struct SortJob : IJob
{
    public float2 origin;
    public float cellSize;
    public int2 size;
    public int count;
    public NativeArray<RoundGrain> grains;
    public NativeArray<RoundGrain> spareGrains;
    public NativeArray<int> cells;
    public NativeArray<int> cellStarts;
    public NativeArray<int> columnAwake;
    public NativeArray<int> stripFirstGrain;
    public NativeReference<int> awakeCount;
    public NativeReference<int> isReordered; // 1: the sorted grains are in spareGrains
    public float fallSpeed;

    public void Execute()
    {
        for (int x = 0; x < size.x; x++) columnAwake[x] = 0;

        int awake = 0;
        int firstColumn = size.x;
        int lastColumn = 0;
        int lastCell = 0;
        bool isSorted = true;
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            int2 cell = CellAt(grain.position, origin, cellSize, size);
            int cellIndex = cell.x * size.y + cell.y;
            cells[i] = cellIndex;
            firstColumn = math.min(firstColumn, cell.x);
            lastColumn = math.max(lastColumn, cell.x);
            isSorted &= cellIndex >= lastCell;
            lastCell = cellIndex;
            if (!IsFixed(grain))
            {
                columnAwake[cell.x]++;
                awake++;
                grain.velocity.y -= fallSpeed;
                float speed = math.length(grain.velocity);
                if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
            }

            grains[i] = grain;
        }

        // Only the columns with sand and the one on either side, the furthest a grain looks, are kept up to date.
        int firstCell = math.max(firstColumn - 1, 0) * size.y;
        int endCell = math.min(lastColumn + 2, size.x) * size.y;
        for (int i = firstCell; i < endCell + 2; i++) cellStarts[i] = 0;
        for (int i = 0; i < count; i++) cellStarts[cells[i] + 2]++;
        int passed = 0;
        for (int i = firstCell + 2; i < endCell + 2; i++)
        {
            passed += cellStarts[i];
            cellStarts[i] = passed;
        }

        for (int i = 0; i < count; i++)
        {
            int target = cellStarts[cells[i] + 1]++;
            if (!isSorted) spareGrains[target] = grains[i];
        }

        CutStrips(awake, firstColumn, lastColumn);
        awakeCount.Value = awake;
        isReordered.Value = isSorted ? 0 : 1;
    }

    // Strips hold equal numbers of moving grains, so each core gets the same share of work.
    // Every strip but the trailing empty ones is at least one column wide.
    private void CutStrips(int awake, int firstColumn, int lastColumn)
    {
        int strip = 1;
        int passed = 0;
        stripFirstGrain[0] = 0;
        for (int x = firstColumn; x <= lastColumn && strip < StripCount && awake > 0; x++)
        {
            passed += columnAwake[x];
            if (passed * StripCount >= strip * awake) stripFirstGrain[strip++] = cellStarts[(x + 1) * size.y];
        }

        while (strip <= StripCount) stripFirstGrain[strip++] = count;
    }
}
```

**Sửa** `RoundSand.cs`

```diff
-                    awakeCount = awakeCount, fallSpeed = settings.gravity * h
+                    awakeCount = awakeCount, isReordered = jobResult, fallSpeed = settings.gravity * h
                 }.Run();
-                (grains, spareGrains) = (spareGrains, grains);
+                if (jobResult.Value != 0) (grains, spareGrains) = (spareGrains, grains);
```

Tổng cộng dồn giữ trong biến `passed` thay vì đọc lại `cellStarts[i - 1]`: cách sau bắt CPU chờ chính ô nhớ vừa ghi.

### 12.3 Tường: mỗi hạt chỉ hỏi tường gần

Màn có 10 khối nguyên là 40 đoạn tường, cộng thành phễu. Chia bàn thành ô lớn (8 × 8 ô nhỏ), mỗi ô ghi sẵn các đoạn tường mà hạt trong ô có thể chạm. Vẫn là counting sort của chặng 5, chỉ khác một đoạn tường nằm được ở nhiều ô.

**Thêm** `RoundSand.cs` › trước `struct SortJob`

```csharp
/// <summary>
/// Lists for every tile of the board the walls that a grain in it can touch, so that a grain looks at
/// one or two walls instead of all of them. Walls keep their order within a tile.
/// </summary>
[BurstCompile]
private struct SortWallsJob : IJob
{
    public float2 origin;
    public float tileSize;
    public int2 tiles;
    [ReadOnly] public NativeArray<WallSegment> walls;
    public float reach;
    public NativeArray<int> tileStarts;
    public NativeList<int> tileWalls;

    public void Execute()
    {
        for (int i = 0; i < tileStarts.Length; i++) tileStarts[i] = 0;
        for (int w = 0; w < walls.Length; w++)
        {
            GetTiles(walls[w], out int2 from, out int2 to);
            for (int x = from.x; x <= to.x; x++)
                for (int y = from.y; y <= to.y; y++) tileStarts[x * tiles.y + y + 2]++;
        }

        for (int i = 2; i < tileStarts.Length; i++) tileStarts[i] += tileStarts[i - 1];
        tileWalls.ResizeUninitialized(tileStarts[tileStarts.Length - 1]);
        for (int w = 0; w < walls.Length; w++)
        {
            GetTiles(walls[w], out int2 from, out int2 to);
            for (int x = from.x; x <= to.x; x++)
                for (int y = from.y; y <= to.y; y++) tileWalls[tileStarts[x * tiles.y + y + 1]++] = w;
        }
    }

    private void GetTiles(in WallSegment wall, out int2 from, out int2 to)
    {
        from = CellAt(math.min(wall.start, wall.end) - reach, origin, tileSize, tiles);
        to = CellAt(math.max(wall.start, wall.end) + reach, origin, tileSize, tiles);
    }
}
```

**Sửa** `RoundSand.cs`

```diff
         private const int ContactsPerGrain = 12;
+        // Side of a wall tile, in cells: smaller tiles hold fewer walls each but take longer to fill.
+        private const int CellsPerWallTile = 8;
@@
         private readonly int2 size;
+        private readonly int2 wallTiles;
+        private readonly float wallTileSize;
+        private readonly float maxRadius;
@@
         private NativeArray<int> stripFirstGrain;
+        private NativeArray<int> tileStarts;
+        private NativeList<int> tileWalls;
@@
             size = (int2)math.ceil((max - min) / cellSize);
+            wallTiles = (size + CellsPerWallTile - 1) / CellsPerWallTile;
+            wallTileSize = cellSize * CellsPerWallTile;
+            this.maxRadius = maxRadius;
@@
             stripFirstGrain = new NativeArray<int>(StripCount + 1, Allocator.Persistent);
+            tileStarts = new NativeArray<int>(wallTiles.x * wallTiles.y + 2, Allocator.Persistent);
+            tileWalls = new NativeList<int>(Allocator.Persistent);
@@
             stripFirstGrain.Dispose();
+            tileStarts.Dispose();
+            tileWalls.Dispose();
@@
             float h = deltaTime / Substeps;
+            new SortWallsJob
+            {
+                origin = origin, tileSize = wallTileSize, tiles = wallTiles, walls = walls,
+                // As far as a grain ever looks for a wall, and a little more to be safe from rounding.
+                reach = (maxRadius * 2f + wallRadius + MaxSpeed * h) * 1.01f, tileStarts = tileStarts, tileWalls = tileWalls
+            }.Run();
@@
-                    walls = walls, wallRadius = wallRadius, settings = settings, h = h
+                    walls = walls, tileSize = wallTileSize, tiles = wallTiles, tileStarts = tileStarts,
+                    tileWalls = tileWalls.AsArray(), wallRadius = wallRadius, settings = settings, h = h
@@
             [ReadOnly] public NativeArray<WallSegment> walls;
+            public float tileSize;
+            public int2 tiles;
+            [ReadOnly] public NativeArray<int> tileStarts;
+            [ReadOnly] public NativeArray<int> tileWalls;
             public float wallRadius;
             public RoundSandSettings settings;
@@
-                for (int i = 0; i < walls.Length && write < limit; i++)
+                int2 tile = CellAt(grain.position, origin, tileSize, tiles);
+                int tileIndex = tile.x * tiles.y + tile.y;
+                for (int i = tileStarts[tileIndex]; i < tileStarts[tileIndex + 1] && write < limit; i++)
                 {
-                    float2 point = walls[i].ClosestPoint(grain.position);
+                    WallSegment wall = walls[tileWalls[i]];
+                    float2 point = wall.ClosestPoint(grain.position);
@@
-                    bool isTip = math.distancesq(point, walls[i].start) < 1e-10f || math.distancesq(point, walls[i].end) < 1e-10f;
+                    bool isTip = math.distancesq(point, wall.start) < 1e-10f || math.distancesq(point, wall.end) < 1e-10f;
```

`reach` của ô phải lớn hơn hoặc bằng `reach` của mọi hạt trong `AddWallContacts` (`2r + wallRadius + |v|·h`, với `|v| ≤ MaxSpeed`); nhỏ hơn là có hạt không thấy tường và lọt qua.

### 12.4 Cặp chưa chạm thì thoát sớm

Danh sách chỗ chạm gồm cả cặp *sắp* chạm, và đa số không bao giờ chạm thật.

**Sửa** `RoundSand.cs`

```diff
-                // The total push never pulls, but one sweep may take back what an earlier one pushed too much.
+                // Most neighbours never touch: no push before, none now, and drag is never more than a share of push.
+                if (contact.push == 0f && approach >= 0f) return 0f;
```

Đúng tuyệt đối, không phải xấp xỉ: `push` cũ bằng 0 và `approach ≥ 0` thì `push` mới bằng 0; `drag` bị kẹp trong ±`friction · push` nên cũng bằng 0.

### 12.5 Tách dữ liệu nóng

Vòng giải đọc hai vận tốc và một chỗ chạm, lặp 8 lần. Để `velocity` nằm chung `struct` 44 byte thì mỗi lần đọc kéo theo màu, số bước ngủ, thời gian giữ… Tách ra:

| Mảng | Byte mỗi phần tử | Ai dùng |
|---|---|---|
| `velocities` | 8 | `SolveJob` |
| `discs` (vị trí, bán kính) | 12 | `FindContactsJob`, `SeparateJob` |
| `isFixed` | 1 | cả ba |
| `pairs` (a, b) | 8 | `SolveJob`, `SeparateJob` |
| `contacts` (phần còn lại) | 32 | `SolveJob` |
| `grains` | 44 | chỉ `SortJob`, `MoveJob`, `SleepJob` |

`SortJob` chép ra đầu mỗi bước con, `SleepJob` chép về cuối bước. Ở giữa, bản mới nhất nằm trong `discs` và `velocities`, nên `SortJob` của bước con thứ hai, thứ ba phải lấy lại từ đó (`areBodiesCurrent`).

Thêm một lợi nữa: mọi chỗ chạm của một hạt nằm liền nhau, nên giữ vận tốc hạt a trong biến cục bộ tới hết nhóm rồi mới ghi.

**Thêm** `RoundSand.cs` › trước `struct Contact`

```csharp
private struct Disc
{
    public float2 position;
    public float radius;
}

/// <summary>The two sides of a contact. Kept apart from the rest: pushing grains apart needs little else.</summary>
private struct Pair
{
    public const int Wall = -1;

    public int a;
    public int b;
}
```

**Viết lại** `RoundSand.cs` › `struct Contact`

```csharp
private struct Contact
{
    public float2 normal; // a → b
    public float closingSpeed; // speed at which the gap closes within this substep, 0 when touching
    public float push;
    public float drag;
    public float friction;
    // Between grains: how easily a and b give way to a push. Against a wall: the wall's closest point.
    public float2 weightsOrWallPoint;
}
```

`weightsOrWallPoint`: chạm tường thì không cần hệ số nhường, chạm hạt thì không cần điểm trên tường, nên hai thứ dùng chung một chỗ.

**Sửa** `RoundSand.cs`

```diff
         private NativeArray<RoundGrain> spareGrains;
+        // What the solver reads and writes of each grain, copied out so that a sweep touches little memory.
+        private NativeArray<Disc> discs;
+        private NativeArray<float2> velocities;
+        private NativeArray<bool> isFixed;
@@
+        private NativeArray<Pair> pairs;
         private NativeArray<Contact> contacts;
@@
             spareGrains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            discs = new NativeArray<Disc>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            velocities = new NativeArray<float2>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
+            isFixed = new NativeArray<bool>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
             // Left unwritten, the pages no contact ever reaches cost no memory.
+            pairs = new NativeArray<Pair>(capacity * ContactsPerGrain, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
@@
             spareGrains.Dispose();
+            discs.Dispose();
+            velocities.Dispose();
+            isFixed.Dispose();
@@
+            pairs.Dispose();
             contacts.Dispose();
```

**Sửa** `RoundSand.cs` — `SortJob` chép ra

```diff
             public NativeArray<RoundGrain> spareGrains;
+            public bool areBodiesCurrent; // discs and velocities hold the last substep's result, newer than the grains
+            public NativeArray<Disc> discs;
+            public NativeArray<float2> velocities;
+            [WriteOnly] public NativeArray<bool> isFixed;
             public NativeArray<int> cells;
@@
                     RoundGrain grain = grains[i];
+                    if (areBodiesCurrent)
+                    {
+                        grain.position = discs[i].position;
+                        grain.velocity = velocities[i];
+                    }
+
                     int2 cell = CellAt(grain.position, origin, cellSize, size);
@@
+                    RoundGrain grain = grains[i];
                     int target = cellStarts[cells[i] + 1]++;
-                    if (!isSorted) spareGrains[target] = grains[i];
+                    if (!isSorted) spareGrains[target] = grain;
+                    discs[target] = new Disc { position = grain.position, radius = grain.radius };
+                    velocities[target] = grain.velocity;
+                    isFixed[target] = IsFixed(grain);
```

**Viết lại** `RoundSand.cs` › `struct FindContactsJob`

```csharp
/// <summary>
/// Lists the contacts of the moving grains of one strip: walls first, so each solver sweep carries
/// the pile's weight upward from its supports.
/// </summary>
[BurstCompile]
private struct FindContactsJob : IJobParallelFor
{
    public float2 origin;
    public float cellSize;
    public int2 size;
    [ReadOnly] public NativeArray<Disc> discs;
    [ReadOnly] public NativeArray<float2> velocities;
    [ReadOnly] public NativeArray<bool> isFixed;
    [ReadOnly] public NativeArray<int> cellStarts;
    [ReadOnly] public NativeArray<int> stripFirstGrain;
    [WriteOnly] [NativeDisableParallelForRestriction] public NativeArray<Pair> pairs;
    [WriteOnly] [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
    [WriteOnly] public NativeArray<int> contactCounts;
    [ReadOnly] public NativeArray<WallSegment> walls;
    public float tileSize;
    public int2 tiles;
    [ReadOnly] public NativeArray<int> tileStarts;
    [ReadOnly] public NativeArray<int> tileWalls;
    public float wallRadius;
    public RoundSandSettings settings;
    public float h;

    public void Execute(int strip)
    {
        int first = stripFirstGrain[strip];
        int end = stripFirstGrain[strip + 1];
        int write = first * ContactsPerGrain;
        int limit = end * ContactsPerGrain;

        for (int i = first; i < end; i++)
            if (!isFixed[i]) AddWallContacts(i, ref write, limit);

        // Only moving grains look for neighbours, so a resting pile costs almost nothing however large it is.
        for (int i = first; i < end; i++)
        {
            if (isFixed[i]) continue;
            int2 cell = CellAt(discs[i].position, origin, cellSize, size);
            int firstRow = math.max(cell.y - 1, 0);
            int lastRow = math.min(cell.y + 1, size.y - 1);
            for (int x = math.max(cell.x - 1, 0); x <= math.min(cell.x + 1, size.x - 1); x++)
                AddGrainContacts(i, cellStarts[x * size.y + firstRow], cellStarts[x * size.y + lastRow + 1], ref write, limit);
        }

        contactCounts[strip] = write - first * ContactsPerGrain;
    }

    private void AddWallContacts(int a, ref int write, int limit)
    {
        Disc disc = discs[a];
        float touching = disc.radius + wallRadius;
        float reach = touching + math.length(velocities[a]) * h + disc.radius;
        int2 tile = CellAt(disc.position, origin, tileSize, tiles);
        int tileIndex = tile.x * tiles.y + tile.y;
        for (int i = tileStarts[tileIndex]; i < tileStarts[tileIndex + 1] && write < limit; i++)
        {
            WallSegment wall = walls[tileWalls[i]];
            float2 point = wall.ClosestPoint(disc.position);
            float2 offset = point - disc.position;
            float distanceSq = math.lengthsq(offset);
            if (distanceSq >= reach * reach) continue;
            float distance = math.sqrt(distanceSq);
            // Friction alone would hold a grain balanced on the tip of a wall, so a tip has none.
            bool isTip = math.distancesq(point, wall.start) < 1e-10f || math.distancesq(point, wall.end) < 1e-10f;
            pairs[write] = new Pair { a = a, b = Pair.Wall };
            contacts[write++] = new Contact
            {
                normal = distance > 1e-6f ? offset / distance : new float2(0f, -1f),
                closingSpeed = math.max(distance - touching, 0f) / h,
                friction = isTip ? 0f : settings.wallFriction,
                weightsOrWallPoint = point
            };
        }
    }

    private void AddGrainContacts(int a, int first, int end, ref int write, int limit)
    {
        Disc disc = discs[a];
        for (int b = first; b < end && write < limit; b++)
        {
            if (b == a) continue;
            bool otherFixed = isFixed[b];
            // Two moving grains meet twice in the scan; the pair belongs to the lower index,
            // which also keeps the other grain in this strip or the one to its right.
            if (!otherFixed && b < a) continue;

            Disc other = discs[b];
            float2 offset = other.position - disc.position;
            float touching = disc.radius + other.radius;
            float reach = touching + math.min(disc.radius, other.radius) * 0.5f;
            float distanceSq = math.lengthsq(offset);
            if (distanceSq >= reach * reach) continue;

            float distance = math.sqrt(distanceSq);
            float2 normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f);
            // The pile beneath holds the lower grain in place, so it barely gives way to the grain resting on it.
            float share = LowerGrainShare;
            if (!otherFixed)
            {
                float fall = -velocities[normal.y > 0f ? a : b].y;
                float impact = math.abs(math.dot(velocities[a] - velocities[b], normal));
                share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
            }

            float lowerShare = math.lerp(1f, share, math.saturate(math.abs(normal.y) * 2f));
            float weightA = normal.y > 0f ? lowerShare : 1f;
            float weightB = otherFixed ? 0f : normal.y > 0f ? 1f : lowerShare;
            pairs[write] = new Pair { a = a, b = b };
            contacts[write++] = new Contact
            {
                normal = normal, closingSpeed = math.max(distance - touching, 0f) / h, friction = settings.friction,
                weightsOrWallPoint = new float2(weightA, weightB)
            };
        }
    }
}
```

**Viết lại** `RoundSand.cs` › `struct SolveJob`

```csharp
/// <summary>One solver sweep over every second strip, starting at <see cref="firstStrip"/>.</summary>
[BurstCompile]
private struct SolveJob : IJobParallelFor
{
    public int firstStrip;
    [NativeDisableParallelForRestriction] public NativeArray<float2> velocities;
    [ReadOnly] public NativeArray<bool> isFixed;
    [ReadOnly] public NativeArray<int> stripFirstGrain;
    [ReadOnly] public NativeArray<Pair> pairs;
    [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
    [ReadOnly] public NativeArray<int> contactCounts;

    public void Execute(int index)
    {
        int strip = firstStrip + index * 2;
        int c = stripFirstGrain[strip] * ContactsPerGrain;
        int end = c + contactCounts[strip];
        for (; c < end && pairs[c].b == Pair.Wall; c++)
        {
            float2 velocity = velocities[pairs[c].a];
            velocities[pairs[c].a] = velocity - Impulse(c, 0f - velocity, 1f);
        }

        while (c < end)
        {
            // All contacts of one grain follow each other, so its velocity stays at hand until the last of them.
            int a = pairs[c].a;
            float2 velocity = velocities[a];
            for (; c < end && pairs[c].a == a; c++)
            {
                int b = pairs[c].b;
                float2 weights = contacts[c].weightsOrWallPoint;
                float2 impulse = Impulse(c, velocities[b] - velocity, weights.x + weights.y);
                velocity -= impulse * weights.x;
                if (!isFixed[b]) velocities[b] += impulse * weights.y;
            }

            velocities[a] = velocity;
        }
    }

    /// <summary>Updates the push and drag of a contact and returns what they changed by.</summary>
    private float2 Impulse(int c, float2 relative, float weights)
    {
        Contact contact = contacts[c];
        float approach = math.dot(relative, contact.normal) + contact.closingSpeed;
        // Most neighbours never touch: no push before, none now, and drag is never more than a share of push.
        if (contact.push == 0f && approach >= 0f) return 0f;
        float push = math.max(contact.push - approach / weights, 0f);
        float2 impulse = contact.normal * (push - contact.push);
        contact.push = push;

        float2 tangent = new float2(-contact.normal.y, contact.normal.x);
        float limit = contact.friction * push;
        float drag = math.clamp(contact.drag - math.dot(relative, tangent) / weights, -limit, limit);
        impulse += tangent * (drag - contact.drag);
        contact.drag = drag;
        contacts[c] = contact;
        return impulse;
    }
}
```

**Viết lại** `RoundSand.cs` › `struct MoveJob`

```csharp
[BurstCompile]
private struct MoveJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    public NativeArray<Disc> discs;
    [ReadOnly] public NativeArray<float2> velocities;
    [ReadOnly] public NativeArray<bool> isFixed;
    [ReadOnly] public NativeArray<int> stripFirstGrain;
    [ReadOnly] public NativeArray<Pair> pairs;
    [ReadOnly] public NativeArray<int> contactCounts;
    public NativeArray<byte> wakeFlags;
    public float h;

    public void Execute()
    {
        // A resting grain acts as a fixed wall, so moving sand wakes the layers around it;
        // otherwise a pile stands as a cliff once the sand beside or below it has flowed away.
        for (int strip = 0; strip < StripCount; strip++)
        {
            int first = stripFirstGrain[strip] * ContactsPerGrain;
            int end = first + contactCounts[strip];
            for (int c = first; c < end; c++)
            {
                Pair pair = pairs[c];
                if (pair.b == Pair.Wall || !isFixed[pair.b]) continue;
                if (grains[pair.b].hold > 0)
                {
                    // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
                    wakeFlags[pair.a] = (byte)math.max(wakeFlags[pair.a], 1);
                    continue;
                }

                bool isMoving = math.lengthsq(velocities[pair.a]) > SleepSpeed * SleepSpeed;
                int reach = math.min(isMoving ? WakeLayers : grains[pair.a].wakeReach - 1, byte.MaxValue);
                if (reach > wakeFlags[pair.b]) wakeFlags[pair.b] = (byte)reach;
            }
        }

        for (int i = 0; i < count; i++)
        {
            if (wakeFlags[i] != 0)
            {
                RoundGrain grain = grains[i];
                grain.stillSteps = 0;
                grain.wakeReach = wakeFlags[i];
                grains[i] = grain;
                wakeFlags[i] = 0;
            }

            Disc disc = discs[i];
            disc.position += velocities[i] * h;
            discs[i] = disc;
        }
    }
}
```

**Viết lại** `RoundSand.cs` › `struct SeparateJob`

```csharp
/// <summary>Pushes overlapping grains apart in every second strip, starting at <see cref="firstStrip"/>.</summary>
[BurstCompile]
private struct SeparateJob : IJobParallelFor
{
    public int firstStrip;
    [NativeDisableParallelForRestriction] public NativeArray<Disc> discs;
    // As it was when the contacts were found: a grain woken during this substep acts as fixed until the next.
    [ReadOnly] public NativeArray<bool> isFixed;
    [ReadOnly] public NativeArray<int> stripFirstGrain;
    [ReadOnly] public NativeArray<Pair> pairs;
    [ReadOnly] public NativeArray<Contact> contacts;
    [ReadOnly] public NativeArray<int> contactCounts;
    public float wallRadius;

    public void Execute(int index)
    {
        int strip = firstStrip + index * 2;
        int c = stripFirstGrain[strip] * ContactsPerGrain;
        int end = c + contactCounts[strip];
        for (; c < end && pairs[c].b == Pair.Wall; c++) PushOffWall(pairs[c].a, contacts[c]);

        while (c < end)
        {
            int pusher = pairs[c].a;
            Disc a = discs[pusher];
            float slop = a.radius * 0.02f;
            for (; c < end && pairs[c].a == pusher; c++)
            {
                Disc b = discs[pairs[c].b];
                float2 between = b.position - a.position;
                float distance = math.length(between);
                float overlap = a.radius + b.radius - slop - distance;
                if (overlap <= 0f || distance < 1e-6f) continue;

                // Both grains give way alike, unlike in the solver: favouring the upper one lifts it off the lower,
                // so the core of a draining pile stays put and sand from the top slides past it and leaves first.
                float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f);
                if (isFixed[pairs[c].b])
                {
                    a.position -= correction;
                    continue;
                }

                correction *= 0.5f;
                a.position -= correction;
                b.position += correction;
                discs[pairs[c].b] = b;
            }

            discs[pusher] = a;
        }
    }

    private void PushOffWall(int a, in Contact contact)
    {
        Disc disc = discs[a];
        float2 offset = contact.weightsOrWallPoint - disc.position;
        float depth = disc.radius + wallRadius - math.dot(offset, contact.normal);
        // Leaving the end of a wall also shortens the projection; only true overlap counts.
        if (depth <= 0f || math.length(offset) >= disc.radius + wallRadius) return;
        disc.position -= contact.normal * depth;
        discs[a] = disc;
    }
}
```

**Viết lại** `RoundSand.cs` › `struct SleepJob`

```csharp
/// <summary>Brings the solver's result back into the grains and puts those that stay still to sleep.</summary>
[BurstCompile]
private struct SleepJob : IJob
{
    public int count;
    public NativeArray<RoundGrain> grains;
    [ReadOnly] public NativeArray<Disc> discs;
    [ReadOnly] public NativeArray<float2> velocities;
    [WriteOnly] public NativeReference<int> awakeCount; // held grains count too: they are about to move

    public void Execute()
    {
        int awake = 0;
        for (int i = 0; i < count; i++)
        {
            RoundGrain grain = grains[i];
            grain.position = discs[i].position;
            grain.velocity = velocities[i];
            if (grain.hold > 0)
            {
                if (--grain.hold == 0) grain.velocity = grain.launch;
                grains[i] = grain;
                awake++;
                continue;
            }

            bool isStill = math.lengthsq(grain.velocity) < SleepSpeed * SleepSpeed;
            grain.stillSteps = isStill ? math.min(grain.stillSteps + 1, SleepSteps) : 0;
            // A woken grain that stays put stops waking others, or two neighbours would keep each other awake.
            if (isStill && grain.wakeReach > 0) grain.wakeReach--;
            // The long reach of sand that lost its support must not travel with it into another pile.
            if (!isStill) grain.wakeReach = math.min(grain.wakeReach, WakeLayers);
            if (grain.stillSteps >= SleepSteps) grain.velocity = 0f;
            else awake++;
            grains[i] = grain;
        }

        awakeCount.Value = awake;
    }
}
```

**Viết lại** `RoundSand.cs` › `hàm Step`

```csharp
public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
{
    if (Count == 0 || isAllAsleep) return;
    Revision++;
    float h = deltaTime / Substeps;
    new SortWallsJob
    {
        origin = origin, tileSize = wallTileSize, tiles = wallTiles, walls = walls,
        // As far as a grain ever looks for a wall, and a little more to be safe from rounding.
        reach = (maxRadius * 2f + wallRadius + MaxSpeed * h) * 1.01f, tileStarts = tileStarts, tileWalls = tileWalls
    }.Run();
    for (int s = 0; s < Substeps; s++)
    {
        SortMarker.Begin();
        new SortJob
        {
            origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, spareGrains = spareGrains,
            areBodiesCurrent = s > 0, discs = discs, velocities = velocities, isFixed = isFixed, cells = cells,
            cellStarts = cellStarts, columnAwake = columnAwake, stripFirstGrain = stripFirstGrain,
            awakeCount = awakeCount, isReordered = jobResult, fallSpeed = settings.gravity * h
        }.Run();
        if (jobResult.Value != 0) (grains, spareGrains) = (spareGrains, grains);
        SortMarker.End();
        if (awakeCount.Value == 0) continue;
        bool isParallel = awakeCount.Value >= ParallelGrainCount;

        FindMarker.Begin();
        var find = new FindContactsJob
        {
            origin = origin, cellSize = cellSize, size = size, discs = discs, velocities = velocities, isFixed = isFixed,
            cellStarts = cellStarts, stripFirstGrain = stripFirstGrain, pairs = pairs, contacts = contacts,
            contactCounts = contactCounts, walls = walls, tileSize = wallTileSize, tiles = wallTiles,
            tileStarts = tileStarts, tileWalls = tileWalls.AsArray(), wallRadius = wallRadius, settings = settings, h = h
        };
        if (isParallel) find.Schedule(StripCount, 1).Complete();
        else find.Run(StripCount);
        FindMarker.End();

        SolveMarker.Begin();
        var solve = new SolveJob
        {
            velocities = velocities, isFixed = isFixed, stripFirstGrain = stripFirstGrain, pairs = pairs,
            contacts = contacts, contactCounts = contactCounts
        };
        if (isParallel) ScheduleSweeps(solve, Iterations).Complete();
        else new SolveAllJob { solve = solve }.Run();
        SolveMarker.End();

        MoveMarker.Begin();
        new MoveJob
        {
            count = Count, grains = grains, discs = discs, velocities = velocities, isFixed = isFixed,
            stripFirstGrain = stripFirstGrain, pairs = pairs, contactCounts = contactCounts, wakeFlags = wakeFlags, h = h
        }.Run();
        var separate = new SeparateJob
        {
            discs = discs, isFixed = isFixed, stripFirstGrain = stripFirstGrain, pairs = pairs, contacts = contacts,
            contactCounts = contactCounts, wallRadius = wallRadius
        };
        if (isParallel) ScheduleSweeps(separate, SeparatePasses).Complete();
        else new SeparateAllJob { separate = separate }.Run();
        MoveMarker.End();
    }

    new SleepJob { count = Count, grains = grains, discs = discs, velocities = velocities, awakeCount = awakeCount }.Run();
    isAllAsleep = awakeCount.Value == 0;
}
```

### Chạy thử

| Làm | Phải thấy |
|---|---|
| **Vỡ hết**, `SandTimes` lúc rơi và lúc yên | lúc rơi khoảng 7 ms mỗi bước (chặng 10: 18 ms), lúc yên 0 |
| Vỡ hết, đợi lắng, **Mở cổ phễu** | khoảng 6 ms mỗi bước lúc cát chảy (chặng 10: 15 ms); hết sạch sau 2,9 giây, mỗi màu 2.026 hạt |

| Dấu hiệu sai | Nguyên nhân thường gặp |
|---|---|
| Cát giật ngược về chỗ cũ mỗi bước | `SortJob` không lấy lại từ `discs`, `velocities`: `areBodiesCurrent = s > 0` |
| Hạt đổi màu, đổi cỡ khi chạy | mảng tách ra xếp theo chỉ số cũ: phải ghi vào `target`, không phải `i` |
| Vẽ đứng hình một lúc sau khi cát đã đổi | thiếu một `Revision++` |

## So với bản đích

Gõ đúng 12 chặng thì từng hàm, từng struct giống `RoundSand/`. Còn khác ở thứ tự của chúng trong `RoundSand.cs`, ở namespace, ở một dòng `Grains` bản đích phơi ra cho công cụ đo, ở `[Serializable]` thừa trên `WallSegment`, và ở vài chú thích. Bản đích còn `RemoveBelow(float)` không ai gọi nên không gõ.

| Cách so | Phải ra |
|---|---|
| Mở hai scene `RoundSand` và `RoundSandStudy`, cùng bấm **Vỡ hết**, đợi, **Mở cổ phễu** | hai bàn cát giống nhau; cùng 2.026 hạt mỗi màu |
| Công cụ so tệp (`git diff --no-index`, hoặc so hai thư mục trong IDE) | tệp ngoài `RoundSand.cs` chỉ khác namespace và chú thích. `RoundSand.cs` hiện nhiều khối lệch vì thứ tự: so từng hàm, từng struct cùng tên |

## Không làm · Mở rộng sau

| Phương án | Vì sao |
|---|---|
| Hạt là `GameObject` + `Rigidbody2D` | mỗi hạt kéo theo một `Transform`, một `Rigidbody2D`, một `Collider2D`; ở đây một hạt chỉ 44 byte trong mảng |
| Position-Based Dynamics (vận tốc suy từ vị trí) | tách hạt lún làm sinh vận tốc, đống bị nén bung ra như lò xo |
| Cho hạt xoay | cát nhỏ, không ai thấy; thêm một biến vào mọi phép giải |
| Tăng `Iterations` thay cho `LowerGrainShare` | đống càng cao càng cần nhiều lần quét, chi phí tăng theo từng lần |
| Số dải lấy theo số nhân của máy | thứ tự giải đổi theo máy, cùng thao tác ra hai kết quả |
| Để người chơi thấy khối rơi | màn hiện tại khối đứng yên; muốn rơi thì khối phải thành một vật thể trong bộ giải |
| Chạy mô phỏng trên GPU | phải đọc ngược số hạt về CPU để đếm màu, trễ vài khung |
| Nhiều bàn cát cùng lúc | `ParticleProvider.Writer` chỉ nhận một lượt ghi mỗi khung; cần thì gom hạt các bàn rồi ghi một lần |
