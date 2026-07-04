using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Lambda.Core;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Notifications.Core;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace Notifications.Producer;

public sealed class Function
{
    private static readonly IAmazonDynamoDB DynamoDb = new AmazonDynamoDBClient();
    private static readonly IAmazonSimpleNotificationService Sns = new AmazonSimpleNotificationServiceClient();

    private static readonly string TableName =
        Environment.GetEnvironmentVariable("TABLE_NAME") ?? "Notifications_dev";

    private static readonly string TopicArn =
        Environment.GetEnvironmentVariable("TOPIC_ARN") ?? string.Empty;

    public async Task<string> FunctionHandler(NotificationRequest request, ILambdaContext context)
    {
        var notificationId = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;

        context.Logger.LogInformation($"Creating notification {notificationId} for user {request.UserId}");

        var item = new Dictionary<string, AttributeValue>
        {
            ["NotificationId"] = new AttributeValue(notificationId),
            ["UserId"] = new AttributeValue(request.UserId),
            ["Channel"] = new AttributeValue(request.Channel),
            ["Message"] = new AttributeValue(request.Message),
            ["Status"] = new AttributeValue("Pending"),
            ["CreatedAt"] = new AttributeValue(now.ToString("O"))
        };

        await DynamoDb.PutItemAsync(new PutItemRequest
        {
            TableName = TableName,
            Item = item
        });

        var payload = JsonSerializer.Serialize(new { NotificationId = notificationId, request.UserId, request.Channel, request.Message });

        await Sns.PublishAsync(new PublishRequest
        {
            TopicArn = TopicArn,
            Message = payload
        });

        context.Logger.LogInformation($"Notification {notificationId} created and published to SNS");
        return notificationId;
    }
}
