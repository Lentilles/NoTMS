using NoTMS.Auth.Contracts.Events;
using NoTMS.Messaging.Kafka.Topics;

namespace NoTMS.Auth.Contracts.Topics;

public class UserRegisteredTopic : IKafkaTopic<UserRegisteredEvent>
{
    public static string Name => "auth.user-registered.v1";
}
