using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Butler.Bot.AWS.Tests;

// Telegram posts updates in its own wire format (snake_case names, unix
// dates, a "status" discriminator on chat members). These tests post that
// format to /update and check what reaches the update service.
public class WebhookUpdateBindingTests : IClassFixture<ButlerApplicationFactory>
{
    private readonly ButlerApplicationFactory factory;

    public WebhookUpdateBindingTests(ButlerApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Update_ChatJoinRequest_IsBound()
    {
        var update = await PostAsync("""
            {
              "update_id": 101,
              "chat_join_request": {
                "chat": { "id": -1001234567890, "title": "Target", "type": "supergroup" },
                "from": { "id": 42, "is_bot": false, "first_name": "Ann", "username": "ann" },
                "user_chat_id": 42,
                "date": 1764500000,
                "invite_link": {
                  "invite_link": "https://t.me/+abcdef",
                  "creator": { "id": 1, "is_bot": false, "first_name": "Admin" },
                  "creates_join_request": true,
                  "is_primary": false,
                  "is_revoked": false,
                  "name": "butler"
                }
              }
            }
            """);

        update.Id.Should().Be(101);
        update.Type.Should().Be(UpdateType.ChatJoinRequest);
        update.ChatJoinRequest!.From.Id.Should().Be(42);
        update.ChatJoinRequest.From.Username.Should().Be("ann");
        update.ChatJoinRequest.Chat.Id.Should().Be(-1001234567890);
        update.ChatJoinRequest.UserChatId.Should().Be(42);
        update.ChatJoinRequest.Date.Should().Be(DateTimeOffset.FromUnixTimeSeconds(1764500000).UtcDateTime);
        update.ChatJoinRequest.InviteLink!.Name.Should().Be("butler");
    }

    [Fact]
    public async Task Update_CallbackQuery_IsBound()
    {
        var update = await PostAsync("""
            {
              "update_id": 102,
              "callback_query": {
                "id": "4382bfdwdsb323b2d9",
                "from": { "id": 7, "is_bot": false, "first_name": "Admin" },
                "chat_instance": "-123456789",
                "data": "postjoin-delete",
                "message": {
                  "message_id": 55,
                  "date": 1764500000,
                  "chat": { "id": -1009876543210, "title": "Admins", "type": "supergroup" },
                  "text": "\u200b#whois",
                  "entities": [
                    { "type": "text_link", "offset": 0, "length": 1, "url": "tg://btn/eyJ2IjoxLCJ1aWQiOjQyfQ==" }
                  ],
                  "reply_markup": {
                    "inline_keyboard": [[ { "text": "Delete", "callback_data": "postjoin-delete" } ]]
                  }
                }
              }
            }
            """);

        update.Type.Should().Be(UpdateType.CallbackQuery);
        update.CallbackQuery!.Data.Should().Be("postjoin-delete");
        update.CallbackQuery.From.Id.Should().Be(7);
        update.CallbackQuery.Message.Should().BeOfType<Message>();
        update.CallbackQuery.Message!.Id.Should().Be(55);
        update.CallbackQuery.Message.Chat.Id.Should().Be(-1009876543210);
        var entity = update.CallbackQuery.Message.Entities.Should().ContainSingle().Subject;
        entity.Type.Should().Be(MessageEntityType.TextLink);
        entity.Url.Should().Be("tg://btn/eyJ2IjoxLCJ1aWQiOjQyfQ==");
        update.CallbackQuery.Message.ReplyMarkup!.InlineKeyboard.Should().ContainSingle()
            .Which.Should().ContainSingle().Which.CallbackData.Should().Be("postjoin-delete");
    }

    [Fact]
    public async Task Update_MyChatMember_IsBound()
    {
        var update = await PostAsync("""
            {
              "update_id": 103,
              "my_chat_member": {
                "chat": { "id": -1001234567890, "title": "Target", "type": "supergroup" },
                "from": { "id": 1, "is_bot": false, "first_name": "Admin" },
                "date": 1764500000,
                "old_chat_member": {
                  "status": "left",
                  "user": { "id": 999, "is_bot": true, "first_name": "Butler" }
                },
                "new_chat_member": {
                  "status": "administrator",
                  "user": { "id": 999, "is_bot": true, "first_name": "Butler" },
                  "can_be_edited": false,
                  "is_anonymous": false,
                  "can_manage_chat": true,
                  "can_delete_messages": true,
                  "can_manage_video_chats": false,
                  "can_restrict_members": true,
                  "can_promote_members": false,
                  "can_change_info": false,
                  "can_invite_users": true,
                  "can_post_stories": false,
                  "can_edit_stories": false,
                  "can_delete_stories": false
                }
              }
            }
            """);

        update.Type.Should().Be(UpdateType.MyChatMember);
        update.MyChatMember!.OldChatMember.Should().BeOfType<ChatMemberLeft>();
        update.MyChatMember.NewChatMember.Should().BeOfType<ChatMemberAdministrator>();
        update.MyChatMember.NewChatMember.Status.Should().Be(ChatMemberStatus.Administrator);
        update.MyChatMember.NewChatMember.User.Id.Should().Be(999);
    }

    [Fact]
    public async Task Update_PrivateTextMessage_IsBound()
    {
        var update = await PostAsync("""
            {
              "update_id": 104,
              "message": {
                "message_id": 12,
                "from": { "id": 42, "is_bot": false, "first_name": "Ann", "language_code": "en" },
                "chat": { "id": 42, "first_name": "Ann", "type": "private" },
                "date": 1764500000,
                "text": "#whois I live in London"
              }
            }
            """);

        update.Type.Should().Be(UpdateType.Message);
        update.Message!.Chat.Type.Should().Be(ChatType.Private);
        update.Message.From!.Id.Should().Be(42);
        update.Message.From.IsBot.Should().BeFalse();
        update.Message.Text.Should().Be("#whois I live in London");
    }

    private async Task<Update> PostAsync(string json)
    {
        var captured = new CapturingUpdateService();

        var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUpdateService>();
                services.AddSingleton<IUpdateService>(captured);
            }))
            .CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", factory.TelegramApiOptions.SecretToken);

        var body = new StringContent(json);
        body.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var result = await client.PostAsync("/update", body);

        result.StatusCode.Should().Be(HttpStatusCode.OK);
        captured.Update.Should().NotBeNull("the controller should hand the bound update to the update service");
        return captured.Update!;
    }

    private sealed class CapturingUpdateService : IUpdateService
    {
        public Update? Update { get; private set; }

        public Task HandleUpdateAsync(Update update, CancellationToken cancellationToken)
        {
            Update = update;
            return Task.CompletedTask;
        }
    }
}
