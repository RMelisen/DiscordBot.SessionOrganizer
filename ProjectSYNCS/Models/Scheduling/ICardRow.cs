namespace ProjectSYNCS.Models;

/// <summary>
/// A row with a card in a channel: a session, a poll, a giveaway, a /tonight call. Posting, redrawing and
/// moving the card is PostedCards' job; who may manage it, SessionPermissions.CanManage's.
/// </summary>
public interface ICardRow
{
    int Id { get; }
    ulong GuildId { get; }

    /// <summary>Who made it.</summary>
    ulong OrganizerId { get; }

    /// <summary>Where its card is now. <see cref="MessageId"/> is 0 until it's posted.</summary>
    ulong ChannelId { get; set; }
    ulong MessageId { get; set; }
}
