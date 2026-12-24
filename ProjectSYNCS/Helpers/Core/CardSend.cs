using Discord;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Sends or edits a Components V2 card together with the pictures it shows by <c>attachment://</c>
/// (a Plynling in its place or dressed, <see cref="PlynlingArt.PlaceOf"/>, <see cref="PlynlingArt.SpriteOf"/>), so no send path forgets them: the files
/// come from <see cref="PlynlingPainter.FilesFor"/> and are disposed once sent. A new send uses the
/// files call only when there is a file; an edit always sets <c>Attachments</c>, even to nothing, so a
/// picture taken off never lingers. Every card goes out with the V2 flag and, unless told otherwise,
/// <see cref="AllowedMentions.None"/>. Commands and buttons answer with a card through their base class
/// (<c>SyncsModuleBase.SendCardAsync</c>, <c>ShowCardAsync</c>), services through a channel.
/// </summary>
public static class CardSend
{
    /// <summary>A message edited into this card: <paramref name="edit"/> is the call that takes the changes.</summary>
    public static Task EditAsync(MessageComponent card, Func<Action<MessageProperties>, Task> edit) =>
        WithFilesAsync(card, files => edit(m =>
        {
            m.Show(card);
            m.Attachments = new Optional<IEnumerable<FileAttachment>>(files);
        }));

    /// <summary>A posted message, rewritten in place.</summary>
    public static Task ModifyCardAsync(this IMessageChannel channel, ulong messageId, MessageComponent card) =>
        EditAsync(card, edit => channel.ModifyMessageAsync(messageId, edit));

    // Pings off unless the caller names who may be pinged (her outing's knock: the host's owner only).
    public static async Task<IUserMessage> SendCardAsync(this IMessageChannel channel, MessageComponent card, MessageReference? reply = null,
        AllowedMentions? allowedMentions = null)
    {
        IUserMessage sent = null!;
        await WithFilesAsync(card, async files => sent = files.Count > 0
            ? await channel.SendFilesAsync(files, components: card, allowedMentions: allowedMentions ?? AllowedMentions.None,
                messageReference: reply, flags: MessageFlags.ComponentsV2)
            : await channel.SendMessageAsync(components: card, allowedMentions: allowedMentions ?? AllowedMentions.None,
                messageReference: reply, flags: MessageFlags.ComponentsV2));
        return sent;
    }

    /// <summary>Runs <paramref name="send"/> with the pictures the card shows (none for most cards), then disposes them.</summary>
    internal static async Task WithFilesAsync(MessageComponent card, Func<IReadOnlyList<FileAttachment>, Task> send)
    {
        // Drawing never breaks a send: a throw here sends the card with no picture instead.
        IReadOnlyList<FileAttachment> files;
        try
        {
            files = PlynlingPainter.FilesFor(card);
            var wanted = PlynlingPainter.NamesIn(card).Count;
            if (files.Count < wanted)
                PlynlingPainter.Log($"[CardSend] {wanted - files.Count} of {wanted} pictures could not be attached");
        }
        catch (Exception ex)
        {
            PlynlingPainter.Log($"[CardSend] could not attach the pictures: {ex.GetType().Name}: {ex.Message}");
            files = Array.Empty<FileAttachment>();
        }
        try
        {
            await send(files);
        }
        finally
        {
            foreach (var file in files) file.Dispose();
        }
    }
}
