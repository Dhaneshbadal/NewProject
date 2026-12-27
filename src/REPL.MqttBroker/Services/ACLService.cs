using MQTTnet.Protocol;
using MQTTnet.Server;
using REPL.Application.RoleAcls;
using REPL.Domain.Entities;
using REPL.Domain.Enums;

namespace MqttBroker.Services;

public sealed class ACLService : IACLService
{
    private readonly MqttServer _server;
    private readonly IAuthenticationService _authenticationService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ACLService> _logger;

    private readonly ITopicTemplateResolver _topicTemplateResolver;

    public ACLService(
        MqttServer server,
        IAuthenticationService authenticationService,
        IServiceScopeFactory scopeFactory,
        ITopicTemplateResolver topicTemplateResolver,
        ILogger<ACLService> logger)
    {
        _server = server;
        _authenticationService = authenticationService;
        _scopeFactory = scopeFactory;
        _topicTemplateResolver = topicTemplateResolver;
        _logger = logger;

        _server.InterceptingPublishAsync += OnPublishAsync;
        _server.InterceptingSubscriptionAsync += OnSubscriptionAsync;
    }

    private async Task OnPublishAsync(
        InterceptingPublishEventArgs args)
    {
        var username = args.UserName;
        var topic = args.ApplicationMessage.Topic;

        var allowed = await CanPublishAsync(
            username,
            topic);

        _logger.LogInformation(
            "Publish request from client {ClientId}, username {Username}, topic {Topic}. Allowed: {Allowed}",
            args.ClientId,
            username,
            topic,
            allowed);

        if (!allowed)
        {
            args.ProcessPublish = false;
            args.Response.ReasonCode = MqttPubAckReasonCode.NotAuthorized;
        }
    }

    private static MqttSubscribeReasonCode GetGrantedQos(
        MqttQualityOfServiceLevel qos)
    {
        return qos switch
        {
            MqttQualityOfServiceLevel.AtMostOnce =>
                MqttSubscribeReasonCode.GrantedQoS0,

            MqttQualityOfServiceLevel.AtLeastOnce =>
                MqttSubscribeReasonCode.GrantedQoS1,

            MqttQualityOfServiceLevel.ExactlyOnce =>
                MqttSubscribeReasonCode.GrantedQoS2,

            _ =>
                MqttSubscribeReasonCode.ImplementationSpecificError
        };
    }

    private async Task OnSubscriptionAsync(
        InterceptingSubscriptionEventArgs args)
    {
        var username = args.UserName;
        var topicFilter = args.TopicFilter.Topic;
        var requestedQos = args.TopicFilter.QualityOfServiceLevel;

        var allowed = await CanSubscribeAsync(
            username,
            topicFilter);

        _logger.LogInformation(
            "Subscription request from client {ClientId}, username {Username}, topic {Topic}. Allowed: {Allowed}",
            args.ClientId,
            username,
            topicFilter,
            allowed);

        args.ProcessSubscription = allowed;

        args.Response.ReasonCode = allowed
            ? GetGrantedQos(requestedQos)
            : MqttSubscribeReasonCode.NotAuthorized;
    }

    private async Task<bool> CanPublishAsync(
        string? username,
        string topic)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        var user = await _authenticationService
            .GetUserAsync(username);

        if (user is null)
        {
            _logger.LogWarning(
                "MQTT publish denied. User {Username} was not found.",
                username);

            return false;
        }

         var hierarchyTopic = await _topicTemplateResolver.ResolveHierarchyTopicAsync(user);

        if (hierarchyTopic is not null &&
            PublishMatchesAcl(
                hierarchyTopic,
                topic))
        {
            _logger.LogInformation(
                "MQTT publish allowed by hierarchy. " +
                "User={Username}, Topic={Topic}, HierarchyTopic={HierarchyTopic}",
                username,
                topic,
                hierarchyTopic);

            return true;
        }

        var roleAcls = await GetRoleAclsAsync(user.RoleId);

        foreach (var acl in roleAcls)
        {
            if (acl.Access != MqttAclAccess.Write &&
                acl.Access != MqttAclAccess.ReadWrite)
            {
                continue;
            }

            var resolvedAcl =
                await _topicTemplateResolver.ResolveAsync(
                    acl.Topic,
                    user);

            if (resolvedAcl is null)
                continue;

            if (PublishMatchesAcl(
                    resolvedAcl,
                    topic))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> CanSubscribeAsync(
        string? username,
        string subscription)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        var user = await _authenticationService
            .GetUserAsync(username);

        if (user is null)
        {
            _logger.LogWarning(
                "MQTT subscribe denied. User {Username} was not found.",
                username);

            return false;
        }

        var hierarchyTopic = await _topicTemplateResolver.ResolveHierarchyTopicAsync(user);

        if (hierarchyTopic is not null &&
            SubscriptionMatchesAcl(
                hierarchyTopic,
                subscription))
        {
            _logger.LogInformation(
                "MQTT subscription allowed by hierarchy. " +
                "User={Username}, Subscription={Subscription}, HierarchyTopic={HierarchyTopic}",
                username,
                subscription,
                hierarchyTopic);

            return true;
        }

        var roleAcls = await GetRoleAclsAsync(user.RoleId);

        foreach (var acl in roleAcls)
        {
            if (acl.Access != REPL.Domain.Enums.MqttAclAccess.Read &&
                acl.Access != REPL.Domain.Enums.MqttAclAccess.ReadWrite)
            {
                continue;
            }

            var resolvedAcl = await _topicTemplateResolver.ResolveAsync(acl.Topic, user);

            if (resolvedAcl is null)
                continue;
            
            _logger.LogInformation("Resolved ACL for {Username}: {Acl}",username,resolvedAcl);

            if (SubscriptionMatchesAcl(
                    resolvedAcl,
                    subscription))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<IReadOnlyList<RoleAcl>> GetRoleAclsAsync(
        Guid roleId)
    {
        using var scope = _scopeFactory.CreateScope();

        var repository = scope.ServiceProvider
            .GetRequiredService<IRoleAclRepository>();

        return await repository.GetByRoleIdAsync(roleId);
    }

    private static bool PublishMatchesAcl(
        string acl,
        string topic)
    {
        var aclLevels = acl.Split('/');
        var topicLevels = topic.Split('/');

        int a = 0;
        int t = 0;

        while (a < aclLevels.Length &&
               t < topicLevels.Length)
        {
            var aclLevel = aclLevels[a];

            // '#' matches everything below this level.
            if (aclLevel == "#")
                return a == aclLevels.Length - 1;

            // '+' matches exactly one topic level.
            if (aclLevel == "+")
            {
                a++;
                t++;
                continue;
            }

            if (!string.Equals(
                    aclLevel,
                    topicLevels[t],
                    StringComparison.Ordinal))
            {
                return false;
            }

            a++;
            t++;
        }

        if (a < aclLevels.Length &&
            aclLevels[a] == "#" &&
            a == aclLevels.Length - 1)
        {
            return true;
        }

        return a == aclLevels.Length &&
               t == topicLevels.Length;
    }

    private static bool SubscriptionMatchesAcl(
        string acl,
        string subscription)
    {
        var aclLevels = acl.Split('/');
        var subLevels = subscription.Split('/');

        int a = 0;
        int s = 0;

        while (a < aclLevels.Length &&
               s < subLevels.Length)
        {
            var aclLevel = aclLevels[a];
            var subLevel = subLevels[s];

            // ACL '#' grants everything below this point.
            if (aclLevel == "#")
            {
                return a == aclLevels.Length - 1;
            }

            // The client is requesting '#'.
            //
            // An ACL without '#' at this position cannot
            // grant the entire subtree.
            if (subLevel == "#")
            {
                return false;
            }

            // ACL '+' grants exactly one level.
            if (aclLevel == "+")
            {
                a++;
                s++;
                continue;
            }

            if (!string.Equals(
                    aclLevel,
                    subLevel,
                    StringComparison.Ordinal))
            {
                return false;
            }

            a++;
            s++;
        }

        // ACL has more levels.
        if (a < aclLevels.Length)
        {
            return aclLevels[a] == "#" &&
                   a == aclLevels.Length - 1;
        }

        // Subscription has more levels.
        if (s < subLevels.Length)
        {
            return false;
        }

        return true;
    }
}