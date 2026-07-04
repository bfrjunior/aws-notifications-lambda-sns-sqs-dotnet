namespace Notifications.Core;

public sealed record NotificationRequest(
    string UserId,
    string Channel,
    string Message);

public sealed record Notification(
    string NotificationId,
    string UserId,
    string Channel,
    string Message,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt = null);