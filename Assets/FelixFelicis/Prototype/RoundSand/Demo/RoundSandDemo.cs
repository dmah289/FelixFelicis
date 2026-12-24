using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandSim.Demo
{
    /// <summary>
    /// Stand-in for gameplay on the sample scene: tap a block to pop it, open the gate, and watch the spout's counts.
    /// </summary>
    public sealed class RoundSandDemo : MonoBehaviour
    {
        [SerializeField] private SandBoard board;
        [SerializeField] private SandSpout spout;
        [SerializeField] private SandBlock[] blocks;
        [Tooltip("The wall that closes the funnel's mouth.")]
        [SerializeField] private GameObject gate;
        [SerializeField] private Camera viewCamera;
        [Tooltip("One name per colour of the board, in the same order.")]
        [SerializeField] private string[] colorNames;

        private int[] sandLeftCounts;
        private float smoothedFrameTime;
        private string report;
        private int reportedGrainCount;
        private int reportedFrameRate;

        // Phones run at 30 unless asked for more, which would hide the sand's real cost.
        private void Awake() => Application.targetFrameRate = 60;

        private void OnEnable()
        {
            sandLeftCounts = new int[colorNames.Length];
            spout.SandLeft += CountSand;
        }

        private void OnDisable() => spout.SandLeft -= CountSand;

        private void CountSand(int colorIndex, int grainCount)
        {
            sandLeftCounts[colorIndex] += grainCount;
            report = null;
        }

        private void Update() => smoothedFrameTime = Mathf.Lerp(smoothedFrameTime, Time.unscaledDeltaTime, 0.05f);

        private void Restart()
        {
            board.Restart();
            gate.SetActive(true);
            System.Array.Clear(sandLeftCounts, 0, sandLeftCounts.Length);
            report = null;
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

            GUILayout.Label(Report());
            GUILayout.EndArea();
            if (Event.current.type == EventType.MouseDown) PopAt(Event.current.mousePosition * scale);
        }
    }
}
