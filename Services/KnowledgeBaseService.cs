using System.IO;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Kursach.Models;
using Kursach.Validators;

namespace Kursach.Services;

public sealed class KnowledgeBaseService
{
    private const int PasswordIterations = 210_000;
    private readonly string _attachmentDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kursach", "Attachments");

    private KnowledgeBaseDbContext CreateContext() => new();

    public void Initialize()
    {
        using var db = CreateContext();
        if (!db.Database.CanConnect())
            throw new InvalidOperationException("Не удалось подключиться к локальной базе данных KnowledgeBaseDB.");

        var roles = new (string Name, string Description)[]
        {
            ("Administrator", "Администратор комнаты"),
            ("Author", "Автор документации"),
            ("User", "Обычный пользователь")
        };
        var existingRoles = db.Roles.Select(role => role.RoleName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, description) in roles)
            if (!existingRoles.Contains(name))
                db.Roles.Add(new Role { RoleName = name, Description = description });
        db.SaveChanges();
    }

    public void ChangePassword(int userId, string currentPassword, string newPassword)
    {
        if (RegistrationValidation.ValidatePassword(newPassword) is { } passwordError)
            throw new InvalidOperationException(passwordError);

        using var db = CreateContext();
        var user = db.Users.SingleOrDefault(candidate => candidate.UserId == userId)
            ?? throw new InvalidOperationException("Пользователь не найден.");
        if (!VerifyPassword(currentPassword, user.PasswordHash))
            throw new InvalidOperationException("Текущий пароль указан неверно.");

        user.PasswordHash = HashPassword(newPassword);
        db.SaveChanges();
    }

    public Room GetRoom(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureMember(db, userId, roomId);
        return db.Rooms.AsNoTracking().SingleOrDefault(room => room.RoomId == roomId)
            ?? throw new InvalidOperationException("Комната не найдена.");
    }

    public User Register(string login, string email, string password)
    {
        login = login.Trim();
        email = email.Trim();
        if (RegistrationValidation.ValidateLogin(login) is { } loginError)
            throw new InvalidOperationException(loginError);
        if (RegistrationValidation.ValidateEmail(email) is { } emailError)
            throw new InvalidOperationException(emailError);
        if (RegistrationValidation.ValidatePassword(password) is { } passwordError)
            throw new InvalidOperationException(passwordError);
        using var db = CreateContext();
        if (db.Users.Any(user => user.Login == login))
            throw new InvalidOperationException("Пользователь с таким логином уже существует.");
        if (db.Users.Any(user => user.Email == email))
            throw new InvalidOperationException("Пользователь с такой почтой уже существует.");

        var user = new User
        {
            Login = login,
            Email = email,
            PasswordHash = HashPassword(password)
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    public User? Authenticate(string login, string password)
    {
        using var db = CreateContext();
        var user = db.Users.SingleOrDefault(candidate => candidate.Login == login.Trim());
        return user is not null && VerifyPassword(password, user.PasswordHash) ? user : null;
    }

    public void UpdateProfile(int userId, string login, string email, string? bio)
    {
        login = login.Trim();
        email = email.Trim();
        if (RegistrationValidation.ValidateLogin(login) is { } loginError)
            throw new InvalidOperationException(loginError);
        if (RegistrationValidation.ValidateEmail(email) is { } emailError)
            throw new InvalidOperationException(emailError);
        if (bio?.Length > 500)
            throw new InvalidOperationException("Описание профиля не должно превышать 500 символов.");
        using var db = CreateContext();
        var user = db.Users.Single(candidate => candidate.UserId == userId);
        if (db.Users.Any(candidate => candidate.UserId != userId && candidate.Login == login))
            throw new InvalidOperationException("Этот логин уже занят.");
        if (db.Users.Any(candidate => candidate.UserId != userId && candidate.Email == email))
            throw new InvalidOperationException("Эта почта уже используется.");

        user.Login = login;
        user.Email = email;
        user.Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        db.SaveChanges();
    }

    public IReadOnlyList<RoomListItem> GetRooms(int userId)
    {
        using var db = CreateContext();
        var rooms = db.Rooms.AsNoTracking()
            .Where(room => db.RoomMembers.Any(member => member.RoomId == room.RoomId && member.UserId == userId))
            .OrderBy(room => room.RoomName)
            .ToList();
        var roomIds = rooms.Select(room => room.RoomId).ToArray();
        var memberCounts = db.RoomMembers.Where(member => roomIds.Contains(member.RoomId))
            .GroupBy(member => member.RoomId).Select(group => new { RoomId = group.Key, Count = group.Count() })
            .ToDictionary(item => item.RoomId, item => item.Count);
        var articleCounts = db.Articles.Where(article => roomIds.Contains(article.Section.RoomId))
            .GroupBy(article => article.Section.RoomId).Select(group => new { RoomId = group.Key, Count = group.Count() })
            .ToDictionary(item => item.RoomId, item => item.Count);

        return rooms.Select(room => new RoomListItem
        {
            Room = room,
            MemberCount = memberCounts.GetValueOrDefault(room.RoomId),
            ArticleCount = articleCounts.GetValueOrDefault(room.RoomId)
        }).ToList();
    }

    public Room CreateRoom(int userId, string name, string? description)
    {
        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (name.Length is 0 or > 100 || description?.Length > 500)
            throw new InvalidOperationException("Название комнаты должно быть до 100 символов, описание - до 500 символов.");
        using var db = CreateContext();
        var adminRole = GetRole(db, "Administrator");
        var room = new Room
        {
            RoomName = name,
            Description = description,
            InviteCode = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            CreatedByUserId = userId
        };
        db.Rooms.Add(room);
        db.SaveChanges();
        db.RoomMembers.Add(new RoomMember { RoomId = room.RoomId, UserId = userId, RoleId = adminRole.RoleId });
        db.Sections.Add(new Section { RoomId = room.RoomId, SectionName = "Общее" });
        db.SaveChanges();
        return room;
    }

    public Room JoinRoom(int userId, string inviteCode)
    {
        using var db = CreateContext();
        var room = db.Rooms.SingleOrDefault(candidate => candidate.InviteCode == inviteCode.Trim());
        if (room is null)
            throw new InvalidOperationException("Комната с таким кодом приглашения не найдена.");
        if (db.RoomMembers.Any(member => member.RoomId == room.RoomId && member.UserId == userId))
            throw new InvalidOperationException("Вы уже состоите в этой комнате.");

        var role = GetRole(db, "User");
        db.RoomMembers.Add(new RoomMember { RoomId = room.RoomId, UserId = userId, RoleId = role.RoleId });
        db.SaveChanges();
        return room;
    }

    public string GetInviteCode(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        return db.Rooms.Where(room => room.RoomId == roomId).Select(room => room.InviteCode).Single();
    }

    public string GetRoleName(int userId, int roomId)
    {
        using var db = CreateContext();
        return GetMemberRole(db, userId, roomId).RoleName;
    }

    public void UpdateRoomDetails(int userId, int roomId, string name, string? description)
    {
        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (name.Length is 0 or > 100 || description?.Length > 500)
            throw new InvalidOperationException("Название комнаты должно быть до 100 символов, описание — до 500 символов.");

        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        var room = db.Rooms.Single(item => item.RoomId == roomId);
        room.RoomName = name;
        room.Description = description;
        db.SaveChanges();
    }

    public IReadOnlyList<Section> GetSections(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureMember(db, userId, roomId);
        return db.Sections.AsNoTracking().Where(section => section.RoomId == roomId)
            .OrderBy(section => section.SectionName).ToList();
    }

    public IReadOnlyList<Section> GetSectionsForUser(int userId)
    {
        using var db = CreateContext();
        var roomIds = db.RoomMembers.Where(member => member.UserId == userId).Select(member => member.RoomId);
        return db.Sections.AsNoTracking().Include(section => section.Room).Where(section => roomIds.Contains(section.RoomId))
            .OrderBy(section => section.Room.RoomName).ThenBy(section => section.SectionName).ToList();
    }

    public Section CreateSection(int userId, int roomId, string name)
    {
        name = name.Trim();
        if (name.Length is 0 or > 100)
            throw new InvalidOperationException("Название раздела должно содержать от 1 до 100 символов.");
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        if (db.Sections.Any(section => section.RoomId == roomId && section.SectionName == name))
            throw new InvalidOperationException("В этой комнате уже есть раздел с таким названием.");
        var section = new Section { RoomId = roomId, SectionName = name };
        db.Sections.Add(section);
        db.SaveChanges();
        return section;
    }

    public IReadOnlyList<ArticleListItem> GetArticles(int userId, int roomId, int? sectionId = null, int? authorId = null,
        string? status = null, bool favoritesOnly = false)
    {
        using var db = CreateContext();
        var role = GetMemberRole(db, userId, roomId);
        var query = db.Articles.AsNoTracking().Include(article => article.Author).Include(article => article.Section).ThenInclude(section => section.Room)
            .Where(article => article.Section.RoomId == roomId);

        if (role.RoleName == "User")
            query = query.Where(article => article.Status == "Published");
        else if (role.RoleName == "Author")
            query = query.Where(article => article.Status == "Published" || article.AuthorId == userId);

        if (sectionId.HasValue)
            query = query.Where(article => article.SectionId == sectionId.Value);
        if (authorId.HasValue)
            query = query.Where(article => article.AuthorId == authorId.Value);
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(article => article.Status == status);
        if (favoritesOnly)
            query = query.Where(article => db.FavoriteArticles.Any(favorite => favorite.UserId == userId && favorite.ArticleId == article.ArticleId));

        return query.OrderByDescending(article => article.UpdatedAt).AsEnumerable().Select(CreateArticleListItem).ToList();
    }

    public Article GetArticle(int userId, int articleId)
    {
        using var db = CreateContext();
        var article = db.Articles.AsNoTracking().Include(item => item.Author).Include(item => item.Section).ThenInclude(section => section.Room)
            .Include(item => item.ArticleAttachments).SingleOrDefault(item => item.ArticleId == articleId);
        if (article is null)
            throw new InvalidOperationException("Статья не найдена.");

        var role = GetMemberRole(db, userId, article.Section.RoomId);
        if (article.Status != "Published" && role.RoleName == "User")
            throw new InvalidOperationException("У вас нет доступа к этой статье.");
        if (article.Status != "Published" && role.RoleName == "Author" && article.AuthorId != userId)
            throw new InvalidOperationException("У вас нет доступа к этой статье.");
        return article;
    }

    public IReadOnlyList<ArticleListItem> GetMyArticles(int userId, string? status = null)
    {
        using var db = CreateContext();
        var roomIds = db.RoomMembers.Where(member => member.UserId == userId).Select(member => member.RoomId);
        var query = db.Articles.AsNoTracking().Include(article => article.Author).Include(article => article.Section).ThenInclude(section => section.Room)
            .Where(article => article.AuthorId == userId && roomIds.Contains(article.Section.RoomId));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(article => article.Status == status);
        return query.OrderByDescending(article => article.UpdatedAt).AsEnumerable().Select(CreateArticleListItem).ToList();
    }

    public IReadOnlyList<ArticleListItem> GetFavorites(int userId)
    {
        using var db = CreateContext();
        var memberships = db.RoomMembers.Where(member => member.UserId == userId);
        var query = db.Articles.AsNoTracking().Include(article => article.Author).Include(article => article.Section).ThenInclude(section => section.Room)
            .Where(article => db.FavoriteArticles.Any(favorite => favorite.UserId == userId && favorite.ArticleId == article.ArticleId) &&
                memberships.Any(member => member.RoomId == article.Section.RoomId &&
                    (member.Role.RoleName == "Administrator" ||
                     member.Role.RoleName == "Author" && (article.Status == "Published" || article.AuthorId == userId) ||
                     member.Role.RoleName == "User" && article.Status == "Published")));
        return query.OrderByDescending(article => article.UpdatedAt).AsEnumerable().Select(CreateArticleListItem).ToList();
    }

    private static ArticleListItem CreateArticleListItem(Article article)
    {
        var searchText = DocumentContent.GetPlainText(article.Content).Trim();
        return new ArticleListItem
        {
            Article = article,
            Summary = DocumentContent.GetSummary(searchText),
            SearchText = searchText
        };
    }

    public bool IsFavorite(int userId, int articleId)
    {
        using var db = CreateContext();
        return db.FavoriteArticles.Any(favorite => favorite.UserId == userId && favorite.ArticleId == articleId);
    }

    public Article SaveArticle(int userId, int? articleId, int sectionId, string title, byte[] content, string status,
        bool favorite, string? changeDescription)
    {
        if (status is not ("Draft" or "Published" or "Archived"))
            throw new InvalidOperationException("Выбран неизвестный статус статьи.");
        title = title.Trim();
        changeDescription = string.IsNullOrWhiteSpace(changeDescription) ? null : changeDescription.Trim();
        if (title.Length is 0 or > 200 || changeDescription?.Length > 500)
            throw new InvalidOperationException("Название статьи должно содержать до 200 символов, описание изменения — до 500 символов.");
        using var db = CreateContext();
        var section = db.Sections.SingleOrDefault(item => item.SectionId == sectionId);
        if (section is null)
            throw new InvalidOperationException("Выбранный раздел больше не существует.");
        var role = GetMemberRole(db, userId, section.RoomId);
        if (role.RoleName == "User")
            throw new InvalidOperationException("В этой комнате у вас нет прав на создание и редактирование статей.");

        Article article;
        if (articleId.HasValue)
        {
            article = db.Articles.SingleOrDefault(item => item.ArticleId == articleId.Value)
                ?? throw new InvalidOperationException("Статья не найдена.");
            if (article.AuthorId != userId && role.RoleName != "Administrator")
                throw new InvalidOperationException("Редактировать чужие статьи может только администратор комнаты.");
            var oldSectionRoomId = db.Sections.Where(item => item.SectionId == article.SectionId).Select(item => item.RoomId).Single();
            if (oldSectionRoomId != section.RoomId)
                throw new InvalidOperationException("Нельзя переносить статью в другую комнату.");

            db.ArticleVersions.Add(new ArticleVersion
            {
                ArticleId = article.ArticleId,
                VersionNumber = article.CurrentVersion,
                Title = article.Title,
                Content = article.Content ?? [],
                ChangeDescription = changeDescription ?? "Изменение статьи"
            });
            article.CurrentVersion++;
            article.SectionId = sectionId;
            article.Title = title;
            article.Content = content;
            article.Status = status;
            article.UpdatedAt = DateTime.Now;
        }
        else
        {
            article = new Article
            {
                SectionId = sectionId,
                AuthorId = userId,
                Title = title,
                Content = content,
                Status = status,
                CurrentVersion = 1,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            db.Articles.Add(article);
            db.SaveChanges();
        }

        db.SaveChanges();
        SetFavorite(db, userId, article.ArticleId, favorite);
        db.SaveChanges();
        return article;
    }

    public void SetFavorite(int userId, int articleId, bool isFavorite)
    {
        using var db = CreateContext();
        var article = db.Articles.Include(item => item.Section).SingleOrDefault(item => item.ArticleId == articleId)
            ?? throw new InvalidOperationException("Статья не найдена.");
        _ = GetArticle(userId, articleId);
        SetFavorite(db, userId, articleId, isFavorite);
        db.SaveChanges();
    }

    public void DeleteArticle(int userId, int articleId)
    {
        using var db = CreateContext();
        var article = db.Articles.Include(item => item.ArticleAttachments).SingleOrDefault(item => item.ArticleId == articleId)
            ?? throw new InvalidOperationException("Статья не найдена.");
        var role = GetMemberRole(db, userId, db.Sections.Where(section => section.SectionId == article.SectionId).Select(section => section.RoomId).Single());
        if (role.RoleName != "Administrator" && (role.RoleName != "Author" || article.AuthorId != userId))
            throw new InvalidOperationException("Удалить эту статью может только автор или администратор комнаты.");
        var files = article.ArticleAttachments.Select(attachment => attachment.FilePath).ToArray();
        db.FavoriteArticles.RemoveRange(db.FavoriteArticles.Where(favorite => favorite.ArticleId == articleId));
        db.ArticleAttachments.RemoveRange(article.ArticleAttachments);
        db.ArticleVersions.RemoveRange(db.ArticleVersions.Where(version => version.ArticleId == articleId));
        db.Articles.Remove(article);
        db.SaveChanges();
        DeleteStoredFiles(files);
    }

    public void DeleteSection(int userId, int roomId, int sectionId)
    {
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        var section = db.Sections.SingleOrDefault(item => item.SectionId == sectionId && item.RoomId == roomId)
            ?? throw new InvalidOperationException("Раздел не найден.");
        var articleIds = db.Articles.Where(article => article.SectionId == sectionId).Select(article => article.ArticleId).ToArray();
        var attachments = db.ArticleAttachments.Where(attachment => articleIds.Contains(attachment.ArticleId)).ToList();
        var files = attachments.Select(attachment => attachment.FilePath).ToArray();
        db.FavoriteArticles.RemoveRange(db.FavoriteArticles.Where(favorite => articleIds.Contains(favorite.ArticleId)));
        db.ArticleVersions.RemoveRange(db.ArticleVersions.Where(version => articleIds.Contains(version.ArticleId)));
        db.ArticleAttachments.RemoveRange(attachments);
        db.Articles.RemoveRange(db.Articles.Where(article => articleIds.Contains(article.ArticleId)));
        db.Sections.Remove(section);
        db.SaveChanges();
        DeleteStoredFiles(files);
    }

    public void DeleteRoom(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        var room = db.Rooms.SingleOrDefault(item => item.RoomId == roomId)
            ?? throw new InvalidOperationException("Комната не найдена.");
        var sectionIds = db.Sections.Where(section => section.RoomId == roomId).Select(section => section.SectionId).ToArray();
        var articleIds = db.Articles.Where(article => sectionIds.Contains(article.SectionId)).Select(article => article.ArticleId).ToArray();
        var files = db.ArticleAttachments.Where(attachment => articleIds.Contains(attachment.ArticleId))
            .Select(attachment => attachment.FilePath).ToArray();
        using var transaction = db.Database.BeginTransaction();
        db.FavoriteArticles.RemoveRange(db.FavoriteArticles.Where(favorite => articleIds.Contains(favorite.ArticleId)));
        db.ArticleVersions.RemoveRange(db.ArticleVersions.Where(version => articleIds.Contains(version.ArticleId)));
        db.ArticleAttachments.RemoveRange(db.ArticleAttachments.Where(attachment => articleIds.Contains(attachment.ArticleId)));
        db.Articles.RemoveRange(db.Articles.Where(article => articleIds.Contains(article.ArticleId)));
        db.Sections.RemoveRange(db.Sections.Where(section => sectionIds.Contains(section.SectionId)));
        db.RoomMembers.RemoveRange(db.RoomMembers.Where(member => member.RoomId == roomId));
        db.Rooms.Remove(room);
        db.SaveChanges();
        transaction.Commit();
        DeleteStoredFiles(files);
    }

    public IReadOnlyList<ArticleVersion> GetArticleVersions(int userId, int articleId)
    {
        var article = GetArticle(userId, articleId);
        using var db = CreateContext();
        return db.ArticleVersions.AsNoTracking().Where(version => version.ArticleId == article.ArticleId)
            .OrderByDescending(version => version.VersionNumber).ToList();
    }

    public IReadOnlyList<RoomMemberListItem> GetMembers(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureMember(db, userId, roomId);
        var roles = db.Roles.AsNoTracking().OrderBy(role => role.RoleId)
            .Select(role => new RoomRoleOption { RoleId = role.RoleId, Name = role.RoleName }).ToList();
        var members = db.RoomMembers.AsNoTracking().Where(member => member.RoomId == roomId)
            .Include(member => member.User).Include(member => member.Role).ToList();
        return members.Select(member => new RoomMemberListItem { Membership = member, AvailableRoles = roles }).ToList();
    }

    public void LeaveRoom(int userId, int roomId)
    {
        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var membership = db.RoomMembers.Include(member => member.Role)
            .SingleOrDefault(member => member.RoomId == roomId && member.UserId == userId)
            ?? throw new InvalidOperationException("Вы не состоите в этой комнате.");

        if (membership.Role.RoleName == "Administrator" &&
            !db.RoomMembers.Include(member => member.Role).Any(member => member.RoomId == roomId &&
                member.UserId != userId && member.Role.RoleName == "Administrator"))
            throw new InvalidOperationException("Нельзя покинуть комнату, пока вы являетесь её единственным администратором. Назначьте другого администратора.");

        db.RoomMembers.Remove(membership);
        db.SaveChanges();
        transaction.Commit();
    }

    public void RemoveMember(int administratorId, int roomId, int memberUserId)
    {
        using var db = CreateContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        EnsureAdministrator(db, administratorId, roomId);
        if (administratorId == memberUserId)
            throw new InvalidOperationException("Нельзя удалить себя из комнаты.");

        var membership = db.RoomMembers.Include(member => member.Role)
            .SingleOrDefault(member => member.RoomId == roomId && member.UserId == memberUserId)
            ?? throw new InvalidOperationException("Участник комнаты не найден.");
        if (membership.Role.RoleName == "Administrator")
            throw new InvalidOperationException("Администратора нельзя выгнать из комнаты.");

        db.RoomMembers.Remove(membership);
        db.SaveChanges();
        transaction.Commit();
    }

    public IReadOnlyList<RoomRoleOption> GetAssignableRoles(int userId, int roomId)
    {
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        return db.Roles.AsNoTracking().OrderBy(role => role.RoleId)
            .Select(role => new RoomRoleOption { RoleId = role.RoleId, Name = role.RoleName }).ToList();
    }

    public void ChangeMemberRole(int userId, int roomId, int memberUserId, int roleId)
    {
        using var db = CreateContext();
        EnsureAdministrator(db, userId, roomId);
        var targetRole = db.Roles.SingleOrDefault(role => role.RoleId == roleId)
            ?? throw new InvalidOperationException("Выбранная роль недоступна.");
        var membership = db.RoomMembers.SingleOrDefault(member => member.RoomId == roomId && member.UserId == memberUserId)
            ?? throw new InvalidOperationException("Участник комнаты не найден.");
        if (membership.UserId == userId)
            throw new InvalidOperationException("Нельзя изменить собственную роль администратора.");
        if (db.Roles.Where(role => role.RoleId == membership.RoleId).Select(role => role.RoleName).Single() == "Administrator")
            throw new InvalidOperationException("Нельзя изменять роль администратора.");
        membership.RoleId = roleId;
        db.SaveChanges();
    }

    public ArticleAttachment AddAttachment(int userId, int articleId, string sourcePath)
    {
        var article = GetArticle(userId, articleId);
        using var db = CreateContext();
        var trackedArticle = db.Articles.Single(item => item.ArticleId == article.ArticleId);
        var role = GetMemberRole(db, userId, article.Section.RoomId);
        if (role.RoleName == "User" || (role.RoleName != "Administrator" && article.AuthorId != userId))
            throw new InvalidOperationException("Нет прав на прикрепление файлов к этой статье.");

        Directory.CreateDirectory(_attachmentDirectory);
        var originalName = Path.GetFileName(sourcePath);
        if (originalName.Length > 255)
            throw new InvalidOperationException("Имя файла не должно превышать 255 символов.");
        var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(originalName)}";
        var destinationPath = Path.Combine(_attachmentDirectory, storedName);
        File.Copy(sourcePath, destinationPath);
        try
        {
            var info = new FileInfo(destinationPath);
            var attachment = new ArticleAttachment
            {
                ArticleId = trackedArticle.ArticleId,
                FileName = originalName,
                FilePath = destinationPath,
                FileType = Path.GetExtension(originalName),
                FileSize = info.Length,
                UploadedAt = DateTime.Now
            };
            db.ArticleAttachments.Add(attachment);
            db.SaveChanges();
            return attachment;
        }
        catch
        {
            File.Delete(destinationPath);
            throw;
        }
    }

    public IReadOnlyList<ArticleAttachment> GetAttachments(int userId, int articleId)
    {
        _ = GetArticle(userId, articleId);
        using var db = CreateContext();
        return db.ArticleAttachments.AsNoTracking().Where(item => item.ArticleId == articleId).OrderBy(item => item.FileName).ToList();
    }

    public void DeleteAttachment(int userId, int attachmentId)
    {
        using var db = CreateContext();
        var attachment = db.ArticleAttachments.Include(item => item.Article).SingleOrDefault(item => item.AttachmentId == attachmentId)
            ?? throw new InvalidOperationException("Вложение не найдено.");
        var roomId = db.Sections.Where(section => section.SectionId == attachment.Article.SectionId).Select(section => section.RoomId).Single();
        var role = GetMemberRole(db, userId, roomId);
        if (role.RoleName != "Administrator" && (role.RoleName != "Author" || attachment.Article.AuthorId != userId))
            throw new InvalidOperationException("Нет прав на удаление этого вложения.");
        var path = attachment.FilePath;
        db.ArticleAttachments.Remove(attachment);
        db.SaveChanges();
        DeleteStoredFiles([path]);
    }

    private static void SetFavorite(KnowledgeBaseDbContext db, int userId, int articleId, bool isFavorite)
    {
        var existing = db.FavoriteArticles.SingleOrDefault(favorite => favorite.UserId == userId && favorite.ArticleId == articleId);
        if (isFavorite && existing is null)
            db.FavoriteArticles.Add(new FavoriteArticle { UserId = userId, ArticleId = articleId, AddedAt = DateOnly.FromDateTime(DateTime.Today) });
        else if (!isFavorite && existing is not null)
            db.FavoriteArticles.Remove(existing);
    }

    private static Role GetRole(KnowledgeBaseDbContext db, string name) =>
        db.Roles.Single(role => role.RoleName == name);

    private static Role GetMemberRole(KnowledgeBaseDbContext db, int userId, int roomId)
    {
        var member = db.RoomMembers.Include(item => item.Role)
            .SingleOrDefault(item => item.UserId == userId && item.RoomId == roomId);
        return member?.Role ?? throw new InvalidOperationException("Вы не состоите в этой комнате.");
    }

    private static void EnsureMember(KnowledgeBaseDbContext db, int userId, int roomId) =>
        _ = GetMemberRole(db, userId, roomId);

    private static void EnsureAdministrator(KnowledgeBaseDbContext db, int userId, int roomId)
    {
        var role = GetMemberRole(db, userId, roomId);
        if (role.RoleName != "Administrator")
            throw new InvalidOperationException("Это действие доступно только администратору комнаты.");
    }

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, PasswordIterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2${PasswordIterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string encodedHash)
    {
        var parts = encodedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" || !int.TryParse(parts[1], out var iterations))
            return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static void DeleteStoredFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
            if (File.Exists(path))
                File.Delete(path);
    }
}
