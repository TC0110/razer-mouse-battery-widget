namespace RazerWidget;

internal sealed class WidgetContext : ApplicationContext
{
    internal const int PollInterval = 180_000;
    internal const int SettleInterval = 950;
    private readonly Func<bool> onAc;
    private readonly Func<CancellationToken, int?> read;
    private readonly Action<bool, int?> show;
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly WindowsEvents? events;
    private CancellationTokenSource? activeRead;
    private bool enabled;
    private bool suspended;
    private bool due;
    private bool stopping;
    private int? percent;

    internal WidgetContext(Func<bool> onAc, Func<CancellationToken, int?> read,
        Action<bool, int?> show, bool subscribe = true)
    {
        this.onAc = onAc;
        this.read = read;
        this.show = show;
        timer.Tick += (_, _) => OnTimer();
        if (subscribe)
            events = new WindowsEvents(this);
        PowerChanged();
    }

    internal bool TimerRunning => timer.Enabled;
    internal int TimerInterval => timer.Interval;

    internal void PowerChanged()
    {
        bool next = !suspended && onAc();
        if (next == enabled)
            return;

        enabled = next;
        ResetReading();
        if (enabled)
            Schedule(SettleInterval);
    }

    internal void Suspend()
    {
        suspended = true;
        PowerChanged();
    }

    internal void Resume()
    {
        if (!suspended)
            return;
        suspended = false;
        PowerChanged();
    }

    internal void ReceiverChanged(bool arrived)
    {
        if (!enabled)
            return;

        ResetReading();
        Schedule(arrived ? SettleInterval : PollInterval);
    }

    internal void AppearanceChanged()
    {
        if (enabled)
            show(true, percent);
    }

    private void ResetReading()
    {
        timer.Stop();
        due = false;
        activeRead?.Cancel();
        percent = null;
        show(enabled, null);
    }

    private void Schedule(int milliseconds)
    {
        timer.Stop();
        timer.Interval = milliseconds;
        timer.Start();
    }

    private void OnTimer()
    {
        timer.Stop();
        PowerChanged();
        if (!enabled)
            return;

        due = true;
        StartRead();
    }

    private async void StartRead()
    {
        if (stopping || !enabled || !due || activeRead is not null)
            return;

        due = false;
        using var attempt = new CancellationTokenSource();
        activeRead = attempt;
        int? value = null;
        try
        {
            value = await Task.Run(() =>
            {
                if (!attempt.IsCancellationRequested && onAc())
                    return read(attempt.Token);
                return null;
            }, attempt.Token);
        }
        catch (OperationCanceledException) when (attempt.IsCancellationRequested) { }
        finally
        {
            activeRead = null;
        }

        if (stopping)
            return;

        PowerChanged();
        if (enabled && !attempt.IsCancellationRequested)
        {
            percent = value;
            show(true, percent);
            Schedule(PollInterval);
        }
        StartRead();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            stopping = true;
            events?.Dispose();
            timer.Dispose();
            activeRead?.Cancel();
        }
        base.Dispose(disposing);
    }
}
