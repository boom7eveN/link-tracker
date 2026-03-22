using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.Entities;
using Npgsql;

namespace LinkTracker.Scrapper.DataAccess.Repositories;

public class SqlLinkRepository(string connectionString) : ILinkRepository
{
    private async Task<NpgsqlConnection> GetConnectionAsync()
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task<bool> ChatExistsAsync(long chatId)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM chats WHERE id = @ChatId)";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ChatId", chatId);

        return (bool)(await command.ExecuteScalarAsync() ?? false);
    }

    public async Task AddChatAsync(long chatId)
    {
        const string sql = @"
            INSERT INTO chats (id)
            VALUES (@ChatId)
            ON CONFLICT (id) DO NOTHING";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ChatId", chatId);

        await command.ExecuteNonQueryAsync();
    }

    public async Task RemoveChatAsync(long chatId)
    {
        await using var connection = await GetConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            const string getLinkIdsSql =
                "SELECT DISTINCT link_id FROM subscriptions WHERE chat_id = @ChatId";
            await using var getLinkIdsCmd = new NpgsqlCommand(getLinkIdsSql, connection, transaction);
            getLinkIdsCmd.Parameters.AddWithValue("@ChatId", chatId);
            await using var reader = await getLinkIdsCmd.ExecuteReaderAsync();

            var linkIds = new List<long>();
            while (await reader.ReadAsync())
                linkIds.Add(reader.GetInt64(0));
            await reader.CloseAsync();

            const string deleteChatSql = "DELETE FROM chats WHERE id = @ChatId";
            await using var deleteChatCmd = new NpgsqlCommand(deleteChatSql, connection, transaction);
            deleteChatCmd.Parameters.AddWithValue("@ChatId", chatId);
            await deleteChatCmd.ExecuteNonQueryAsync();

            foreach (var linkId in linkIds)
            {
                const string checkSubsSql =
                    "SELECT EXISTS(SELECT 1 FROM subscriptions WHERE link_id = @LinkId)";
                await using var checkSubsCmd = new NpgsqlCommand(checkSubsSql, connection, transaction);
                checkSubsCmd.Parameters.AddWithValue("@LinkId", linkId);

                if (!(bool)(await checkSubsCmd.ExecuteScalarAsync()!))
                {
                    const string deleteLinkSql = "DELETE FROM links WHERE id = @LinkId";
                    await using var deleteLinkCmd = new NpgsqlCommand(deleteLinkSql, connection, transaction);
                    deleteLinkCmd.Parameters.AddWithValue("@LinkId", linkId);
                    await deleteLinkCmd.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<LinkEntity?> AddLinkToChatAsync(long chatId, string url, List<string> tags)
    {
        var type = DetermineLinkType(url);

        await using var connection = await GetConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            const string checkChatSql = "SELECT EXISTS(SELECT 1 FROM chats WHERE id = @ChatId)";
            await using var checkChatCmd = new NpgsqlCommand(checkChatSql, connection, transaction);
            checkChatCmd.Parameters.AddWithValue("@ChatId", chatId);

            if (!(bool)(await checkChatCmd.ExecuteScalarAsync()!))
            {
                await transaction.RollbackAsync();
                return null;
            }

            const string findLinkSql = "SELECT id FROM links WHERE url = @Url";
            await using var findLinkCmd = new NpgsqlCommand(findLinkSql, connection, transaction);
            findLinkCmd.Parameters.AddWithValue("@Url", url);

            var existingLinkId = await findLinkCmd.ExecuteScalarAsync();
            long linkId;

            if (existingLinkId != null)
            {
                linkId = (long)existingLinkId;

                const string checkSubSql = @"
                    SELECT EXISTS(
                        SELECT 1 FROM subscriptions
                        WHERE chat_id = @ChatId AND link_id = @LinkId
                    )";

                await using var checkSubCmd = new NpgsqlCommand(checkSubSql, connection, transaction);
                checkSubCmd.Parameters.AddWithValue("@ChatId", chatId);
                checkSubCmd.Parameters.AddWithValue("@LinkId", linkId);

                if ((bool)(await checkSubCmd.ExecuteScalarAsync()!))
                {
                    await transaction.CommitAsync();
                    return null;
                }
            }
            else
            {
                const string insertLinkSql = @"
                    INSERT INTO links (url, type, last_updated)
                    VALUES (@Url, @Type, @LastUpdated)
                    RETURNING id";

                await using var insertLinkCmd = new NpgsqlCommand(insertLinkSql, connection, transaction);
                insertLinkCmd.Parameters.AddWithValue("@Url", url);
                insertLinkCmd.Parameters.AddWithValue("@Type", type);
                insertLinkCmd.Parameters.AddWithValue("@LastUpdated", DateTime.UtcNow);

                linkId = (long)(await insertLinkCmd.ExecuteScalarAsync()!);
            }

            const string insertSubSql = @"
                INSERT INTO subscriptions (chat_id, link_id)
                VALUES (@ChatId, @LinkId)
                RETURNING id";

            await using var insertSubCmd = new NpgsqlCommand(insertSubSql, connection, transaction);
            insertSubCmd.Parameters.AddWithValue("@ChatId", chatId);
            insertSubCmd.Parameters.AddWithValue("@LinkId", linkId);

            var subscriptionId = (long)(await insertSubCmd.ExecuteScalarAsync()!);

            foreach (var tagName in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                const string getOrCreateTagSql = @"
                    WITH ins AS (
                        INSERT INTO tags (name)
                        VALUES (@TagName)
                        ON CONFLICT (name) DO NOTHING
                        RETURNING id
                    )
                    SELECT id FROM ins
                    UNION
                    SELECT id FROM tags WHERE name = @TagName";

                await using var tagCmd = new NpgsqlCommand(getOrCreateTagSql, connection, transaction);
                tagCmd.Parameters.AddWithValue("@TagName", tagName);

                var tagId = (int)(await tagCmd.ExecuteScalarAsync()!);

                const string linkTagSql = @"
                    INSERT INTO subscription_tags (subscription_id, tag_id)
                    VALUES (@SubscriptionId, @TagId)
                    ON CONFLICT DO NOTHING";

                await using var linkTagCmd = new NpgsqlCommand(linkTagSql, connection, transaction);
                linkTagCmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                linkTagCmd.Parameters.AddWithValue("@TagId", tagId);

                await linkTagCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            await using var finalConnection = await GetConnectionAsync();
            return await LoadLinkEntityAsync(linkId, finalConnection);
        }
        catch
        {
            if (transaction.Connection != null)
                await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<LinkEntity?> RemoveLinkFromChatAsync(long chatId, string url)
    {
        await using var connection = await GetConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            const string findLinkSql = "SELECT id FROM links WHERE url = @Url";
            await using var findLinkCmd = new NpgsqlCommand(findLinkSql, connection, transaction);
            findLinkCmd.Parameters.AddWithValue("@Url", url);

            var linkIdObj = await findLinkCmd.ExecuteScalarAsync();
            if (linkIdObj == null)
                return null;

            var linkId = (long)linkIdObj;

            var link = await LoadLinkEntityAsync(linkId, connection, transaction);
            if (link == null)
                return null;

            const string deleteSubSql = @"
                DELETE FROM subscriptions
                WHERE chat_id = @ChatId AND link_id = @LinkId
                RETURNING id";

            await using var deleteSubCmd = new NpgsqlCommand(deleteSubSql, connection, transaction);
            deleteSubCmd.Parameters.AddWithValue("@ChatId", chatId);
            deleteSubCmd.Parameters.AddWithValue("@LinkId", linkId);

            var deletedId = await deleteSubCmd.ExecuteScalarAsync();
            if (deletedId == null)
                return null;

            const string checkOtherSubsSql =
                "SELECT EXISTS(SELECT 1 FROM subscriptions WHERE link_id = @LinkId)";

            await using var checkSubCmd = new NpgsqlCommand(checkOtherSubsSql, connection, transaction);
            checkSubCmd.Parameters.AddWithValue("@LinkId", linkId);

            if (!(bool)(await checkSubCmd.ExecuteScalarAsync()!))
            {
                const string deleteLinkSql = "DELETE FROM links WHERE id = @LinkId";
                await using var deleteLinkCmd = new NpgsqlCommand(deleteLinkSql, connection, transaction);
                deleteLinkCmd.Parameters.AddWithValue("@LinkId", linkId);
                await deleteLinkCmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return link;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<IEnumerable<LinkEntity>> GetChatLinksAsync(long chatId, string? tag = null)
    {
        var sql = @"
            SELECT DISTINCT l.id
            FROM links l
            JOIN subscriptions s ON l.id = s.link_id
            LEFT JOIN subscription_tags st ON s.id = st.subscription_id
            LEFT JOIN tags t ON st.tag_id = t.id
            WHERE s.chat_id = @ChatId";

        if (!string.IsNullOrEmpty(tag))
        {
            sql += @"
                AND EXISTS (
                    SELECT 1 FROM subscription_tags st2
                    JOIN tags t2 ON st2.tag_id = t2.id
                    WHERE st2.subscription_id = s.id
                    AND t2.name ILIKE @Tag
                )";
        }

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@ChatId", chatId);

        if (!string.IsNullOrEmpty(tag))
            command.Parameters.AddWithValue("@Tag", $"%{tag}%");

        await using var reader = await command.ExecuteReaderAsync();

        var linkIds = new List<long>();
        while (await reader.ReadAsync())
            linkIds.Add(reader.GetInt64(0));
        await reader.CloseAsync();

        var links = new List<LinkEntity>();
        foreach (var linkId in linkIds)
        {
            var link = await LoadLinkEntityAsync(linkId, connection);
            if (link != null)
                links.Add(link);
        }

        return links;
    }

    public async Task<IEnumerable<LinkEntity>> GetAllLinksAsync()
    {
        const string sql = "SELECT id FROM links";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        var linkIds = new List<long>();
        while (await reader.ReadAsync())
            linkIds.Add(reader.GetInt64(0));
        await reader.CloseAsync();

        var links = new List<LinkEntity>();
        foreach (var linkId in linkIds)
        {
            var link = await LoadLinkEntityAsync(linkId, connection);
            if (link != null)
                links.Add(link);
        }

        return links;
    }

    public async Task UpdateLinkLastUpdatedAsync(long linkId, DateTime lastUpdated)
    {
        const string sql = "UPDATE links SET last_updated = @LastUpdated WHERE id = @LinkId";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@LinkId", linkId);
        command.Parameters.AddWithValue("@LastUpdated", lastUpdated);

        await command.ExecuteNonQueryAsync();
    }

    private async Task<LinkEntity?> LoadLinkEntityAsync(
        long linkId, NpgsqlConnection connection, NpgsqlTransaction? transaction = null)
    {
        const string sql = @"
            SELECT
                l.id, l.url, l.type, l.last_updated,
                s.id AS sub_id, s.chat_id,
                t.id AS tag_id, t.name AS tag_name
            FROM links l
            LEFT JOIN subscriptions s ON l.id = s.link_id
            LEFT JOIN subscription_tags st ON s.id = st.subscription_id
            LEFT JOIN tags t ON st.tag_id = t.id
            WHERE l.id = @LinkId";

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@LinkId", linkId);

        await using var reader = await command.ExecuteReaderAsync();

        LinkEntity? link = null;
        var subscriptions = new Dictionary<long, SubscriptionEntity>();

        while (await reader.ReadAsync())
        {
            link ??= new LinkEntity
            {
                Id = reader.GetInt64(reader.GetOrdinal("id")),
                Url = reader.GetString(reader.GetOrdinal("url")),
                Type = reader.GetString(reader.GetOrdinal("type")),
                LastUpdated = reader.GetDateTime(reader.GetOrdinal("last_updated"))
            };

            if (!reader.IsDBNull(reader.GetOrdinal("sub_id")))
            {
                var subId = reader.GetInt64(reader.GetOrdinal("sub_id"));

                if (!subscriptions.TryGetValue(subId, out var sub))
                {
                    sub = new SubscriptionEntity
                    {
                        Id = subId,
                        ChatId = reader.GetInt64(reader.GetOrdinal("chat_id")),
                        LinkId = link.Id,
                        Link = link
                    };
                    subscriptions[subId] = sub;
                }

                if (!reader.IsDBNull(reader.GetOrdinal("tag_id")))
                {
                    var tag = new TagEntity
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("tag_id")),
                        Name = reader.GetString(reader.GetOrdinal("tag_name"))
                    };

                    sub.SubscriptionTags.Add(new SubscriptionTagEntity
                    {
                        SubscriptionId = subId,
                        TagId = tag.Id,
                        Subscription = sub,
                        Tag = tag
                    });
                }
            }
        }

        if (link != null)
        {
            link.Subscriptions = subscriptions.Values.ToList();
        }

        return link;
    }

    private static string DetermineLinkType(string url)
    {
        var uri = new Uri(url);

        if (uri.Host.Contains("github.com", StringComparison.OrdinalIgnoreCase))
            return "github";

        if (uri.Host.Contains("stackoverflow.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Contains("stackexchange.com", StringComparison.OrdinalIgnoreCase))
            return "stackoverflow";

        return "unknown";
    }
}
