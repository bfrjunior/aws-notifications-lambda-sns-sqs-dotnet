using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace Notifications.Dispatcher;

public sealed class Function
{
    private static readonly IAmazonDynamoDB DynamoDb = new AmazonDynamoDBClient();

    private static readonly string TableName =
        Environment.GetEnvironmentVariable("TABLE_NAME") ?? "Notifications_dev";

    public async Task FunctionHandler(SQSEvent sqsEvent, ILambdaContext context)
    {
        foreach (var record in sqsEvent.Records)
        {
            try
            {
                using var document = JsonDocument.Parse(record.Body);
                var root = document.RootElement;

                var message = root.GetProperty("Message").GetString();
                if (message == null) continue;

                var notification = JsonDocument.Parse(message);
                var notificationId = notification.RootElement.GetProperty("NotificationId").GetString();

                if (!string.IsNullOrWhiteSpace(notificationId))
                {
                    await MarkAsSentAsync(notificationId);
                    context.Logger.LogInformation($"Notification {notificationId} marked as Sent");
                }
            }
            catch (Exception ex)
            {
                context.Logger.LogError(ex, $"Failed to process message {record.MessageId}");
            }
        }
    }

    private static async Task MarkAsSentAsync(string notificationId)
    {
        await DynamoDb.UpdateItemAsync(new UpdateItemRequest
        {
            TableName = TableName,
            Key = new Dictionary<string, AttributeValue>
            {
                ["NotificationId"] = new AttributeValue(notificationId)
            },
            UpdateExpression = "SET #s = :sent, #u = :updatedAt",
            ExpressionAttributeNames = new Dictionary<string, string>
            {
                ["#s"] = "Status",
                ["#u"] = "UpdatedAt"
            },
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":sent"] = new AttributeValue("Sent"),
                [":updatedAt"] = new AttributeValue(DateTimeOffset.UtcNow.ToString("O"))
            }
        });
    }
}
