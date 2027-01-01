namespace Notification.Worker;

public class WorkerOptions
{
    // Xác suất gửi thất bại (0.3 = 30%) để thử trạng thái Failed
    public double FailureRate { get; set; } = 0.3;

    // Thời gian giả lập gửi một thông báo
    public int MinDelayMs { get; set; } = 300;
    public int MaxDelayMs { get; set; } = 1200;
}
