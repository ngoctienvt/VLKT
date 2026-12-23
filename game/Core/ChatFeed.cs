namespace VLKT.Core;

/// <summary>Kênh của một dòng trong khung chat; mỗi kênh có một tab riêng ngoài tab "Tất cả".</summary>
public enum ChatChannel { Player, Event, Reward, System }

/// <summary>
/// Máy chủ gửi dòng chat kèm tên người gửi. Tên trong ngoặc vuông là nguồn của trò chơi (phụ bản, sự kiện, phần thưởng...),
/// tên trần là người chơi.
/// </summary>
public static class ChatFeed
{
    public const string SystemSender = "[Hệ thống]", EventSender = "[Sự kiện]", RewardSender = "[Thưởng]";

    public static ChatChannel ChannelOf(string sender) => sender switch
    {
        SystemSender => ChatChannel.System,
        RewardSender => ChatChannel.Reward,
        _ when sender.StartsWith('[') && sender.EndsWith(']') => ChatChannel.Event,
        _ => ChatChannel.Player,
    };

    /// <summary>Chữ người chơi gõ có thể chứa thẻ BBCode: đổi ngoặc mở để khung chat in nguyên văn.</summary>
    public static string EscapeBbcode(string text) => text.Replace("[", "[lb]");
}
