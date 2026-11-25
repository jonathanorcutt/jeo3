namespace JEO3.Site.Components
{
    // Register scoped (one per circuit on Blazor Server): builder.Services.AddScoped<LoadProgress>();
    public sealed class LoadProgress
    {
        private readonly List<(string Name, double Weight)> _stages = new();
        public bool IsActive { get; private set; }
        public double Percent { get; private set; }
        public string Stage { get; private set; } = "";
        public string Message { get; private set; } = "";
        public event Action? Changed;

        // Weights are relative. Run once, read the "[load]" lines in the Output window, and use those milliseconds as the weights.
        public void Begin(params (string Name, double Weight)[] stages) { _stages.Clear(); _stages.AddRange(stages); Percent = 0; Stage = stages.Length > 0 ? stages[0].Name : ""; Message = ""; IsActive = true; Changed?.Invoke(); }

        // fraction is 0..1 progress within the stage. Unknown stage names are ignored. Overall percent never moves backwards.
        public void Report(string stage, double fraction, string? message = null)
        {
            var index = _stages.FindIndex(s => s.Name == stage);
            var total = _stages.Sum(s => s.Weight);
            if (index < 0 || total <= 0) return;
            var before = _stages.Take(index).Sum(s => s.Weight);
            Stage = stage;
            if (message != null) Message = message;
            Percent = Math.Max(Percent, Math.Clamp((before + _stages[index].Weight * Math.Clamp(fraction, 0, 1)) / total * 100, 0, 100));
            Changed?.Invoke();
        }

        // Announces the stage, yields so the UI can paint it, runs the work, marks the stage done, and traces how long it took.
        public async Task StageAsync(string stage, Func<Task> work, string? message = null)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Report(stage, 0, message ?? "");
            await Task.Yield();
            await work();
            Report(stage, 1);
            System.Diagnostics.Trace.WriteLine($"[load] {stage}: {sw.ElapsedMilliseconds} ms");
        }

        public void Complete() { Percent = 100; Changed?.Invoke(); IsActive = false; Changed?.Invoke(); }
    }
}