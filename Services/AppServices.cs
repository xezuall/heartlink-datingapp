using DatingApp.Data;

namespace DatingApp.Services;

/// <summary>Точка сборки зависимостей приложения (composition root).</summary>
public sealed class AppServices
{
    public AppServices()
    {
        Database = new DatabaseService();
        Users = new UserRepository(Database);
        Likes = new LikeRepository(Database);
        Messages = new MessageRepository(Database);
        Avatars = new AvatarService(Database);

        new DatabaseInitializer(Database, Users, Avatars).Initialize();

        Auth = new AuthService(Users, Likes, Messages, Avatars);
        Matches = new MatchService(Users, Likes);
        Chats = new ChatService(Likes, Messages);
        Profiles = new ProfileService(Database, Users);
        History = new ProfileHistoryService(Likes, Messages);
        FileDialogs = new FileDialogService();
    }

    public DatabaseService Database { get; }

    public UserRepository Users { get; }

    public LikeRepository Likes { get; }

    public MessageRepository Messages { get; }

    public AvatarService Avatars { get; }

    public AuthService Auth { get; }

    public MatchService Matches { get; }

    public ChatService Chats { get; }

    public ProfileService Profiles { get; }

    public ProfileHistoryService History { get; }

    public IFileDialogService FileDialogs { get; }
}
